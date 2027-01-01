namespace Uptime.Connections
{
    public sealed partial class ConnectionsRunRecorder
    {
        public void RecordTask(string type, JobsTask task, float now, string reason)
        {
            if (!IsRecording) return; var e = CreateEvent(type, now);
            e.task = JobsTaskRecord.Capture(task); e.jobsQueue = JobsQueueRecord.Capture(task.Owner); e.reason = reason; CommitEvent(e);
        }
        public void RecordJobs(string type, JobsState jobs, float now, string reason)
        { if (!IsRecording) return; var e = CreateEvent(type, now); e.jobsQueue = JobsQueueRecord.Capture(jobs); e.reason = reason; CommitEvent(e); }
        public void RecordJobsTransfer(LogicalConnectionState source, JobsConnectionSpec spec, float now, string reason)
        {
            if (!IsRecording) return; var e = CreateEvent("jobs_obligation_transferred", now);
            e.connectionId = source.ConnectionId; e.reason = reason; e.userId = source.UserId; e.targetNodeId = spec.JobsId; CommitEvent(e);
        }
        public void RecordAccount(string type, string user, float now, string reason)
        { if (!IsRecording) return; var e = CreateEvent(type, now); e.userId = user; e.reason = reason; CommitEvent(e); }
        private void CaptureJobsAuth(NetworkSnapshot snapshot)
        {
            host.RefreshAuthTelemetry();
            var list = host.TaskRecords(); snapshot.tasks = list;
            snapshot.jobs = new JobsQueueRecord[host.Jobs.Count]; for(int i=0;i<snapshot.jobs.Length;i++) snapshot.jobs[i]=JobsQueueRecord.Capture(host.Jobs[i]);
            snapshot.accounts = new UserAccountRecord[host.Accounts.Count]; for(int i=0;i<snapshot.accounts.Length;i++) snapshot.accounts[i]=UserAccountRecord.Capture(host.Accounts[i]);
            snapshot.authUsable=host.AuthUsable;
        }
        private static JobsPlanRecord JobsPlan(LogicalConnectionDefinition d)
        {
            var j = d.Jobs; if (j == null) return null;
            return new JobsPlanRecord { sourceBusinessDemandId=j.BusinessDemand, kind=j.Kind, jobsId=j.JobsId, taskId=j.TaskId, sourceConnectionId=j.SourceConnection,
                sourceOperationIndex=j.SourceOperation, targetNodeId=j.WorkPlan.Target.NodeId, workerUser=UserIdentity.Worker(j.WorkPlan.ProfileId),
                businessWork=j.WorkPlan.BusinessWorkValue, operations=Definition(LogicalConnectionDefinition.FromPlan(j.WorkPlan)).operations };
        }
    }
}
