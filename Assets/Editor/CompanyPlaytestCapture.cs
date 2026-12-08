using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Uptime.Connections.Display;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad] public static class CompanyPlaytestCapture
    {
        private const string Pending="Uptime.CompanyPlaytestCapture";
        static CompanyPlaytestCapture()=>EditorApplication.update+=Launch;
        public static void RunValidated(){ReactiveCacheWitness.FinalChecks();Run();}
        public static void RunCompositionValidated(){CompanyShiftCompositionWitness.Run();CompanyOperationsWitness.Run();RunComposition();}
        public static void RunSmallValidated(){SmallReadableBaselineWitness.Run();RecorderWitness.Run();RunSmall();}
        public static void RunSmall(){SessionState.SetBool(Pending+".SmallBaseline",true);RunComposition();}
        public static void RunComposition(){SessionState.SetBool(Pending+".Composition",true);Run();}
        public static void Run(){EditorSceneManager.OpenScene(SessionState.GetBool(Pending+".Composition",false)&&!SessionState.GetBool(Pending+".SmallBaseline",false)?CompanyOperationsWitness.Scene:CanonicalSceneAuthoring.Scenes[0]);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        private static void Launch()
        {
            if(!SessionState.GetBool(Pending,false)||!Application.isPlaying)return;
            SessionState.SetBool(Pending,false);var runner=new GameObject("Company playtest evidence (Editor only)").AddComponent<CompanyPlaytestCaptureRunner>();
            runner.Composition=SessionState.GetBool(Pending+".Composition",false);SessionState.SetBool(Pending+".Composition",false);
            runner.SmallBaseline=SessionState.GetBool(Pending+".SmallBaseline",false);SessionState.SetBool(Pending+".SmallBaseline",false);
        }
    }
    public sealed class CompanyPlaytestCaptureRunner:MonoBehaviour
    {
        public bool Composition,SmallBaseline;
        private string Evidence=>SmallBaseline?SmallReadableBaselineWitness.Evidence:Composition?CompanyShiftCompositionWitness.Evidence:ReactiveCacheWitness.Evidence;
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private readonly List<string> checks=new();
        private Keyboard keyboard;private ConnectionsSshOverlay ssh;
        private Camera evidenceCamera;private RenderTexture viewport;
        private void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;
            float oldScale=Time.timeScale;bool oldBackground=Application.runInBackground;Application.runInBackground=true;
            int oldFrameRate=Application.targetFrameRate,oldVsync=QualitySettings.vSyncCount;
            Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            var oldFocus=InputSystem.settings.editorInputBehaviorInPlayMode;var oldBehavior=InputSystem.settings.backgroundBehavior;var oldUpdate=InputSystem.settings.updateMode;
            // Frozen screenshot frames still need input edges to advance exactly once.
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
            var stack=new Stack<IEnumerator>();stack.Push(Composition?CaptureComposition():Capture());Exception failure=null;
            while(stack.Count>0)
            {
                var next=stack.Peek();bool more;try{more=next.MoveNext();}catch(Exception e){failure=e;break;}
                if(!more){stack.Pop();(next as IDisposable)?.Dispose();continue;}
                if(next.Current is IEnumerator nested)stack.Push(nested);else yield return next.Current;
            }
            while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();InputSystem.RemoveDevice(keyboard);Time.timeScale=oldScale;Application.runInBackground=oldBackground;Application.targetFrameRate=oldFrameRate;QualitySettings.vSyncCount=oldVsync;
            InputSystem.settings.editorInputBehaviorInPlayMode=oldFocus;InputSystem.settings.backgroundBehavior=oldBehavior;InputSystem.settings.updateMode=oldUpdate;
            Directory.CreateDirectory(Evidence);File.WriteAllLines(Evidence+"/play-checks.txt",checks);
            if(failure!=null)Debug.LogException(failure);else Debug.Log((SmallBaseline?"SmallReadableBaselineCapture":Composition?"CompanyCompositionCapture":"CompanyPlaytestCapture")+" PASS: "+checks.Count+" actual Play Mode checks.");
            if(Application.isBatchMode)EditorApplication.Exit(failure==null?0:1);else EditorApplication.isPlaying=false;
        }
        private IEnumerator Press(params Key[] keys)
        {
            keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
        }
        private IEnumerator Wait(SimulationHost h,Func<bool> done,float limit=90)
        {
            Time.timeScale=8;float deadline=Time.realtimeSinceStartup+limit;
            while(!done()&&!h.RunEnded&&Time.realtimeSinceStartup<deadline){ObserveSmall(h);yield return null;}
            Time.timeScale=0;Check(done(),"FixedUpdate reaches expected boundary at "+h.SimulationTimeSeconds+" / "+h.Ending);
        }
        private IEnumerator Scene(string path)
        {
            Time.timeScale=0;
            if(SceneManager.GetActiveScene().path!=path){EditorSceneManager.LoadSceneInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;}
            var terminal=FindFirstObjectByType<Terminal>();var canvas=terminal.GetComponentInParent<Canvas>();
            evidenceCamera=new GameObject("Reactive evidence evidenceCamera",typeof(Camera)).GetComponent<Camera>();evidenceCamera.clearFlags=CameraClearFlags.SolidColor;
            evidenceCamera.backgroundColor=new Color(.025f,.065f,.08f);evidenceCamera.orthographic=true;evidenceCamera.transform.position=new Vector3(0,0,-100);
            viewport=new RenderTexture(1280,720,24);evidenceCamera.targetTexture=viewport;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=evidenceCamera;canvas.planeDistance=10;
            ssh=FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);yield return null;
        }
        private TMP_InputField Input()=> (TMP_InputField)new SerializedObject(FindFirstObjectByType<Terminal>()).FindProperty("commandInput").objectReferenceValue;
        private IEnumerator Policy(SimulationHost h,bool clear,string selectedPurpose="product-lookup")
        {
            var duelOverlay=FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
            if(duelOverlay!=null&&duelOverlay.IsOpen)
            {
                duelOverlay.DismissFromEscape(); // Ordinary player concession; retain real consequences/receipts.
                float deadline=Time.realtimeSinceStartup+5;
                while(duelOverlay.IsOpen&&Time.realtimeSinceStartup<deadline)yield return null;
                Check(!duelOverlay.IsOpen&&!h.RunEnded,"Duel handoff retains consequences before CACHE input");
            }
            Input().onSubmit.Invoke("ssh cache");yield return null;yield return Press();Check(ssh.IsOpen,"ordinary ssh cache command opens authored overlay");
            var catalog=h.CachePurposeChoices.ToList();
            int current=catalog.FindIndex(p=>p.id==h.CachePurposeId)+1;
            int target=clear?0:catalog.FindIndex(p=>p.id==selectedPurpose)+1;
            for(int step=0;step<(target-current+catalog.Count+1)%(catalog.Count+1);step++)yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);Check(h.CachePurposeId==(clear?"":selectedPurpose),"keyboard applies "+(clear?"clear":selectedPurpose)+"; actual="+h.CachePurposeId);
            yield return new WaitForSecondsRealtime(.18f); // Respect the existing 150ms Escape target-change protection.
            yield return Press(Key.Escape);Check(!ssh.IsOpen&&Input().interactable,"Escape restores terminal input");
        }
        private void Save(string name)
        {
            Canvas.ForceUpdateCanvases();var paths=FindFirstObjectByType<LogicalPathPresenter>();paths.RefreshLayouts();paths.RefreshSocketSizes();Canvas.ForceUpdateCanvases();evidenceCamera.Render();
            var old=RenderTexture.active;RenderTexture.active=viewport;var pic=new Texture2D(1280,720,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1280,720),0,0);pic.Apply();
            Directory.CreateDirectory(Evidence+"/Captures");File.WriteAllBytes(Evidence+"/Captures/"+name+".png",pic.EncodeToPNG());RenderTexture.active=old;Destroy(pic);
        }
        private static LogicalPathView View(LogicalConnectionState state)=>FindObjectsByType<LogicalPathView>(FindObjectsSortMode.None).Single(v=>ReferenceEquals(typeof(LogicalPathView).GetField("state",Private).GetValue(v),state));
        private void Receipt(SimulationHost h,string name)
        {
            h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds);h.Recorder.FlushAndExportForDiagnostics();
            File.WriteAllText(Evidence+"/"+name+".json",JsonUtility.ToJson(h.Recorder.CurrentLog,true));
        }
        private string observedPrefix;
        private float observeAt,contentionAt;
        private bool capturedContention,capturedRecovery;
        private readonly HashSet<string> capturedThreats=new();
        private void ObserveSmall(SimulationHost h)
        {
            if(!SmallBaseline||string.IsNullOrEmpty(observedPrefix)||h.RunEnded||h.SimulationTimeSeconds<observeAt)return;
            observeAt=h.SimulationTimeSeconds+.5f;
            bool contended=h.RuntimeConnections.Any(c=>c.IsDemanding&&c.AllocatedLoad+.001f<c.DesiredLoad);
            void Sample(string suffix){h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds);Save(observedPrefix+"-"+suffix);}
            if(contended&&!capturedContention){capturedContention=true;contentionAt=h.SimulationTimeSeconds;Sample("contention");}
            if(capturedContention&&!capturedRecovery&&!contended&&h.RuntimeConnections.Any(c=>c.IsDemanding)&&h.SimulationTimeSeconds>contentionAt+5)
            {capturedRecovery=true;Sample("recovery");}
            foreach(var c in h.RuntimeConnections.Where(c=>c.IsDemanding&&c.IsHostile))
            {
                var queued=h.Recorder.CurrentLog.events.FirstOrDefault(e=>e.type=="plan_queued"&&e.connectionId==c.ConnectionId);
                if(queued?.generation?.hasInfector!=true)continue;
                string signature=null;
                if(c.Behaviors.ActiveModifiers.Any(m=>m.SourceId=="WAVING"))signature="waving";
                else
                {
                    var normal=queued.generation.normalOperations;
                    float source=normal[Math.Min(c.CurrentOperationIndex,normal.Length-1)].desiredLoad;
                    if(c.Definition.LoadAt(c.CurrentOperationIndex)>source*2)signature="high-load";
                }
                if(signature!=null&&capturedThreats.Add(signature))Sample(signature);
            }
        }
        private IEnumerator CaptureComposition()
        {
            Directory.CreateDirectory(Evidence);
            string compositionScene=SmallBaseline?SmallReadableBaselineWitness.Scene:CompanyOperationsWitness.Scene;
            foreach(var circumstance in new[]{CompanyCircumstance.ProductLaunch,CompanyCircumstance.FinancialAudit,CompanyCircumstance.AccidentalVirality})
            {
                Time.timeScale=0;EditorSceneManager.LoadSceneInPlayMode(compositionScene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                yield return Scene(compositionScene);
                var h=FindFirstObjectByType<SimulationHost>();var t=h.GetComponent<ConnectionTrafficDirector>();var ops=h.GetComponent<CompanyOperationsDirector>();
                Check(h.enabled&&h.ShiftWorkTarget==(SmallBaseline?800:1250)&&h.BusinessFailureLimit==10&&h.IntegrityEnabled&&t.AutoGenerationEnabled&&t.HostileGenerationEnabled&&Math.Abs(t.LegitimateMeanArrivalSeconds-(SmallBaseline?23.225807f:20f))<.001&&t.HostileMeanIntervalSeconds==(SmallBaseline?45:25)&&t.LegitimateWorkloadMultiplier==1.5f,"ordinary authored objectives/Integrity/traffic retained: "+circumstance);
                t.RandomizeSeed=false;t.Seed=1701;CompanyShiftCompositionWitness.Set(ops,"mode",CompanyOperationsMode.ProceduralShift);
                // Historical two-event capture fixture; do not use this menu to regenerate the new long-form evidence.
                var authored=ops.Configuration.proceduralShift;authored.forceCircumstance=circumstance;authored.eventCount=2;
                CompanyShiftCompositionWitness.Set(ops,"proceduralShift",authored);h.ResetSimulation();
                var plan=ops.CurrentShiftPlan;string prefix=plan.CircumstanceId;observedPrefix=prefix;observeAt=0;capturedContention=capturedRecovery=false;capturedThreats.Clear();Check(plan.Events.Count==2&&h.Recorder.CurrentLog.run.companyShift.circumstanceId==prefix,"forced circumstance and frozen metadata: "+prefix);
                Check(!h.Recorder.CurrentLog.events.Any(e=>e.type=="company_instruction_executed"),"no immediate briefing: "+prefix);
                yield return Wait(h,()=>h.SimulationTimeSeconds>=5.1f||h.RunEnded);yield return new WaitForSecondsRealtime(.25f);Save(prefix+"-briefing");
                if(!h.RunEnded)Check(h.Recorder.CurrentLog.events.Single(e=>e.type=="company_instruction_executed").companyOperation.delivered,"existing Operations IM delivers circumstance briefing: "+prefix);
                yield return Wait(h,()=>h.SimulationTimeSeconds>=plan.Events[0].StartsAtSeconds+10||h.RunEnded);
                if(!h.RunEnded)
                {
                    var first=plan.Events[0];var ids=h.Recorder.CurrentLog.events.Where(e=>e.type=="company_request_generated"&&e.companyEventId==first.Id&&e.companyOperation.outcome=="queued").Select(e=>e.connectionId).ToArray();
                    if(ids.Length>0)Input().onSubmit.Invoke("inspect -v "+string.Join(" ",ids.Take(2)));yield return null;Save(prefix+"-first-event");
                    var choice=first.Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate&&h.CachePurposeChoices.Any(p=>p.id==i.purposeId)).Select(i=>i.purposeId).FirstOrDefault();
                    var duel=FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                    if(choice!=null&&(duel==null||!duel.IsOpen))
                    { yield return Policy(h,false,choice);yield return new WaitForSecondsRealtime(.25f);Save(prefix+"-configured"); }
                }
                yield return Wait(h,()=>h.SimulationTimeSeconds>=plan.Events[1].StartsAtSeconds+10||h.RunEnded);
                yield return null;Save(prefix+"-second-event");
                if(!h.RunEnded)
                {
                    var nextChoice=plan.Events[1].Instructions.Where(i=>i.kind==CompanyInstructionKind.SpawnLegitimate&&h.CachePurposeChoices.Any(p=>p.id==i.purposeId)).Select(i=>i.purposeId).FirstOrDefault();
                    var duel=FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                    if(nextChoice!=null&&nextChoice!=h.CachePurposeId&&(duel==null||!duel.IsOpen))
                    { yield return Policy(h,false,nextChoice);yield return new WaitForSecondsRealtime(.25f);Save(prefix+"-reconfigured"); }
                }
                // Existing shift endings take precedence; never raise the goal or keep the shift alive.
                yield return Wait(h,()=>h.SimulationTimeSeconds>=(SmallBaseline?360:240)||h.RunEnded,120);
                yield return new WaitForSecondsRealtime(.25f);Save(prefix+"-outcome");Receipt(h,prefix+"-gameplay");
                var log=h.Recorder.CurrentLog;
                Check(log.run.shiftWorkTarget==(SmallBaseline?800:1250)&&log.run.businessFailureLimit==10&&log.run.traffic.autoGenerationEnabled&&log.run.traffic.hostileGenerationEnabled,"recorded ordinary configuration remains truthful: "+prefix);
                Check(log.events.Any(e=>e.type=="hostile_opportunity")&&log.events.Any(e=>e.type=="business_demand_arrived"),"actual ambient and hostile opportunities: "+prefix);
                Debug.Log((SmallBaseline?"Small baseline outcome ":"Composed ordinary outcome ")+prefix+": "+h.SimulationTimeSeconds+"s / "+h.Ending+" / WORK="+h.CreditedWork+" / failures="+h.BusinessFailureUnits+" / event requests="+log.events.Count(e=>e.type=="company_request_generated"));
                if(SmallBaseline)Debug.Log("Small observed signals "+prefix+": contention="+capturedContention+" recovery="+capturedRecovery+" signatures="+string.Join(",",capturedThreats));
                observedPrefix=null;Destroy(evidenceCamera.gameObject);Destroy(viewport);
            }
        }
        private IEnumerator Capture()
        {
            Directory.CreateDirectory(Evidence);
            foreach(string path in CanonicalSceneAuthoring.Scenes)
            {
                yield return Scene(path);var h=FindFirstObjectByType<SimulationHost>();var t=h.GetComponent<ConnectionTrafficDirector>();
                t.RandomizeSeed=false;t.Seed=1701;t.AutoGenerationEnabled=t.HostileGenerationEnabled=false;
                OperationRoutingCacheWitness.Set(h,"shiftWorkTarget",100000f);OperationRoutingCacheWitness.Set(h,"businessFailureLimit",1000);OperationRoutingCacheWitness.Set(h,"integrityTuning",new IntegrityTuning{enabled=false});h.ResetSimulation();
                var a=OperationRoutingCacheWitness.Add(h,"r0",new[]{new OperationStage(OperationKind.Read,200,8,"Reactive READ")});
                var peer=OperationRoutingCacheWitness.Add(h,"p0",new[]{new OperationStage(OperationKind.Read,1000,8,"Uncached DB peer")},purpose:"sales-export");
                yield return Wait(h,()=>a.CompletedWork>10);Input().onSubmit.Invoke("inspect -v r0 p0");yield return null;Save(h.gameObject.scene.name+"-before");
                int view=View(a).GetInstanceID();var socket=View(a).TerminalMarker;float lost=a.CompletedWork,deadline=a.ServiceDeadlineSeconds,start=a.OperationStartedAtSeconds;
                yield return Policy(h,false);Check(a.IsRerouting&&a.CompletedWork==0&&a.CurrentTotalWork==50&&a.DesiredLoad==4&&peer.AllocatedLoad==8,"actual keyboard intervention discards "+lost+" WORK and relieves DB immediately");
                float now=h.SimulationTimeSeconds;yield return Wait(h,()=>h.SimulationTimeSeconds>now+.12f);yield return null;Save(h.gameObject.scene.name+"-rerouting");
                Check(a.IsRerouting&&a.CompletedWork==0&&View(a).GetInstanceID()==view&&View(a).TerminalMarker==socket,"visible REROUTING retains shared view/socket with no processing");
                yield return Wait(h,()=>a.IsActive&&a.CompletedWork>2);yield return new WaitForSecondsRealtime(.25f);Save(h.gameObject.scene.name+"-cached");
                Check(a.ServiceDeadlineSeconds==deadline&&a.OperationStartedAtSeconds==start,"actual resumption retains service and operation clocks");
                yield return Policy(h,true);Check(a.IsRerouting&&a.CompletedWork==0&&!a.IsCached&&a.CurrentTotalWork==200,"actual keyboard clear returns current READ to ordinary requirements");
                yield return null;Save(h.gameObject.scene.name+"-return");Receipt(h,h.gameObject.scene.name+"-mechanical");Destroy(evidenceCamera.gameObject);Destroy(viewport);
            }
            // Reload Advanced so ALL temporary fixture tuning is discarded before ordinary play.
            EditorSceneManager.LoadSceneInPlayMode(CompanyOperationsWitness.Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            yield return Scene(CompanyOperationsWitness.Scene);var host=FindFirstObjectByType<SimulationHost>();var traffic=host.GetComponent<ConnectionTrafficDirector>();var ops=host.GetComponent<CompanyOperationsDirector>();
            Check(host.enabled&&host.ShiftWorkTarget==1250&&host.BusinessFailureLimit==10&&host.IntegrityEnabled&&traffic.AutoGenerationEnabled&&traffic.HostileGenerationEnabled&&traffic.ImportantConnectionChance==.05f,"ordinary Advanced tuning restored, ambient/hostiles/Integrity/objectives enabled");
            traffic.RandomizeSeed=false;traffic.Seed=1701;CompanyOperationsWitness.Set(ops,"mode",CompanyOperationsMode.StandalonePromotion);host.ResetSimulation();
            Check(!host.Recorder.CurrentLog.events.Any(e=>e.type=="company_instruction_executed"),"ordinary opening not dispatched at reset");
            yield return Wait(host,()=>host.SimulationTimeSeconds>=5.1f);Check(host.Recorder.CurrentLog.events.Single(e=>e.type=="company_instruction_executed").companyOperation.delivered,"ordinary opening IM delivered after five simulation seconds");Save("Advanced-ordinary-opening");
            yield return Wait(host,()=>host.SimulationTimeSeconds>=60.1f);yield return null;Save("Advanced-ordinary-launch");
            LogicalConnectionState product=null;
            yield return Wait(host,()=>{product=host.Recorder.CurrentLog.events.Where(e=>e.type=="company_request_generated"&&e.companyOperation.purposeId=="product-lookup").Select(e=>host.FindConnection(e.connectionId)).FirstOrDefault(c=>c!=null&&c.IsActive&&c.CompletedWork>3);return product!=null;});
            Input().onSubmit.Invoke("inspect -v "+product.ConnectionId);yield return null;Save("Advanced-ordinary-before");float progress=product.CompletedWork;float service=product.ServiceDeadlineSeconds;
            yield return Policy(host,false);Check(product.IsRerouting&&product.CompletedWork==0&&product.ServiceDeadlineSeconds==service,"ordinary event READ intervention discards "+progress+" WORK without deadline reset");yield return null;Save("Advanced-ordinary-reactive");
            yield return Wait(host,()=>product.IsActive&&product.IsCached&&product.CompletedWork>1);yield return new WaitForSecondsRealtime(.25f);Save("Advanced-ordinary-resumed");
            Check(host.Recorder.CurrentLog.events.Any(e=>e.type=="business_demand_arrived")&&host.Recorder.CurrentLog.events.Any(e=>e.type=="hostile_opportunity"),"real shift includes ambient legitimate and hostile generation alongside event intervention");
            Time.timeScale=8;float end=Time.realtimeSinceStartup+180,nextReport=host.SimulationTimeSeconds;
            while(host.SimulationTimeSeconds<125&&!host.RunEnded&&Time.realtimeSinceStartup<end)
            {
                if(host.SimulationTimeSeconds>=nextReport)
                { Debug.Log("Company ordinary capture: sim="+host.SimulationTimeSeconds+" real="+Time.realtimeSinceStartup+" scale="+Time.timeScale+" host="+host.enabled+" DuelPause="+host.GetComponent<ConnectionsDuelDirector>().PausesSimulation);nextReport+=5; }
                yield return null;
            }
            Debug.Log("Company ordinary capture boundary: sim="+host.SimulationTimeSeconds+" real="+Time.realtimeSinceStartup+" deadline="+end+" scale="+Time.timeScale);
            Time.timeScale=0;
            Save("Advanced-ordinary-later");Receipt(host,"Advanced-ordinary-gameplay");
            Check(host.SimulationTimeSeconds>=125||host.RunEnded,"ordinary shift retains actual simulation/ending boundary: "+host.SimulationTimeSeconds+" / "+host.Ending+" / requests="+host.Recorder.CurrentLog.events.Count(e=>e.type=="company_request_generated"));
        }
    }
}
