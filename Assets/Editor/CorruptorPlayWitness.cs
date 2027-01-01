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
    public static class CorruptorPlayWitness
    {
        private const string Pending = "Uptime.CorruptorPlay";
        static CorruptorPlayWitness() => EditorApplication.update += Launch;
        public static void Run()
        {
            if (!Application.dataPath.Contains("/tmp/")) throw new Exception("Use a disposable project");
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            InfrastructurePlayWitness.GameSize(1920); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false); new GameObject("CORRUPTOR SSH witness").AddComponent<CorruptorPlayRunner>();
        }
    }
    public sealed class CorruptorPlayRunner : MonoBehaviour
    {
        private readonly List<string> checks = new();
        private Keyboard keyboard;
        private SimulationHost host; private Terminal terminal; private TMP_InputField input;
        private ConnectionsSshOverlay ssh; private ConnectionsMonitoringWindow monitor;
        private void Check(bool okay, string label) { checks.Add((okay ? "PASS " : "FAIL ") + label); if (!okay) throw new Exception(label); }
        private IEnumerator Press(params Key[] keys)
        {
            keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }
        private void Submit(string text) { Check(input.interactable, "terminal owns command / " + text); input.onSubmit.Invoke(text); }
        private IEnumerator Capture(string state, int width)
        {
            yield return new WaitForSecondsRealtime(.25f);
            Check(Screen.width == width && Screen.height == width * 9 / 16, state + " native Game View resolution " + width);
            Check(terminal.GetComponentInParent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay, state + " normal authored canvas");
            if (ssh.IsOpen)
            {
                var frame = (RectTransform)ssh.transform;
                foreach (var text in ssh.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate(); Check(!text.isTextOverflowing, state + " text fits / " + text.name);
                    var corners = new Vector3[4]; text.rectTransform.GetWorldCorners(corners);
                    Check(corners.All(c => frame.rect.Contains((Vector2)frame.InverseTransformPoint(c))), state + " text inside SSH frame / " + text.name);
                }
                var bounds = new Vector3[4]; frame.GetWorldCorners(bounds);
                Check(bounds.All(c => { var p = RectTransformUtility.WorldToScreenPoint(null, c); return p.x >= 0 && p.y >= 0 && p.x <= Screen.width && p.y <= Screen.height; }), state + " frame in viewport");
            }
            string dir = CorruptorWitness.Evidence + "/Captures"; Directory.CreateDirectory(dir);
            string path = dir + "/" + state + "-" + width + "x" + width * 9 / 16 + ".png";
            ScreenCapture.CaptureScreenshot(path); yield return new WaitForSecondsRealtime(.25f); Check(File.Exists(path), state + " captured");
        }
        private IEnumerator Start()
        {
            Application.runInBackground = true; Application.targetFrameRate = 60;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
            var stack = new Stack<IEnumerator>(); stack.Push(Exercise()); Exception failure = null;
            while (stack.Count > 0)
            {
                object next = null; bool more;
                try { more = stack.Peek().MoveNext(); if (more) next = stack.Peek().Current; } catch (Exception e) { failure = e; break; }
                if (!more) { stack.Pop(); continue; } if (next is IEnumerator nested) { stack.Push(nested); continue; } yield return next;
            }
            if (failure != null) { checks.Add(failure.ToString()); Debug.LogException(failure); }
            Directory.CreateDirectory(CorruptorWitness.Evidence); File.WriteAllLines(CorruptorWitness.Evidence + "/game-view-checks.txt", checks);
            InputSystem.RemoveDevice(keyboard); EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Exercise()
        {
            yield return null;
            host = FindFirstObjectByType<SimulationHost>(); terminal = FindFirstObjectByType<Terminal>();
            input = (TMP_InputField)typeof(Terminal).GetField("commandInput", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(terminal);
            ssh = FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include); monitor = FindFirstObjectByType<ConnectionsMonitoringWindow>();
            host.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled = false;
            InfrastructureWitness.Set(host.GetComponent<CompanyOperationsDirector>(), "mode", CompanyOperationsMode.Disabled);
            InfrastructureWitness.Set(host, "serviceTimeoutsEnabled", false);
            InfrastructureWitness.Set(host, "connectionTravelSecondsPerLink", .000001f);
            var settings = new SerializedObject(host); settings.FindProperty("integrityTuning.enabled").boolValue = false; settings.ApplyModifiedPropertiesWithoutUndo();
            foreach (int width in new[] { 1920, 1280 })
            {
                InfrastructurePlayWitness.GameSize(width); host.SetRunMode(ConnectionRunMode.Generated); host.ResetSimulation();
                host.DatabaseTuning.readWearPerWork = host.DatabaseTuning.writeWearPerWork = host.DatabaseTuning.executeWearPerWork = host.DatabaseTuning.corruptorWearPerWork = 0;
                host.DatabaseTuning.vacuumWork = 60;
                yield return new WaitForSecondsRealtime(.2f); var db = host.Databases[0];
                InfrastructureWitness.Efficiency(db.FindTable("inventory"), .42f);
                Check(host.TryStartVacuum(db.Resources.View, "inventory", out _), "maintenance begins before carrier");
                yield return new WaitForSecondsRealtime(.3f); CorruptorWitness.Carrier(host, "sshcarrier1");
                yield return new WaitForSecondsRealtime(.4f);
                Check(host.CorruptorFor(db.Resources.View) != null && db.Vacuum == null, "closed-window delivery cancels maintenance");
                yield return Press(Key.Tab); yield return new WaitForSecondsRealtime(.35f);
                Check(monitor.InfrastructureSelected && !InfrastructureReadout.Summary(host, db.Resources.View).Contains("BLOCKED") && !InfrastructureReadout.Summary(host, db.Resources.View).Contains("CORRUPTOR"), "infrastructure retains symptoms without obstruction flag");
                yield return Capture("infrastructure-symptoms", width);
                Submit("ssh DB"); yield return Press();
                Check(ssh.OwnsInput && !input.interactable, "SSH owns input");
                yield return Press(Key.DownArrow); yield return Press(Key.DownArrow); yield return Press(Key.DownArrow);
                yield return new WaitForSecondsRealtime(.2f);
                Check(ssh.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("VACUUM INTERRUPTED")) && ssh.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("VACUUM BLOCKED")), "reopened SSH shows local interruption and blocked actual table");
                yield return Capture("ssh-interrupted-blocked", width);
                yield return Press(Key.Enter); Check(db.Vacuum == null, "keyboard Enter refuses blocked job");
                yield return Press(Key.Tab); Check(ssh.PanelIndex == 1 && monitor.InfrastructureSelected, "SSH owns contextual ACTIVITY Tab");
                yield return Capture("ssh-activity", width); yield return Press(Key.LeftShift, Key.Tab);
                Check(ssh.PanelIndex == 0 && ssh.SelectedIndex == 3, "Shift Tab retains table selection");
                // Exercise the ordinary captured-instances PID UI while SSH is open.
                host.StartClean("DB", "clean DB", out var clean);
                var overlay = FindFirstObjectByType<ConnectionsCleanOverlay>(FindObjectsInactive.Include);
                overlay.Open(clean, host, terminal); yield return null;
                Check(!ssh.OwnsInput, "CLEAN suspends SSH ownership");
                host.SelectCleanPid(clean.Processes.Single(p => p.CpuPercent >= 82).Pid, out _);
                overlay.AbortForRun(); yield return new WaitForSecondsRealtime(.3f);
                Check(ssh.OwnsInput && ssh.PanelIndex == 0, "CLEAN removal restores SSH input ownership");
                Check(db.FindTable("inventory").Efficiency == .42f, "CLEAN retains damage");
                yield return Press(Key.Enter); Check(db.Vacuum?.Table.Id == "inventory", "keyboard maintenance succeeds after CLEAN");
                yield return Capture("ssh-clean-recovery", width); yield return Press(Key.Escape);
                Check(!ssh.IsOpen && input.interactable, "Escape restores terminal input");
                if (monitor.InfrastructureSelected) { yield return Press(Key.Tab); yield return new WaitForSecondsRealtime(.35f); }
            }
        }
    }
}
