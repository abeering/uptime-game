using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class ThreatTuningWitness
    {
        public const string Evidence="Docs/Review/ConnectionsThreatTuningV1";
        public static readonly int[] Seeds={1701,1702,3141,9001,42,2026,2046222214,992129755};
        private static readonly List<string> checks=new(), rows=new();
        private static readonly string[] Families={"ordinary","reconnaissance","payload","worm","payload_launcher","direct_duel","connection_duel"};
        public static void Set(object o,string field,object value)=>CompanyOperationsWitness.Set(o,field,value);
        private static void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        public static SimulationHost Open(string scene,int seed,bool before=false,bool record=false)
        {
            EditorSceneManager.OpenScene(scene);var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();h.enabled=false;
            var t=h.GetComponent<ConnectionTrafficDirector>();t.RandomizeSeed=false;t.Seed=seed;
            if(before)Before(h);
            h.Recorder.RecordingEnabled=record;h.ResetSimulation();if(record)h.Recorder.BeginRun();return h;
        }
        private static void Before(SimulationHost h)
        {
            var t=h.GetComponent<ConnectionTrafficDirector>();var a=h.GetComponent<HostileActivityDirector>();bool small=h.Nodes.Length==5;
            Set(t,"legitimateWorkloadMultiplier",2.5f);t.HostileMeanIntervalSeconds=small?54:30;a.OrdinaryWeight=4;a.DirectDuelWeight=1;
            if(small)
            {
                Set(t,"infectorHighLoadWeight",60f);Set(t,"infectorWavingWeight",40f);Set(t,"infectorSpikingWeight",0f);Set(t,"infectorOverloadWeight",0f);
            }
            if(!small)
            {
                Set(t,"benignOutlierChance",.08f);Set(t,"subtleDeliveryChance",.1f);
                Set(t,"infectorHighLoadWeight",50f);Set(t,"infectorLowLoadWeight",10f);Set(t,"infectorOperationWeight",15f);Set(t,"infectorWorkLongWeight",10f);Set(t,"infectorWavingWeight",15f);Set(t,"infectorSpikingWeight",0f);Set(t,"infectorOverloadWeight",0f);
            }
        }
        public static void Authored(SimulationHost h)
        {
            var t=h.GetComponent<ConnectionTrafficDirector>();var a=h.GetComponent<HostileActivityDirector>();bool small=h.Nodes.Length==5;
            Check(t.LegitimateWorkloadMultiplier==1.5f&&t.HostileMeanIntervalSeconds==(small?45:25),h.gameObject.scene.name+" authored 1.5x workload and hostile mean");
            Check(a.OrdinaryWeight==5&&a.ReconnaissanceWeight==2&&a.PayloadWeight==2&&a.WormWeight==1&&a.PayloadLauncherWeight==1&&a.DirectDuelWeight==.25f&&a.ConnectionDuelWeight==1,"all seven authored relative activity weights");
            Check(t.BenignOutlierChance==(small?0:.02f)&&t.SubtleDeliveryChance==(small?0:.02f)&&t.InfectorDelayedChance==(small?.1f:.33f)&&t.LoaderDelayedChance==(small?.15f:.35f),"readability rates and retained DELAYED probabilities");
            Check(t.InfectorHighLoadWeight==35&&t.InfectorLowLoadWeight==(small?0:3)&&t.InfectorOperationWeight==(small?0:5)&&t.InfectorWorkLongWeight==(small?0:2)&&t.InfectorWavingWeight==(small?25:20)&&t.InfectorSpikingWeight==(small?25:20)&&t.InfectorOverloadWeight==15,"exact INFECTOR signature weights");
            Check(t.ImportantConnectionChance==.05f&&h.ImportantFailureMultiplier==3&&h.BusinessFailureLimit==10&&h.ShiftWorkTarget==(small?800:1250)&&t.LegitimateMeanArrivalSeconds==(small?23.225807f:20f),"business pacing, shift-credit objectives and importance");
        }
        private static string Digest(string text)=>BitConverter.ToString(SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");
        private static string ActivityTrace(SimulationHost h,Dictionary<string,int> counts)
        {
            var a=h.GetComponent<HostileActivityDirector>();var trace=new StringBuilder();float[] weights={a.OrdinaryWeight,a.ReconnaissanceWeight,a.PayloadWeight,a.WormWeight,a.PayloadLauncherWeight,a.DirectDuelWeight,a.ConnectionDuelWeight};
            for(int i=0;i<64;i++)
            {
                var r=a.QueueAmbientActivity(i);float choice=r.SelectionRoll*weights.Sum();int expected=0;while(expected<6&&choice>=weights[expected]){choice-=weights[expected];expected++;}
                if(r.Activity!=Families[expected])throw new Exception("weighted interval mismatch");
                void Count(string key){counts[key]=counts.GetValueOrDefault(key)+1;}
                Count("selected:"+r.Activity);if(r.Succeeded)Count("produced:"+r.Activity);else Count("rejected:"+r.Activity+":"+r.Reason);
                trace.Append(r.Activity).Append('/').Append(r.SelectionRoll.ToString("R",CultureInfo.InvariantCulture)).Append('/').Append(r.ConnectionId).Append('/').Append(r.TargetNodeId).Append('/').Append(r.Reason).Append('|');
            }
            return Digest(trace.ToString());
        }
        private static string InfectorTrace(SimulationHost h,Dictionary<string,int> counts)
        {
            var t=h.GetComponent<ConnectionTrafficDirector>();var trace=new StringBuilder();
            for(int i=0;i<128;i++)
            {
                var p=t.GenerateInfectorPlanForWitness(i);var g=p.GenerationTrace.infector;
                void Count(string key){counts[key]=counts.GetValueOrDefault(key)+1;}
                Count("primary:"+g.primarySignature);Count("secondary:"+g.secondarySignature);Count("structure:"+g.structure);Count("decision:"+p.GenerationTrace.generationDecision);
                if(g.secondarySignature!="none")
                {
                    var first=(InfectorSignature)Enum.Parse(typeof(InfectorSignature),g.primarySignature=="work-deviation"?"WorkLong":g.primarySignature.Replace("-", ""),true);
                    var second=(InfectorSignature)Enum.Parse(typeof(InfectorSignature),g.secondarySignature=="work-deviation"?"WorkLong":g.secondarySignature.Replace("-", ""),true);
                    bool valid=(bool)typeof(ConnectionTrafficDirector).GetMethod("CompatibleSignatures",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{first,second});
                    if(!valid)throw new Exception("invalid signature pair");
                }
                if(g.structure=="DELAYED"&&p.Operations.Length!=p.GenerationTrace.normalOperations.Length+1)throw new Exception("DELAYED structure lost baseline arc");
                if(p.Operations.Last().EffectOnCompletion!=CompletionEffect.InfectionDelivery)throw new Exception("missing delivery");
                trace.Append(JsonUtility.ToJson(p.GenerationTrace));
            }
            return Digest(trace.ToString());
        }
        [MenuItem("Tools/Connections/Run Threat Tuning Witness")]
        public static void Run()
        {
            checks.Clear();rows.Clear();Directory.CreateDirectory(Evidence);rows.Add("scene,phase,seed,batch,key,count");
            try
            {
                foreach(string scene in CanonicalSceneAuthoring.Scenes)
                {
                    var h=Open(scene,1701,record:true);Authored(h);var t=h.GetComponent<ConnectionTrafficDirector>();var a=h.GetComponent<HostileActivityDirector>();
                    a.QueueAmbientActivity(0);h.Recorder.EndRun();var saved=h.Recorder.CurrentLog;
                    Check(saved.run.legitimateWorkloadMultiplier==1.5&&saved.run.traffic.hostileMeanIntervalSeconds==t.HostileMeanIntervalSeconds&&saved.run.traffic.directDuelActivityWeight==.25f&&saved.run.traffic.connectionDuelActivityWeight==1&&saved.run.traffic.ordinaryActivityWeight==5,"disk metadata includes tested workload, interval and both duel weights");
                    var selection=saved.events.Single(e=>e.type=="hostile_activity_selected");Check(selection.directDuelActivityWeight==.25f&&selection.connectionDuelActivityWeight==1&&selection.ordinaryActivityWeight==5,"actual selection event matches complete configured weights");
                    File.WriteAllText(Evidence+"/"+h.gameObject.scene.name+"-metadata.json",JsonUtility.ToJson(saved.run,true));
                    Workload(scene);
                    foreach(bool before in new[]{true,false})foreach(int seed in Seeds)
                    {
                        string phase=before?"before":"after";
                        h=Open(scene,seed,before);var counts=new Dictionary<string,int>();string first=ActivityTrace(h,counts);
                        foreach(var kv in counts)rows.Add($"{h.gameObject.scene.name},{phase},{seed},64-opportunities,{kv.Key},{kv.Value}");
                        h=Open(scene,seed,before);Check(first==ActivityTrace(h,new Dictionary<string,int>()),"exact activity replay and weighted intervals: "+h.gameObject.scene.name+"/"+phase+"/"+seed);
                        h=Open(scene,seed,before);counts.Clear();first=InfectorTrace(h,counts);
                        foreach(var kv in counts)rows.Add($"{h.gameObject.scene.name},{phase},{seed},128-infectors,{kv.Key},{kv.Value}");
                        h=Open(scene,seed,before);Check(first==InfectorTrace(h,new Dictionary<string,int>()),"exact INFECTOR trace replay, compatible secondary and DELAYED arcs: "+h.gameObject.scene.name+"/"+phase+"/"+seed);
                    }
                }
            }
            finally{File.WriteAllLines(Evidence+"/checks.txt",checks);File.WriteAllLines(Evidence+"/sample-counts.csv",rows);}
            Debug.Log("ThreatTuningWitness PASS: "+checks.Count+" checks.");
        }
        private static void Workload(string scene)
        {
            ConnectionSpawnPlan[] baseline=null;
            foreach(float factor in new[]{1f,1.5f})
            {
                var h=Open(scene,1701);var t=h.GetComponent<ConnectionTrafficDirector>();Set(t,"legitimateWorkloadMultiplier",factor);h.ResetSimulation();
                var plans=Enumerable.Range(0,24).Select(i=>t.GenerateBenignPlan(i)).ToArray();
                if(baseline!=null)for(int n=0;n<plans.Length;n++)
                {
                    var p=plans[n];var b=baseline[n];bool match=p.BusinessWorkValue==b.BusinessWorkValue&&p.ProfileId==b.ProfileId;
                    for(int i=0;i<p.Operations.Length;i++)match &= Math.Abs(p.Operations[i].TotalWork-b.Operations[i].TotalWork*factor)<.001&&Math.Abs(p.Operations[i].DesiredLoad-b.Operations[i].DesiredLoad*factor)<.001&&Math.Abs(p.Operations[i].TotalWork/p.Operations[i].DesiredLoad-b.Operations[i].TotalWork/b.Operations[i].DesiredLoad)<.001;
                    match &= Math.Abs(SimulationHost.NominalServiceDuration(LogicalConnectionDefinition.FromPlan(p))-SimulationHost.NominalServiceDuration(LogicalConnectionDefinition.FromPlan(b)))<.001;
                    Check(match,"legitimate processing scales, original value and nominal duration: "+h.gameObject.scene.name+"/"+n);
                }
                baseline=plans;
            }
        }
        public static void Mechanics()
        {
            var report=new List<string>();Directory.CreateDirectory(Evidence);
            foreach(var test in new (string name,Action run)[]{("Clock",Clock),("Canonical new settings",CanonicalSceneWitness.Run),("INFECTOR historical composition",InfectorWitness.Run),("LOADER structures/patterns",LoaderWitness.Run),("Direct/carrier consequences",ConsequenceWitness.Run)})
            {
                try{test.run();report.Add("PASS "+test.name);}catch(Exception e){report.Add("FAIL "+test.name+": "+e.Message);Debug.LogException(e);}
            }
            File.WriteAllLines(Evidence+"/mechanics-checks.txt",report);
            if(report.Any(r=>r.StartsWith("FAIL")))throw new Exception("Threat mechanics checks failed; see ledger.");
        }
        private static void Clock()
        {
            foreach(string scene in CanonicalSceneAuthoring.Scenes)
            {
                var h=Open(scene,1701);var t=h.GetComponent<ConnectionTrafficDirector>();float current=t.HostileMeanIntervalSeconds;
                var delay=typeof(ConnectionTrafficDirector).GetMethod("HostileDelay",BindingFlags.NonPublic|BindingFlags.Instance);
                float[] Sample()=>Enumerable.Range(0,128).Select(_=>(float)delay.Invoke(t,null)).ToArray();
                var after=Sample();t.HostileMeanIntervalSeconds=h.Nodes.Length==5?54:30;h.ResetSimulation();var before=Sample();
                if(after.Distinct().Count()<120)throw new Exception("clock lost stochastic spacing");
                for(int i=0;i<after.Length;i++)if(after[i]>.10001f&&before[i]>.10001f&&Math.Abs(after[i]/current-before[i]/t.HostileMeanIntervalSeconds)>.00001f)throw new Exception("independent seeded exponential draws changed");
            }
        }
        public static void Regressions()
        {
            SmallReadableBaselineWitness.Run();CompanyShiftCompositionWitness.Run();CompanyOperationsWitness.Run();RecorderPolicyEvidenceWitness.Run();OperationRoutingCacheWitness.Regressions();
        }
    }
}
