using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class SimulationHost
    {
        [Header("JOBS background work (planned demand substitution)")]
        [SerializeField] private JobsTuning jobsTuning = new();
        private readonly HashSet<string> taskCreationSources = new(StringComparer.Ordinal);
        private readonly List<JobsState> jobs = new();
        private readonly Dictionary<string, ConnectionSpawnPlan> pendingJobSchedulers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, JobsTask> tasks = new(StringComparer.Ordinal);
        public JobsTuning JobsTuning => jobsTuning;
        public IReadOnlyList<JobsState> Jobs => jobs;
        public JobsState JobsFor(NodeView node) { foreach (var j in jobs) if (j.Node == node) return j; return null; }
        public JobsTask TaskFor(LogicalConnectionState c) => c?.Definition.Jobs?.TaskId != null && tasks.TryGetValue(c.Definition.Jobs.TaskId, out var t) ? t : null;
        private void ResetJobs()
        {
            jobs.Clear(); tasks.Clear(); pendingJobSchedulers.Clear(); taskCreationSources.Clear();
            if (!jobsTuning.enabled) return;
            if (jobsTuning.slots < 1 || jobsTuning.slots > 8 || !float.IsFinite(jobsTuning.minimumDeadline) || jobsTuning.minimumDeadline <= 0 ||
                !float.IsFinite(jobsTuning.deadlineNominalMultiplier) || jobsTuning.deadlineNominalMultiplier <= 0) throw new InvalidOperationException("Invalid JOBS tuning");
            foreach (var n in nodes) if (UserIdentity.IsType(n.View, "JOBS")) jobs.Add(new JobsState(n.View, jobsTuning.slots));
            jobs.Sort((a,b) => string.CompareOrdinal(a.Node.NodeId,b.Node.NodeId));
        }
        public JobsTask CreateTask(JobsConnectionSpec request, float? deadline = null)
        {
            var owner = JobsFor(FindNodeResources(request.JobsId)?.View);
            if (RunEnded || owner == null || request.WorkPlan == null) return null;
            if(deadline.HasValue && (!float.IsFinite(deadline.Value) || deadline.Value<simulationTimeSeconds)) throw new InvalidOperationException("Task deadline must be finite and not in the past");
            var creator=FindConnection(request.SourceConnection);
            if(request.WorkPlan.IsHostile && (creator?.IsHostile!=true || creator.Definition.Jobs==null || request.SourceOperation<0 || (creator.Definition.Jobs.Kind!="direct" && creator.Definition.Jobs.Kind!="relay") || creator.Definition.Jobs.WorkPlan!=request.WorkPlan || creator.CompletedOperationCount<=request.SourceOperation || creator.TargetNode!=owner.Node)) return null;
            string sourceKey=request.SourceConnection!=null ? request.JobsId+":"+request.SourceConnection+":"+request.SourceOperation : request.BusinessDemand!=null?"demand:"+request.BusinessDemand:null;
            if(sourceKey!=null && taskCreationSources.Contains(sourceKey)) return null;
            var route = FindOperationRoute(owner.Node, request.WorkPlan.Target, false);
            if (route == null) return null;
            string id = owner.Node.NodeId + ":T" + (++owner.nextTask).ToString("00");
            var t = new JobsTask(id, owner, request, simulationTimeSeconds, deadline ?? simulationTimeSeconds +
                Mathf.Max(jobsTuning.minimumDeadline, NominalServiceDuration(LogicalConnectionDefinition.FromPlan(request.WorkPlan)) * jobsTuning.deadlineNominalMultiplier));
            var ledgerPlan = request.WorkPlan.WithJobs(null, Array.ConvertAll(route, n => n.Node), id: id, at: simulationTimeSeconds);
            t.Ledger = BuildState(LogicalConnectionDefinition.FromPlan(ledgerPlan));
            if(sourceKey!=null) taskCreationSources.Add(sourceKey);
            tasks.Add(id, t); owner.queue.Add(t); recorder?.RecordTask("task_created", t, simulationTimeSeconds, request.Kind);
            return t;
        }
        public bool SetJobsPaused(NodeView node, bool paused)
        {
            var j = JobsFor(node); if (RunEnded || j == null) return false;
            j.Paused = paused; recorder?.RecordJobs("jobs_control", j, simulationTimeSeconds, paused ? "pause" : "play");
            UpdateJobs(false); RefreshPayloadAllocations(); return true;
        }
        public bool MoveTask(JobsTask task, int delta)
        {
            if (RunEnded || task == null || task.Outcome.HasValue) return false;
            var q = task.Owner.queue; int old = q.IndexOf(task), next = Mathf.Clamp(old + delta, 0, q.Count - 1);
            if (old < 0 || old == next) return false;
            q.RemoveAt(old); q.Insert(next, task); recorder?.RecordTask("task_reordered", task, simulationTimeSeconds, next.ToString());
            UpdateJobs(false); RefreshPayloadAllocations(); return true;
        }
        public bool CancelTask(JobsTask t)
        {
            if (RunEnded || t == null || t.Outcome.HasValue) return false;
            bool boundary = BeginBoundaryMutation();
            try
            {
                if (t.Execution?.IsLive == true) return KillConnection(t.Execution.ConnectionId);
                if (t.Execution != null && !t.Execution.Resolution.HasValue)
                {
                    var c = t.Execution; c.TerminationPhase=c.Lifecycle; c.TerminationCause=ConnectionTerminationCause.Player;
                    c.Lifecycle=Lifecycle.Complete; c.TerminationRequiredWork=c.CurrentTotalWork;
                    Resolve(c, ConnectionResolution.Killed); return true;
                }
                FinishTask(t, ConnectionResolution.Killed);
                var penalty = health.Resolve(t.Ledger, ConnectionResolution.Killed, simulationTimeSeconds);
                if (penalty != null) recorder?.RecordHealthPenalty(penalty, health.Snapshot.Value);
                return true;
            }
            finally { EndBoundaryMutation(boundary); }
        }
        private void FinishTask(JobsTask t, ConnectionResolution result)
        {
            if (t.Outcome.HasValue) return;
            t.Outcome = result; t.Owner.queue.Remove(t);
            var ledger = t.Ledger; ledger.Resolution = result; ledger.ResolvedAtSeconds = simulationTimeSeconds;
            ledger.TerminationCause = result==ConnectionResolution.Completed ? ConnectionTerminationCause.None : t.Execution?.TerminationCause ?? (result==ConnectionResolution.TimedOut ? ConnectionTerminationCause.TaskDeadline : ConnectionTerminationCause.Player);
            if(t.Execution!=null)
            {
                ledger.CurrentOperationIndex=t.Execution.CurrentOperationIndex;
                ledger.CompletedWork=t.Execution.CompletedWork;
                ledger.TerminationPhase=t.Execution.TerminationPhase;
            }
            ledger.TerminationRequiredWork = t.Execution?.CurrentTotalWork ?? ledger.CurrentTotalWork;
            AccountBusinessFailure(ledger); CreditSuccessfulConnection(ledger);
            recorder?.RecordTask("task_resolved", t, simulationTimeSeconds, result.ToString());
        }
        private void SuspendTask(JobsTask t)
        {
            var c = t.Execution; if (c == null || !c.IsLive) return;
            c.Lifecycle = Lifecycle.Suspended; c.AllocatedLoad = 0;
            pathPresenter?.Suspend(c); recorder?.RecordTask("task_suspended", t, simulationTimeSeconds, "outside_active_set");
        }
        private void ResumeTask(JobsTask t)
        {
            if (t.Execution == null)
            {
                string id = trafficDirector.AllocateJobsId(); if (id == null) { FinishTask(t, ConnectionResolution.Canceled); return; }
                var route = FindOperationRoute(t.Owner.Node, t.Source.WorkPlan.Target, false);
                if (route == null) { FinishTask(t, ConnectionResolution.Canceled); return; }
                var spec = new JobsConnectionSpec("execution", t.Owner.Node.NodeId, t.Source.WorkPlan, t.Id,
                    t.Source.SourceConnection, t.Source.SourceOperation, UserIdentity.Worker(t.Source.WorkPlan.ProfileId));
                var plan = t.Source.WorkPlan.WithJobs(spec, Array.ConvertAll(route, n => n.Node), id: id, at: simulationTimeSeconds);
                RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
                recorder?.RecordTask("task_dispatched", t, simulationTimeSeconds, null);
            }
            else
            {
                var c = t.Execution;
                if (c.Routing == null) CommitOperationRoute(c); else ReevaluateCacheRoute(c);
                c.Lifecycle = Lifecycle.Connecting; c.ReachedRouteNodeIndex = 0; c.LinkTravelElapsedSeconds = 0;
                c.AllocatedLoad = 0;
                recorder?.RecordTask("task_resumed", t, simulationTimeSeconds, "full_ordinary_reconnect");
                if (Application.isPlaying) pathPresenter?.Add(c);
                if (!AccountPermitted(c.UserId)) RefuseAccount(c);
                else if (IsNodeOffline(c.Route[0].Node)) CancelConnection(c, c.Route[0].Node.NodeId, UnavailabilityCause(c.Route[0].Node));
            }
        }
        private void UpdateJobs(bool expire = true)
        {
            // Stable snapshots: connection resolution can remove a task during dispatch.
            foreach (var j in jobs)
            {
                var snapshot = j.queue.ToArray();
                foreach (var t in snapshot)
                {
                    if (expire && simulationTimeSeconds >= t.Deadline)
                    {
                        var c = t.Execution;
                        if (c != null && !c.Resolution.HasValue)
                        {
                            c.TerminationPhase = c.Lifecycle; c.TerminationCause = ConnectionTerminationCause.TaskDeadline;
                            c.TerminationRequiredWork = c.CurrentTotalWork; c.Lifecycle = Lifecycle.Complete; c.AllocatedLoad = 0;
                            Resolve(c, ConnectionResolution.TimedOut); pathPresenter?.Retire(c);
                        }
                        else FinishTask(t, ConnectionResolution.TimedOut);
                    }
                }
                snapshot = j.queue.ToArray();
                // Suspend before starting replacements so a paused allocation never reserves LOAD.
                for (int i = 0; i < snapshot.Length; i++) if (j.Paused || i >= j.Slots) SuspendTask(snapshot[i]);
                for (int i = 0; i < Math.Min(j.Slots, snapshot.Length); i++)
                    if (!j.Paused && !snapshot[i].Outcome.HasValue && (snapshot[i].Execution == null || snapshot[i].Execution.IsSuspended)) ResumeTask(snapshot[i]);
            }
        }
        internal JobsTaskRecord[] TaskRecords()
        { var r = new JobsTaskRecord[tasks.Count]; int i=0; foreach(var t in tasks.Values) r[i++]=JobsTaskRecord.Capture(t); return r; }
        private float NextTaskBoundary()
        {
            float left = float.PositiveInfinity;
            foreach (var j in jobs) foreach (var t in j.queue) left = Mathf.Min(left, Mathf.Max(.000001f, t.Deadline - simulationTimeSeconds));
            return left;
        }
        private void JobsCompleted(LogicalConnectionState c, int index)
        {
            var spec = c.Definition.Jobs;
            if (spec == null || spec.Kind == "execution" || index != c.OperationCount - 1) return;
            if (spec.Kind == "indirect")
            {
                var owner = FindNodeResources(spec.JobsId)?.View;
                var route = FindOperationRoute(c.TargetNode, owner, false);
                if (route == null) return;
                string id = trafficDirector.AllocateJobsId(); if (id == null) return;
                c.AccountsBusiness = false;
                var relaySpec = new JobsConnectionSpec("relay", spec.JobsId, spec.WorkPlan, source: c.ConnectionId, operation: index, user: c.UserId);
                var relay = spec.WorkPlan.WithJobs(relaySpec, Array.ConvertAll(route, n => n.Node),
                    new[] { new OperationStage(OperationKind.Write, jobsTuning.schedulingWork, jobsTuning.schedulingLoad, "Scheduling background work") }, id, simulationTimeSeconds);
                recorder?.RecordJobsTransfer(c, spec, simulationTimeSeconds, "internal_scheduler");
                pendingJobSchedulers.Add(relay.ConnectionId,relay);
                trafficDirector.QueueSpawnPlan(relay, "jobs_internal_scheduler");
            }
            else if (JobsFor(c.TargetNode) != null && c.TargetNode.NodeId == spec.JobsId)
            {
                var request = new JobsConnectionSpec(spec.Kind, spec.JobsId, spec.WorkPlan, source: c.ConnectionId, operation: index);
                var task = CreateTask(request);
                if (task != null) { c.AccountsBusiness = false; recorder?.RecordJobsTransfer(c, spec, simulationTimeSeconds, task.Id); }
            }
        }
    }
}
