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
    [InitializeOnLoad]
    public static class InfrastructureProgressionWitness
    {
        private const string Pending = "Uptime.InfrastructureProgression";
        static InfrastructureProgressionWitness() => EditorApplication.update += Launch;
        public static void RunJobsAuth() { SessionState.SetBool("Uptime.JobsAuthProgression", true); Run(); }
        public static void RunCorruptor() { SessionState.SetBool("Uptime.CorruptorProgression", true); Run(); }
        public static void Run()
        {
            if (!Application.dataPath.Contains("/tmp/")) throw new Exception("Use a disposable project");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var run = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RunDirector>());
            run.FindProperty("runEnabled").boolValue = true; run.FindProperty("topologyProgressionEnabled").boolValue = true;
            run.FindProperty("configuration.randomizeRunSeed").boolValue = false; run.FindProperty("configuration.fixedRunSeed").intValue = 1701; run.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            InfrastructurePlayWitness.GameSize(1920); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            var runner = new GameObject("Infrastructure progression audit").AddComponent<InfrastructureProgressionRunner>();
            runner.JobsAuthMode = SessionState.GetBool("Uptime.JobsAuthProgression", false); SessionState.SetBool("Uptime.JobsAuthProgression", false);
            runner.CorruptorMode = SessionState.GetBool("Uptime.CorruptorProgression", false); SessionState.SetBool("Uptime.CorruptorProgression", false);
        }
    }
    public sealed class InfrastructureProgressionRunner : MonoBehaviour
    {
        public bool CorruptorMode, JobsAuthMode;
        private string Evidence => JobsAuthMode ? JobsAuthWitness.Evidence : CorruptorMode ? CorruptorWitness.Evidence : InfrastructureWitness.Evidence;
        private readonly List<string> checks = new();
        private Keyboard keyboard;
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly MethodInfo Finish = typeof(SimulationHost).GetMethod("FinishRun", Private);
        private static RunDirector Current => UnityEngine.Object.FindFirstObjectByType<RunDirector>();
        private void Check(bool okay, string detail) { checks.Add((okay ? "PASS " : "FAIL ") + detail); if (!okay) throw new Exception(detail); }
        private IEnumerator WaitFor(Func<bool> condition, string detail)
        {
            double until = Time.realtimeSinceStartupAsDouble + 60;
            while (!condition() && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Check(condition(), detail); yield return null;
        }
        private IEnumerator Press(params Key[] keys)
        {
            keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }
        private void Submit(string command)
        {
            var terminal = FindFirstObjectByType<Terminal>();
            var input = (TMP_InputField)typeof(Terminal).GetField("commandInput", Private).GetValue(terminal);
            Check(input.interactable, "progression command owner available / " + command); input.onSubmit.Invoke(command);
        }
        private IEnumerator Capture(int depth, string state)
        {
            foreach (int width in new[] { 1920, 1280 })
            {
                InfrastructurePlayWitness.GameSize(width); yield return new WaitForSecondsRealtime(.25f);
                Check(Screen.width == width && Screen.height == width * 9 / 16, state + " normal Game View resolution " + width);
                var views = FindFirstObjectByType<ConnectionsMonitoringWindow>().Instruments;
                var bounds = new List<Rect>(); var canvas = FindFirstObjectByType<Terminal>().GetComponentInParent<Canvas>();
                var windowCorners = new Vector3[4]; ((RectTransform)FindFirstObjectByType<ConnectionsMonitoringWindow>().transform).GetWorldCorners(windowCorners);
                Vector2 windowMin = RectTransformUtility.WorldToScreenPoint(null, windowCorners[0]);
                Vector2 windowMax = RectTransformUtility.WorldToScreenPoint(null, windowCorners[2]);
                float headerBottom = windowMax.y - 42 * canvas.scaleFactor;
                foreach (var view in views)
                {
                    var corners = new Vector3[4]; ((RectTransform)view.transform).GetWorldCorners(corners);
                    var a = RectTransformUtility.WorldToScreenPoint(null, corners[0]); var b = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                    var rect = Rect.MinMaxRect(a.x, a.y, b.x, b.y); bounds.Add(rect);
                    Check(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= Screen.width && rect.yMax <= Screen.height, state + " instrument in viewport / " + view.Node.NodeId + " / " + rect);
                    Check(rect.yMax <= headerBottom + .5f && rect.yMin >= windowMin.y + 8 * canvas.scaleFactor - .5f &&
                        rect.xMin >= windowMin.x && rect.xMax <= windowMax.x, state + " instrument clears monitoring header and frame / " + view.Node.NodeId);
                    foreach (var text in view.GetComponentsInChildren<TMP_Text>()) Check(!text.isTextOverflowing, state + " readable instrument " + view.Node.NodeId + "/" + text.name);
                }
                Check(bounds.SelectMany((r, i) => bounds.Skip(i + 1).Select(other => !r.Overlaps(other))).All(x => x), state + " expanded instruments do not overlap");
                string dir = Evidence + (CorruptorMode || JobsAuthMode ? "/ProgressionCaptures" : "/Captures"); Directory.CreateDirectory(dir);
                ScreenCapture.CaptureScreenshot(dir + "/progression-" + depth + "-" + width + "x" + width * 9 / 16 + ".png"); yield return new WaitForSecondsRealtime(.3f);
            }
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true; Application.targetFrameRate = 60; Time.timeScale = 1;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
            Exception failure = null; var routine = Exercise();
            var stack = new Stack<IEnumerator>(); stack.Push(routine);
            while (stack.Count > 0)
            {
                object next = null; bool more;
                try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; }
                catch (Exception e) { failure = e; break; }
                if (!more) { stack.Pop(); continue; }
                if (next is IEnumerator nested) { stack.Push(nested); continue; }
                yield return next;
            }
            if (failure != null) { checks.Add(failure.ToString()); Debug.LogException(failure); }
            Directory.CreateDirectory(Evidence); File.WriteAllLines(Evidence + "/progression-checks.txt", checks);
            InputSystem.RemoveDevice(keyboard); EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Exercise()
        {
            yield return WaitFor(() => Current?.IsActiveShift == true, "root active shift");
            int[] offers = { 1, 1, 3, 1, 1, 1 }; bool duplicateSeen = false;
            for (int depth = 3; depth <= 9; depth++)
            {
                var run = Current; var host = run.GetComponent<SimulationHost>(); var harness = run.GetComponent<TopologySnapshotHarness>();
                string state = harness.Snapshot.StateId;
                yield return WaitFor(() => FindFirstObjectByType<ConnectionsMonitoringWindow>()?.Instruments.Count == host.Nodes.Length, state + " monitoring rebound to current nodes");
                Check(harness.Snapshot.Depth == depth && host.Nodes.Count(n => !n.View.NodeId.StartsWith("EXT")) == depth, "actual topology depth " + depth);
                Check(host.Databases.Count == host.Nodes.Count(n => DatabaseSchema.IsDatabase(n.View)) && host.Databases.All(d => d.Vacuum == null && d.Tables.All(t => t.Efficiency == 1)), state + " fresh DB instances healthy with no carried maintenance");
                Check(Math.Abs(run.CurrentSettings.creditTarget - 800 * Math.Pow(1.25, depth - 3)) < .1, state + " accepted CREDIT growth unchanged");
                var monitor = FindFirstObjectByType<ConnectionsMonitoringWindow>();
                var anchors = host.Nodes.ToDictionary(n => n.View, n => n.View.transform.position);
                yield return Press(Key.Tab); yield return new WaitForSecondsRealtime(.35f);
                Check(monitor.InfrastructureSelected && host.Nodes.All(n => n.View.transform.position == anchors[n.View]), state + " keyboard monitoring transformation preserves anchors");
                var db = host.Databases[0]; InfrastructureWitness.Efficiency(db.Tables[0], 0);
                Check(host.TryStartVacuum(db.Resources.View, db.Tables[0].Id, out _), state + " maintenance available after topology binding");
                if (host.Databases.Count > 1)
                { duplicateSeen = true; Check(host.Databases.Skip(1).All(d => d.Tables.All(t => t.Efficiency == 1) && d.Vacuum == null), state + " duplicate DB damage and maintenance independent"); }
                if (CorruptorMode)
                {
                    Check(host.Infections.Count == 0, state + " no carried infection after consecutive shift");
                    CorruptorWitness.Carrier(host, "pc1", "inventory", target: db.Resources.View.NodeId);
                    yield return WaitFor(() => host.CorruptorFor(db.Resources.View) != null, state + " real carrier completes ordinary traversal and delivery");
                    Check(host.CorruptorFor(db.Resources.View)?.TableId == "inventory" &&
                        !host.TryStartVacuum(db.Resources.View, "inventory", out _), state + " actual DB/table infection and maintenance obstruction bound");
                    Check(host.Databases.Skip(1).All(d => host.CorruptorFor(d.Resources.View) == null), state + " duplicate DB infection independent");
                }
                if (JobsAuthMode)
                {
                    Check(host.Accounts.All(a => a.Enabled) && host.Jobs.All(j => j.Queue.Count == 0), state + " fresh shift resets accounts and task queues without carried obligations");
                    Check(host.AuthUsable, state + " current AUTH capability bound");
                    if (host.Jobs.Count > 0)
                    {
                        var task = JobsAuthWitness.Task(host, 300);
                        Check(task != null, state + " new topology admits ordinary JOBS execution");
                        yield return WaitFor(() => task.Execution?.HasEstablished == true, state + " internal task completes ordinary traversal");
                        float done = task.Execution.CompletedWork; string identity = task.Execution.ConnectionId;
                        host.SetJobsPaused(task.Owner.Node, true); yield return new WaitForSecondsRealtime(.15f);
                        Check(task.Execution.IsSuspended && task.Execution.CompletedWork == done && task.Execution.AllocatedLoad == 0, state + " paused execution preserves WORK and releases LOAD");
                        host.SetJobsPaused(task.Owner.Node, false);
                        Check(task.Execution.ConnectionId == identity && task.Execution.IsConnecting, state + " resumption retains identity and reconnects");
                    }
                    Check(host.ToggleAccount("svc_reporting", out _) && !host.Account("svc_reporting").Enabled, state + " account policy changed for next-shift reset witness");
                }
                Submit("ssh " + db.Resources.View.NodeId); yield return Press();
                var ssh = FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);
                Check(ssh.IsOpen && ssh.OwnsInput, state + " bound DB SSH owns input");
                yield return Press(Key.Tab); Check(ssh.PanelIndex == 1 && monitor.InfrastructureSelected, state + " local ACTIVITY Tab");
                yield return new WaitForSecondsRealtime(.18f); yield return Press(Key.Escape); yield return null;
                if (depth == 3 || depth == 5 || depth == 9 || host.Databases.Count > 1 && depth == 6) yield return Capture(depth, state);
                if (depth == 9) break;
                string expected = harness.Tree.Offers(state)[offers[depth - 3] - 1].Id;
                string recording = host.Recorder.OutputPath; Finish.Invoke(host, new object[] { RunEnding.ShiftComplete });
                yield return WaitFor(() => Current != run && Current?.Mode == EmploymentMode.Preparation, "next Preparation after depth " + depth);
                run = Current; Check(run.GetComponent<SimulationHost>().SimulationTimeSeconds == 0 && !run.GetComponent<ConnectionsRunRecorder>().IsRecording, "Preparation remains frozen and unrecorded");
                var log = JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(recording));
                Check(log.run.topologyStateId == state && log.snapshots.Any(s => s.databases?.Length > 0), "shift recording preserves topology and DB observations");
                Submit("offer " + offers[depth - 3]);
                yield return WaitFor(() => Current?.GetComponent<TopologySnapshotHarness>()?.Snapshot?.StateId == expected, "offer preview " + expected);
                Check(Current.Mode == EmploymentMode.Preparation && Current.State.topologyStateId == state, "preview remains uncommitted");
                Submit("confirm"); yield return WaitFor(() => Current?.IsActiveShift == true && Current.State.topologyStateId == expected, "confirmed shift " + expected);
            }
            Check(duplicateSeen, "progression path exercised duplicate DB instances");
        }
    }
}
