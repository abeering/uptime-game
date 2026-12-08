using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad] public static class ThreatTuningPlayWitness
    {
        private const string Pending="Uptime.ThreatTuningPlay";
        static ThreatTuningPlayWitness()=>EditorApplication.update+=Launch;
        public static void Run(){EditorSceneManager.OpenScene(CanonicalSceneAuthoring.Scenes[0]);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        private static void Launch()
        {
            if(!SessionState.GetBool(Pending,false)||!Application.isPlaying)return;
            SessionState.SetBool(Pending,false);new GameObject("Threat tuning Play witness").AddComponent<ThreatTuningPlayRunner>();
        }
    }
    public sealed class ThreatTuningPlayRunner:MonoBehaviour
    {
        private readonly List<string> checks=new(),summaries=new(){"scene,seed,simulation_seconds,ending,credited_work,failures,hostile_opportunities,ordinary_selected,direct_selected,carrier_selected,company_requests,concessions"};
        private void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;Time.timeScale=0;
            var run=Run();Exception failure=null;
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){failure=e;break;}if(!more)break;yield return run.Current;}
            Directory.CreateDirectory(ThreatTuningWitness.Evidence);File.WriteAllLines(ThreatTuningWitness.Evidence+"/play-checks.txt",checks);File.WriteAllLines(ThreatTuningWitness.Evidence+"/play-summary.csv",summaries);
            if(failure!=null)Debug.LogException(failure);else Debug.Log("ThreatTuningPlayWitness PASS "+checks.Count+" checks; actual FixedUpdate at 8x, not human playtest acceptance.");
            EditorApplication.Exit(failure==null?0:1);
        }
        private IEnumerator Run()
        {
            foreach(var fixture in new[]{(CanonicalSceneAuthoring.Scenes[0],1701),(CanonicalSceneAuthoring.Scenes[1],2046222214),(CanonicalSceneAuthoring.Scenes[1],992129755)})
            {
                Time.timeScale=0;EditorSceneManager.LoadSceneInPlayMode(fixture.Item1,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                var h=FindFirstObjectByType<SimulationHost>();var t=h.GetComponent<ConnectionTrafficDirector>();var ops=h.GetComponent<CompanyOperationsDirector>();
                t.RandomizeSeed=false;t.Seed=fixture.Item2;ThreatTuningWitness.Set(ops,"mode",CompanyOperationsMode.ProceduralShift);
                // Retain the historical two-event threat-tuning capture independently of current scene defaults.
                var historical=ops.Configuration.proceduralShift;historical.eventCount=2;
                ThreatTuningWitness.Set(ops,"proceduralShift",historical);h.ResetSimulation();
                Check(h.enabled&&t.AutoGenerationEnabled&&t.HostileGenerationEnabled&&h.ShiftEnabled&&h.IntegrityEnabled&&t.LegitimateWorkloadMultiplier==1.5f,"ordinary generated shift enabled: "+fixture.Item1+"/"+fixture.Item2);
                Check(ops.CurrentShiftPlan!=null&&ops.CurrentShiftPlan.Events.Count==2&&h.Recorder.IsRecording,"procedural company manifest and journal active");
                int policy=0,concessions=0;Time.timeScale=8;double deadline=Time.realtimeSinceStartupAsDouble+180;
                while(!h.RunEnded&&h.SimulationTimeSeconds<600&&Time.realtimeSinceStartupAsDouble<deadline)
                {
                    if(policy==0&&h.SimulationTimeSeconds>=6){h.TrySetApiPurpose("product-lookup",out _);h.TrySetCachePurpose("product-lookup",out _);policy++;}
                    if(policy==1&&h.SimulationTimeSeconds>=95)
                    {
                        string purpose=ops.CurrentShiftPlan.CircumstanceId=="financial-audit"?"sales-export":"product-lookup";
                        h.TrySetCachePurpose(purpose,out _);policy++;
                    }
                    var overlay=FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                    if(overlay!=null&&overlay.IsOpen){overlay.DismissFromEscape();concessions++;}
                    yield return null;
                }
                Time.timeScale=0;Check(h.RunEnded,"normal shift/run ending reached without altered objectives: "+fixture.Item2+" / "+h.Ending);
                h.Recorder.EndRun();var log=h.Recorder.CurrentLog;var selected=log.events.Where(e=>e.type=="hostile_activity_selected").ToArray();
                Check(log.run.legitimateWorkloadMultiplier==1.5f&&log.run.companyShift.events.Length==2&&selected.All(e=>e.ordinaryActivityWeight==5&&e.directDuelActivityWeight==.25f&&e.connectionDuelActivityWeight==1),"recorded actual new tuning, company provenance and both duel weights");
                Check(log.events.Any(e=>e.type=="company_instruction_executed")&&log.events.Any(e=>e.type=="business_demand_arrived")&&log.run.finalShift.ending==h.Ending.ToString(),"ordinary company/ambient work and final outcome recorded");
                concessions=log.events.Count(e=>e.type=="duel_resolved"&&e.duelOutcome=="conceded");
                string name=h.gameObject.scene.name+"-"+fixture.Item2;
                Directory.CreateDirectory(ThreatTuningWitness.Evidence);
                using(var source=File.OpenRead(h.Recorder.OutputPath))using(var dest=File.Create(ThreatTuningWitness.Evidence+"/"+name+".json.gz"))using(var zip=new GZipStream(dest,System.IO.Compression.CompressionLevel.Optimal))source.CopyTo(zip);
                summaries.Add(FormattableString.Invariant($"{h.gameObject.scene.name},{fixture.Item2},{h.SimulationTimeSeconds},{h.Ending},{h.CreditedWork},{h.BusinessFailureUnits},{selected.Length},{selected.Count(e=>e.hostileActivity=="ordinary")},{selected.Count(e=>e.hostileActivity=="direct_duel")},{selected.Count(e=>e.hostileActivity=="connection_duel")},{log.events.Count(e=>e.type=="company_request_generated")},{concessions}"));
                yield return null;
            }
        }
    }
}
