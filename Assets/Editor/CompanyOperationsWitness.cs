using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class CompanyOperationsWitness
    {
        public const string Scene="Assets/Scenes/ConnectionsAdvanced.unity";
        public const string Evidence="Docs/Review/ConnectionsCompanyOperationsV0";
        private const string CurrentEvidence="Docs/Review/ConnectionsContinuousCompanyOperationsV0";
        private static readonly List<string> checks=new(),comparison=new();
        public static void Set(object o,string name,object value)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,value);
        private static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        private static void Near(double a,double b,string message)=>Check(Math.Abs(a-b)<.00001,message+$": expected {b:R}, observed {a:R}");
        public static SimulationHost Open(bool enabled=true,bool ambient=false,bool hostile=false)
        {
            EditorSceneManager.OpenScene(Scene);var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();h.enabled=false;
            Configure(h,enabled,ambient,hostile,false);return h;
        }
        public static void Configure(SimulationHost h,bool enabled,bool ambient,bool hostile,bool presentation)
        {
            var t=h.GetComponent<ConnectionTrafficDirector>();var ops=h.GetComponent<CompanyOperationsDirector>();
            // Preserve this historical 2.5x company/CACHE fixture; current authored tuning is checked separately.
            Set(t,"legitimateWorkloadMultiplier",2.5f);
            Set(ops,"mode",CompanyOperationsMode.Disabled);t.RandomizeSeed=false;t.Seed=1701;t.AutoGenerationEnabled=ambient;t.HostileGenerationEnabled=hostile;
            Set(h,"shiftWorkTarget",100000f);Set(h,"businessFailureLimit",1000);Set(h,"integrityTuning",new IntegrityTuning { enabled=false });
            var messages=UnityEngine.Object.FindFirstObjectByType<TextCommunicationDirector>();messages.enabled=presentation;
            h.SetRunMode(ConnectionRunMode.Generated);Set(ops,"mode",enabled?CompanyOperationsMode.StandalonePromotion:CompanyOperationsMode.Disabled);h.Recorder.BeginRun();ops.BeginRun();
        }
        private static void Until(SimulationHost h,float time){while(h.SimulationTimeSeconds<time&&!h.RunEnded)h.StepSimulation(.02f);}
        private static RunEvent[] Events(SimulationHost h,string type)=>h.Recorder.CurrentLog.events.Where(e=>e.type==type).ToArray();
        private static string[] Demand(SimulationHost h)=>Events(h,"business_demand_arrived").Select(e=>e.demandDueAtSeconds.ToString("R",CultureInfo.InvariantCulture)+":"+e.demandIntervalSeconds.ToString("R",CultureInfo.InvariantCulture)).ToArray();
        private static string Recipe(ConnectionSpawnPlan p)=>p.ProfileId+":"+p.BusinessWorkValue+":"+string.Join(",",p.Route.Select(n=>n.NodeId))+":"+JsonUtility.ToJson(p.GenerationTrace)+":"+string.Join("|",p.Operations.Select(o=>JsonUtility.ToJson(o)));
        private static string[] HostileClock(SimulationHost h)=>Events(h,"hostile_opportunity").Select(e=>e.scheduledSpawnTime.ToString("R",CultureInfo.InvariantCulture)+":"+e.nextHostileIntervalSeconds.ToString("R",CultureInfo.InvariantCulture)).ToArray();

        [MenuItem("Tools/Connections/Run Company Operations Witness")]
        public static void Run()
        {
            checks.Clear();comparison.Clear();Directory.CreateDirectory(CurrentEvidence);
            try
            {
                var h=Open(false,true);Check(!h.GetComponent<CompanyOperationsDirector>().PromotionalEmailEnabled,"Advanced authors opt-in off by default");
                Check(h.GetComponent<ConnectionTrafficDirector>().OpeningArrivalPolicy==BusinessOpeningArrivalPolicy.UniformWindow&&
                    h.Recorder.CurrentLog.run.traffic.openingArrivalPolicy=="UniformWindow",
                    "disabled and standalone company modes retain the authored opening demand policy");
                Until(h,125);var schedule=Demand(h);var recipes=Events(h,"plan_queued").Select(e=>e.connectionId+JsonUtility.ToJson(e.definition)+JsonUtility.ToJson(e.generation)).ToArray();
                Check(!h.Recorder.CurrentLog.events.Any(e=>e.type.StartsWith("company_")||e.type.StartsWith("ambient_rate_cap")),"disabled feature emits no company actions/caps");
                h=Open(false,true);UnityEngine.Object.DestroyImmediate(h.GetComponent<CompanyOperationsDirector>());Until(h,125);
                Check(schedule.SequenceEqual(Demand(h))&&recipes.SequenceEqual(Events(h,"plan_queued").Select(e=>e.connectionId+JsonUtility.ToJson(e.definition)+JsonUtility.ToJson(e.generation))),"disabled versus absent component preserves exact seeded demand, recipes, IDs and importance");
                // Disabled coarse historical execution must not gain new fixed-step subdivision.
                h=Open(false,false);Set(h,"shiftEnabled",false);h.StepSimulation(4);var coarseTime=h.SimulationTimeSeconds;
                h=Open(false,false);UnityEngine.Object.DestroyImmediate(h.GetComponent<CompanyOperationsDirector>());Set(h,"shiftEnabled",false);h.StepSimulation(4);Near(h.SimulationTimeSeconds,coarseTime,"disabled coarse-clock parity");
                Caps();Generation();Independence();Construction();Timeline();Endings();Benefit();
            }
            finally{File.WriteAllLines(CurrentEvidence+"/company-operations-checks.txt",checks);File.WriteAllLines(CurrentEvidence+"/cache-comparison.csv",comparison);}
            Debug.Log("CompanyOperationsWitness PASS: "+checks.Count+" assertions.");
        }
        private static void Caps()
        {
            var h=Open(false,false);var t=h.GetComponent<ConnectionTrafficDirector>();double due=t.BusinessDemand.nextArrivalAtSeconds;
            Check(t.AcquireLegitimateRateCap("event-a",60),"first cap acquired");Near(t.EffectiveLegitimateMeanArrivalSeconds,60,"first cap effective mean");Near(t.BusinessDemand.nextArrivalAtSeconds,due*3,"remaining exponential wait scales with rate without redrawing");
            Check(t.AcquireLegitimateRateCap("event-b",120),"overlap cap acquired");Near(t.BusinessDemand.nextArrivalAtSeconds,due*6,"stronger cap preserves sampled wait");
            Check(!t.AcquireLegitimateRateCap("event-a",999)&&!t.ReleaseLegitimateRateCap("not-owner"),"duplicate acquisition and foreign release rejected");
            double next=t.BusinessDemand.nextArrivalAtSeconds;Check(t.ReleaseLegitimateRateCap("event-a"),"release one owner");Near(t.EffectiveLegitimateMeanArrivalSeconds,120,"another owner's cap remains");Near(t.BusinessDemand.nextArrivalAtSeconds,next,"unchanged effective rate leaves due time exact");
            Check(t.ReleaseLegitimateRateCap("event-b"),"last cap released");Near(t.BusinessDemand.nextArrivalAtSeconds,due,"uncapped wait restored with no extra draw");
            var intervals=Events(h,"ambient_rate_cap_acquired");Check(intervals.Length==2&&intervals[1].companyOperation.activeCaps==2&&intervals[1].companyOperation.meanBefore==60&&intervals[1].companyOperation.meanAfter==120,"raw cap ownership/effective mean/wait evidence");
            h.ResetSimulation();Check(t.LegitimateRateCapCount==0,"reset clears cap owners");Near(t.BusinessDemand.nextArrivalAtSeconds,due,"reset deterministic original wait");
            // Change at a nonzero clock time, not only at initialization.
            h.StepSimulation(.5f);double remaining=t.BusinessDemand.nextArrivalAtSeconds-h.SimulationTimeSeconds;
            Check(t.AcquireLegitimateRateCap("later",60),"nonzero-time acquisition");Near(t.BusinessDemand.nextArrivalAtSeconds-h.SimulationTimeSeconds,remaining*3,"only remaining wait is rescaled");
        }
        private static void Generation()
        {
            List<string> baseline=null;
            foreach(bool interleave in new[]{false,true})
            {
                var h=Open(false,false);var t=h.GetComponent<ConnectionTrafficDirector>();var rows=new List<string>();var eventRng=new System.Random(99);var importanceRng=new System.Random(101);
                for(int n=0;n<8;n++)
                {
                    rows.Add(Recipe(t.GenerateBenignPlan(n)));rows.Add(Recipe(t.GenerateHostilePlan(n)));
                    if(interleave)
                    {
                        var p=t.GenerateCompanyPlan("product-lookup",n,.25f,eventRng,importanceRng);
                        Check(!p.IsHostile&&p.ImportanceSelectionChance==.25f&&(p.Importance==BusinessImportance.Important)==(p.ImportanceSelectionRoll<.25f),"event generation is legitimate and uses explicit importance probability");
                    }
                }
                if(baseline==null)baseline=rows;else Check(baseline.SequenceEqual(rows),"event recipe/importance draws do not perturb ambient or hostile recipe streams (IDs intentionally shared)");
            }
            var host=Open(false,false);var traffic=host.GetComponent<ConnectionTrafficDirector>();
            bool rejected=false;try{traffic.GenerateCompanyPlan("basic-threat",0,0,new System.Random(1),new System.Random(2));}catch(ArgumentException){rejected=true;}
            Check(rejected,"hostile/fixed profiles cannot be used as company PURPOSE traffic");
        }
        private static string[] EventTrace(SimulationHost h)=>Events(h,"company_request_generated").Select(e=>JsonUtility.ToJson(e.companyOperation)).ToArray();
        private static void Independence()
        {
            string[] baseline=null;
            foreach(bool enabled in new[]{false,true})
            {
                var h=Open(enabled,true,true);var t=h.GetComponent<ConnectionTrafficDirector>();Set(t,"deliveryChance",0f);
                var activity=h.GetComponent<HostileActivityDirector>();activity.OrdinaryWeight=1;
                activity.ReconnaissanceWeight=activity.PayloadWeight=activity.WormWeight=activity.PayloadLauncherWeight=activity.DirectDuelWeight=activity.ConnectionDuelWeight=0;
                h.ResetSimulation();h.Recorder.BeginRun();h.GetComponent<CompanyOperationsDirector>().BeginRun();Until(h,125);
                if(baseline==null)baseline=HostileClock(h);else Check(baseline.Length>0&&baseline.SequenceEqual(HostileClock(h)),"enabled event/caps preserve independent hostile clock at equivalent execution boundaries");
            }
            var normal=Open(false,true);Until(normal,125);var expected=Demand(normal);
            var capped=Open(false,true);var traffic=capped.GetComponent<ConnectionTrafficDirector>();traffic.AcquireLegitimateRateCap("temporary",60);traffic.ReleaseLegitimateRateCap("temporary");Until(capped,125);
            Check(expected.SequenceEqual(Demand(capped)),"cap acquire/release consumes no extra arrival RNG draws, including subsequent waits");
        }
        private static void Construction()
        {
            var settings=new PromotionalEmailSettings();
            var a=PromotionalEmailEventConstructor.Build(settings,new System.Random(99));
            var b=PromotionalEmailEventConstructor.Build(settings,new System.Random(99));
            var c=PromotionalEmailEventConstructor.Build(settings,new System.Random(100));
            string Frozen(CompanyEventPlan p)=>string.Join("|",p.Instructions.Select(i=>JsonUtility.ToJson(i)));
            Check(Frozen(a)==Frozen(b)&&Frozen(a)!=Frozen(c),"same-seed frozen irregular schedule replays; another seed varies bounded times");
            settings.bursts[1].quantity=99;Check(a.Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate).Sum(i=>i.quantity)==7,"later Inspector edits cannot mutate concrete arrival plan");
            settings=new PromotionalEmailSettings { bursts=new[]{new CompanyBurst { pattern=CompanyArrivalPattern.Sustained,afterSeconds=2,untilSeconds=20,meanIntervalSeconds=2,purposeId="product-lookup",importantChance=.8f }} };
            var sustained=PromotionalEmailEventConstructor.Build(settings,new System.Random(99)).Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate).ToArray();
            Check(sustained.Length>2&&sustained.All(i=>i.quantity==1&&i.afterSeconds>=62&&i.afterSeconds<80&&i.importantChance==.8f)&&sustained.Select(i=>i.afterSeconds).Distinct().Count()==sustained.Length,"authored sustained PURPOSE frequency freezes independent exponential single arrivals in its window");
        }
        private static void Timeline()
        {
            var h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();Set(t,"benignOutlierChance",0f);Until(h,125);
            var executed=Events(h,"company_instruction_executed");var generated=Events(h,"company_request_generated");
            Check(executed.Length==10&&Events(h,"company_event_planned").Single().companyOperation.instructions.Length==10,"constructor freezes ten instructions; each dispatches exactly once");
            Check(generated.Length==7&&generated.All(e=>e.companyOperation.outcome=="queued")&&Events(h,"company_request_admitted").Length==7,"3+2 lookups and two checkouts use existing queue/lifecycle");
            Check(generated.Count(e=>e.companyOperation.plannedAtSeconds==62)==2 && generated.Count(e=>e.companyOperation.purposeId=="product-lookup"&&e.companyOperation.plannedAtSeconds>=78&&e.companyOperation.plannedAtSeconds<=115)==3 && generated.Count(e=>e.companyOperation.purposeId=="order-submit"&&e.companyOperation.plannedAtSeconds>=90&&e.companyOperation.plannedAtSeconds<=120)==2,"two immediate lookups and bounded irregular later group arrivals");
            Check(executed.Single(e=>e.companyInstructionId=="opening").companyOperation.plannedAtSeconds==5,"opening IM delayed to five simulation seconds");
            Check(executed.All(e=>e.timeSeconds>=e.companyOperation.plannedAtSeconds && e.timeSeconds-e.companyOperation.plannedAtSeconds<.025),"observed instructions execute within one fixed simulation quantum");
            Check(executed.Where(e=>e.companyOperation.kind=="InstantMessage").Select(e=>e.companyOperation.message).SequenceEqual(new[]{"We've got a major promotion today. Keep the site running.","Email's out. Site better work."}) && executed.Where(e=>e.companyOperation.kind=="InstantMessage").All(e=>!e.companyOperation.delivered&&e.companyOperation.deliveryOutcomeKnown),"headless delivery failures recorded honestly; planned IM text/times retained");
            var plans=Events(h,"plan_queued").Where(e=>e.companyEventId=="promotional-email").ToArray();
            Check(plans.Length==7&&plans.Where(e=>e.definition.profileId=="product-lookup").Count()==5&&plans.Where(e=>e.definition.profileId=="product-lookup").All(e=>e.definition.profileId=="product-lookup"&&e.definition.operations.Length==1&&e.definition.operations[0].kind=="Read")&&plans.Where(e=>e.definition.profileId=="order-submit").Count()==2&&plans.Where(e=>e.definition.profileId=="order-submit").All(e=>e.definition.profileId=="order-submit"&&e.definition.operations.Select(o=>o.kind).SequenceEqual(new[]{"Write","Read"})),"named canonical PURPOSE operation arcs preserved");
            Check(plans.All(e=>!e.definition.isHostile&&Math.Abs(e.definition.businessWorkValue-e.definition.operations.Sum(o=>(double)o.totalWork/o.desiredLoad))<.0001&&e.definition.importanceSelectionChance==(e.definition.profileId=="product-lookup"?.5f:.75f)),"2.5x processing, shift credit and event importance evidence preserved");
            Check(t.LegitimateRateCapCount==0&&t.EffectiveLegitimateMeanArrivalSeconds==20,"event releases cap at 120; authored base rate stays20");
            var trace=EventTrace(h);h=Open();Set(h.GetComponent<ConnectionTrafficDirector>(),"benignOutlierChance",0f);Until(h,125);Check(trace.SequenceEqual(EventTrace(h)),"reset/replay same event IDs, requests and importance rolls");
            // Invalid generation remains an observed failure, not fabricated jobs or retries.
            h=Open(false,false);var ops=h.GetComponent<CompanyOperationsDirector>();ops.Schedule(new CompanyEventPlan("invalid",0,new CompanyEventInstruction{id="bad",kind=CompanyInstructionKind.SpawnLegitimate,purposeId="missing",quantity=2}));h.StepSimulation(.02f);
            Check(Events(h,"company_request_generated").Length==2&&Events(h,"company_request_generated").All(e=>e.companyOperation.outcome=="generation_or_queue_failed")&&h.RuntimeConnections.Count==0,"generation failures retain planned quantities and honest failure receipts");
            t=h.GetComponent<ConnectionTrafficDirector>();
            var duplicatePlan=t.GenerateCompanyPlan("product-lookup",h.SimulationTimeSeconds,0,new System.Random(1),new System.Random(2));
            t.QueueSpawnPlan(duplicatePlan,"company_event","admission-fixture","one");h.RegisterConnection(LogicalConnectionDefinition.FromPlan(duplicatePlan));h.StepSimulation(.02f);
            Check(Events(h,"company_request_unadmitted").Single().companyOperation.outcome=="registration_failed"&&h.RuntimeConnections.Count==1,"admission failure recorded separately without fabricated admission or duplicate model");
            // Shared same-time cap owners, stable insertion order, and explicit release isolation.
            ops.Schedule(new CompanyEventPlan("a",h.SimulationTimeSeconds,new CompanyEventInstruction{id="cap",kind=CompanyInstructionKind.AcquireAmbientCap,capId="owned",capMeanSeconds=60}));
            ops.Schedule(new CompanyEventPlan("b",h.SimulationTimeSeconds,new CompanyEventInstruction{id="cap",kind=CompanyInstructionKind.AcquireAmbientCap,capId="owned",capMeanSeconds=120}));h.StepSimulation(.02f);
            Check(Events(h,"company_instruction_executed").TakeLast(2).Select(e=>e.companyEventId).SequenceEqual(new[]{"a","b"})&&h.GetComponent<ConnectionTrafficDirector>().LegitimateRateCapCount==2,"same-time plans use stable scheduling order with independent cap ownership");
            var rate=h.GetComponent<ConnectionTrafficDirector>();rate.AcquireLegitimateRateCap("external",180);
            bool duplicate=false;try{ops.Schedule(new CompanyEventPlan("a",0));}catch(ArgumentException){duplicate=true;}
            Check(duplicate,"duplicate concrete event ID cannot dispatch twice");
            ops.enabled=false;typeof(CompanyOperationsDirector).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ops,null);
            Check(rate.LegitimateRateCapCount==1&&rate.EffectiveLegitimateMeanArrivalSeconds==180&&ops.PendingInstructionCount==0,"disable callback releases only its owned caps, preserves external cap and cancels pending actions");
        }
        private static void Endings()
        {
            var h=Open();Set(h,"businessFailureLimit",1);BusinessImportanceWitness.Add(h,"x0",false);h.KillConnection("x0");
            int count=h.Recorder.CurrentLog.events.Count;Check(h.Ending==RunEnding.Fired,"validation reaches existing failure ending");h.StepSimulation(200);
            Check(h.Recorder.CurrentLog.events.Count==count&&h.GetComponent<CompanyOperationsDirector>().PendingInstructionCount==10,"no scheduled actions/recording after shift termination");
        }
        public static void AddPeer(SimulationHost h)
        {
            var t=h.GetComponent<ConnectionTrafficDirector>();
            // Controlled peer: canonical sales recipe, explicitly target DB instead of Advanced's RPT.
            // Restore routing immediately; neither the authored scene nor event recipes are retuned.
            var targets=(Dictionary<string,string[]>)typeof(ConnectionTrafficDirector).GetField("effectivePurposeTargets",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(t);
            var previous=targets["sales-export"];
            try
            {
                targets["sales-export"]=new[]{"DB"};
                var plan=t.GenerateCompanyPlan("sales-export",50,0,new System.Random(2026),new System.Random(2027));
                t.QueueSpawnPlan(plan,"company_validation_peer");
            }
            finally{targets["sales-export"]=previous;}
        }
        [MenuItem("Tools/Connections/Load Promotion Review Fixture")]
        public static void LoadReview()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Enter Advanced Play Mode first.");
            var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();if(h.GetComponent<CompanyOperationsDirector>()==null)throw new InvalidOperationException("Open ConnectionsAdvanced.");
            Configure(h,true,false,false,true);AddPeer(h);
        }
        private static void Benefit()
        {
            comparison.Add("cache,sim_time,event_processing_completed,event_requested,event_allocated,peer_completed,peer_rate,credited,event_completed,event_failed");
            double[] eventWork=new double[2],peerWork=new double[2];string[] trace=null;
            foreach(int mode in new[]{0,1})
            {
                var h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();Set(t,"benignOutlierChance",0f);AddPeer(h);if(mode==1)h.TrySetCachePurpose("product-lookup",out _);
                for(int i=0;i<11000&&!h.RunEnded;i++)
                {
                    h.StepSimulation(.02f);
                    if(i%250!=0)continue;
                    var jobs=Events(h,"company_request_generated").Where(e=>e.companyOperation.outcome=="queued").Select(e=>h.FindConnection(e.connectionId)).Where(c=>c!=null).ToArray();
                    var peerId=Events(h,"plan_queued").Single(e=>e.source=="company_validation_peer").connectionId;var peer=h.FindConnection(peerId);
                    comparison.Add(FormattableString.Invariant($"{mode},{h.SimulationTimeSeconds},{jobs.Sum(c=>c.CompletedWork)},{jobs.Where(c=>c.IsDemanding).Sum(c=>c.DesiredLoad)},{jobs.Sum(c=>c.AllocatedLoad)},{peer?.CompletedWork??0},{peer?.ActualWorkRate??0},{h.CreditedWork},{jobs.Count(c=>c.Resolution==ConnectionResolution.Completed)},{jobs.Count(c=>c.Resolution.HasValue&&c.Resolution!=ConnectionResolution.Completed)}"));
                    if(h.SimulationTimeSeconds>=120&&h.SimulationTimeSeconds<121)
                    { eventWork[mode]=jobs.Where(c=>c.Definition.ProfileId=="product-lookup").Sum(c=>c.CompletedOperationCount>0?1d:0d);peerWork[mode]=peer.CompletedWork; }
                }
                Check(!h.RunEnded,"controlled target prevents premature termination / CACHE="+mode);
                var credits=Events(h,"business_work_credit");
                Check(credits.GroupBy(e=>e.connectionId).All(g=>g.Count()==1)&&credits.All(e=>Math.Abs(e.businessWork-h.FindConnection(e.connectionId).BusinessWorkValue)<.0001)&&Math.Abs(credits.Sum(e=>e.businessWork)-h.CreditedWork)<.0001,"event and peer whole-job WORK credited exactly once at original value / CACHE="+mode);
                Check(Events(h,"business_failure").Length==h.LegitimateFailureCount,"failure receipts agree with existing business accounting / CACHE="+mode);
                if(trace==null)trace=EventTrace(h);else Check(trace.SequenceEqual(EventTrace(h)),"CACHE changes neither concrete event generation nor importance assignment");
                h.Recorder.FlushAndExportForDiagnostics();var log=h.Recorder.CurrentLog;
                File.WriteAllText(Evidence+"/cache-"+mode+"-receipts.json",JsonUtility.ToJson(new CompanyEvidence { company=log.run.companyOperations,events=log.events.Where(e=>e.companyOperation!=null||e.type=="business_work_credit"||e.type=="business_failure").ToArray(),shift=h.Shift },true));
            }
            Check(eventWork[1]>eventWork[0],"CACHE materially improves product READ completion by t120: off="+eventWork[0]+", on="+eventWork[1]);
            Check(peerWork[1]>peerWork[0]+10,"CACHE relieves DB peer processing by t120: off="+peerWork[0]+", on="+peerWork[1]);
        }
        [Serializable] private sealed class CompanyEvidence{public CompanyOperationsConfiguration company;public RunEvent[] events;public ShiftSnapshot shift;}
        public static void Regressions(){Run();BusinessImportanceWitness.Run();OperationRoutingCacheWitness.Regressions();}
    }
}
