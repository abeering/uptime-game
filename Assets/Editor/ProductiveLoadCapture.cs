using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class ProductiveLoadCapture
    {
        public const string Evidence="Docs/Review/ConnectionsProductiveLoadV0";
        private static void Set(object o,string field,object value)=>FragilityWitness.Set(o,field,value);
        public static SimulationHost Open(string scene)
        {
            EditorSceneManager.OpenScene(scene);var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();h.enabled=false;
            Configure(h);return h;
        }
        private static void Configure(SimulationHost h)
        {
            LegacyMechanicWitness.Configure(h);Set(h,"serviceTimeoutsEnabled",true);Set(h,"naturalLoadNoiseEnabled",false);
            Set(h,"connectionTravelSecondsPerLink",.000001f);var t=h.GetComponent<ConnectionTrafficDirector>();
            t.AutoGenerationEnabled=t.HostileGenerationEnabled=false;t.RandomizeSeed=false;t.Seed=1701;
            Set(h.GetComponent<CompanyOperationsDirector>(),"mode",CompanyOperationsMode.Disabled);h.SetRunMode(ConnectionRunMode.Generated);
            h.Recorder.BeginRun();
        }
        private static float Read(LogicalConnectionState c,string property,float oldValue)=>
            typeof(LogicalConnectionState).GetProperty(property)?.GetValue(c) is float value?value:oldValue;
        public static void Capture()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-productiveLabel");string label=index>=0?args[index+1]:"after";
            Directory.CreateDirectory(Evidence);var rows=new List<string>{"scene,pattern,phase,sim_time,productive_requested,nonproductive_requested,total_requested,total_allocated,productive_allocated,rate_factor,actual_work_rate,heartbeat_speed,service_budget,at_risk,completed_work,resolution"};
            foreach(string scene in CanonicalSceneAuthoring.Scenes)foreach(LoaderPattern pattern in Enum.GetValues(typeof(LoaderPattern)))
            {
                var h=Open(scene);var t=h.GetComponent<ConnectionTrafficDirector>();
                var plan=t.GenerateLoaderPlanForWitness(0,LoaderStructure.Single,pattern);Set(h.FindNodeResources(plan.Target.NodeId),"loadCapacity",100f);
                var c=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
                void Sample(string phase)
                {
                    var style=AssetDatabase.LoadAssetAtPath<ConnectionDisplayStyle>("Assets/Prefabs/Connections/Display/DisplayStyle.asset");
                    var d=ConnectionGameplayDisplay.Map(c,style);
                    rows.Add(FormattableString.Invariant($"{h.gameObject.scene.name},{pattern},{phase},{h.SimulationTimeSeconds},{Read(c,"ProductiveRequestedLoad",c.DesiredLoad)},{Read(c,"NonproductiveRequestedLoad",0)},{c.DesiredLoad},{c.AllocatedLoad},{Read(c,"ProductiveAllocatedLoad",c.AllocatedLoad)},{c.EffectiveWorkRateMultiplier},{c.ActualWorkRate},{d.productiveSpeed},{c.ServiceBudgetSeconds},{c.AtRisk},{c.CompletedWork},{c.Resolution}"));
                }
                while(c.LoaderActivatedAtSeconds<0&&!c.IsComplete&&h.SimulationTimeSeconds<30)h.StepSimulation(.02f);
                Sample("first_attack");
                if(pattern==LoaderPattern.Spiking)
                {float quiet=c.LoaderActivatedAtSeconds+plan.LoaderAttack.spikeElevatedSeconds+.05f;while(!c.IsComplete&&h.SimulationTimeSeconds<quiet)h.StepSimulation(.02f);Sample("first_quiet");}
                while(!c.IsComplete&&h.SimulationTimeSeconds<180)h.StepSimulation(.1f);Sample("ended");h.Recorder.EndRun();
            }
            File.WriteAllLines(Evidence+"/"+label+"-loaders.csv",rows);Debug.Log("ProductiveLoadCapture "+label+" complete");
        }
        [MenuItem("Tools/Connections/Productive LOAD/Load Isolated SPIKING LOADER (Play Mode)")]
        public static void Isolated()=>Fixture(false);
        [MenuItem("Tools/Connections/Productive LOAD/Load Contended SPIKING LOADER (Play Mode)")]
        public static void Contended()=>Fixture(true);
        private static void Fixture(bool contended)
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Enter either canonical scene first. Fixture is in memory; stop/reload to discard.");
            var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();Configure(h);h.enabled=true;
            var t=h.GetComponent<ConnectionTrafficDirector>();var plan=t.GenerateLoaderPlanForWitness(0,LoaderStructure.Single,LoaderPattern.Spiking);
            Set(h.FindNodeResources(plan.Target.NodeId),"loadCapacity",contended?10f:20f);t.QueueSpawnPlan(plan,"productive_load_manual_fixture");
            if(contended)t.QueueSpawnPlan(new ConnectionSpawnPlan(0,"peer",plan.Route,"test","Visible comparison peer",new[]{new OperationStage(OperationKind.Read,1000,6,"Competing service")}));
            Debug.Log("SPIKING fixture "+(contended?"with peer":"isolated")+": inspect -v "+plan.ConnectionId+"; work "+plan.Target.NodeId+". Original service deadlines and actual completion/withdrawal remain live.");
        }
    }
}
