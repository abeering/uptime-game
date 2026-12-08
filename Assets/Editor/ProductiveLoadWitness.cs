using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class ProductiveLoadWitness
    {
        private static readonly List<string> checks=new();
        private static void Check(bool ok,string label){checks.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception("ProductiveLoad: "+label);}
        private static void Near(float actual,float expected,string label)=>Check(Math.Abs(actual-expected)<.002f,label+FormattableString.Invariant($": expected {expected}, observed {actual}"));
        private static void Set(object o,string field,object value)=>FragilityWitness.Set(o,field,value);
        private static SimulationHost Open()=>ProductiveLoadCapture.Open("Assets/Scenes/Connections.unity");
        private static LogicalConnectionState Add(SimulationHost h,string id,float productive,float excess,float work=1000,
            TimedModifierBehaviorDefinition[] behaviors=null,TimedModifierBehaviorDefinition[] connection=null,string purpose="product-lookup",bool infector=false,LoaderAttackPlan attack=null,string target="DB")
        {
            var list=new List<TimedModifierBehaviorDefinition>(behaviors??Array.Empty<TimedModifierBehaviorDefinition>());
            if(productive==0)list.Add(new TimedModifierBehaviorDefinition("zero-productive",0,0,0,-1));
            if(excess>0)list.Add(new TimedModifierBehaviorDefinition("excess",0,0,0,excess,nonproductiveLoad:true));
            return h.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(0,id,
                new[]{h.FindNodeResources("EXT1").View,h.FindNodeResources("API").View,h.FindNodeResources(target).View},purpose,"Controlled resource witness",
                new[]{new OperationStage(OperationKind.Read,work,productive==0?1:productive,"Processing",infector?CompletionEffect.InfectionDelivery:CompletionEffect.None,list.ToArray(),logs:new[]{new PlannedOperationLog(.5f,"middle"),new PlannedOperationLog(1,"last")})},
                isHostile:infector||attack!=null,connectionBehaviors:connection,loaderAttack:attack,naturalLoadNoise:true,naturalLoadSeed:17)));
        }
        [MenuItem("Tools/Connections/Run Productive LOAD Witness")]
        public static void Run()
        {
            checks.Clear();Directory.CreateDirectory(ProductiveLoadCapture.Evidence);
            try{Examples();IndependentAndCompletion();Composition();Rerouting();Policies();RatesAndRisk();Generated();Guard();Lifetimes();}
            finally{File.WriteAllLines(ProductiveLoadCapture.Evidence+"/checks.txt",checks);}
            Debug.Log("ProductiveLoadWitness PASS "+checks.Count+" checks");
        }
        private static void Examples()
        {
            foreach(var test in new[]{(2f,0f,10f,2f),(2f,8f,10f,2f),(2f,8f,8f,1.6f),(2f,8f,0f,0f),(0f,8f,10f,0f),(0f,0f,10f,0f)})
            {
                var h=Open();Set(h.FindNodeResources("DB"),"loadCapacity",test.Item3);var c=Add(h,"a",test.Item1,test.Item2,100);h.StepSimulation(.02f);
                Near(c.DesiredLoad,test.Item1+test.Item2,"combined allocator demand");Near(c.ProductiveRequestedLoad,test.Item1,"productive request");Near(c.NonproductiveRequestedLoad,test.Item2,"nonproductive request");Near(c.ActualWorkRate,test.Item4,"numerical productive WORK/s");
                Near(c.ProductiveAllocatedLoad,test.Item4,"productive allocation at neutral factor");Check(h.FindNodeResources("DB").AllocatedLoad<=test.Item3+.0001,"capacity conserved");
                if(test.Item1>0)Near(c.ServiceNominalDurationSeconds,50,"service duration uses authored productive demand");
            }
            var shared=Open();var a=Add(shared,"a",2,8);var b=Add(shared,"b",2,0);shared.StepSimulation(.02f);
            Near(a.AllocatedLoad,100f/12,"shared total-demand allocation A");Near(a.ActualWorkRate,20f/12,"productive share A");Near(b.ActualWorkRate,20f/12,"productive share B");
            Check(shared.KillConnection("a")&&a.AllocatedLoad==0,"kill releases its allocation");shared.StepSimulation(.02f);Near(b.AllocatedLoad,2,"peer receives released capacity next step");
            shared.Recorder.CaptureSnapshot(shared.SimulationTimeSeconds);var saved=shared.Recorder.CurrentLog;var snapshot=saved.snapshots.Last().connections.Single(c=>c.id=="b");
            Check(snapshot.hasProductiveLoadBreakdown&&snapshot.productiveRequestedLoad==2&&snapshot.nonproductiveRequestedLoad==0&&snapshot.actualWorkRate==snapshot.productiveAllocatedLoad,"disk snapshots carry authoritative breakdown and rate");
        }
        private static void IndependentAndCompletion()
        {
            var h=Open();var a=Add(h,"db",2,8);var b=Add(h,"auth",2,0,target:"AUTH");h.StepSimulation(.02f);
            Near(a.AllocatedLoad,10,"independent DB pool is fully satisfied");Near(b.AllocatedLoad,2,"independent AUTH pool is fully satisfied");
            h=Open();a=Add(h,"done",2,8,.2f);h.StepSimulation(.1f);h.StepSimulation(.1f);
            Check(a.Resolution==ConnectionResolution.Completed&&h.WorkCreditCount==1&&Math.Abs(h.CreditedWork-.2)<.001,"nonproductive legitimate completion credits original whole-job WORK once");
            Check(a.EmittedLogs.Select(l=>l.Activity).SequenceEqual(new[]{"middle","last"}),"LOGS follow productive WORK milestones exactly once");
            Near(h.FindNodeResources("DB").AllocatedLoad,0,"natural completion releases combined allocation");h.StepSimulation(.1f);
            Check(h.WorkCreditCount==1&&h.Recorder.CurrentLog.events.Count(e=>e.type=="connection_resolved"&&e.connectionId=="done")==1,"later steps cannot resolve or credit again");
        }
        private static void Composition()
        {
            var h=Open();Set(h.FindNodeResources("DB"),"loadCapacity",100f);
            var c=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(0,"scope",new[]{h.FindNodeResources("EXT1").View,h.FindNodeResources("API").View,h.FindNodeResources("DB").View},"test","Scope",
                new[]{new OperationStage(OperationKind.Read,.3f,2,"First",behaviors:new[]{new TimedModifierBehaviorDefinition("operation-excess",0,0,0,5,true),TimedModifierBehaviorDefinition.Overload("productive-overload",0,1)}),new OperationStage(OperationKind.Read,1000,2,"Next")},
                connectionBehaviors:new[]{new TimedModifierBehaviorDefinition("connection-excess",0,0,0,3,true)})));
            h.StepSimulation(.02f);Near(c.ProductiveRequestedLoad,3,"existing OVERLOAD remains productive by default");Near(c.NonproductiveRequestedLoad,8,"both excess scopes compose");Near(c.ActualWorkRate,3,"excess does not accelerate WORK");
            h.StepSimulation(.1f);h.StepSimulation(.02f);Near(c.ProductiveRequestedLoad,2,"operation productive cleanup");Near(c.NonproductiveRequestedLoad,3,"connection excess survives operation transition");h.KillConnection("scope");Check(c.Behaviors.ActiveModifiers.Count==0&&h.FindNodeResources("DB").AllocatedLoad==0,"all scopes release on kill");
            var older=JsonUtility.FromJson<TimedModifierBehaviorDefinition>("{\"id\":\"legacy\",\"loadDelta\":3}");Check(!older.NonproductiveLoad&&!older.Copy().NonproductiveLoad,"older serialized behavior stays productive");
            var extra=new TimedModifierBehaviorDefinition("copy",0,0,0,8,true);Check(extra.Copy().NonproductiveLoad&&JsonUtility.FromJson<TimedModifierBehaviorDefinition>(JsonUtility.ToJson(extra)).NonproductiveLoad,"explicit capability survives copy and serialization");
            bool rejected=false;try{Add(h,"invalid",2,0,behaviors:new[]{new TimedModifierBehaviorDefinition("negative",0,0,0,-1,true)});}catch(InvalidOperationException){rejected=true;}Check(rejected,"invalid negative excess rejected");
        }
        private static void Rerouting()
        {
            var h=Open();Set(h,"connectionTravelSecondsPerLink",.5f);
            var a=Add(h,"moving",2,0,behaviors:new[]{TimedModifierBehaviorDefinition.Overload("later-excess",.3f,8,true)});
            while(!a.IsActive)h.StepSimulation(.02f);
            h.StepSimulation(.2f);float start=a.OperationStartedAtSeconds,deadline=a.ServiceDeadlineSeconds;
            h.TrySetCachePurpose("product-lookup",out _);
            Check(a.IsRerouting&&a.CompletedWork==0,"CACHE discards only current processing WORK");
            h.StepSimulation(.15f);h.StepSimulation(.1f);
            Check(a.IsRerouting&&a.CompletedWork==0&&a.AllocatedLoad==0,"rerouting performs no productive WORK");
            Near(a.ProductiveRequestedLoad,1,"reroute productive scaling");Near(a.NonproductiveRequestedLoad,4,"operation excess timer advances through rerouting");
            while(!a.IsActive)h.StepSimulation(.02f);h.StepSimulation(.02f);
            Near(a.ActualWorkRate,1,"resumed productive rate after route scaling");
            Check(a.OperationStartedAtSeconds==start&&a.ServiceDeadlineSeconds==deadline&&a.Behaviors.History.Count(e=>e.Action==ModifierChangeKind.Added)==1,"rerouting retains scope clock, modifier identity and deadline");
            h.TrySetCachePurpose(null,out _);while(!a.IsActive)h.StepSimulation(.02f);
            Near(a.ProductiveRequestedLoad,2,"uncached productive restoration");Near(a.NonproductiveRequestedLoad,8,"uncached excess restoration without compounding");
            h.TryInjectInfection("DB",InfectionKind.Blackout,0,out _);
            Check(a.IsComplete&&h.FindNodeResources("DB").AllocatedLoad==0&&a.Behaviors.ActiveModifiers.Count==0,"blocking cancels and releases both portions");
            h=Open();Set(h,"naturalLoadNoiseEnabled",true);var ordinary=Add(h,"noise",2,0);
            var mixed=Add(h,"mixed",2,8);Set(h.FindNodeResources("DB"),"loadCapacity",100f);h.StepSimulation(.3f);
            Near(ordinary.ProductiveRequestedLoad,ordinary.DesiredLoad,"natural variation stays wholly productive");Near(ordinary.ActualWorkRate,ordinary.AllocatedLoad,"legacy no-excess rate parity with noise");
            Near(mixed.NonproductiveRequestedLoad,8,"natural noise does not perturb excess");Near(mixed.ActualWorkRate,mixed.ProductiveRequestedLoad,"natural variation remains productive alongside excess");
            var legacy=JsonUtility.FromJson<ConnectionSnapshot>("{\"desiredLoad\":2,\"allocatedLoad\":1}");Check(!legacy.hasProductiveLoadBreakdown,"old snapshot is distinguishable from explicit zero productive demand");
        }
        private static void Policies()
        {
            var h=Open();var a=Add(h,"a",2,8);var b=Add(h,"b",2,0,purpose:"sales-export");h.TrySetApiPurpose("product-lookup",out _);h.StepSimulation(.02f);
            Near(a.AllocatedLoad,200f/22,"API weights use total demand");Near(a.ActualWorkRate,40f/22,"API productive progress uses same satisfaction");Near(b.AllocatedLoad,20f/22,"API peer conservation");
            h=Open();h.TrySetCachePurpose("product-lookup",out _);a=Add(h,"cached",2,8);h.StepSimulation(.02f);
            Check(a.IsCached,"CACHE redirects eligible READ");Near(a.DesiredLoad,5,"CACHE combined scaling");Near(a.ProductiveRequestedLoad,1,"CACHE productive scaling");Near(a.NonproductiveRequestedLoad,4,"CACHE nonproductive scaling");Near(a.ActualWorkRate,1,"CACHE productive allocation");Near(a.CurrentTotalWork,250,"CACHE WORK scaling");Near(a.ServiceBudgetSeconds,750,"CACHE preserves original whole-connection budget");
            h=Open();Set(h.FindNodeResources("DB"),"baselineLoad",1f);a=Add(h,"reserved",2,8);h.TryInjectInfection("DB",InfectionKind.PhantomLoad,2,out _);Check(h.Payloads.TryIntercept(null,"DB",out _),"defense reserve accepted");h.StepSimulation(.02f);
            Near(a.AllocatedLoad,3,"baseline/infection/defense keep allocation priority");Near(a.ActualWorkRate,.6f,"reservations reduce productive allocation proportionally");
            h=Open();a=Add(h,"clocked",2,8);b=Add(h,"peer",10,0);h.StepSimulation(.02f);Check(h.TryActivateOverclock("DB","productive witness",out _),"Overclock accepted");h.StepSimulation(.02f);Near(a.AllocatedLoad,7.5f,"Overclock capacity feeds same pool");Near(a.ActualWorkRate,1.5f,"Overclock satisfaction feeds productive rate");
        }
        private static void RatesAndRisk()
        {
            var style=AssetDatabase.LoadAssetAtPath<ConnectionDisplayStyle>("Assets/Prefabs/Connections/Display/DisplayStyle.asset");
            var h=Open();var a=Add(h,"healthy",2,8,100);h.StepSimulation(.02f);
            Near(a.ActualWorkRate,2,"healthy full-allocation progress");Near(ConnectionGameplayDisplay.Map(a,style).productiveSpeed,1,"heartbeat uses productive reference");Check(!a.AtRisk&&!InspectEntry.ShowsVerboseStatus(a),"healthy full request creates no artificial risk/verbose stall");
            Set(h.FindNodeResources("DB"),"loadCapacity",1f);h.StepSimulation(.02f);Check(a.AtRisk&&ConnectionGameplayDisplay.Map(a,style).productiveSpeed<1,"real contention produces risk and slowdown");
            h=Open();a=Add(h,"paused",2,8,behaviors:new[]{TimedModifierBehaviorDefinition.Rate("pause",0,0,0)});h.StepSimulation(.02f);Near(a.AllocatedLoad,10,"explicit pause consumes LOAD");Near(a.ActualWorkRate,0,"explicit zero factor still pauses");Near(ConnectionGameplayDisplay.Map(a,style).productiveSpeed,0,"explicit pause stays stalled");Check(InspectEntry.CurrentOperationEta(a).Contains("PAUSED"),"existing paused ETA retained");
            h=Open();a=Add(h,"delivery",2,8,infector:true);h.TryInjectInfection("DB",InfectionKind.Backdoor,0,out _);h.StepSimulation(.02f);Near(a.ActualWorkRate,4,"BACKDOOR accelerates productive portion only");Near(a.DesiredLoad,10,"BACKDOOR adds no demand");Near(ConnectionGameplayDisplay.Map(a,style).productiveSpeed,2,"accelerated productive heartbeat");
        }
        private static void Generated()
        {
            foreach(string scene in CanonicalSceneAuthoring.Scenes)foreach(LoaderStructure structure in Enum.GetValues(typeof(LoaderStructure)))foreach(LoaderPattern pattern in Enum.GetValues(typeof(LoaderPattern)))
            {
                var h=ProductiveLoadCapture.Open(scene);var t=h.GetComponent<ConnectionTrafficDirector>();var p=t.GenerateLoaderPlanForWitness(0,structure,pattern);var intent=p.LoaderAttack;Set(h.FindNodeResources(p.Target.NodeId),"loadCapacity",100f);
                var a=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(p));while(a.LoaderActivatedAtSeconds<0&&!a.IsComplete&&h.SimulationTimeSeconds<400)h.StepSimulation(.1f);
                Check(!a.IsComplete&&a.EffectiveWorkRateMultiplier==1&&a.ActualWorkRate>0,scene+" "+structure+"/"+pattern+" attack remains productive");Near(a.ProductiveRequestedLoad,intent.normalLoad,"sampled productive LOAD retained");Near(a.NonproductiveRequestedLoad,intent.attackLoad-intent.normalLoad,"capacity attack represented as excess");
                Check(intent.durationSeconds>=30&&intent.durationSeconds<=60,"unchanged maximum duration range");Near(a.ServiceNominalDurationSeconds,SimulationHost.NominalServiceDuration(a.Definition),"fixed budget uses authored productive stages");
                if(pattern!=LoaderPattern.Immediate){float until=a.LoaderActivatedAtSeconds+intent.initialActiveWindowSeconds-.1f;while(h.SimulationTimeSeconds<until&&!a.IsComplete)h.StepSimulation(.1f);Check(!a.IsComplete,"temporal viability reaches full initial attack window");}
                if(pattern==LoaderPattern.Spiking){float quiet=a.LoaderActivatedAtSeconds+intent.spikeElevatedSeconds+.15f;while(h.SimulationTimeSeconds<quiet&&!a.IsComplete)h.StepSimulation(.05f);Check(!a.IsComplete&&a.NonproductiveRequestedLoad==0&&a.ActualWorkRate>0,"first quiet interval processes ordinary WORK");}
                Check(structure!=LoaderStructure.Delayed||p.Operations.Length==p.GenerationTrace.normalOperations.Length+1,"DELAYED retains full preparation arc");
                h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds);var saved=h.Recorder.CurrentLog;Check(saved.events.Any(e=>e.type=="modifier_added"&&e.connectionId==a.ConnectionId&&e.nonproductiveLoad),"excess behavior activation recorded");
            }
        }
        private static void Guard()
        {
            foreach(string scene in CanonicalSceneAuthoring.Scenes)
            {
                var h=ProductiveLoadCapture.Open(scene);Set(h,"naturalLoadNoiseEnabled",true);
                var t=h.GetComponent<ConnectionTrafficDirector>();
                // Synthetic short-WORK catalog in memory forces this guard branch; canonical recipes stay untouched.
                foreach(var profile in t.Profiles.Where(p=>p.purposeTemplate))foreach(var op in profile.operations)op.meanWork=.1f;
                Set(t,"ambientWeightOverrides",t.Profiles.Where(p=>p.purposeTemplate).Select(p=>new AmbientWeightOverride{profileId=p.id,weight=p.id=="customer-login"?1:0}).ToArray());
                ConnectionSpawnPlan guarded=null;
                for(int i=0;i<128&&guarded==null;i++)
                {
                    var p=t.GenerateLoaderPlanForWitness(0,LoaderStructure.Single,LoaderPattern.Spiking);
                    if(p.LoaderAttack.attackWork>p.LoaderAttack.normalWork+.001f)guarded=p;
                }
                Check(guarded!=null,"short-WORK fixture actually exercises temporal guard: "+scene);
                var intent=guarded.LoaderAttack;
                Near(intent.attackWork,intent.normalLoad*(1+h.NaturalLoadNoiseAmplitude)*(intent.onsetSeconds+intent.spikeElevatedSeconds+1)+.01f,"guard bounds first window, not withdrawal duration");
                Set(h.FindNodeResources(guarded.Target.NodeId),"loadCapacity",100f);var a=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(guarded));
                while(a.LoaderActivatedAtSeconds<0&&!a.IsComplete)h.StepSimulation(.1f);
                float end=a.LoaderActivatedAtSeconds+intent.spikeElevatedSeconds+.05f;
                while(!a.IsComplete&&h.SimulationTimeSeconds<end)h.StepSimulation(.05f);
                Check(!a.IsComplete&&a.NonproductiveRequestedLoad==0&&a.CompletedWork>0,"guarded noisy sample reaches entire first elevated interval and quiet phase");
            }
        }
        private static void Lifetimes()
        {
            var h=Open();var intent=new LoaderAttackPlan{structure=LoaderStructure.Single,pattern=LoaderPattern.Immediate,attackOperationIndex=0,targetCapacity=10,normalLoad=2,attackLoad=10,onsetSeconds=0,durationSeconds=30};
            var a=Add(h,"timed",2,8,10000,behaviors:new[]{new TimedModifierBehaviorDefinition("LOADER_ACTIVE",0,0,0,0)},attack:intent);h.StepSimulation(31);Check(a.Resolution==ConnectionResolution.Withdrawn,"explicit long-work attack withdraws at maximum duration");Near(h.FindNodeResources("DB").AllocatedLoad,0,"withdrawal releases resources");h.StepSimulation(2);Check(!h.KillConnection("timed"),"timed resolution claimed exactly once");
            int natural=0;
            foreach(int seed in new[]{1,2,3,42,101,1701,9001,1745817519})
            {
                h=Open();var t=h.GetComponent<ConnectionTrafficDirector>();t.Seed=seed;Set(t,"ambientWeightOverrides",t.Profiles.Where(p=>p.purposeTemplate).Select(p=>new AmbientWeightOverride{profileId=p.id,weight=p.id=="customer-login"?1:0}).ToArray());h.ResetSimulation();h.Recorder.BeginRun();
                var p=t.GenerateLoaderPlanForWitness(0,LoaderStructure.Single,LoaderPattern.Immediate);Set(h.FindNodeResources(p.Target.NodeId),"loadCapacity",100f);a=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(p));while(!a.IsComplete&&h.SimulationTimeSeconds<150)h.StepSimulation(.1f);
                Check(a.Resolution==ConnectionResolution.Completed||a.Resolution==ConnectionResolution.Withdrawn,"generated lifetime resolves naturally or by maximum duration");
                if(a.Resolution==ConnectionResolution.Completed){natural++;Check(a.ResolvedAtSeconds<a.LoaderWithdrawAtSeconds,"unmodified generated attack can finish before withdrawal");}
                var events=h.Recorder.CurrentLog.events.Where(e=>e.connectionId==a.ConnectionId).ToArray();Check(events.Count(e=>e.type=="connection_resolved")==1&&events.Count(e=>e.type=="loader_withdrawal")== (a.Resolution==ConnectionResolution.Withdrawn?1:0),"natural/timed receipts are exactly once");
            }
            Check(natural>0,"bounded ordinary generation contains actual natural completions");
        }
        public static void Regressions()
        {
            var results=new List<string>();Directory.CreateDirectory(ProductiveLoadCapture.Evidence);
            foreach(var test in new (string name,Action run)[]{("Productive",Run),("Resource",ResourceWitness.Run),("Behavior",BehaviorWitness.Run),("Traffic",TrafficWitness.Run),("LOADER",LoaderWitness.Run),("INFECTOR",InfectorWitness.Run),("CACHE",OperationRoutingCacheWitness.Run),("ReactiveCACHE",ReactiveCacheWitness.Run),("BACKDOOR",BackdoorWitness.Run),("Fragility",FragilityWitness.Run),("Display",ConnectionVisualIntegrationWitness.Run),("Recorder",RecorderWitness.Run),("PolicyRecorder",RecorderPolicyEvidenceWitness.Run)})
            {try{test.run();results.Add("PASS "+test.name);}catch(Exception e){results.Add("FAIL "+test.name+": "+e.Message);Debug.LogException(e);}}
            File.WriteAllLines(ProductiveLoadCapture.Evidence+"/regressions.txt",results);if(results.Any(r=>r.StartsWith("FAIL")))throw new Exception("See productive LOAD regression ledger.");
        }
    }
}
