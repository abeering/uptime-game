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

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad] public static class JobsAuthPlayWitness
    {
        private const string Pending="Uptime.JobsAuthPlay";
        static JobsAuthPlayWitness()=>EditorApplication.update+=Launch;
        public static void Run()
        {
            if(!Application.dataPath.Contains("/tmp/")) throw new Exception("Use a disposable project");
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsEndgame.unity"); InfrastructurePlayWitness.GameSize(1920);
            SessionState.SetBool(Pending,true); EditorApplication.isPlaying=true;
        }
        private static void Launch()
        { if(!SessionState.GetBool(Pending,false)||!Application.isPlaying)return; SessionState.SetBool(Pending,false); new GameObject("JOBS AUTH review").AddComponent<JobsAuthPlayRunner>(); }
    }
    public sealed class JobsAuthPlayRunner:MonoBehaviour
    {
        private readonly List<string> checks=new(); private Keyboard keyboard;
        private SimulationHost host; private Terminal terminal; private TMP_InputField input; private ConnectionsSshOverlay ssh; private ConnectionsMonitoringWindow monitor;
        private static T Field<T>(object owner,string name)=>(T)owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);
        private void Check(bool good,string text) { checks.Add((good?"PASS ":"FAIL ")+text); if(!good)throw new Exception(text); }
        private IEnumerator Press(params Key[] keys)
        { keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys)); yield return null;yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null; }
        private IEnumerator Type(string text)
        { foreach(char c in text){InputSystem.QueueTextEvent(keyboard,c);yield return null;} yield return null; }
        private void Submit(string text) { Check(input.interactable,"terminal owns / "+text); input.onSubmit.Invoke(text); }
        private IEnumerator Capture(string name,int width)
        {
            yield return new WaitForSecondsRealtime(.25f);
            Check(Screen.width==width&&Screen.height==width*9/16,name+" native Game View "+width);
            if(ssh.IsOpen)
            {
                var frame=(RectTransform)ssh.transform;
                foreach(var text in ssh.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate(); Check(!text.isTextOverflowing,name+" text fits / "+text.name);
                    var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
                    Check(corners.All(c=>frame.rect.Contains((Vector2)frame.InverseTransformPoint(c))),name+" text inside frame / "+text.name);
                }
                var bounds=new Vector3[4];frame.GetWorldCorners(bounds);
                Check(bounds.All(c=>{var p=RectTransformUtility.WorldToScreenPoint(null,c);return p.x>=0&&p.y>=0&&p.x<=Screen.width&&p.y<=Screen.height;}),name+" complete SSH frame in viewport");
            }
            string dir=JobsAuthWitness.Evidence+"/Captures";Directory.CreateDirectory(dir);
            string file=dir+"/"+name+"-"+width+"x"+width*9/16+".png";ScreenCapture.CaptureScreenshot(file);yield return new WaitForSecondsRealtime(.25f);
            Check(File.Exists(file),name+" native capture written");
        }
        private IEnumerator Start()
        {
            Application.runInBackground=true; Application.targetFrameRate=60;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();yield return null;
            var stack=new Stack<IEnumerator>();stack.Push(Exercise());Exception failure=null;
            while(stack.Count>0)
            {
                object next=null;bool more;
                try { more=stack.Peek().MoveNext();if(more)next=stack.Peek().Current; } catch(Exception e){failure=e;break;}
                if(!more){stack.Pop();continue;}if(next is IEnumerator nested){stack.Push(nested);continue;}yield return next;
            }
            if(failure!=null){checks.Add(failure.ToString());Debug.LogException(failure);}
            Directory.CreateDirectory(JobsAuthWitness.Evidence);File.WriteAllLines(JobsAuthWitness.Evidence+"/game-view-checks.txt",checks);
            InputSystem.RemoveDevice(keyboard);EditorApplication.Exit(failure==null?0:1);
        }
        private IEnumerator Exercise()
        {
            host=FindFirstObjectByType<SimulationHost>();terminal=FindFirstObjectByType<Terminal>();input=Field<TMP_InputField>(terminal,"commandInput");
            ssh=FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);monitor=FindFirstObjectByType<ConnectionsMonitoringWindow>();
            InfrastructureWitness.Set(host,"shiftEnabled",false);InfrastructureWitness.Set(host,"connectionTravelSecondsPerLink",.05f);
            var tune=new SerializedObject(host);tune.FindProperty("integrityTuning.enabled").boolValue=false;tune.ApplyModifiedPropertiesWithoutUndo();
            foreach(int width in new[]{1920,1280})
            {
                InfrastructurePlayWitness.GameSize(width);host.SetRunMode(ConnectionRunMode.Generated);host.ResetSimulation();
                host.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled=false; InfrastructureWitness.Set(host.GetComponent<CompanyOperationsDirector>(),"mode",CompanyOperationsMode.Disabled);
                host.DatabaseTuning.readWearPerWork=host.DatabaseTuning.writeWearPerWork=host.DatabaseTuning.executeWearPerWork=0;
                for(int i=0;i<7;i++) JobsAuthWitness.Task(host,1000);
                var named=JobsAuthWitness.AccountConnection(host,"svc_inventory");JobsAuthWitness.AccountConnection(host,"svc_inventory",true);
                yield return new WaitForSecondsRealtime(.4f);
                if(monitor.InfrastructureSelected){yield return Press(Key.Tab);yield return new WaitForSecondsRealtime(.35f);}
                yield return Capture("network-controlled-tasks",width);
                yield return Press(Key.Tab);yield return new WaitForSecondsRealtime(.35f);
                Check(host.Jobs[0].Queue.Count==7,"seven tasks with independent queue and two active slots");
                yield return Capture("infrastructure",width);
                Submit("inspect "+named.ConnectionId);yield return Press();yield return Capture("inspect-user",width);
                Check(terminal.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="USER svc_inventory"),"usable AUTH binds USER in INSPECT");
                Submit("ssh JOBS");yield return Press();Check(ssh.OwnsInput&&ssh.PanelIndex==0,"JOBS CONTROL owns input");
                yield return Press(Key.Enter);Check(host.Jobs[0].Paused,"Enter pauses JOBS");yield return Capture("jobs-control-paused",width);
                yield return Press(Key.Tab);Check(ssh.PanelIndex==1&&monitor.InfrastructureSelected,"Tab owns JOBS QUEUE, retains monitoring view");
                yield return Press(Key.DownArrow);yield return Press(Key.DownArrow);var selected=host.Jobs[0].Queue[2];
                yield return Press(Key.LeftArrow);Check(host.Jobs[0].Queue[1]==selected,"Left reorders by task identity");
                yield return Press(Key.RightArrow);Check(host.Jobs[0].Queue[2]==selected,"Right returns same task identity");
                for(int i=0;i<4;i++)yield return Press(Key.DownArrow);
                yield return Capture("jobs-queue-scrolled",width);
                var clean=FindFirstObjectByType<ConnectionsCleanOverlay>(FindObjectsInactive.Include);
                Check(host.StartClean("DB","clean DB",out var session)==CleanStartResult.Started,"CLEAN can interrupt JOBS queue");clean.Open(session,host,terminal);yield return null;
                yield return Press(Key.Tab);Check(!ssh.OwnsInput&&ssh.PanelIndex==1&&monitor.InfrastructureSelected,"CLEAN suppresses background JOBS and monitoring Tab");
                yield return Press(Key.Escape);yield return Press();Check(ssh.OwnsInput&&!input.interactable&&ssh.PanelIndex==1,"CLEAN Escape restores JOBS queue ownership");
                int before=host.Jobs[0].Queue.Count;yield return Press(Key.X);Check(host.Jobs[0].Queue.Count==before-1,"X cancels a never-dispatched queue item");
                yield return Press(Key.LeftShift,Key.Tab);yield return Press(Key.Enter);Check(!host.Jobs[0].Paused,"PLAY resumes current top two");
                yield return Press(Key.Escape);Check(!ssh.IsOpen&&input.interactable,"Escape restores terminal after JOBS");
                Submit("ssh AUTH");yield return Press();yield return Type(named.KnownIdentity);
                Check(Field<TMP_Text[]>(ssh,"authUsers").Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("svc_inventory")),"visible-ID search locates account owner");
                yield return Press(Key.RightArrow);yield return Capture("auth-linked-sections",width);
                var duel=host.GetComponent<ConnectionsDuelDirector>();Check(duel.TrySchedule("AUTH",DuelVariant.CommandRace,0,"jobs-auth-test",out _),"INTRUSION interrupts AUTH");
                yield return Press(Key.Tab);Check(!ssh.OwnsInput&&ssh.PanelIndex==0&&monitor.InfrastructureSelected,"INTRUSION suppresses AUTH and monitoring Tab");
                typeof(ConnectionsDuelDirector).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(duel,null);
                yield return Press();Check(ssh.OwnsInput&&!input.interactable,"INTRUSION restores AUTH ownership");
                yield return Press(Key.X);Check(named.Resolution==ConnectionResolution.Killed,"AUTH X uses ordinary visible-ID kill");
                int failures=host.LegitimateFailureCount;yield return Press(Key.X);Check(host.LegitimateFailureCount==failures,"removed connection never silently transfers destructive selection");
                yield return Press(Key.LeftArrow);for(int i=0;i<named.KnownIdentity.Length;i++)yield return Press(Key.Backspace);
                for(int i=0;i<5;i++)yield return Press(Key.UpArrow);
                yield return Press(Key.DownArrow);yield return Press(Key.DownArrow);yield return Press(Key.Enter);
                Check(!host.Account("svc_inventory").Enabled,"Enter toggles named account policy");yield return Capture("auth-account-disabled",width);
                yield return Press(Key.Tab);Check(ssh.PanelIndex==0&&monitor.InfrastructureSelected,"AUTH remains one panel and owns Tab");
                yield return Press(Key.Escape);Submit("disrupt AUTH 3");yield return Press();
                var admitted=JobsAuthWitness.AccountConnection(host,"svc_inventory");yield return new WaitForSecondsRealtime(.15f);
                Check(admitted.IsLive&&!host.AuthUsable&&!admitted.UserVisible,"DISRUPTED is fail-open without USER disclosure");
                Submit("ssh AUTH");yield return Press();yield return Capture("auth-disrupted",width);
                yield return new WaitForSecondsRealtime(3.2f);Check(host.AuthUsable&&admitted.Resolution==ConnectionResolution.Killed,"expiry restores stored enforcement");
                yield return Capture("auth-restored-policy",width);yield return Press(Key.Escape);
                host.ShowUserInInspect=false;Submit("inspect "+admitted.ConnectionId);yield return Press();Check(!admitted.UserVisible,"AUTH-only comparison option hides INSPECT identity");host.ShowUserInInspect=true;
                if(monitor.InfrastructureSelected){yield return Press(Key.Tab);yield return new WaitForSecondsRealtime(.35f);}
            }
        }
    }
}
