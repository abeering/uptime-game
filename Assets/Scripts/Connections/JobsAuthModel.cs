using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    [Serializable] public sealed class JobsTuning
    {
        public bool enabled = true;
        [Range(1, 8)] public int slots = 2;
        [Range(0, 1)] public float autonomousDemandShare = .04f, indirectWriteChance = .06f, hostileSchedulingChance = .15f;
        [Min(1)] public float minimumDeadline = 90, deadlineNominalMultiplier = 3;
        [Min(.01f)] public float schedulingWork = 4, schedulingLoad = 2;
    }
    // JOBS-only concrete plan provenance. WorkPlan has no JOBS context of its own.
    public sealed class JobsConnectionSpec
    {
        public string Kind { get; }
        public string JobsId { get; }
        public string TaskId { get; }
        public string SourceConnection { get; }
        public int SourceOperation { get; }
        public string User { get; }
        public string BusinessDemand { get; }
        public ConnectionSpawnPlan WorkPlan { get; }
        public JobsConnectionSpec(string kind, string jobs, ConnectionSpawnPlan work, string task = null,
            string source = null, int operation = -1, string user = null, string demand = null)
        { BusinessDemand=demand; Kind = kind; JobsId = jobs; WorkPlan = work; TaskId = task; SourceConnection = source; SourceOperation = operation; User = user; }
    }
    public sealed class JobsState
    {
        public NodeView Node { get; }
        public bool Paused { get; internal set; }
        public int Slots { get; }
        internal readonly List<JobsTask> queue = new();
        internal int nextTask;
        public IReadOnlyList<JobsTask> Queue => queue;
        internal JobsState(NodeView node, int slots) { Node = node; Slots = slots; }
    }
    public sealed class JobsTask
    {
        public string Id { get; }
        public JobsState Owner { get; }
        public JobsConnectionSpec Source { get; }
        public float CreatedAt { get; }
        public float Deadline { get; }
        public LogicalConnectionState Execution { get; internal set; }
        internal LogicalConnectionState Ledger;
        public ConnectionResolution? Outcome { get; internal set; }
        public string User => UserIdentity.Worker(Source.WorkPlan.ProfileId);
        public bool IsHostile => Source.WorkPlan.IsHostile;
        public string VisibleConnection => Execution?.KnownIdentity ?? "—";
        public string Target => Execution?.TargetNode.NodeId ?? Source.WorkPlan.Target.NodeId;
        public float NominalRemaining
        {
            get
            {
                if (Execution == null) { float nominal=0; foreach(var stage in Source.WorkPlan.Operations) nominal+=stage.TotalWork/Mathf.Max(.001f,stage.DesiredLoad); return nominal; }
                float time = Execution.RemainingWork / Mathf.Max(.001f, Execution.Definition.LoadAt(Execution.CurrentOperationIndex) * Execution.LoadMultiplier);
                for (int i = Execution.CurrentOperationIndex + 1; i < Execution.OperationCount; i++) time += Execution.Definition.WorkAt(i) / Mathf.Max(.001f, Execution.Definition.LoadAt(i));
                return time;
            }
        }
        internal JobsTask(string id, JobsState owner, JobsConnectionSpec source, float time, float deadline)
        { Id = id; Owner = owner; Source = source; CreatedAt = time; Deadline = deadline; }
    }
    public sealed class UserAccount
    {
        public string Id { get; }
        public bool Enabled { get; internal set; } = true;
        public int ActiveCount { get; internal set; }
        public float AllocatedLoad { get; internal set; }
        public float LastActivity { get; internal set; } = -1;
        public bool IsPublic => Id == "PUBLIC";
        internal UserAccount(string id) => Id = id;
    }
    public static class UserIdentity
    {
        public static readonly string[] Accounts = { "PUBLIC", "svc_checkout", "svc_inventory", "svc_reporting", "svc_ops" };
        public static string Worker(string purpose) => purpose == "inventory-sync" ? "svc_inventory" : purpose == "sales-export" ? "svc_reporting" :
            purpose == "queue-dispatch" || purpose == "file-archive" ? "svc_ops" : "svc_checkout";
        public static string Assign(string purpose, string id, int seed, bool hostile)
        {
            int hash = DatabaseSchema.Hash(seed + ":user:" + id + ":" + purpose);
            string normal = purpose == "product-lookup" ? (hash % 4 == 0 ? "svc_checkout" : "PUBLIC") :
                purpose == "inventory-sync" || purpose == "sales-export" || purpose == "cart-pricing" || purpose == "order-submit" || purpose == "queue-dispatch" || purpose == "file-archive" ?
                (hash % 8 == 0 ? "svc_ops" : Worker(purpose)) : "PUBLIC";
            return hostile && hash % 100 < 8 ? Accounts[(Array.IndexOf(Accounts, normal) + 1 + hash % 4) % Accounts.Length] : normal;
        }
        public static bool IsType(NodeView node, string type) => node != null && (node.NodeId.Equals(type, StringComparison.OrdinalIgnoreCase) ||
            node.NodeId.StartsWith(type, StringComparison.OrdinalIgnoreCase) && int.TryParse(node.NodeId.AsSpan(type.Length), out _));
    }
}
