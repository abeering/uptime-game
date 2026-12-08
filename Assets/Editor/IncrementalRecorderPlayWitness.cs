using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad] public static class IncrementalRecorderPlayWitness
    {
        private const string Pending="Uptime.IncrementalRecorderPlay";
        static IncrementalRecorderPlayWitness()
        {EditorApplication.update+=Launch;EditorApplication.playModeStateChanged+=Exited;}
        public static void Run()
        {EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        private static void Launch()
        {
            if(!SessionState.GetBool(Pending,false)||!Application.isPlaying)return;
            SessionState.SetBool(Pending,false);new GameObject("Incremental recorder Play witness").AddComponent<IncrementalRecorderPlayRunner>();
        }
        private static void Exited(PlayModeStateChange state)
        {
            string path=SessionState.GetString(Pending+".path","");
            if(state!=PlayModeStateChange.EnteredEditMode||string.IsNullOrEmpty(path))return;
            SessionState.EraseString(Pending+".path");
            try
            {
                var log=JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(path));
                if(string.IsNullOrEmpty(log.run.endedUtc)||!log.events.Any(e=>e.type=="player_action"&&e.command=="pending exit"))throw new Exception("Play exit did not drain/finalize pending records");
                File.AppendAllText(IncrementalRecorderWitness.Evidence+"/play-checks.txt","PASS actual Play Mode exit with pending writes produces JSON and end timestamp\n");
                Debug.Log("IncrementalRecorderPlayWitness PASS");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void StopAndCheck(string path)
        {SessionState.SetString(Pending+".path",path);EditorApplication.isPlaying=false;}
    }
    public sealed class IncrementalRecorderPlayRunner:MonoBehaviour
    {
        private readonly List<string> checks=new();
        private void Check(bool ok,string message){checks.Add((ok?"PASS ":"FAIL ")+message);if(!ok)throw new Exception(message);}
        private IEnumerator Start()
        {
            Application.runInBackground=true;Time.timeScale=1;yield return null;
            var run=Run();Exception failure=null;
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){failure=e;break;}if(!more)break;yield return run.Current;}
            Directory.CreateDirectory(IncrementalRecorderWitness.Evidence);File.WriteAllLines(IncrementalRecorderWitness.Evidence+"/play-checks.txt",checks);
            if(failure!=null){Debug.LogException(failure);EditorApplication.Exit(1);}
        }
        private IEnumerator Run()
        {
            var h=FindFirstObjectByType<SimulationHost>();var r=h.Recorder;var t=h.GetComponent<ConnectionTrafficDirector>();
            t.RandomizeSeed=false;t.Seed=1701;h.ResetSimulation();
            float start=h.SimulationTimeSeconds;while(h.SimulationTimeSeconds<start+.5f)yield return null;
            Check(h.SimulationTimeSeconds>start&&r.IsRecording,"automatic recording observes actual host FixedUpdate");
            Time.timeScale=0;
            var terminal=FindFirstObjectByType<Terminal>();var input=(TMP_InputField)new SerializedObject(terminal).FindProperty("commandInput").objectReferenceValue;
            input.onSubmit.Invoke("mark exact Play Mode marker λ  ");input.onSubmit.Invoke("log save");input.onSubmit.Invoke("log dir");
            Check(r.FlushAndExportForDiagnostics(),"terminal mark/save request reaches durable journal and diagnostic JSON");
            var log=r.CurrentLog;var marker=log.events.Single(e=>e.type=="marker");
            Check(marker.note=="exact Play Mode marker λ  "&&log.snapshots[marker.snapshotIndex].timeSeconds==marker.timeSeconds,"terminal preserves exact note and snapshot reference");
            var submitted=log.events.Where(e=>e.type=="command_submitted").ToArray();
            Check(submitted.Length==3&&submitted[0].command=="mark exact Play Mode marker λ  "&&
                submitted[0].commandVerb=="mark"&&submitted[0].sequence<marker.sequence&&
                submitted[1].command=="log save"&&submitted[1].sequence>marker.sequence&&
                submitted[2].command=="log dir", "mark/save/dir submissions precede their actions in the live journal");
            float paused=h.SimulationTimeSeconds;string journal=r.JournalPath;long size=new FileInfo(journal).Length;
            r.RecordPlayerAction("paused flush",null,true);
            double due=Time.realtimeSinceStartupAsDouble+2.2;while(Time.realtimeSinceStartupAsDouble<due)yield return null;
            Check(h.SimulationTimeSeconds==paused&&new FileInfo(journal).Length>size,"real-time worker flush continues while simulation paused");
            string prior=r.OutputPath;input.onSubmit.Invoke("restart");yield return null;
            var priorLog=JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(prior));
            Check(r.OutputPath!=prior&&File.Exists(prior)&&!string.IsNullOrEmpty(priorLog.run.endedUtc)&&
                priorLog.events.Last(e=>e.type=="command_submitted").command=="restart",
                "terminal restart submission is exported in the previous run before distinct new run");
            Time.timeScale=1;while(h.SimulationTimeSeconds<.1f)yield return null;Time.timeScale=0;
            var existing=h.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(h.SimulationTimeSeconds,"observe-live",
                new[]{h.FindNodeResources("EXT1").View,h.FindNodeResources("API").View,h.FindNodeResources("DB").View},"test","Existing definition",
                new[]{new OperationStage(OperationKind.Read,1000,1,"Observe existing operation")})));
            float observedTime=h.SimulationTimeSeconds;
            r.RecordingEnabled=false;Check(!r.IsRecording&&r.WritesFinished,"disable finalizes pending writes");
            r.RecordingEnabled=true;Check(r.IsRecording,"enable automatically starts distinct recording");
            var resumed=r.CurrentLog;
            Check(resumed.run.recordingStartedAtSeconds==observedTime&&resumed.events.Single(e=>e.type=="connection_observed"&&e.connectionId=="observe-live").definition.operations[0].totalWork==1000&&
                resumed.snapshots.Count==1&&ReferenceEquals(h.FindConnection("observe-live"),existing)&&h.SimulationTimeSeconds==observedTime,"mid-run enable captures full existing definition/snapshot without resetting state or fabricating a spawn");
            r.enabled=false;Check(!r.IsRecording&&r.WritesFinished,"component disable finalizes");r.enabled=true;yield return null;Check(r.IsRecording,"component re-enable resumes with new recording");
            var serialized=new SerializedObject(r);serialized.FindProperty("recordingEnabled").boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();yield return null;
            Check(!r.IsRecording&&r.WritesFinished,"Inspector recording disable transition finalized");
            serialized.Update();serialized.FindProperty("recordingEnabled").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();yield return null;
            Check(r.IsRecording,"Inspector recording enable transition starts automatically");
            for(int i=0;i<100;i++)r.RecordPlayerAction("pending exit",null,true);
            Check(r.PendingBytes<=ConnectionsRunJournal.DefaultCapacityBytes,"pending exit queue bounded");
            IncrementalRecorderPlayWitness.StopAndCheck(r.OutputPath);
        }
    }
}
