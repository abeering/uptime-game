using System;

namespace Uptime.Connections
{
    [Serializable] public sealed class JobsTaskRecord
    {
        public string taskId, jobsId, sourceKind, sourceBusinessDemandId, sourceConnectionId, executionConnectionId, targetNodeId, userId, outcome;
        public int sourceOperationIndex, operationIndex;
        public float createdAt, deadline, completedWork, nominalRemaining;
        public bool hostile, important;
        public static JobsTaskRecord Capture(JobsTask t) => new() {
            sourceBusinessDemandId=t.Source.BusinessDemand, taskId = t.Id, jobsId = t.Owner.Node.NodeId, sourceKind = t.Source.Kind, sourceConnectionId = t.Source.SourceConnection,
            sourceOperationIndex = t.Source.SourceOperation, executionConnectionId = t.Execution?.ConnectionId, targetNodeId = t.Target,
            userId = t.User, outcome = t.Outcome?.ToString(), createdAt = t.CreatedAt, deadline = t.Deadline,
            completedWork = t.Execution?.CompletedWork ?? 0, operationIndex = t.Execution?.CurrentOperationIndex ?? 0,
            nominalRemaining = t.NominalRemaining, hostile = t.IsHostile, important = t.Source.WorkPlan.Importance == BusinessImportance.Important };
    }
    [Serializable] public sealed class JobsQueueRecord
    {
        public string nodeId;
        public bool paused;
        public int slots;
        public string[] taskOrder;
        public static JobsQueueRecord Capture(JobsState j)
        { var r = new JobsQueueRecord { nodeId = j.Node.NodeId, paused = j.Paused, slots = j.Slots, taskOrder = new string[j.Queue.Count] };
            for (int i=0;i<r.taskOrder.Length;i++) r.taskOrder[i]=j.Queue[i].Id; return r; }
    }
    [Serializable] public sealed class UserAccountRecord
    {
        public string id; public bool enabled; public int active; public float allocatedLoad, lastActivity;
        public static UserAccountRecord Capture(UserAccount a) => new() { id=a.Id, enabled=a.Enabled, active=a.ActiveCount, allocatedLoad=a.AllocatedLoad, lastActivity=a.LastActivity };
    }
    [Serializable] public sealed class JobsPlanRecord
    { public string kind, jobsId, taskId, sourceBusinessDemandId, sourceConnectionId, targetNodeId, workerUser; public int sourceOperationIndex; public double businessWork; public OperationRecord[] operations; }
}
