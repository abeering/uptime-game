using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class CompanyShiftCompositionWitness
    {
        public const string Evidence="Docs/Review/ConnectionsProceduralShiftV0";
        private static readonly List<string> checks=new();
        private static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        public static void Set(object obj,string field,object value)=>CompanyOperationsWitness.Set(obj,field,value);
        private static void Until(SimulationHost h,float time){while(h.SimulationTimeSeconds<time&&!h.RunEnded)h.StepSimulation(.02f);}
        private static RunEvent[] Events(SimulationHost h,string type)=>h.Recorder.CurrentLog.events.Where(e=>e.type==type).ToArray();
        private static string Trace(CompanyShiftPlan plan)=>JsonUtility.ToJson(plan.Record())+"|"+string.Join("|",new[]{plan.Briefing}.Concat(plan.Events).SelectMany(p=>p.Instructions.Select(i=>p.Id+":"+JsonUtility.ToJson(i))));
        public static SimulationHost Open(CompanyCircumstance force=CompanyCircumstance.ProductLaunch)
        {
            var h=CompanyOperationsWitness.Open(false,false);var ops=h.GetComponent<CompanyOperationsDirector>();
            Set(ops,"mode",CompanyOperationsMode.ProceduralShift);Set(ops,"proceduralShift",new CompanyShiftSettings {forceCircumstance=force});
            h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();return h;
        }
        [MenuItem("Tools/Connections/Run Company Shift Composition Witness")]
        public static void Run()
        {
            checks.Clear();Directory.CreateDirectory(Evidence);
            try
            {
                var selections=new HashSet<string>();
                foreach(int seed in new[]{0,1,2,3,42,99,1701,2026})
                {
                    var a=CompanyShiftComposer.Compose(new CompanyShiftSettings(),seed,new PromotionalEmailSettings());
                    var b=CompanyShiftComposer.Compose(new CompanyShiftSettings(),seed,new PromotionalEmailSettings());
                    Check(Trace(a)==Trace(b),"same-seed circumstance/composition/arrival replay "+seed);selections.Add(Trace(a));
                    Check(a.Events.Count==2&&a.Events.Select(p=>p.EventTypeId).Distinct().Count()==2&&a.Events.Select(p=>p.Id).Distinct().Count()==2,"two distinct types and instance IDs "+seed);
                    Check(a.Events[0].StartsAtSeconds>=45&&a.Events[0].StartsAtSeconds<=60&&a.Events[1].StartsAtSeconds-a.Events[0].StartsAtSeconds>=45&&a.Events[1].StartsAtSeconds-a.Events[0].StartsAtSeconds<=70,"authored placement bounds "+seed);
                    var r=a.Record();Check(r.events.All(e=>e.plannedRequestCount>0&&e.firstTrafficAtSeconds>=e.startsAtSeconds&&e.lastTrafficAtSeconds>=e.firstTrafficAtSeconds)&&a.Briefing.StartsAtSeconds==5,"manifest records planned traffic bounds and one delayed briefing "+seed);
                }
                Check(selections.Count>1,"different seeds vary frozen composition");
                Check(CompanyShiftComposer.Compose(new CompanyShiftSettings(),1569938791,new PromotionalEmailSettings()).CircumstanceId=="product-launch" &&
                    CompanyShiftComposer.Compose(new CompanyShiftSettings(),190528411,new PromotionalEmailSettings()).CircumstanceId=="financial-audit",
                    "requested Advanced seeds select product launch and financial audit");
                foreach(var c in new[]{CompanyCircumstance.ProductLaunch,CompanyCircumstance.FinancialAudit,CompanyCircumstance.AccidentalVirality})
                {
                    var settings=new CompanyShiftSettings {forceCircumstance=c,eventCount=3};
                    var plan=CompanyShiftComposer.Compose(settings,1701,new PromotionalEmailSettings());
                    Check(plan.CircumstanceId==CompanyBusinessEvents.CircumstanceId(c)&&plan.Events.Select(p=>p.EventTypeId).OrderBy(x=>x).SequenceEqual(CompanyBusinessEvents.Pool(c).OrderBy(x=>x)),"forced circumstance selects its complete eligible pool: "+c);
                    string frozen=Trace(plan);settings.eventCount=1;settings.firstEventMinSeconds=999;Check(Trace(plan)==frozen,"Inspector settings cannot mutate composed plan: "+c);
                    Check(plan.Events.All(p=>p.Instructions.Count(i=>i.kind==CompanyInstructionKind.InstantMessage)==1)&&plan.Briefing.Instructions.Count==1,"one shift briefing plus each event's contextual cue: "+c);
                }
                Content();Overlap();Endings();
            }
            finally{File.WriteAllLines(Evidence+"/composition-checks.txt",checks);}
            Debug.Log("CompanyShiftCompositionWitness PASS: "+checks.Count+" assertions.");
        }
        private static void Content()
        {
            var h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();
            var expected=new Dictionary<string,int> { ["promotional-email"]=7,["advertising-campaign"]=6,["conversion-push"]=5,["sales-history-export"]=3,["inventory-verification"]=4,["revenue-reconciliation"]=2,["storefront-surge"]=8,["product-curiosity"]=6,["impulse-purchases"]=5 };
            foreach(var c in new[]{CompanyCircumstance.ProductLaunch,CompanyCircumstance.FinancialAudit,CompanyCircumstance.AccidentalVirality})
            foreach(string type in CompanyBusinessEvents.Pool(c))
            {
                var plan=CompanyBusinessEvents.Build(type,"test-"+type,50,new System.Random(99),new PromotionalEmailSettings());
                var spawns=plan.Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate).ToArray();
                Check(spawns.Sum(i=>i.quantity)==expected[type]&&plan.EventTypeId==type&&plan.Id!=type,"authored quantity and separate type/instance: "+type);
                Check(spawns.All(i=>c==CompanyCircumstance.FinancialAudit?i.importantChance>=.85f:c==CompanyCircumstance.AccidentalVirality?i.importantChance<=.2f:i.importantChance>=.25f&&i.importantChance<=.75f),"circumstance importance character: "+type);
                foreach(var spawn in spawns)
                {
                    var request=t.GenerateCompanyPlan(spawn.purposeId,50+spawn.afterSeconds,spawn.importantChance,new System.Random(99),new System.Random(100));
                    var profile=t.Profiles.Single(p=>p.id==spawn.purposeId);
                    Check(!request.IsHostile&&request.ImportanceSelectionChance==spawn.importantChance&&(request.Importance==BusinessImportance.Important)==(request.ImportanceSelectionRoll<spawn.importantChance)&&request.Operations.Select(o=>o.Operation).SequenceEqual(profile.operations.Select(o=>o.operation))&&t.EffectiveTargetIds(profile).Contains(request.Target.NodeId)&&Math.Abs(request.BusinessWorkValue-request.Operations.Sum(o=>(double)o.TotalWork/o.DesiredLoad))<.001,"canonical legitimate recipe, Advanced destination and shift credit: "+type+"/"+spawn.purposeId);
                }
            }
        }
        private static void Overlap()
        {
            var h=Open();var ops=h.GetComponent<CompanyOperationsDirector>();var t=h.GetComponent<ConnectionTrafficDirector>();
            // Repeat the SAME type with distinct instances: ownership/provenance must not collide.
            h.ResetSimulation();h.Recorder.BeginRun();Set(ops,"mode",CompanyOperationsMode.Disabled);ops.BeginRun();
            var first=CompanyBusinessEvents.Build("sales-history-export","repeat-a",10,new System.Random(1),new PromotionalEmailSettings());
            var second=CompanyBusinessEvents.Build("sales-history-export","repeat-b",30,new System.Random(2),new PromotionalEmailSettings());
            ops.Schedule(first);ops.Schedule(second);Until(h,31);
            Check(t.LegitimateRateCapCount==2&&t.EffectiveLegitimateMeanArrivalSeconds==90,"overlapping same-type instances acquire distinct owned caps");
            Until(h,71);Check(t.LegitimateRateCapCount==1&&t.EffectiveLegitimateMeanArrivalSeconds==90,"first release leaves overlapping second instance's cap intact");
            Until(h,91);Check(t.LegitimateRateCapCount==0&&t.EffectiveLegitimateMeanArrivalSeconds==20,"second release restores ordinary mean");
            var queued=Events(h,"plan_queued");Check(queued.Length==6&&queued.All(e=>e.companyEventTypeId=="sales-history-export")&&queued.Select(e=>e.companyEventId).Distinct().Count()==2&&Events(h,"company_request_admitted").Length==6,"same-type instance provenance reaches queue and actual admission");
            Check(Events(h,"company_instruction_executed").Select(e=>e.companyEventId+"/"+e.companyInstructionId).Distinct().Count()==Events(h,"company_instruction_executed").Length,"owner-qualified instructions dispatch once without collisions");
            h=Open(CompanyCircumstance.FinancialAudit);ops=h.GetComponent<CompanyOperationsDirector>();string expected=Trace(ops.CurrentShiftPlan);
            Until(h,65);h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();Check(Trace(ops.CurrentShiftPlan)==expected&&h.GetComponent<ConnectionTrafficDirector>().LegitimateRateCapCount==0,"reset clears prior owners/requests and reconstructs deterministic shift");
        }
        private static void Endings()
        {
            foreach(bool success in new[]{false,true})
            {
                var h=Open();Set(h,"shiftWorkTarget",success?.02f:100000f);Set(h,"businessFailureLimit",1);
                if(success){OperationRoutingCacheWitness.Add(h,"finish",new[]{new OperationStage(OperationKind.Read,.1f,4,"Witness")});Until(h,3);}
                else{BusinessImportanceWitness.Add(h,"finish",false);h.KillConnection("finish");}
                Check(h.RunEnded&&h.Ending==(success?RunEnding.ShiftComplete:RunEnding.Fired),"existing "+h.Ending+" can end before event starts");
                Check(h.Recorder.CurrentLog.run.companyShift.events.Length==2&&Events(h,"company_request_generated").Length==0&&h.LegitimateFailureCount==(success?0:1),"future undispatched requests are never counted as business failures");
                int count=h.Recorder.CurrentLog.events.Count;h.StepSimulation(300);Check(h.Recorder.CurrentLog.events.Count==count,"no dispatch/recording after early "+h.Ending);
                Retain(h,success?"early-success":"early-failure");
            }
            var partial=Open(CompanyCircumstance.FinancialAudit);Until(partial,partial.GetComponent<CompanyOperationsDirector>().CurrentShiftPlan.Events[0].StartsAtSeconds+4);
            Set(partial,"businessFailureLimit",1);BusinessImportanceWitness.Add(partial,"stop",false);partial.KillConnection("stop");
            Check(Events(partial,"company_request_generated").Length>0&&Events(partial,"company_request_generated").Length<partial.Recorder.CurrentLog.run.companyShift.events.Sum(e=>e.plannedRequestCount),"failed shift preserves partial dispatch and outstanding generated work");Retain(partial,"partial-failure");
            var earlyComplete=Open(CompanyCircumstance.FinancialAudit);Until(earlyComplete,earlyComplete.GetComponent<CompanyOperationsDirector>().CurrentShiftPlan.Events[0].StartsAtSeconds+4);
            Set(earlyComplete,"shiftWorkTarget",.02f);OperationRoutingCacheWitness.Add(earlyComplete,"finish",new[]{new OperationStage(OperationKind.Read,.1f,4,"Early completion witness")});Until(earlyComplete,earlyComplete.SimulationTimeSeconds+3);
            Check(earlyComplete.Ending==RunEnding.ShiftComplete&&Events(earlyComplete,"company_request_generated").Length>0&&earlyComplete.Recorder.CurrentLog.snapshots.Last().connections.Any(c=>c.lifecycle=="Active"),"success can retain unfinished event work and undispatched future requests without a completion gate");Retain(earlyComplete,"partial-success");
            var full=Open(CompanyCircumstance.FinancialAudit);var plan=full.GetComponent<CompanyOperationsDirector>().CurrentShiftPlan;
            float afterTraffic=plan.Record().events.Max(e=>e.lastTrafficAtSeconds)+.1f;Until(full,afterTraffic);
            Check(Events(full,"company_request_generated").Length==plan.Record().events.Sum(e=>e.plannedRequestCount)&&full.RuntimeConnections.Any(c=>c.IsLive),"all traffic can dispatch while generated connections remain outstanding");Retain(full,"fully-dispatched");
            Until(full,400);Check(Events(full,"company_request_generated").All(e=>full.FindConnection(e.connectionId)?.Resolution.HasValue==true)&&full.LegitimateFailureCount==full.BusinessFailures.Count,"terminal generation retains ordinary resolution and business accounting");Retain(full,"terminal-requests");
        }
        private static void Retain(SimulationHost h,string name)
        {
            h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds);h.Recorder.FlushAndExportForDiagnostics();
            File.WriteAllText(Evidence+"/"+name+".json",JsonUtility.ToJson(h.Recorder.CurrentLog,true));
        }
        public static void Regressions()
        {
            Run();CompanyOperationsWitness.Run();ReactiveCacheWitness.Run();RecorderPolicyEvidenceWitness.Run();RouteTransitionWitness.Run();BusinessImportanceWitness.Run();OperationRoutingCacheWitness.Regressions();
        }
    }
}
