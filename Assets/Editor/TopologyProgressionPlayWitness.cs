using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

namespace Uptime.Connections.EditorTools
{
    // Run only in a disposable project copy with both scene opt-in flags enabled.
    [InitializeOnLoad]
    public static class TopologyProgressionPlayWitness
    {
        private const string Pending = "Uptime.TopologyProgressionPlayWitness";
        static TopologyProgressionPlayWitness() => EditorApplication.update += Launch;
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var run = UnityEngine.Object.FindFirstObjectByType<RunDirector>();
            if (!run.RunEnabled || !run.TopologyProgressionEnabled)
                throw new InvalidOperationException("Enable Run and Topology Progression on the disposable scene copy.");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Topology progression Play witness").AddComponent<TopologyProgressionPlayRunner>();
        }
    }

    public sealed class TopologyProgressionPlayRunner : MonoBehaviour
    {
        private static readonly MethodInfo Finish = typeof(SimulationHost).GetMethod("FinishRun",
            BindingFlags.Instance | BindingFlags.NonPublic);
        private static void Check(bool okay, string message)
        {
            if (!okay) throw new Exception("Topology progression Play witness: " + message);
            Debug.Log("PASS Topology progression Play: " + message);
        }
        private static RunDirector Current() => UnityEngine.Object.FindFirstObjectByType<RunDirector>();
        private static void Submit(string command)
        {
            var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
            var input = (TMP_InputField)typeof(Terminal).GetField("commandInput",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(terminal);
            Check(input.interactable, "Preparation terminal accepts typing");
            input.onSubmit.Invoke(command);
        }
        private static IEnumerator WaitFor(Func<bool> ready, string message)
        {
            double timeout = Time.realtimeSinceStartupAsDouble + 40;
            while (!ready() && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            Check(ready(), message);
        }
        private static void Bound(RunDirector run, string id)
        {
            var host = run.GetComponent<SimulationHost>();
            var harness = run.GetComponent<TopologySnapshotHarness>();
            var data = harness.Tree.Snapshot(id);
            Check(harness.Snapshot.StateId == id && host.Nodes.Length == data.Nodes.Count &&
                host.PhysicalLinks.Length == data.Edges.Count &&
                host.Nodes.Select(n => n.View.NodeId).OrderBy(x => x).SequenceEqual(
                    data.Nodes.Select(n => n.Id).OrderBy(x => x)) &&
                host.Nodes.All(n => n.View != null && n.View.gameObject.activeInHierarchy) &&
                host.PhysicalLinks.All(e => e.View != null && e.View.gameObject.activeInHierarchy) &&
                UnityEngine.Object.FindObjectsByType<NodeView>(FindObjectsSortMode.None)
                    .Count(n => n.gameObject.activeInHierarchy) == data.Nodes.Count,
                id + " board has only current bound nodes and edges");
            var traffic = run.GetComponent<ConnectionTrafficDirector>();
            Check(traffic.SnapshotEligiblePurposes.Count > 0 &&
                run.GetComponent<CompanyOperationsDirector>().ContentVariant ==
                    (data.Depth <= 5 ? CompanyContentVariant.Small : CompanyContentVariant.Advanced),
                id + " traffic and company eligibility bound");
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            yield return null;
            Time.timeScale = 0;
            Exception failure = null;
            var steps = Exercise();
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception error) { failure = error; break; }
                if (!more) break;
                yield return steps.Current;
            }
            Time.timeScale = 1;
            if (failure == null) Debug.Log("TopologyProgressionPlayWitness PASS.");
            else Debug.LogException(failure);
            EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Exercise()
        {
            var run = Current();
            Check(run != null && run.IsActiveShift && run.State.currentShift == 1 &&
                run.State.topologyStateId == "r", "root shift starts active");
            Bound(run, "r");
            string runId = run.State.runId;
            string state = "r";
            int[] choices = { 1, 1, 3, 1, 1, 1 };
            for (int i = 0; i < choices.Length; i++)
            {
                var host = run.GetComponent<SimulationHost>();
                string recording = host.Recorder.OutputPath;
                host.StepSimulation(4f);
                Finish.Invoke(host, new object[] { RunEnding.ShiftComplete });
                int nextShift = i + 2;
                var priorSceneRun = run;
                yield return WaitFor(() => Current() != priorSceneRun && Current()?.Mode == EmploymentMode.Preparation &&
                    Current()?.State?.currentShift == nextShift, "shift " + (i + 1) + " enters Preparation");
                run = Current();
                Check(run.State.topologyStateId == state && run.State.topologyAvailableOffers.Length == 3 &&
                    run.GetComponent<SimulationHost>().SimulationTimeSeconds == 0 &&
                    !run.GetComponent<ConnectionsRunRecorder>().IsRecording,
                    "Preparation preserves committed state and stops simulation");
                Bound(run, state);
                var saved = JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(recording));
                Check(saved.run.employmentRunId == runId && saved.run.topologyTreeSeed == "1701" &&
                    saved.run.topologyStateId == state && saved.run.employmentShiftNumber == i + 1 &&
                    saved.run.employmentShiftSeed == RunDirector.ShiftSeed(run.State.runSeed, i + 1) &&
                    (i == 0 ? string.IsNullOrEmpty(saved.run.topologySelectedOfferId) :
                        saved.run.topologySelectedOfferId == state),
                    "shift recording carries tree and employment metadata");
                if (i == 0)
                {
                    Submit("confirm");
                    Check(run.Mode == EmploymentMode.Preparation && run.State.topologyStateId == "r",
                        "confirmation requires a selected offer");
                    Submit("offer 2");
                    yield return WaitFor(() => Current()?.Mode == EmploymentMode.Preparation &&
                        Current()?.GetComponent<TopologySnapshotHarness>()?.Snapshot?.StateId == "r.2",
                        "alternate root offer previews its descendant");
                    run = Current();
                    Bound(run, "r.2");
                    Check(run.State.topologyStateId == "r", "alternate preview remains uncommitted");
                }
                string offered = run.GetComponent<TopologySnapshotHarness>().Tree.Offers(state)[choices[i] - 1].Id;
                if (i == 0) Submit("offer " + choices[i]);
                else Check(run.TryHandlePreparationCommand(new[] { "offer", choices[i].ToString() }),
                    "offer command accepted");
                yield return WaitFor(() => Current()?.Mode == EmploymentMode.Preparation &&
                    Current()?.GetComponent<TopologySnapshotHarness>()?.Snapshot?.StateId == offered,
                    "candidate preview rebound before confirmation");
                run = Current();
                Check(run.State.topologyStateId == state && !run.GetComponent<ConnectionsRunRecorder>().IsRecording,
                    "preview does not commit or record");
                Bound(run, offered);
                if (i == 0) Submit("confirm");
                else Check(run.TryHandlePreparationCommand(new[] { "confirm" }), "confirmation accepted");
                state = offered;
                run = Current();
                Check(run.IsActiveShift && run.State.topologyStateId == state &&
                    run.State.topologySelectedOfferId == state &&
                    run.GetComponent<SimulationHost>().Recorder.IsRecording &&
                    Mathf.Approximately(run.CurrentSettings.creditTarget, 800f * Mathf.Pow(1.25f, i + 1)),
                    "confirmed acquisition and ordinary shift settings");
                Bound(run, state);
            }
            Check(run.GetComponent<TopologySnapshotHarness>().Snapshot.Depth == 9 &&
                run.GetComponent<TopologySnapshotHarness>().Snapshot.Nodes.Count(n => n.Type == "EXT") == 3,
                "nine-node branch includes third ingress");
            var finalHost = run.GetComponent<SimulationHost>();
            Finish.Invoke(finalHost, new object[] { RunEnding.ShiftComplete });
            var priorNineNodeRun = run;
            yield return WaitFor(() => Current() != priorNineNodeRun && Current()?.Mode == EmploymentMode.Preparation &&
                Current()?.State?.currentShift == 8, "nine-node network retained in Preparation");
            run = Current();
            Check(run.State.topologyAvailableOffers.Length == 0 &&
                run.GetComponent<TopologySnapshotHarness>().Snapshot.StateId == state,
                "no acquisition beyond nine internal nodes");
            run.TryHandlePreparationCommand(new[] { "confirm" });
            Check(run.IsActiveShift && run.State.topologyStateId == state,
                "ordinary shift resumes at nine nodes");
            Finish.Invoke(run.GetComponent<SimulationHost>(), new object[] { RunEnding.Fired });
            yield return WaitFor(() => Current()?.Mode == EmploymentMode.EmploymentEnded,
                "failure ends employment without expansion");
            run = Current();
            var priorFailedRun = run;
            run.RestartEmployment();
            yield return WaitFor(() => Current() != priorFailedRun && Current()?.IsActiveShift == true &&
                Current()?.State?.runId != runId, "restart opens fresh employment");
            run = Current();
            Check(run.State.currentShift == 1 && run.State.topologyStateId == "r" &&
                run.State.completed.Count == 0, "restart returns to tree root");
            Bound(run, "r");
            var restartedRoot = run;
            Finish.Invoke(run.GetComponent<SimulationHost>(), new object[] { RunEnding.ShiftComplete });
            yield return WaitFor(() => Current() != restartedRoot &&
                Current()?.Mode == EmploymentMode.Preparation, "fresh run reaches its first decision");
            run = Current();
            run.TryHandlePreparationCommand(new[] { "offer", "2" });
            yield return WaitFor(() => Current()?.Mode == EmploymentMode.Preparation &&
                Current()?.GetComponent<TopologySnapshotHarness>()?.Snapshot?.StateId == "r.2",
                "second branch preview after restart");
            run = Current();
            run.TryHandlePreparationCommand(new[] { "confirm" });
            Check(run.IsActiveShift && run.State.topologyStateId == "r.2",
                "different root selection commits its own descendant");
            Bound(run, "r.2");
        }
    }
}
