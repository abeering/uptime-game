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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class InfrastructurePlayWitness
    {
        private const string Pending = "Uptime.InfrastructurePlay";
        static InfrastructurePlayWitness() => EditorApplication.update += Launch;
        public static void GameSize(int width)
        {
            var assembly = typeof(EditorWindow).Assembly;
            var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
            view.position = new Rect(20, 40, Math.Min(width, 1600), Math.Min(width * 9 / 16 + 40, 950));
            var sizes = assembly.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null);
            var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
            int index = (int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group, null) + (int)group.GetType().GetMethod("GetCustomCount").Invoke(group, null);
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)width, width * 9 / 16, "Infrastructure " + width });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, index);
            view.Focus();
        }
        public static void Run()
        {
            if (!Application.dataPath.Contains("/tmp/") && !Application.dataPath.Contains("/private/tmp/")) throw new Exception("Use a disposable project");
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            GameSize(1920); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false); new GameObject("Infrastructure Game View witness").AddComponent<InfrastructurePlayRunner>();
        }
    }
    public sealed class InfrastructurePlayRunner : MonoBehaviour
    {
        private readonly List<string> checks = new();
        private SimulationHost host;
        private Terminal terminal;
        private TMP_InputField input;
        private ConnectionsMonitoringWindow monitor;
        private ConnectionsSshOverlay ssh;
        private Keyboard keyboard;
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private void Check(bool okay, string detail)
        { checks.Add((okay ? "PASS " : "FAIL ") + detail); if (!okay) throw new Exception(detail); }
        private static T Field<T>(object o, string field) => (T)o.GetType().GetField(field, Private).GetValue(o);
        private static void Invoke(object o, string method) => o.GetType().GetMethod(method, Private).Invoke(o, null);
        private IEnumerator Press(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); keyboard.MakeCurrent();
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
        }
        private IEnumerator Type(string text)
        { foreach (char c in text) { InputSystem.QueueTextEvent(keyboard, c); yield return null; } yield return null; }
        private void Submit(string command)
        { input.SetTextWithoutNotify(command); input.onSubmit.Invoke(command); }
        private IEnumerator Capture(string name, int width)
        {
            yield return null; yield return null;
            Check(Screen.width == width && Screen.height == width * 9 / 16, name + " actual Game View " + Screen.width + "x" + Screen.height);
            Check(terminal.GetComponentInParent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay, name + " uses normal authored canvas and Game View");
            if (ssh.IsOpen)
            {
                var frame = (RectTransform)ssh.transform;
                void Contained(RectTransform part)
                {
                    var corners = new Vector3[4]; part.GetWorldCorners(corners);
                    Check(corners.All(c => {
                        Vector2 p = frame.InverseTransformPoint(c); Rect bounds = frame.rect;
                        return p.x >= bounds.xMin - .1f && p.x <= bounds.xMax + .1f &&
                            p.y >= bounds.yMin - .1f && p.y <= bounds.yMax + .1f;
                    }), name + " contained in SSH frame: " + part.name);
                }
                foreach (var text in ssh.GetComponentsInChildren<TMP_Text>()) Contained(text.rectTransform);
                foreach (var button in ssh.GetComponentsInChildren<UnityEngine.UI.Button>()) Contained((RectTransform)button.transform);
                var screenCorners = new Vector3[4]; frame.GetWorldCorners(screenCorners);
                Check(screenCorners.All(c => { Vector2 p = RectTransformUtility.WorldToScreenPoint(null, c);
                    return p.x >= -.1f && p.x <= Screen.width + .1f && p.y >= -.1f && p.y <= Screen.height + .1f;
                }), name + " complete SSH frame inside Game View");
            }
            string dir = InfrastructureWitness.Evidence + "/Followup/Captures"; Directory.CreateDirectory(dir);
            string path = dir + "/" + name + "-" + width + "x" + width * 9 / 16 + ".png";
            ScreenCapture.CaptureScreenshot(path); yield return new WaitForSecondsRealtime(.3f);
            Check(File.Exists(path), name + " rendered screenshot written");
            foreach (var label in (ssh.IsOpen ? ssh.GetComponentsInChildren<TMP_Text>() : monitor.InfrastructureSelected ? monitor.GetComponentsInChildren<InfrastructureInstrument>().SelectMany(i => i.GetComponentsInChildren<TMP_Text>()).ToArray() : Array.Empty<TMP_Text>()))
                Check(!label.isTextOverflowing, name + " text fits: " + label.name + " / " + label.text.Replace('\n', '|'));
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true; Application.targetFrameRate = 60; Time.timeScale = 1;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
            yield return null;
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
            Directory.CreateDirectory(InfrastructureWitness.Evidence); File.WriteAllLines(InfrastructureWitness.Evidence + "/Followup/game-view-checks.txt", checks);
            InputSystem.RemoveDevice(keyboard); EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private void Bind()
        {
            host = FindFirstObjectByType<SimulationHost>(); terminal = FindFirstObjectByType<Terminal>(); input = Field<TMP_InputField>(terminal, "commandInput");
            monitor = FindFirstObjectByType<ConnectionsMonitoringWindow>(); ssh = FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);
            InfrastructureWitness.Set(host, "shiftEnabled", true); InfrastructureWitness.Set(host, "serviceTimeoutsEnabled", false);
            var h = new SerializedObject(host); h.FindProperty("integrityTuning.enabled").boolValue = false; h.ApplyModifiedPropertiesWithoutUndo();
            host.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled = false;
            InfrastructureWitness.Set(host.GetComponent<CompanyOperationsDirector>(), "mode", CompanyOperationsMode.Disabled);
            host.SetRunMode(ConnectionRunMode.Generated); host.DatabaseTuning.vacuumWork = 6;
            InfrastructureWitness.Add(host, "observe1", load: 1, work: 1000);
            InfrastructureWitness.Add(host, "observe2", purpose: "sales-export", load: 1, work: 1000);
        }
        private IEnumerator Exercise()
        {
            foreach (int width in new[] { 1920, 1280 })
            {
                InfrastructurePlayWitness.GameSize(width); Bind(); yield return new WaitForSecondsRealtime(.35f);
                Check(!monitor.InfrastructureSelected && input.isFocused, "initial NETWORK and terminal focus");
                input.SetTextWithoutNotify("inspect draft"); string draft = input.text;
                float time = host.SimulationTimeSeconds; var positions = host.Nodes.ToDictionary(n => n.View, n => n.View.transform.position);
                yield return Capture("small-network", width);
                yield return Press(Key.Tab); yield return new WaitForSecondsRealtime(.35f);
                Check(monitor.InfrastructureSelected && input.text == draft && input.isFocused && host.SimulationTimeSeconds > time, "Tab reveals infrastructure, preserves draft/focus and live clock");
                Check(host.Nodes.All(n => n.View.transform.position == positions[n.View]), "view transformation preserves node geometry");
                yield return Capture("small-infrastructure", width);
                terminal.enabled = false; yield return Press(Key.Tab); Check(monitor.InfrastructureSelected, "no input context cannot switch monitoring view"); terminal.enabled = true;
                Submit("ssh api"); yield return Press();
                Check(ssh.IsOpen && ssh.OwnsInput && !input.interactable && ssh.VisibleCount == 5, "SSH owns input with bounded five-row list");
                yield return Type("product look"); Check(ssh.MatchCount == 1, "partial separator-insensitive typed filter");
                yield return Press(Key.Enter); Check(host.ApiFavoredPurposeId == "product-lookup", "Enter commits highlighted canonical PURPOSE");
                yield return Capture("api-search", width);
                yield return Press(Key.Tab); Check(ssh.PanelIndex == 1 && monitor.InfrastructureSelected, "SSH Tab changes local information panel");
                yield return Capture("api-activity", width);
                yield return Press(Key.LeftShift, Key.Tab); Check(ssh.PanelIndex == 0 && ssh.Filter == "product look", "Shift Tab returns selection with filter intact");
                yield return Type("zzzz"); yield return Press(Key.Enter); Check(ssh.MatchCount == 0 && host.ApiFavoredPurposeId == "product-lookup", "no-match Enter cannot change policy");
                for (int i = 0; i < 16; i++) yield return Press(Key.Backspace);
                Check(ssh.Filter == "" && ssh.MatchCount > 5, "Backspace restores full real catalog");
                for (int i = 0; i < 6; i++) yield return Press(Key.DownArrow);
                Check(ssh.SelectedIndex == 6 && ssh.VisibleCount == 5, "keyboard navigates beyond bounded viewport");
                yield return Capture("api-scrolled", width);
                for (int i = 0; i < 6; i++) yield return Press(Key.UpArrow); yield return Press(Key.Enter);
                Check(host.ApiFavoredPurposeId == "", "explicit NONE clears policy");
                yield return Press(Key.Escape); yield return null; yield return null;
                Check(!ssh.IsOpen && monitor.InfrastructureSelected && input.isFocused, "SSH close restores selected monitoring view and terminal");

                host.KillConnection("observe1"); host.KillConnection("observe2");
                Submit("dbtest DB zero"); var waiting = host.RuntimeConnections.Last(); var table = waiting.Routing.DatabaseAccess.Table;
                yield return new WaitForSecondsRealtime(2); Check(waiting.IsActive && waiting.DesiredLoad == 0, "fully degraded table waiting is live in real Play Mode");
                Submit("ssh DB"); yield return Press(); int tableIndex = host.DatabaseFor(waiting.TargetNode).Tables.ToList().IndexOf(table);
                for (int i = 0; i < tableIndex; i++) yield return Press(Key.DownArrow);
                yield return Capture("db-zero-maintenance", width);
                yield return Press(Key.Enter); Check(host.DatabaseFor(waiting.TargetNode).Vacuum != null, "keyboard starts VACUUM at zero efficiency");
                for (int i = tableIndex; i < 4; i++) yield return Press(Key.DownArrow);
                yield return Press(Key.Enter); Check(host.DatabaseFor(waiting.TargetNode).Vacuum == null && table.Efficiency == 0, "keyboard cancels without partial restoration");
                while (ssh.SelectedIndex > tableIndex) yield return Press(Key.UpArrow); yield return Press(Key.Enter);
                yield return Capture("db-active-vacuum", width);
                yield return Press(Key.Escape); yield return new WaitForSecondsRealtime(2.3f);
                Check(host.DatabaseFor(waiting.TargetNode).Vacuum == null && table.Efficiency > .95f && waiting.CompletedWork > 0 && waiting.DesiredLoad > 0, "VACUUM survives SSH close, restores table and waiting LOAD");
                Submit("dbtest DB access"); yield return new WaitForSecondsRealtime(2);
                Submit("ssh DB"); yield return Press(); yield return Press(Key.Tab);
                Check(ssh.PanelText.Contains("dbtest2") && !ssh.PanelText.Contains("HOSTILE"), "DB ACTIVITY exposes actual access without truth classification");
                yield return Capture("db-observed-access", width);
                var messages = FindFirstObjectByType<TextCommunicationDirector>();
                var escape = FindFirstObjectByType<EscapeCoordinator>(); var priorTarget = escape.CurrentTarget;
                messages.PushSampleInstantMessage(); int messagePage = ssh.PanelIndex; yield return Press(Key.Tab);
                Check(ssh.PanelIndex != messagePage && ReferenceEquals(escape.CurrentTarget, priorTarget) && monitor.InfrastructureSelected, "passive IM changes neither typing/Tab ownership nor Escape target");
                var call = FindFirstObjectByType<ConnectionsVideoCall>(FindObjectsInactive.Include); Check(call.TryStartSampleCall(), "non-modal call can arrive above SSH");
                int page = ssh.PanelIndex; yield return Press(Key.Tab); Check(ssh.PanelIndex != page && monitor.InfrastructureSelected, "call owning Escape does not steal SSH contextual Tab");
                yield return new WaitForSecondsRealtime(.18f); yield return Press(Key.Escape);
                Check(!call.IsActive && ssh.IsOpen && ssh.OwnsInput, "one fresh Escape hangs up without closing SSH");
                var duel = host.GetComponent<ConnectionsDuelDirector>(); Check(duel.TrySchedule("AUTH", DuelVariant.CommandRace, 0, "infrastructure-test", out _), "INTRUSION interrupts SSH");
                page = ssh.PanelIndex; yield return Press(Key.Tab); Check(ssh.PanelIndex == page && monitor.InfrastructureSelected && !ssh.OwnsInput, "INTRUSION suppresses both contextual tab targets");
                Invoke(duel, "OnDisable"); yield return Press(); Check(ssh.OwnsInput && !input.interactable, "interrupted SSH input owner restored");
                var clean = FindFirstObjectByType<ConnectionsCleanOverlay>(FindObjectsInactive.Include);
                host.StartClean("DB", "clean DB", out var session); clean.Open(session, host, terminal); yield return null;
                page = ssh.PanelIndex; yield return Press(Key.Tab); Check(ssh.PanelIndex == page && monitor.InfrastructureSelected && !ssh.OwnsInput, "CLEAN local input blocks background tabs");
                yield return new WaitForSecondsRealtime(.18f); yield return Press(Key.Escape); yield return Press();
                Check(ssh.OwnsInput && EventSystem.current.currentSelectedGameObject == ssh.gameObject, "CLEAN interruption restores SSH rather than terminal");
                yield return new WaitForSecondsRealtime(.18f); yield return Press(Key.Escape); yield return null; yield return null;
                Submit("ssh cache"); yield return Press(); yield return Type("product"); yield return Press(Key.Enter);
                Check(host.CachePurposeId == "product-lookup", "CACHE searchable selector retains existing reactive policy");
                InfrastructureWitness.Add(host, "observe3", work: 1000); yield return new WaitForSecondsRealtime(2);
                Check(host.FindConnection("observe3").IsCached, "matching READ actually redirects to CACHE");
                yield return Capture("cache-policy", width); yield return Press(Key.Escape);
                host.Recorder.CaptureSnapshot(host.SimulationTimeSeconds); host.Recorder.FlushAndExportForDiagnostics();

                host.ResetSimulation(); yield return null; yield return null;
                yield return Press(Key.Tab); yield return new WaitForSecondsRealtime(.35f);
                Check(!monitor.InfrastructureSelected && input.isFocused, "return to NETWORK keeps terminal focus");
            }
        }
    }
}
