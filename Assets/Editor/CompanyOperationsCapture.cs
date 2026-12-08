using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Uptime.Connections.Display;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad] public static class CompanyOperationsCapture
    {
        private const string Pending="Uptime.CompanyOperationsCapture";
        static CompanyOperationsCapture()=>EditorApplication.update+=Launch;
        public static void Run()
        {
            EditorSceneManager.OpenScene(CompanyOperationsWitness.Scene);
            SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
        }
        private static void Launch()
        {
            if(!SessionState.GetBool(Pending,false)||!Application.isPlaying)return;
            SessionState.SetBool(Pending,false);
            new GameObject("Company Operations evidence (Editor only)").AddComponent<CompanyOperationsCaptureRunner>();
        }
    }
    public sealed class CompanyOperationsCaptureRunner:MonoBehaviour
    {
        private readonly List<string> checks=new();
        private void Check(bool ok,string label){checks.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        private IEnumerator Start()
        {
            yield return null;float oldScale=Time.timeScale;bool oldBackground=Application.runInBackground;
            Application.runInBackground=true;var capture=Capture();Exception failure=null;
            while(true)
            {
                bool more;try{more=capture.MoveNext();}catch(Exception e){failure=e;break;}
                if(!more)break;yield return capture.Current;
            }
            (capture as IDisposable)?.Dispose();Time.timeScale=oldScale;Application.runInBackground=oldBackground;
            Directory.CreateDirectory(CompanyOperationsWitness.Evidence);
            File.WriteAllLines(CompanyOperationsWitness.Evidence+"/graphical-checks.txt",checks);
            if(failure!=null)Debug.LogException(failure);else Debug.Log("CompanyOperationsCapture PASS: "+checks.Count+" actual FixedUpdate Play Mode checks.");
            if(Application.isBatchMode)EditorApplication.Exit(failure==null?0:1);else EditorApplication.isPlaying=false;
        }
        private IEnumerator Capture()
        {
            var h=FindFirstObjectByType<SimulationHost>();var t=h.GetComponent<ConnectionTrafficDirector>();var ops=h.GetComponent<CompanyOperationsDirector>();
            Check(!ops.PromotionalEmailEnabled&&h.ShiftWorkTarget==1250&&t.LegitimateWorkloadMultiplier==2.5f,"authored Advanced opt-in off; shift credit objective and workload");
            Time.timeScale=0;CompanyOperationsWitness.Configure(h,true,false,false,true);
            // Production reset seam, rather than calling BeginRun after resetting the recorder ourselves.
            h.ResetSimulation();
            Check(h.Recorder.CurrentLog.events.Count(e=>e.type=="company_event_planned")==1&&!h.Recorder.CurrentLog.events.Any(e=>e.type=="company_instruction_executed")&&ops.PendingInstructionCount==10,"normal host reset retains concrete schedule and defers opening");
            Time.timeScale=8;while(h.SimulationTimeSeconds<5.1f)yield return null;Time.timeScale=0;
            Check(h.Recorder.CurrentLog.events.Single(e=>e.type=="company_instruction_executed").companyOperation.delivered,"opening delivered after five host seconds");
            // A genuine Duel pause must freeze both simulation time and pending event dispatch.
            var duel=h.GetComponent<ConnectionsDuelDirector>();
            CompanyOperationsWitness.Set(duel,"continueSimulationDuringDuel",false); // Exercise supported pause mode; canonical default continues.
            Check(duel.TrySchedule("AUTH",DuelVariant.CommandRace,0,"company_validation",out _),"Duel scheduled through existing director");
            Time.timeScale=1;float deadline=Time.realtimeSinceStartup+5;
            while(!duel.PausesSimulation&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(duel.PausesSimulation,"actual Duel pauses host");float frozen=h.SimulationTimeSeconds;int count=h.Recorder.CurrentLog.events.Count;
            yield return new WaitForSecondsRealtime(.3f);
            Check(h.SimulationTimeSeconds==frozen&&h.Recorder.CurrentLog.events.Count==count&&ops.PendingInstructionCount==9,"Duel pause freezes event clock/actions");
            Time.timeScale=0;CompanyOperationsWitness.Set(duel,"continueSimulationDuringDuel",true);h.ResetSimulation();
            var terminal=FindFirstObjectByType<Terminal>();var canvas=terminal.GetComponentInParent<Canvas>();
            var camera=new GameObject("Company evidence camera",typeof(Camera)).GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.025f,.065f,.08f);camera.orthographic=true;camera.transform.position=new Vector3(0,0,-100);
            var viewport=new RenderTexture(1280,720,24);camera.targetTexture=viewport;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            Directory.CreateDirectory(CompanyOperationsWitness.Evidence+"/Captures");
            foreach(int cache in new[]{0,1})
            {
                Time.timeScale=0;CompanyOperationsWitness.Set(t,"benignOutlierChance",0f);h.ResetSimulation();CompanyOperationsWitness.AddPeer(h);
                if(cache==1)Check(h.TrySetCachePurpose("product-lookup",out _),"CACHE configured through production policy seam");
                Check(h.enabled,"real host FixedUpdate enabled; capture never invokes StepSimulation");
                foreach(float target in new[]{0f,60.1f,80f,120.1f,170f})
                {
                    Time.timeScale=8;deadline=Time.realtimeSinceStartup+90;
                    while(h.SimulationTimeSeconds<target&&!h.RunEnded&&Time.realtimeSinceStartup<deadline)yield return null;
                    Time.timeScale=0;Check(h.SimulationTimeSeconds>=target&&!h.RunEnded,"CACHE="+cache+" reaches "+target+" via FixedUpdate; actual="+h.SimulationTimeSeconds);
                    yield return null;yield return null;Canvas.ForceUpdateCanvases();
                    var paths=FindFirstObjectByType<LogicalPathPresenter>();paths.RefreshLayouts();paths.RefreshSocketSizes();Canvas.ForceUpdateCanvases();
                    camera.Render();var old=RenderTexture.active;RenderTexture.active=viewport;var picture=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    picture.ReadPixels(new Rect(0,0,1280,720),0,0);picture.Apply();
                    File.WriteAllBytes(CompanyOperationsWitness.Evidence+"/Captures/cache-"+cache+"-t"+target.ToString("0")+".png",picture.EncodeToPNG());
                    RenderTexture.active=old;Destroy(picture);
                }
                var log=h.Recorder.CurrentLog;
                Check(log.events.Count(e=>e.type=="company_request_generated")==7&&log.events.Count(e=>e.type=="company_request_admitted")==7,"CACHE="+cache+" all seven requests generated/admitted in actual Play Mode");
                Check(log.events.Where(e=>e.type=="company_instruction_executed"&&e.companyOperation.kind=="InstantMessage").Count()==2&&log.events.Where(e=>e.type=="company_instruction_executed"&&e.companyOperation.kind=="InstantMessage").All(e=>e.companyOperation.delivered&&e.companyOperation.deliveryOutcomeKnown),"CACHE="+cache+" both IMs delivered through existing communication UI");
                Check(t.LegitimateRateCapCount==0&&t.EffectiveLegitimateMeanArrivalSeconds==20,"CACHE="+cache+" cap released; base mean restored");
                File.WriteAllText(CompanyOperationsWitness.Evidence+"/play-cache-"+cache+".json",JsonUtility.ToJson(new PlayReceipt{company=log.run.companyOperations,events=log.events.Where(e=>e.companyOperation!=null||e.type=="business_work_credit"||e.type=="business_failure").ToArray(),shift=h.Shift},true));
            }
            Destroy(camera.gameObject);Destroy(viewport);
        }
        [Serializable] private sealed class PlayReceipt{public CompanyOperationsConfiguration company;public RunEvent[] events;public ShiftSnapshot shift;}
    }
}
