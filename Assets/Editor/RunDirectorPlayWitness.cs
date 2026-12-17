using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Enable Run mode in Small before invoking. Use a disposable project copy in batch mode.
    [InitializeOnLoad]
    public static class RunDirectorPlayWitness
    {
        private const string Pending = "Uptime.RunDirectorPlayWitness";
        static RunDirectorPlayWitness() => EditorApplication.update += Launch;

        [MenuItem("Tools/Connections/Run Employment Play Witness")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            var director = UnityEngine.Object.FindFirstObjectByType<RunDirector>();
            if (director == null || !director.RunEnabled)
                throw new InvalidOperationException("Enable Run Enabled on Small's RunDirector in a disposable project copy.");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Employment Play witness").AddComponent<RunDirectorPlayRunner>();
        }
    }

    public sealed class RunDirectorPlayRunner : MonoBehaviour
    {
        private static readonly MethodInfo Finish = typeof(SimulationHost).GetMethod("FinishRun",
            BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo Begin = typeof(RunDirector).GetMethod("BeginShift",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception("Employment Play witness: " + label);
            Debug.Log("PASS Employment Play: " + label);
        }

        private static IEnumerator WaitFor(Func<bool> ready, string label)
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 20;
            while (!ready() && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            Check(ready(), label);
        }

        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            yield return null;
            Time.timeScale = 0;
            Exception failure = null;
            var sequence = Exercise();
            while (true)
            {
                bool more;
                try { more = sequence.MoveNext(); }
                catch (Exception error) { failure = error; break; }
                if (!more) break;
                yield return sequence.Current;
            }
            Time.timeScale = 1;
            if (failure != null) Debug.LogException(failure);
            else Debug.Log("Employment Play witness passed in actual Play Mode.");
            EditorApplication.Exit(failure == null ? 0 : 1);
        }

        private IEnumerator Exercise()
        {
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var run = host.GetComponent<RunDirector>();
            Check(run.RunEnabled && run.IsActiveShift && run.State.currentShift == 1,
                "first shift active");
            string employmentId = run.State.runId;
            int runSeed = run.State.runSeed;
            string firstRecording = host.Recorder.OutputPath;
            host.StepSimulation(4f);
            Finish.Invoke(host, new object[] { RunEnding.ShiftComplete });
            yield return WaitFor(() => run.Mode == EmploymentMode.Preparation, "first success enters preparation");
            Check(run.State.currentShift == 2 && run.State.completed.Count == 1 &&
                Math.Abs(run.State.totalUptimeSeconds - 4) < .1,
                "result captured once and active uptime accumulated");
            Check(host.SimulationTimeSeconds == 0 && host.RuntimeConnections.Count == 0 &&
                !host.Recorder.IsRecording && host.Recorder.WritesFinished,
                "preparation has no simulation, traffic or active recording");
            var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
            Check((bool)typeof(Terminal).GetField("keyboardSuspended", BindingFlags.Instance |
                BindingFlags.NonPublic).GetValue(terminal), "preparation owns terminal input");
            Check(host.GetComponent<CompanyOperationsDirector>().PendingInstructionCount == 0,
                "preparation has no pending company instructions");
            var first = Read(firstRecording);
            Check(first.run.employmentRunId == employmentId && first.run.employmentShiftNumber == 1 &&
                first.run.employmentShiftSeed == RunDirector.ShiftSeed(runSeed, 1) &&
                first.run.employmentUptimeAtShiftEnd >= 4 && first.run.finalShift.shiftSucceeded,
                "first recording linked and finalized");

            Begin.Invoke(run, null);
            Check(run.Mode == EmploymentMode.ActiveShift && host.Recorder.IsRecording &&
                host.SimulationTimeSeconds == 0 && run.State.currentShift == 2,
                "second shift starts only after confirmation");
            string secondRecording = host.Recorder.OutputPath;
            host.StepSimulation(4f);
            Finish.Invoke(host, new object[] { RunEnding.ShiftComplete });
            yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<RunDirector>()?.State?.currentShift == 3 &&
                UnityEngine.Object.FindFirstObjectByType<RunDirector>()?.Mode == EmploymentMode.Preparation &&
                UnityEngine.Object.FindFirstObjectByType<SimulationHost>()?.gameObject.scene.name == "ConnectionsAdvanced",
                "Small to Advanced preparation");
            host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            run = host.GetComponent<RunDirector>();
            Check(host.gameObject.scene.name == "ConnectionsAdvanced" && run.CurrentSettings.topology == RunTopology.Advanced &&
                run.State.completed.Count == 2 && Math.Abs(run.State.totalUptimeSeconds - 8) < .1 &&
                host.SimulationTimeSeconds == 0 && !host.Recorder.IsRecording,
                "run state survives authored topology transition");
            var second = Read(secondRecording);
            Check(second.run.employmentRunId == employmentId && second.run.runId != first.run.runId &&
                second.run.employmentShiftNumber == 2,
                "separate linked second recording");

            Begin.Invoke(run, null);
            host.StepSimulation(4f);
            Finish.Invoke(host, new object[] { RunEnding.Fired });
            yield return WaitFor(() => run.Mode == EmploymentMode.EmploymentEnded, "FIRED ends employment");
            Check(run.State.currentShift == 3 && run.State.completed.Count == 2 &&
                Math.Abs(run.State.totalUptimeSeconds - 12) < .1 && host.Nodes.Length > 0,
                "failed shift uptime included and final network retained");
            run.RestartEmployment();
            yield return WaitFor(() => UnityEngine.Object.FindFirstObjectByType<RunDirector>()?.State?.runId != employmentId &&
                UnityEngine.Object.FindFirstObjectByType<RunDirector>()?.IsActiveShift == true,
                "fresh employment starts");
            host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            run = host.GetComponent<RunDirector>();
            Check(run.State.currentShift == 1 && run.State.completed.Count == 0 &&
                run.State.totalUptimeSeconds == 0 && host.gameObject.scene.name == "Connections",
                "fresh run resets accumulated state and topology");
            Finish.Invoke(host, new object[] { RunEnding.CoreBreached });
            yield return WaitFor(() => run.Mode == EmploymentMode.EmploymentEnded,
                "CORE BREACHED ends employment");
        }

        private static ConnectionsRunLog Read(string path)
        {
            Check(!string.IsNullOrEmpty(path) && File.Exists(path), "recording exported: " + path);
            return JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(path));
        }
    }
}
