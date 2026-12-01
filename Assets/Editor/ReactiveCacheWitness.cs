using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class ReactiveCacheWitness
    {
        public const string Evidence="Docs/Review/ConnectionsCompanyOperationsV0/PlaytestRefinement";
        private static readonly List<string> checks=new();
        private static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        private static void Near(float value,float expected,string label)=>Check(Math.Abs(value-expected)<.003f,label+": "+value+" / "+expected);
        private static void Until(SimulationHost h,Func<bool> done)=>OperationRoutingCacheWitness.Until(h,done);
        private static SimulationHost Open(string scene)=>OperationRoutingCacheWitness.Open(scene);
        private static LogicalConnectionState Add(SimulationHost h,string id="r0",bool hostile=false,OperationStage[] stages=null)=>OperationRoutingCacheWitness.Add(h,id,stages??new[]{new OperationStage(OperationKind.Read,200,8,"Read")},hostile:hostile);
        public static void FinalChecks(){Run();CompanyOperationsWitness.Run();RecorderPolicyEvidenceWitness.Run();}
        public static void Regressions()
        {
            Run(); CompanyOperationsWitness.Run(); RecorderPolicyEvidenceWitness.Run();
            RouteTransitionWitness.Run(); BusinessImportanceWitness.Run(); OperationRoutingCacheWitness.Regressions();
        }
        [MenuItem("Tools/Connections/Run Reactive CACHE Witness")]
        public static void Run()
        {
            checks.Clear();Directory.CreateDirectory(Evidence);
            try
            {
                foreach(string scene in CanonicalSceneAuthoring.Scenes)
                {
                    var h=Open(scene);var a=Add(h);var peer=OperationRoutingCacheWitness.Add(h,"p0",new[]{new OperationStage(OperationKind.Read,1000,8,"Peer")},purpose:"sales-export");
                    Until(h,()=>a.CompletedWork>10);float work=a.CompletedWork,deadline=a.ServiceDeadlineSeconds,start=a.OperationStartedAtSeconds;double value=a.BusinessWorkValue;
                    Near(peer.AllocatedLoad,5,"shared DB before intervention");Check(h.TrySetCachePurpose("product-lookup",out _),"reactive policy accepted");
                    Check(a.IsRerouting&&a.IsCached&&a.CompletedWork==0&&a.AllocatedLoad==0,"already-processing READ visibly reroutes, discards WORK and releases allocation");
                    Near(a.CurrentTotalWork,50,"requirements recomputed from original WORK");Near(a.DesiredLoad,4,"requirements recomputed from original LOAD");Near(peer.AllocatedLoad,8,"DB peer receives immediate relief");
                    Check(a.ServiceDeadlineSeconds==deadline&&a.BusinessWorkValue==value&&a.ConnectionId=="r0"&&a.Importance==BusinessImportance.Ordinary,"identity/value/importance/original deadline preserved");
                    var receipt=h.Recorder.CurrentLog.events.Last(e=>e.type=="cache_operation_reconfigured"&&e.connectionId=="r0").cacheReconfiguration;
                    Check(receipt.destinationChanged&&receipt.previous.actualDestination=="DB"&&receipt.decision.actualDestination=="CACHE"&&receipt.discardedWork==work&&receipt.requiredWorkAfter==50,"raw recorder records policy route decision and exact discarded progress");
                    Until(h,()=>a.IsActive);Check(a.OperationStartedAtSeconds==start&&h.Recorder.CurrentLog.events.Count(e=>e.type=="operation_started"&&e.connectionId=="r0")==1,"reroute resumes same operation without duplicate start");
                    h.StepSimulation(.5f);work=a.CompletedWork;int revision=a.RouteRevision;h.TrySetCachePurpose("product-lookup",out _);
                    Check(a.CompletedWork==work&&a.RouteRevision==revision,"unchanged selection/destination does not reset progress");
                    h.TrySetCachePurpose(null,out _);Check(a.IsRerouting&&!a.IsCached&&a.CompletedWork==0&&a.CurrentTotalWork==200&&a.DesiredLoad==8,"clearing policy returns cached READ to original requirements and ordinary destination");
                    // During reroute, latest selection wins only at its completed traversal boundary.
                    h.TrySetCachePurpose("sales-export",out _);h.TrySetCachePurpose("product-lookup",out _);
                    int before=a.RouteRevision;h.StepSimulation(.1f);Check(a.RouteRevision==before&&a.IsRerouting,"policy edits do not overlap an in-flight route transition");
                    Until(h,()=>a.IsActive&&a.IsCached);Check(a.RouteRevision==before+1&&a.CurrentTotalWork==50&&a.DesiredLoad==4,"latest pending selection coalesces once without compounded factors");
                    Check(a.ServiceDeadlineSeconds==deadline&&a.OperationStartedAtSeconds==start,"repeated policy changes preserve service and operation clocks");
                    h.KillConnection("p0");Until(h,()=>a.IsComplete);Check(a.Resolution==ConnectionResolution.Completed&&h.WorkCreditCount==1&&h.CreditedWork==value,"repeated intervention credits whole business WORK exactly once");
                    Check(h.Recorder.CurrentLog.events.Count(e=>e.type=="operation_completed"&&e.connectionId=="r0")==1,"same operation completes once after repeated rerouting");
                    // Initial CONNECTING policies coalesce at first destination establishment.
                    h=Open(scene);a=Add(h);var original=a.Routing;h.TrySetCachePurpose("product-lookup",out _);h.TrySetCachePurpose(null,out _);
                    Until(h,()=>a.IsActive);Check(ReferenceEquals(original,a.Routing)&&a.RouteRevision==1&&a.TargetNode.NodeId=="DB","CONNECTING latest-clear preserves initial commitment without needless transition");
                    h=Open(scene);a=Add(h);h.TrySetCachePurpose("product-lookup",out _);Until(h,()=>a.IsRerouting);
                    Check(a.HasEstablished&&a.CompletedWork==0&&a.IsCached,"CONNECTING latest-match reroutes at establishment before any processing");
                    Until(h,()=>a.IsActive);Check(h.Recorder.CurrentLog.events.Count(e=>e.type=="connection_established")==1&&h.Recorder.CurrentLog.events.Count(e=>e.type=="operation_started")==1,"initial coalescing establishes connection and starts operation exactly once");
                    // Blocked cache must not discard work or start a failover/retry loop.
                    h=Open(scene);a=Add(h);Until(h,()=>a.CompletedWork>5);h.TryInjectInfection("CACHE",InfectionKind.Blackout,0,out _);work=a.CompletedWork;revision=a.RouteRevision;
                    h.TrySetCachePurpose("product-lookup",out _);Check(a.CompletedWork==work&&a.RouteRevision==revision&&a.TargetNode.NodeId=="DB"&&a.IsActive,"unavailable CACHE retains work/destination; no automatic failover");
                    Check(h.Recorder.CurrentLog.events.Last(e=>e.type=="cache_operation_reconfigured"&&e.connectionId=="r0").cacheReconfiguration.decision.reason=="cache_unavailable_or_unreachable","unavailable decision recorded honestly");
                    // Timers/modifiers/logs continue on the same hostile operation, including during reroute.
                    h=Open(scene);a=Add(h,hostile:true,stages:new[]{new OperationStage(OperationKind.Read,200,8,"Hostile READ",CompletionEffect.InfectionDelivery,
                        behaviors:new[]{new TimedModifierBehaviorDefinition("work",0,0,40,2),TimedModifierBehaviorDefinition.Overload("later",1,2)},
                        payload:new InfectionPayload(InfectionKind.PhantomLoad,2),logs:new[]{new PlannedOperationLog(.01f,"first"),new PlannedOperationLog(.5f,"middle"),new PlannedOperationLog(1,"last")})});
                    Until(h,()=>a.CompletedWork>8);start=a.OperationStartedAtSeconds;var first=a.EmittedLogs.First();h.TrySetCachePurpose("product-lookup",out _);
                    Near(a.CurrentTotalWork,60,"CACHE composes live WORK modifier once");Near(a.DesiredLoad,5,"CACHE composes live LOAD modifier once");
                    h.StepSimulation(.26f);Check(a.IsRerouting&&a.Behaviors.ActiveModifiers.Count==2,"already-started operation timer fires during reactive traversal");
                    Until(h,()=>h.SimulationTimeSeconds>start+2.1f);Check(a.Behaviors.ActiveModifiers.Count==2&&a.Behaviors.History.Count==2&&a.OperationStartedAtSeconds==start,"operation timers continue through reroute and modifiers are never restarted");
                    Check(ReferenceEquals(first,a.EmittedLogs.First())&&a.EmittedLogs.Count(l=>l.Activity=="first")==1,"previous evidence retained without duplication after reset progress");
                    h.TrySetCachePurpose(null,out _);Until(h,()=>a.IsActive);Near(a.CurrentTotalWork,240,"return uses original plus modifiers, not cached requirements");Near(a.DesiredLoad,12,"return restores composed uncached LOAD");
                    h.TrySetCachePurpose("product-lookup",out _);Until(h,()=>a.IsComplete);
                    Check(a.Behaviors.History.Count(e=>e.Action==ModifierChangeKind.Added)==2&&a.EmittedLogs.Select(l=>l.Activity).SequenceEqual(new[]{"first","middle","last"}),"hostile modifiers/evidence each occur once across repeated interventions");
                    Check(h.Occurrences.Count==1&&h.Infections.Single().Target.View.NodeId=="CACHE"&&h.CreditedWork==0&&h.LegitimateFailureCount==0,"hostile completion effect preserved once at latest actual destination");
                    // Completed operation history is retained when a later READ is redirected.
                    h=Open(scene);a=Add(h,stages:new[]{new OperationStage(OperationKind.Write,.4f,4,"First"),new OperationStage(OperationKind.Read,100,4,"Second")});
                    Until(h,()=>a.CurrentOperationIndex==1&&a.CompletedWork>1);var firstDestination=a.OperationDestinationAt(0);deadline=a.ServiceDeadlineSeconds;
                    h.TrySetCachePurpose("product-lookup",out _);Check(a.CompletedOperationCount==1&&a.OperationDestinationAt(0)==firstDestination&&a.ServiceDeadlineSeconds==deadline&&a.CompletedWork==0,"prior operation history survives reactive later READ reset");
                    Until(h,()=>a.IsComplete);Check(h.WorkCreditCount==1&&Math.Abs(h.CreditedWork-100.4)<.001,"multi-operation job retains original business value once");
                    // Timeout and blackout keep existing interruption/accounting behavior during intervention.
                    h=Open(scene);a=Add(h);Until(h,()=>a.CompletedWork>1);deadline=a.ServiceDeadlineSeconds;h.TrySetCachePurpose("product-lookup",out _);h.TryInjectInfection("API",InfectionKind.Blackout,0,out _);
                    Check(a.Resolution==ConnectionResolution.Canceled&&a.TerminationPhase==Lifecycle.Rerouting&&h.LegitimateFailureCount==1&&h.CreditedWork==0,"retained-prefix blackout interrupts reactive reroute once");
                    h=Open(scene);a=Add(h);Until(h,()=>a.CompletedWork>1);deadline=a.ServiceDeadlineSeconds;OperationRoutingCacheWitness.Set(h.FindNodeResources("DB"),"baselineLoad",9.9f);
                    while(h.SimulationTimeSeconds<deadline-.3f&&!a.IsComplete)h.StepSimulation(.02f);
                    h.TrySetCachePurpose("product-lookup",out _);h.StepSimulation(1);
                    Check(a.Resolution==ConnectionResolution.TimedOut&&a.ServiceDeadlineSeconds==deadline&&a.TerminationPhase==Lifecycle.Rerouting&&h.LegitimateFailureCount==1,"reactive reroute consumes original remaining service budget");
                    // READ launch effects retain eligibility checks on a live intervention.
                    h=Open(scene);a=OperationRoutingCacheWitness.Add(h,"launch",new[]{new OperationStage(OperationKind.Read,20,4,"Launch",CompletionEffect.PayloadLaunch,launch:new PayloadLaunchSpec("DB",PayloadMotionProfile.Steady))},target:"API",hostile:true);
                    Until(h,()=>a.CompletedWork>1);work=a.CompletedWork;h.TrySetCachePurpose("product-lookup",out _);
                    Check(!a.IsCached&&a.CompletedWork==work&&a.TargetNode.NodeId=="API","reactive READ retains effect-route compatibility check");Until(h,()=>a.IsComplete);
                    Check(h.Occurrences.Single().LaunchedPayloadId!=null,"incompatible READ still launches its original effect once");
                }
            }
            finally{File.WriteAllLines(Evidence+"/reactive-cache-checks.txt",checks);}
            Debug.Log("ReactiveCacheWitness PASS: "+checks.Count+" assertions.");
        }
    }
}
