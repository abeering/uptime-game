using System;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class ConnectionTrafficDirector
    {
        internal string AllocateJobsId() => NewId();
        private ConnectionSpawnPlan ConfigureInfrastructurePlan(ConnectionSpawnPlan plan)
        {
            if (plan == null || plan.Jobs != null) return plan;
            if (plan.IsHostile && UserIdentity.IsType(plan.Target, "AUTH") &&
                new System.Random(DatabaseSchema.Hash(seed + ":auth-disruption:" + plan.ConnectionId)).NextDouble() < host.AuthDisruptionChance)
                plan = plan.WithAuthDisruption();
            if (host.Jobs.Count == 0) return plan;
            if (UserIdentity.IsType(plan.Target, "JOBS") && plan.ProfileId == "inventory-sync" &&
                (!plan.IsHostile || plan.LoaderAttack==null && Array.Exists(plan.Operations,o=>o.EffectOnCompletion==CompletionEffect.InfectionDelivery) && new System.Random(DatabaseSchema.Hash(seed + ":hostile-task:" + plan.ConnectionId)).NextDouble() < host.JobsTuning.hostileSchedulingChance))
            {
                var databases=new System.Collections.Generic.List<NodeView>();
                foreach(var n in host.Nodes) if(DatabaseSchema.IsDatabase(n.View)) databases.Add(n.View);
                databases.Sort((a,b)=>string.CompareOrdinal(a.NodeId,b.NodeId));
                if(databases.Count==0)return plan;
                NodeView target=databases[DatabaseSchema.Hash(seed+":task-destination:"+plan.ConnectionId)%databases.Count];
                NodeView[] workRoute;
                try { workRoute = FindRoute(plan.Origin, target); } catch (InvalidOperationException) { return plan; }
                var work = plan.WithJobs(null, workRoute);
                var spec = new JobsConnectionSpec("direct", plan.Target.NodeId, work, user: plan.UserId);
                return plan.WithJobs(spec, stages: new[] { new OperationStage(OperationKind.Write,
                    host.JobsTuning.schedulingWork, host.JobsTuning.schedulingLoad, "Scheduling inventory reconciliation") });
            }
            if (!plan.IsHostile && !UserIdentity.IsType(plan.Target, "JOBS"))
            {
                int last = plan.Operations.Length - 1; var stage = plan.Operations[last];
                if (stage.Operation == OperationKind.Write && stage.EffectOnCompletion == CompletionEffect.None &&
                    new System.Random(DatabaseSchema.Hash(seed + ":indirect-task:" + plan.ConnectionId)).NextDouble() < host.JobsTuning.indirectWriteChance)
                {
                    var owner = host.Jobs[DatabaseSchema.Hash(plan.ConnectionId + ":jobs") % host.Jobs.Count];
                    var half = new OperationStage(stage.Operation, stage.TotalWork * .5f, stage.DesiredLoad, stage.ActivityDescription,
                        behaviors: stage.Behaviors, logs: stage.PlannedLogs, intendedDestination: stage.IntendedDestination, databaseBehavior: stage.DatabaseBehavior);
                    var work = plan.WithJobs(null, stages: new[] { half });
                    var stages = (OperationStage[])plan.Operations.Clone(); stages[last] = half;
                    return plan.WithJobs(new JobsConnectionSpec("indirect", owner.Node.NodeId, work, user: plan.UserId), stages: stages);
                }
            }
            return plan;
        }
        private bool SubstituteAutonomousTask(ConnectionSpawnPlan plan)
        {
            if (plan == null || plan.Jobs != null || host.Jobs.Count == 0 || UserIdentity.IsType(plan.Target, "JOBS") ||
                new System.Random(DatabaseSchema.Hash(seed + ":autonomous-task:" + plan.ConnectionId)).NextDouble() >= host.JobsTuning.autonomousDemandShare) return false;
            var owner = host.Jobs[DatabaseSchema.Hash(plan.ConnectionId + ":jobs") % host.Jobs.Count];
            return host.CreateTask(new JobsConnectionSpec("autonomous_business_demand", owner.Node.NodeId, plan, demand: plan.ConnectionId)) != null;
        }
        public ConnectionSpawnPlan QueueJobsScenario(string pathway, string jobsId = null, bool hostile = false)
        {
            if (host.Jobs.Count == 0) throw new InvalidOperationException("No JOBS instance");
            var owner = jobsId == null ? host.Jobs[0] : host.JobsFor(host.FindNodeResources(jobsId)?.View);
            if (owner == null) throw new InvalidOperationException("Unknown JOBS");
            NodeView target = null, origin = null;
            foreach (var n in host.Nodes) { if (target == null && DatabaseSchema.IsDatabase(n.View)) target = n.View; if (origin == null && IsAmbientOrigin(n.View.NodeId)) origin = n.View; }
            if (target == null || origin == null) throw new InvalidOperationException("No compatible inventory workload");
            string id = NewId(); if (id == null) throw new InvalidOperationException("IDs exhausted");
            var stage = new OperationStage(OperationKind.Write, 24, 2, "Updating inventory", hostile ? CompletionEffect.InfectionDelivery : CompletionEffect.None,
                payload: hostile ? new InfectionPayload(InfectionKind.PhantomLoad, host.DefaultPhantomLoad) : null);
            var work = new ConnectionSpawnPlan(host.SimulationTimeSeconds, id, FindRoute(origin, target), "inventory-sync", "Inventory Reconciliations", new[] { stage }, hostile);
            if (pathway == "auto")
            {
                if (host.CreateTask(new JobsConnectionSpec("developer_autonomous", owner.Node.NodeId, work)) == null) throw new InvalidOperationException("No execution route");
                return work;
            }
            if (pathway != "direct" && pathway != "indirect") throw new InvalidOperationException("jobstest auto|direct|indirect|hostile [JOBS]");
            var spec = new JobsConnectionSpec(pathway, owner.Node.NodeId, work, user: work.UserId);
            var route = FindRoute(origin, pathway == "direct" ? owner.Node : target);
            var scheduler = work.WithJobs(spec, route, new[] { new OperationStage(OperationKind.Write, 4, 2, "Scheduling inventory work") });
            QueueSpawnPlan(scheduler, "developer_jobs"); return scheduler;
        }
        public ConnectionSpawnPlan QueueAuthDisruption(string nodeId)
        {
            var node = host.FindNodeResources(nodeId)?.View;
            if (!UserIdentity.IsType(node, "AUTH")) throw new InvalidOperationException("AUTH target required");
            NodeView origin = null; foreach (var n in host.Nodes) if (IsAmbientOrigin(n.View.NodeId)) { origin = n.View; break; }
            string id = NewId(); if (id == null) throw new InvalidOperationException("IDs exhausted");
            var plan = new ConnectionSpawnPlan(host.SimulationTimeSeconds, id, FindRoute(origin, node), "customer-login", "Customer Authentications",
                new[] { new OperationStage(OperationKind.Execute, 24, 2, "Processing authentication data", CompletionEffect.ConditionApplication,
                    condition: new ConditionPayload(ConditionKind.Disrupted, host.AuthDisruptionSeconds)) }, true);
            QueueSpawnPlan(plan, "developer_auth_disruption"); return plan;
        }
    }
}
