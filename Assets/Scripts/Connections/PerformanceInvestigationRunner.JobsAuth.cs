using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Uptime.Connections
{
    // Explicit optional cases in the existing rendered harness; never enabled by gameplay.
    public sealed partial class PerformanceInvestigationRunner
    {
        private string infrastructureWorkload;
        private readonly List<JobsTask> taskWorkload=new();
        private float nextTaskChurn;
        private int taskChurns;
        private bool accountRevoked, accountReenabled, disruptionStarted, failOpenArrivals;
        private void ResetInfrastructureWorkload()
        {
            infrastructureWorkload=Arg("-performanceWorkload","ordinary"); taskWorkload.Clear(); nextTaskChurn=8; taskChurns=0;
            accountRevoked=accountReenabled=disruptionStarted=failOpenArrivals=false;
            if(infrastructureWorkload!="ordinary" && host.Jobs.Count==0) throw new Exception("JOBS performance cases require a JOBS topology (size 9)");
        }
        private void FixedInfrastructureWorkload(float now)
        {
            if(infrastructureWorkload=="ordinary") return;
            var owner=host.Jobs[0];
            if(now>=3 && taskWorkload.Count==0)
            {
                var origin=host.Nodes.First(n=>n.View.NodeId=="EXT1").View;
                var target=host.Databases[0].Resources.View;
                for(int i=0;i<6;i++)
                {
                    var plan=new ConnectionSpawnPlan(now,"task-plan"+i,Route(origin,target),"inventory-sync","Inventory Reconciliations",
                        new[]{new OperationStage(OperationKind.Write,1000,2,"Controlled task workload")});
                    taskWorkload.Add(host.CreateTask(new JobsConnectionSpec("rendered_performance",owner.Node.NodeId,plan)));
                }
                Event("tasks-created");
            }
            if((infrastructureWorkload=="jobs-churn"||infrastructureWorkload=="combined") && now>=nextTaskChurn && now<20)
            {
                if(taskChurns%2==0) host.SetJobsPaused(owner.Node,!owner.Paused);
                else if(owner.Queue.Count>2) host.MoveTask(owner.Queue[owner.Queue.Count-1],-owner.Queue.Count);
                taskChurns++;nextTaskChurn+=.5f;Event("task-membership-change");
            }
            if((infrastructureWorkload=="account-revocation"||infrastructureWorkload=="combined") && now>=12 && !accountRevoked)
            { host.ToggleAccount("svc_inventory",out _);accountRevoked=true;Event("account-disabled"); }
            if(infrastructureWorkload=="combined" && now>=13 && !disruptionStarted)
            {
                foreach(var n in host.Nodes) if(UserIdentity.IsType(n.View,"AUTH")) host.ApplyCondition(n,new ConditionPayload(ConditionKind.Disrupted,5),"performance");
                disruptionStarted=true;Event("auth-disrupted");
            }
            if(infrastructureWorkload=="combined" && now>=14 && !failOpenArrivals)
            { SpawnJobs(6,1000,2);failOpenArrivals=true;Event("fail-open-arrivals"); }
            if(accountRevoked && now>=(infrastructureWorkload=="combined"?19:17) && !accountReenabled)
            { host.ToggleAccount("svc_inventory",out _);SpawnJobs(3,1000,2);accountReenabled=true;Event("account-enabled-future-arrivals"); }
            if(now>=20) foreach(var t in taskWorkload) if(!t.Outcome.HasValue) host.CancelTask(t);
        }
        private void AppendInfrastructureOutcome(StringBuilder line)
        {
            if(infrastructureWorkload=="ordinary")return;
            foreach(var t in taskWorkload) line.Append('|').Append(t.Id).Append(':').Append(t.Outcome).Append(':').Append(t.Execution?.Lifecycle)
                .Append(':').Append(t.Execution?.ConnectionId).Append(':').Append((t.Execution?.CompletedWork??0).ToString("F4",System.Globalization.CultureInfo.InvariantCulture));
            line.Append("|auth:").Append(host.AuthUsable).Append(':').Append(host.Account("svc_inventory").Enabled);
        }
        [Serializable] private sealed class TaskWorkloadResult
        { public string workload;public int membershipChanges,failures,creditCount;public double credit;public JobsTaskRecord[] tasks; }
        private void WriteInfrastructureWorkload(string prefix)
        {
            if(infrastructureWorkload=="ordinary")return;
            File.WriteAllText(prefix+".task-workload.json",JsonUtility.ToJson(new TaskWorkloadResult { workload=infrastructureWorkload,
                membershipChanges=taskChurns,failures=host.LegitimateFailureCount,creditCount=host.WorkCreditCount,credit=host.CreditedWork,
                tasks=taskWorkload.Select(JobsTaskRecord.Capture).ToArray() },true));
        }
    }
}
