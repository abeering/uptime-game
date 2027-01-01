using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class JobsAuthWitness
    {
        public const string Evidence="Docs/Review/ConnectionsJobsAuthV1";
        private static readonly List<string> checks=new();
        private static void Check(bool good,string text) { checks.Add((good?"PASS ":"FAIL ")+text); if(!good) throw new Exception(text); }
        private static void Near(double actual,double expected,string label,double tolerance=.002) => Check(Math.Abs(actual-expected)<tolerance,label+$" expected {expected:0.######}, observed {actual:0.######}");
        internal static SimulationHost Open(string scene="ConnectionsEndgame")
        { var h=InfrastructureWitness.Open(scene); h.DatabaseTuning.corruptorWearPerWork=0; return h; }
        internal static void Advance(SimulationHost h,float seconds) { for(float left=seconds;left>.000001f;left-=.02f) h.StepSimulation(Math.Min(.02f,left)); }
        internal static ConnectionSpawnPlan Work(SimulationHost h,string id="work1",float work=24,OperationKind kind=OperationKind.Write,string purpose="inventory-sync",bool hostile=false)
        {
            var origin=h.Nodes.First(n=>n.View.NodeId.StartsWith("EXT")).View; var target=h.Databases[0].Resources.View;
            var route=PerformanceOptimizationWitness.Route(origin,target,h.PhysicalLinks.Select(l=>l.View).ToArray());
            return new ConnectionSpawnPlan(h.SimulationTimeSeconds,id,route,purpose,"Inventory Reconciliations",new[]{new OperationStage(kind,work,2,"Reconciling inventory")},hostile);
        }
        internal static JobsTask Task(SimulationHost h,float work=24,float? due=null,string kind="witness",JobsState owner=null)
        { owner??=h.Jobs[0]; return h.CreateTask(new JobsConnectionSpec(kind,owner.Node.NodeId,Work(h,work:work)),due.HasValue?h.SimulationTimeSeconds+due:null); }
        internal static LogicalConnectionState AccountConnection(SimulationHost h,string user,bool hostile=false,float work=100)
        {
            for(int i=0;i<1000;i++)
            {
                string id=(hostile?"h":"u")+i;
                if(h.HasEverUsedId(id) || UserIdentity.Assign("inventory-sync",id,0,hostile)!=user) continue;
                return h.RegisterConnection(LogicalConnectionDefinition.FromPlan(Work(h,id,work,hostile:hostile)));
            }
            throw new Exception("No account fixture");
        }
        [MenuItem("Tools/Connections/Run JOBS and AUTH Witness")]
        public static void Run()
        {
            Directory.CreateDirectory(Evidence); checks.Clear();
            try { Paths(); Suspension(); Accounting(); AccountsAndDisruption(); Duplicates(); Boundaries(); }
            finally { File.WriteAllLines(Evidence+"/mechanical-checks.txt",checks); }
        }
        private static void Paths()
        {
            foreach(string mode in new[]{"auto","direct","indirect"})
            {
                var h=Open(); var traffic=h.GetComponent<ConnectionTrafficDirector>(); var plan=traffic.QueueJobsScenario(mode);
                Advance(h,6.2f);
                var t=h.Jobs[0].Queue.Single();
                Check(t.Execution!=null && t.Execution.SchedulerControlled && t.Execution.Definition.Route[0].Node==h.Jobs[0].Node,mode+" creates exactly one real internal execution connection");
                Check(t.Source.Kind==(mode=="auto"?"developer_autonomous":mode=="indirect"?"relay":"direct"),mode+" causal source retained");
                Check(h.Jobs[0].Node==t.Owner.Node,mode+" task owner retained"); Near(t.Deadline,t.CreatedAt+90,mode+" task deadline starts at creation");
                Near(h.FindNodeResources(h.Jobs[0].Node.NodeId).ConnectionRequestedLoad,0,mode+" outgoing task has no duplicate local LOAD");
                Check(h.CreditedWork==0 && h.WorkCreditCount==0,mode+" scheduler/relay completion does not duplicate CREDIT");
                Advance(h,20); Check(t.Outcome==ConnectionResolution.Completed,mode+" execution completes obligation");
                Near(h.CreditedWork,12,mode+" exact single original business value"); Check(h.WorkCreditCount==1 && h.LegitimateFailureCount==0,mode+" exact-once successful accounting");
            }
            foreach(string mode in new[]{"direct","indirect"})
            {
                var h=Open(); var plan=h.GetComponent<ConnectionTrafficDirector>().QueueJobsScenario(mode); Advance(h,.1f);
                Check(h.KillConnection(plan.ConnectionId),mode+" scheduling source can be intercepted"); Advance(h,10);
                Check(h.Jobs[0].Queue.Count==0 && h.WorkCreditCount==0 && h.LegitimateFailureCount==1,mode+" interrupted source creates no task and one failure");
            }
            {
                var h=Open(); h.GetComponent<ConnectionTrafficDirector>().QueueJobsScenario("indirect"); Advance(h,2.2f);
                var relay=h.RuntimeConnections.Single(c=>c.Definition.Jobs?.Kind=="relay"); Check(h.KillConnection(relay.ConnectionId),"internal scheduler can be killed"); Advance(h,5);
                Check(h.Jobs[0].Queue.Count==0 && h.LegitimateFailureCount==1 && h.CreditedWork==0,"killed relay is one failure without phantom task or credit");
            }
            {
                var h=Open(); var p=h.GetComponent<ConnectionTrafficDirector>().QueueJobsScenario("direct",hostile:true); Advance(h,2.2f);
                var t=h.Jobs[0].Queue.Single(); Check(t.IsHostile,"hostile task has completed hostile scheduler provenance");
                Advance(h,15); Check(h.Infections.Any(i=>i.Target.View==h.Databases[0].Resources.View) && t.Outcome==ConnectionResolution.Completed,"causal hostile execution delivers through ordinary infection lifecycle");
                Check(h.WorkCreditCount==0 && h.LegitimateFailureCount==0,"hostile chain has no legitimate business receipts");
            }
        }
        private static void Suspension()
        {
            var h=Open(); var a=Task(h,100); var b=Task(h,100); var c=Task(h,100); Advance(h,1);
            var execution=a.Execution; string id=execution.ConnectionId, user=execution.UserId; float work=execution.CompletedWork, deadline=a.Deadline;
            Check(h.Jobs[0].Queue.Count==3 && c.Execution==null,"two slots admit first two and retain a never-dispatched waiting task");
            Check(h.MoveTask(c,-1) && b.Execution.IsSuspended && c.Execution!=null,"cross-boundary reorder suspends only leaving member and admits new member");
            Check(a.Execution==execution && a.Execution.IsLive,"reorder within active set preserves established member");
            h.SetJobsPaused(h.Jobs[0].Node,true); Advance(h,1);
            Near(execution.CompletedWork,work,"pause preserves performed WORK"); Near(execution.AllocatedLoad,0,"pause releases LOAD");
            Check(h.CreditedWork==0 && h.LegitimateFailureCount==0 && a.Deadline==deadline,"suspension is not a terminal business outcome and deadline stays absolute");
            h.SetJobsPaused(h.Jobs[0].Node,false); Advance(h,.1f);
            Check(a.Execution==execution && execution.ConnectionId==id && execution.UserId==user && execution.CompletedWork>work,"resume preserves task, connection, user and productive WORK");
            Near(execution.ServiceDeadlineSeconds,deadline,"execution uses task's original absolute service deadline");
            InfrastructureWitness.Set(h,"connectionTravelSecondsPerLink",.6f); InfrastructureWitness.Set(execution,"<TravelSecondsPerLink>k__BackingField",.6f);
            h.SetJobsPaused(h.Jobs[0].Node,true); float retained=execution.CompletedWork; h.SetJobsPaused(h.Jobs[0].Node,false);
            Check(execution.IsConnecting && execution.ReachedRouteNodeIndex==0,"resume requires full ordinary re-establishment from JOBS origin");
            Advance(h,.1f); Near(execution.CompletedWork,retained,"reconnection performs no processing WORK");
            Check(h.CancelTask(b) && b.Outcome==ConnectionResolution.Killed && b.Execution.Resolution==ConnectionResolution.Killed,"queue X cancels suspended execution permanently");
            Check(h.LegitimateFailureCount==1,"suspended cancellation resolves business exactly once");
            h=Open(); h.SetJobsPaused(h.Jobs[0].Node,true); var waiting=Task(h,10,.5f); Advance(h,.7f);
            Check(waiting.Execution==null && waiting.Outcome==ConnectionResolution.TimedOut && h.LegitimateFailureCount==1,"never-dispatched paused task expires once from creation deadline");
            h=Open(); var read=TaskFromRead(h); Advance(h,.5f); var old=read.Execution; float before=old.CompletedWork;
            h.SetJobsPaused(h.Jobs[0].Node,true); h.TrySetCachePurpose("product-lookup",out _); h.SetJobsPaused(h.Jobs[0].Node,false);
            Check(old==read.Execution && old.IsCached && old.CompletedWork==0 && before>0,"resume respects ordinary changed CACHE destination and discards only current WORK");
            Check(read.Deadline==old.ServiceDeadlineSeconds,"CACHE change does not reset task deadline");
        }
        private static JobsTask TaskFromRead(SimulationHost h) => h.CreateTask(new JobsConnectionSpec("read_fixture",h.Jobs[0].Node.NodeId,Work(h,work:100,kind:OperationKind.Read,purpose:"product-lookup")));
        private static void Accounting()
        {
            var h=Open(); var t=Task(h,10); Advance(h,.1f); string id=t.Execution.ConnectionId;
            Check(h.KillConnection(id),"ordinary kill cancels task execution"); Advance(h,10);
            Check(t.Outcome==ConnectionResolution.Killed && h.LegitimateFailureCount==1 && h.WorkCreditCount==0 && !h.CancelTask(t),"kill is permanent exact-once task failure with no retry");
            h=Open(); t=Task(h,100); Advance(h,1); float performed=t.Execution.CompletedWork;h.KillConnection(t.Execution.ConnectionId);
            Near(h.BusinessFailures.Single().CompletedWork,performed,"task failure receipt retains actual execution WORK");
            h=Open(); h.SetJobsPaused(h.Jobs[0].Node,true); t=Task(h,10);
            Check(t.Execution==null && h.CancelTask(t),"queue cancellation before ID assignment"); Check(h.LegitimateFailureCount==1 && h.Shift.lost==5,"waiting cancellation enters existing failure/lost accounting once");
            h=Open(); t=Task(h,10,.1f); Advance(h,.3f); Check(t.Outcome==ConnectionResolution.TimedOut && h.LegitimateFailureCount==1,"running task deadline is authoritative without a restarted service budget");
            h.ResetSimulation(); Check(h.Jobs.All(j=>j.Queue.Count==0) && h.WorkCreditCount==0 && h.LegitimateFailureCount==0,"shift reset clears task state without manufacturing failures");
        }
        private static void AccountsAndDisruption()
        {
            var h=Open(); var legitimate=AccountConnection(h,"svc_inventory"); var hostile=AccountConnection(h,"svc_inventory",true);
            Advance(h,.1f); h.RefreshAuthTelemetry();
            Check(legitimate.UserId==hostile.UserId && !legitimate.IsHostile && hostile.IsHostile,"same stable account supports legitimate and hostile activity");
            Check(h.Account("svc_inventory").ActiveCount==2 && h.ActiveNamedUsers==1,"AUTH counts active accounts across network without mandatory AUTH routing");
            Near(h.Account("svc_inventory").AllocatedLoad,legitimate.AllocatedLoad+hostile.AllocatedLoad,"network-wide aggregate allocated LOAD");
            Check(legitimate.UserVisible,"usable AUTH exposes USER in INSPECT"); h.ShowUserInInspect=false; Check(!legitimate.UserVisible,"Inspector AUTH-only lookup comparison hides INSPECT field"); h.ShowUserInInspect=true;
            Check(h.AuthKill(hostile) && legitimate.IsLive,"individual AUTH kill uses ordinary visible identity without collateral account kill");
            Check(h.ToggleAccount("svc_inventory",out _) && legitimate.Resolution==ConnectionResolution.Killed,"account disable revokes existing membership and legitimate collateral matters");
            int failures=h.LegitimateFailureCount; var refused=AccountConnection(h,"svc_inventory");
            Check(refused.Resolution==ConnectionResolution.Canceled && h.LegitimateFailureCount==failures+1,"future disabled account attempt refuses once without reroll");
            Check(!h.ToggleAccount("PUBLIC",out _),"PUBLIC cannot be disabled");
            var auth=h.Nodes.First(n=>UserIdentity.IsType(n.View,"AUTH"));
            h.ApplyCondition(auth,new ConditionPayload(ConditionKind.Disrupted,.5f),"witness"); h.RefreshPayloadAllocations();
            Check(!h.AuthUsable && !h.IsNodeOffline(auth.View) && !legitimate.UserVisible,"DISRUPTED removes capability while node remains online");
            var bypass=AccountConnection(h,"svc_inventory"); Advance(h,.1f);
            Check(bypass.IsLive && !h.Account("svc_inventory").Enabled,"fail-open admits real activity without erasing disabled policy");
            var authWork=h.GetComponent<ConnectionTrafficDirector>().QueueAuthDisruption(auth.View.NodeId); Advance(h,.1f);
            Check(h.FindConnection(authWork.ConnectionId).IsLive && auth.ConnectionRequestedLoad>0,"disrupted AUTH continues ordinary processing LOAD");
            Advance(h,.6f); Check(h.AuthUsable && bypass.Resolution==ConnectionResolution.Killed && !h.Account("svc_inventory").Enabled,"expiry restores stored enforcement and revokes surviving disabled-account activity");
            Check(h.ToggleAccount("svc_inventory",out _) && AccountConnection(h,"svc_inventory").IsLive && refused.IsComplete,"re-enable allows new attempts without resurrecting old connections");
            h=Open(); var plan=h.GetComponent<ConnectionTrafficDirector>().QueueAuthDisruption("AUTH"); Advance(h,.1f); h.KillConnection(plan.ConnectionId); Advance(h,15);
            Check(h.ConditionFor(h.FindNodeResources("AUTH").View,ConditionKind.Disrupted)==null,"kill before hostile AUTH completion prevents disruption");
            plan=h.GetComponent<ConnectionTrafficDirector>().QueueAuthDisruption("AUTH"); Advance(h,13);
            Check(h.ConditionFor(h.FindNodeResources("AUTH").View,ConditionKind.Disrupted)!=null,"real eligible hostile completion installs timed disruption");
            h=Open(); var task=Task(h,100); Advance(h,.1f); h.ToggleAccount("svc_inventory",out _);
            Check(task.Outcome==ConnectionResolution.Killed && h.LegitimateFailureCount==1,"AUTH revocation resolves executing task once");
            var blocked=Task(h,100); Advance(h,.1f); Check(blocked.Outcome==ConnectionResolution.Canceled && h.LegitimateFailureCount==2,"disabled worker dispatch refuses and resolves queued obligation once");
            h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds); var log=h.Recorder.CurrentLog;
            Check(log.events.Any(e=>e.type=="task_resolved") && log.events.Any(e=>e.type=="account_refused_connection") && log.snapshots.Last().tasks.Length==2,"task/account recorder lineage and snapshots are additive and exact");
            File.WriteAllText(Evidence+"/representative-run.json",JsonUtility.ToJson(log,true));
        }
        internal static void CloneNode(SimulationHost h,string originalId,string nextId)
        {
            var original=h.FindNodeResources(originalId).View; var clone=UnityEngine.Object.Instantiate(original,original.transform.parent);
            InfrastructureWitness.Set(clone,"nodeId",nextId); InfrastructureWitness.Set(h,"nodes",h.Nodes.Concat(new[]{new NodeResources(clone,10)}).ToArray());
            var edge=UnityEngine.Object.Instantiate(h.PhysicalLinks.First(l=>l.View.NodeA==original||l.View.NodeB==original).View);
            var other=edge.NodeA==original?edge.NodeB:edge.NodeA;
            InfrastructureWitness.Set(edge,"nodeA",other); InfrastructureWitness.Set(edge,"nodeB",clone); InfrastructureWitness.Set(edge,"linkId",nextId+"edge");
            InfrastructureWitness.Set(h,"physicalLinks",h.PhysicalLinks.Concat(new[]{new PhysicalLinkReference(edge)}).ToArray());
        }
        private static void Duplicates()
        {
            var h=Open(); CloneNode(h,"JOBS","JOBS2"); CloneNode(h,"AUTH","AUTH2"); h.ResetSimulation();
            Check(h.Jobs.Count==2,"duplicate JOBS owns independent queues"); var one=Task(h,100,owner:h.Jobs[0]); var two=Task(h,100,owner:h.Jobs[1]); Advance(h,.1f);
            h.SetJobsPaused(h.Jobs[0].Node,true); Check(one.Execution.IsSuspended && two.Execution.IsLive,"pause affects only one JOBS owner");
            h.ApplyCondition(h.FindNodeResources("AUTH"),new ConditionPayload(ConditionKind.Disrupted,5)); h.RefreshPayloadAllocations();
            Check(h.AuthUsable,"one usable duplicate AUTH retains shared authority"); h.ToggleAccount("svc_inventory",out _); Check(two.Outcome==ConnectionResolution.Killed,"duplicate AUTH shares one account registry");
            h=Open("Connections"); Check(h.Jobs.Count==0,"no-JOBS canonical network retains ordinary workload");
            bool rejected=false; try { h.GetComponent<ConnectionTrafficDirector>().QueueJobsScenario("auto"); } catch(InvalidOperationException){rejected=true;} Check(rejected,"no-JOBS developer request is bounded unavailable");
            h.ToggleAccount("svc_inventory",out _); var auth=h.FindNodeResources("AUTH").View; InfrastructureWitness.Set(auth,"nodeId","SERVICE"); Advance(h,.05f);
            var c=AccountConnection(h,"svc_inventory"); Check(!h.AuthUsable && c.IsLive && !c.UserVisible,"no-AUTH network is fail-open with hidden USER, not anonymous reassignment");
            InfrastructureWitness.Set(auth,"nodeId","AUTH"); Advance(h,.05f); Check(c.Resolution==ConnectionResolution.Killed,"restored AUTH enforces retained account policy");
        }
        private static void Boundaries()
        {
            var h=Open(); var malicious=Work(h,hostile:true);
            Check(h.CreateTask(new JobsConnectionSpec("clean",h.Jobs[0].Node.NodeId,malicious))==null,"clean JOBS rejects source-free hostile task");
            var traffic=h.GetComponent<ConnectionTrafficDirector>(); traffic.QueueJobsScenario("direct",hostile:true);Advance(h,2.2f);
            var hostileTask=h.Jobs[0].Queue.Single();
            Check(h.CreateTask(hostileTask.Source)==null && h.Jobs[0].Queue.Count==1,"same completed scheduler cannot create duplicate obligations");
            h=Open(); h.SetJobsPaused(h.Jobs[0].Node,true);
            var important=Work(h).WithBusinessImportance(BusinessImportance.Important);
            var task=h.CreateTask(new JobsConnectionSpec("important",h.Jobs[0].Node.NodeId,important)); h.CancelTask(task);
            Check(h.LegitimateFailureCount==1 && h.BusinessFailureUnits==h.ImportantFailureMultiplier,"waiting IMPORTANT task uses existing weighted failure cost once");
            h=Open(); var a=Task(h,1000);var b=Task(h,1000);
            var ordinary=InfrastructureWitness.Add(h,"contend",purpose:"inventory-sync",kind:OperationKind.Write,load:20,work:1000);Advance(h,.1f);
            var db=h.Databases[0].Resources; float available=db.LoadCapacity-db.BaselineLoad;
            Near(a.Execution.AllocatedLoad+b.Execution.AllocatedLoad+ordinary.AllocatedLoad,available,"task and ordinary oversubscription share authoritative target capacity");
            float before=a.Execution.CompletedWork,rate=a.Execution.ActualWorkRate;Advance(h,.2f);
            Near(a.Execution.CompletedWork-before,rate*.2,"task WORK derives from the same allocated LOAD rate");
            h.SetJobsPaused(h.Jobs[0].Node,true);h.RefreshPayloadAllocations();Near(ordinary.AllocatedLoad,Math.Min(20,available),"suspension releases allocation to foreground traffic");
            h=Open(); h.GetComponent<ConnectionTrafficDirector>().QueueJobsScenario("indirect");Advance(h,2.05f);
            Near(h.Shift.eligible,12,"handoff keeps one business obligation across pending relay boundary");
            Advance(h,4);Near(h.Shift.eligible,12,"task transfer retains original eligible business value once");
            h=Open();
            var hopping=Work(h,"hp1",100,hostile:true);
            // Manual mode needs an authored positive interval; the production path normally supplies it.
            hopping=new ConnectionSpawnPlan(0,"hp1",hopping.Route,hopping.ProfileId,hopping.ClaimedPurpose,hopping.Operations,isHostile:true,
                identityHopSeconds:.1f,identitySeed:17,identityMode:ConnectionIdentityMode.ContinuousHopping);
            var hoppingSpec=new JobsConnectionSpec("direct",h.Jobs[0].Node.NodeId,hopping);
            var scheduler=hopping.WithJobs(hoppingSpec,PerformanceOptimizationWitness.Route(hopping.Origin,h.Jobs[0].Node,h.PhysicalLinks.Select(l=>l.View).ToArray()),
                new[]{new OperationStage(OperationKind.Write,4,2,"Scheduling hopping fixture")});
            h.GetComponent<ConnectionTrafficDirector>().QueueSpawnPlan(scheduler,"witness");Advance(h,2.05f);
            var hoppingTask=h.Jobs[0].Queue.Single();
            h.SetJobsPaused(h.Jobs[0].Node,true);float paused=hoppingTask.Execution.CompletedWork;Advance(h,1);
            Near(h.SimulationTimeSeconds,3.05,"suspended hopping execution cannot stall fixed-step boundaries");
            Near(hoppingTask.Execution.CompletedWork,paused,"suspended hopping execution preserves WORK");
            h.SetJobsPaused(h.Jobs[0].Node,false);Advance(h,.2f);Check(hoppingTask.Execution.IsActive,"hopping execution resumes ordinary processing");
            h=Open();
            foreach(var mode in new[]{ConnectionIdentityMode.Masked,ConnectionIdentityMode.ReactiveMisdirection})
            {
                var p=Work(h,mode==ConnectionIdentityMode.Masked?"m1":"r1",100,hostile:true).WithManualIdentity(mode);
                var c=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(p));Advance(h,.05f);string visible=c.KnownIdentity;
                Check(!h.AuthKill(c) && c.IsLive,"AUTH individual kill preserves "+mode+" addressing protection");
                if(mode==ConnectionIdentityMode.ReactiveMisdirection)Check(c.KnownIdentity!=visible,"failed AUTH alias kill triggers existing misdirection reaction");
            }
            bool anomaly=false,normal=false;
            for(int i=0;i<1000;i++){string id="check"+i;var legit=UserIdentity.Assign("inventory-sync",id,1701,false);var bad=UserIdentity.Assign("inventory-sync",id,1701,true);anomaly|=legit!=bad;normal|=legit==bad;}
            Check(anomaly&&normal,"hostile identities share ordinary users with a bounded unexpected-user subset");
        }
        public static void Regressions()
        {
            Directory.CreateDirectory(Evidence);var results=new List<string>();
            void Isolate(UnityEngine.SceneManagement.Scene scene,OpenSceneMode mode)
            {
                var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>(); if(h==null)return;
                h.DatabaseTuning.readWearPerWork=h.DatabaseTuning.writeWearPerWork=h.DatabaseTuning.executeWearPerWork=0;
                h.JobsTuning.enabled=false;h.ShowUserInInspect=false;InfrastructureWitness.Set(h,"authDisruptionChance",0f);
            }
            EditorSceneManager.sceneOpened+=Isolate;
            try
            {
                foreach(Action suite in new Action[]{InfectionWitness.Run,OperationRoutingCacheWitness.Run,RecorderWitness.Run,
                    InfrastructureWitness.Run,CorruptorWitness.Run,BusinessImportanceWitness.Run,RunDirectorWitness.Run,
                    PerformanceOptimizationWitness.Validate,MaskedIdentityWitness.Run,ReactiveIdentityWitness.Run})
                { try{suite();results.Add("PASS "+suite.Method.DeclaringType.Name);}catch(Exception e){results.Add("FAIL "+suite.Method.DeclaringType.Name+" "+e);} }
            }
            finally {EditorSceneManager.sceneOpened-=Isolate;File.WriteAllLines(Evidence+"/regressions.txt",results);}
            if(results.Any(x=>x.StartsWith("FAIL")))throw new Exception("Regression failure; see receipt");
        }
        public static void Validate() { Run(); Regressions(); }
        public static void ValidateAndBuild() { Validate(); PerformanceInvestigation.Build(); }
        public static void LegitimateOnly()
        {
            Directory.CreateDirectory(Evidence);
            var rows=new List<string>{"seed,jobs_enabled,arrived,admitted,unadmitted,tasks_created,tasks_completed,tasks_failed,active_tasks,peak_queue,credited,failures,health"};
            foreach(int seed in new[]{1701,42,9001}) foreach(bool enabled in new[]{false,true})
            {
                var h=Open(); var traffic=h.GetComponent<ConnectionTrafficDirector>();
                h.JobsTuning.enabled=enabled;traffic.RandomizeSeed=false;traffic.Seed=seed;traffic.AutoGenerationEnabled=true;traffic.HostileGenerationEnabled=false;
                InfrastructureWitness.Set(h,"serviceTimeoutsEnabled",true);InfrastructureWitness.Set(h,"connectionTravelSecondsPerLink",.6f);InfrastructureWitness.Set(h,"naturalLoadNoiseEnabled",true); h.DatabaseTuning.readWearPerWork=.00004f;h.DatabaseTuning.writeWearPerWork=.00012f;h.DatabaseTuning.executeWearPerWork=.00008f;
                h.ResetSimulation(); h.Recorder.BeginRun();int peak=0;
                for(int step=0;step<3000;step++) {h.StepSimulation(.2f);peak=Math.Max(peak,h.Jobs.Sum(j=>j.Queue.Count));}
                var log=h.Recorder.CurrentLog; var demand=traffic.BusinessDemand;
                int created=log.events.Count(e=>e.type=="task_created"),complete=log.events.Count(e=>e.type=="task_resolved"&&e.reason=="Completed"),failed=log.events.Count(e=>e.type=="task_resolved"&&e.reason!="Completed");
                rows.Add($"{seed},{enabled},{demand.arrived},{demand.admitted},{demand.unadmitted},{created},{complete},{failed},{h.Jobs.Sum(j=>j.Queue.Count)},{peak},{h.CreditedWork:0.###},{h.LegitimateFailureCount},{h.Health.Value:0.###}");
                if(log.events.Any(e=>e.type=="task_created"&&e.task.hostile))throw new Exception("Clean JOBS invented hostile task");
                h.Recorder.EndRun();
            }
            File.WriteAllLines(Evidence+"/legitimate-only.csv",rows);
        }
    }
}
