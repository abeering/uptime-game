using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Uptime.Connections.Display;

namespace Uptime.Connections.EditorTools
{
    public static class SmallReadableBaselineWitness
    {
        public const string Scene="Assets/Scenes/Connections.unity";
        public const string Evidence="Docs/Review/ConnectionsSmallReadableBaselineV0";
        private static readonly List<string> checks=new(),contrast=new();
        private static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        public static void Set(object obj,string field,object value)=>CompanyOperationsWitness.Set(obj,field,value);
        private static SimulationHost Open()
        {
            EditorSceneManager.OpenScene(Scene);var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();h.enabled=false;
            var t=h.GetComponent<ConnectionTrafficDirector>();t.RandomizeSeed=false;t.Seed=1701;
            h.ResetSimulation();h.Recorder.BeginRun();h.GetComponent<CompanyOperationsDirector>().BeginRun();return h;
        }
        private static void Until(SimulationHost h,float at){while(h.SimulationTimeSeconds<at&&!h.RunEnded)h.StepSimulation(.02f);}
        [MenuItem("Tools/Connections/Run Small Readable Baseline Witness")]
        public static void Run()
        {
            checks.Clear();contrast.Clear();Directory.CreateDirectory(Evidence);
            try
            {
                var h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();var ops=h.GetComponent<CompanyOperationsDirector>();
                var refs=new SerializedObject(ops);
                Check(refs.FindProperty("host").objectReferenceValue==h&&refs.FindProperty("traffic").objectReferenceValue==t&&refs.FindProperty("communications").objectReferenceValue==UnityEngine.Object.FindFirstObjectByType<TextCommunicationDirector>()&&refs.FindProperty("company").objectReferenceValue==UnityEngine.Object.FindFirstObjectByType<CompanyKillFeedback>().Company,"Small existing host/traffic/company/communication bindings");
                Check(ops.Mode==CompanyOperationsMode.Disabled&&ops.ContentVariant==CompanyContentVariant.Small,"authored explicit Small content and Disabled opt-in default");
                Check(h.Nodes.Select(n=>n.View.NodeId).OrderBy(x=>x).SequenceEqual(new[]{"API","AUTH","CACHE","DB","EXT1"})&&h.PhysicalLinks.Length==4,"Small retains its five nodes and four physical links");
                Check(h.ShiftWorkTarget==1000&&h.BusinessFailureLimit==10&&h.ImportantFailureMultiplier==3&&t.LegitimateWorkloadMultiplier==1.5f&&Math.Abs(t.LegitimateMeanArrivalSeconds-23.225807f)<.001&&t.HostileMeanIntervalSeconds==45&&t.ImportantConnectionChance==.05f,"accepted goals/costs/capacity pacing/workload and requested ambient importance");
                Check(t.BenignOutlierChance==0&&t.SubtleDeliveryChance==0&&t.InfectorDelayedChance==.1f&&t.LoaderDelayedChance==.15f&&t.InfectorHighLoadWeight==60&&t.InfectorWavingWeight==40&&t.InfectorLowLoadWeight==0&&t.InfectorOperationWeight==0&&t.InfectorWorkLongWeight==0,"Small authored readable generation tuning");
                var settings=(CompanyShiftSettings)typeof(CompanyOperationsDirector).GetField("proceduralShift",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(ops);
                var promotion=ops.Configuration.settings;
                Check(settings.eventCount==2&&settings.firstEventMinSeconds==45&&settings.firstEventMaxSeconds==60&&settings.eventGapMinSeconds==65&&settings.eventGapMaxSeconds==85,"Small default two events with recovery gap65–85s");
                foreach(var c in new[]{CompanyCircumstance.ProductLaunch,CompanyCircumstance.FinancialAudit,CompanyCircumstance.AccidentalVirality})
                {
                    settings.forceCircumstance=c;
                    var a=CompanyShiftComposer.Compose(settings,1701,promotion,CompanyContentVariant.Small);
                    var b=CompanyShiftComposer.Compose(settings,1701,promotion,CompanyContentVariant.Small);
                    Check(JsonUtility.ToJson(a.Record())==JsonUtility.ToJson(b.Record())&&a.ContentVariant==CompanyContentVariant.Small,"Small deterministic forced composition and variant manifest: "+c);
                    Check(a.Events.Select(e=>e.EventTypeId).Distinct().Count()==2&&a.Events.Select(e=>e.EventTypeId).OrderBy(x=>x).SequenceEqual(CompanyBusinessEvents.Pool(c,CompanyContentVariant.Small).OrderBy(x=>x)),"Small distinct eligible two-event pool: "+c);
                    foreach(var e in a.Events)
                    {
                        t.ValidateCompanyEvent(e);var spawn=e.Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate).ToArray();
                        int count=e.EventTypeId=="promotional-email"||e.EventTypeId=="product-curiosity"?4:e.EventTypeId=="conversion-push"||e.EventTypeId=="impulse-purchases"?2:1;
                        Check(spawn.Sum(i=>i.quantity)==count&&spawn.All(i=>i.purposeId!="storefront-page")&&e.Instructions.Where(i=>i.kind==CompanyInstructionKind.AcquireAmbientCap).All(i=>i.capMeanSeconds>=45&&i.capMeanSeconds<=60),"Small authored quantities/eligible PURPOSEs/modest cap: "+e.EventTypeId);
                        foreach(var i in spawn)
                        {
                            var p=t.GenerateCompanyPlan(i.purposeId,1,i.importantChance,new System.Random(1),new System.Random(2));
                            Check(!p.IsHostile&&p.Route.First().NodeId=="EXT1"&&p.Route.Last()==p.Target&&p.Target.NodeId==(i.purposeId=="order-submit"||i.purposeId=="cart-pricing"?"API":"DB")&&Math.Abs(p.BusinessWorkValue-p.Operations.Sum(o=>(double)o.TotalWork)/t.LegitimateWorkloadMultiplier)<.001,"canonical Small destination/route and unscaled credit: "+i.purposeId);
                        }
                    }
                    settings.eventCount=3;bool rejected=false;try{CompanyShiftComposer.Compose(settings,1701,promotion,CompanyContentVariant.Small);}catch(ArgumentException){rejected=true;}Check(rejected,"Small event count cannot exceed its pool: "+c);settings.eventCount=2;
                }
                bool unsupported=false;try{t.ValidateCompanyEvent(CompanyBusinessEvents.Build("advertising-campaign","bad",1,new System.Random(1),promotion));}catch(ArgumentException){unsupported=true;}
                Check(unsupported,"unavailable Storefront PURPOSE rejected before automatic scheduling without substitution");
                ModeChecks();AdvancedParity();Generation();
            }
            finally{File.WriteAllLines(Evidence+"/focused-checks.txt",checks);File.WriteAllLines(Evidence+"/load-contrast.csv",contrast);}
            Debug.Log("SmallReadableBaselineWitness PASS: "+checks.Count+" assertions.");
        }
        private static void ModeChecks()
        {
            var h=Open();var ops=h.GetComponent<CompanyOperationsDirector>();var t=h.GetComponent<ConnectionTrafficDirector>();
            t.AutoGenerationEnabled=t.HostileGenerationEnabled=false;
            Set(ops,"mode",CompanyOperationsMode.StandalonePromotion);h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();Until(h,125);
            var generated=h.Recorder.CurrentLog.events.Where(e=>e.type=="company_request_generated").ToArray();
            Check(generated.Length==4&&generated.Count(e=>e.companyOperation.purposeId=="product-lookup")==3&&generated.Count(e=>e.companyOperation.purposeId=="order-submit")==1&&h.Recorder.CurrentLog.events.Count(e=>e.type=="company_instruction_executed"&&e.companyOperation.kind=="InstantMessage")==2,"Small standalone modest3 lookup/1 checkout fixture and both IM instructions");
            Check(h.Recorder.CurrentLog.run.companyOperations.contentVariant==CompanyContentVariant.Small&&t.LegitimateRateCapCount==0,"standalone variant recorded; cap released");
            Set(ops,"mode",CompanyOperationsMode.ProceduralShift);h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();string before=JsonUtility.ToJson(ops.CurrentShiftPlan.Record());Until(h,60);
            h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();Check(before==JsonUtility.ToJson(ops.CurrentShiftPlan.Record())&&t.LegitimateRateCapCount==0&&h.RuntimeConnections.Count==0,"Small reset clears requests/owners and replays composed plan");
            Set(ops,"mode",CompanyOperationsMode.Disabled);h.ResetSimulation();h.Recorder.BeginRun();ops.BeginRun();Until(h,65);
            Check(!h.Recorder.CurrentLog.events.Any(e=>e.type.StartsWith("company_")||e.type.StartsWith("ambient_rate_cap_")),"Small Disabled mode emits no automatic company activity");
        }
        private static void AdvancedParity()
        {
            // The accepted #142 evidence is the reference, not newly generated expectations.
            foreach(string line in File.ReadAllLines("Docs/Review/ConnectionsProceduralShiftV0/selected-plans.csv").Skip(1))
            {
                var row=line.Split(',');if(row.Length<8)continue;
                var c=row[0]=="product-launch"?CompanyCircumstance.ProductLaunch:row[0]=="financial-audit"?CompanyCircumstance.FinancialAudit:CompanyCircumstance.AccidentalVirality;
                var plan=CompanyShiftComposer.Compose(new CompanyShiftSettings {forceCircumstance=c},1701,new PromotionalEmailSettings());
                var e=plan.Record().events.Single(x=>x.instanceId==row[1]);
                Check(e.eventTypeId==row[2]&&Math.Abs(e.startsAtSeconds-double.Parse(row[3],CultureInfo.InvariantCulture))<.0001&&Math.Abs(e.firstTrafficAtSeconds-double.Parse(row[4],CultureInfo.InvariantCulture))<.0001&&Math.Abs(e.lastTrafficAtSeconds-double.Parse(row[5],CultureInfo.InvariantCulture))<.0001&&e.plannedRequestCount==int.Parse(row[6])&&e.arrivalSeed==int.Parse(row[7]),"Advanced accepted manifest unchanged: "+row[0]+"/"+row[1]);
            }
        }
        private static void Generation()
        {
            var h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();
            var benign=Enumerable.Range(0,32).Select(i=>t.GenerateBenignPlan(i)).ToArray();
            Check(benign.All(p=>!p.IsHostile&&p.GenerationTrace.generationDecision=="BENIGN_NORMAL"&&p.GenerationTrace.anomalies.Length==0)&&benign.SelectMany(p=>p.Operations).Select(o=>o.TotalWork).Distinct().Count()>1,"authored benign outliers absent while seeded WORK/LOAD variation remains");
            t.ResetDirector();var infectors=Enumerable.Range(0,48).Select(i=>t.GenerateInfectorPlanForWitness(i)).ToArray();
            Check(infectors.All(p=>p.GenerationTrace.generationDecision=="DELIVERY_ANOMALOUS"&&new[]{"high-load","waving"}.Contains(p.GenerationTrace.infector.primarySignature)&&new[]{"none","high-load","waving"}.Contains(p.GenerationTrace.infector.secondarySignature)),"authored infector sampling contains no subtle/low-load/operation/work-long signature");
            Check(infectors.Select(p=>p.GenerationTrace.infector.primarySignature).Distinct().Count()==2,"both HIGH LOAD and WAVING appear in bounded seeded sample");
            var style=AssetDatabase.LoadAssetAtPath<ConnectionDisplayStyle>("Assets/Prefabs/Connections/Display/DisplayStyle.asset");
            Check(infectors.Where(p=>p.GenerationTrace.infector.primarySignature=="waving").All(p=>p.GenerationTrace.infector.secondarySignature=="none"),"optional secondary skips gracefully when WAVING has no compatible positive-weight choice");
            contrast.Add("purpose,operation_index,secondary_signature,canonical_load,matched_legitimate_1_5x,high_load,high_vs_legitimate_ratio,legitimate_spacing,high_spacing");
            var waves=new List<string>{"purpose,operation_index,base_load,minimum_load,maximum_load,spacing_at_minimum,spacing_at_maximum"};
            foreach(var p in infectors.Where(p=>p.GenerationTrace.infector.primarySignature=="waving"))
                for(int index=0;index<p.Operations.Length;index++)
                    foreach(var behavior in p.Operations[index].Behaviors.Where(b=>b.Kind==ConnectionBehaviorKind.Waving))
                    {
                        float load=p.Operations[index].DesiredLoad,min=Math.Max(0,load+behavior.MinimumLoadOffset),max=load+behavior.MaximumLoadOffset;
                        waves.Add(FormattableString.Invariant($"{p.ProfileId},{index},{load},{min},{max},{style.Spacing(min)},{style.Spacing(max)}"));
                    }
            File.WriteAllLines(Evidence+"/waving-contrast.csv",waves);
            foreach(var p in infectors.Where(p=>p.GenerationTrace.infector.primarySignature=="high-load"))
            {
                var normal=p.GenerationTrace.normalOperations;
                int index=Enumerable.Range(0,p.Operations.Length).OrderByDescending(i=>p.Operations[i].DesiredLoad/normal[Math.Min(i,normal.Length-1)].desiredLoad).First();
                float raw=normal[Math.Min(index,normal.Length-1)].desiredLoad,legit=raw*t.LegitimateWorkloadMultiplier,hostile=p.Operations[index].DesiredLoad,ratio=hostile/legit;
                int changed=Enumerable.Range(0,p.Operations.Length).Count(i=>p.Operations[i].DesiredLoad/normal[Math.Min(i,normal.Length-1)].desiredLoad>1.0001f);
                // Two HIGH LOAD picks may affect separate operations; only one changed operation means compounding.
                bool compounded=p.GenerationTrace.infector.secondarySignature=="high-load"&&changed==1;
                Check(ratio*t.LegitimateWorkloadMultiplier>=(compounded?6.25f:2.5f)-.001f&&ratio*t.LegitimateWorkloadMultiplier<=(compounded?16f:4f)+.001f,"single/separate-operation/compounded HIGH LOAD magnitude retained: "+p.ProfileId);
                contrast.Add(FormattableString.Invariant($"{p.ProfileId},{index},{p.GenerationTrace.infector.secondarySignature},{raw},{legit},{hostile},{ratio},{style.Spacing(legit)},{style.Spacing(hostile)}"));
            }
        }
        public static void Regressions()
        {
            Run();CompanyShiftCompositionWitness.Regressions();
        }
    }
}
