using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class PerformanceOptimizationPlayWitness
    {
        private const string Pending = "Uptime.PerformanceOptimizationPlay";
        static PerformanceOptimizationPlayWitness() => EditorApplication.update += Launch;
        public static void Run()
        {
            if (!Application.dataPath.StartsWith("/private/tmp/", StringComparison.Ordinal) &&
                !Application.dataPath.StartsWith("/tmp/", StringComparison.Ordinal)) throw new Exception("Use a disposable project");
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var settings = new SerializedObject(host);
            settings.FindProperty("shiftEnabled").boolValue = false;
            settings.FindProperty("integrityTuning.enabled").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var traffic = host.GetComponent<ConnectionTrafficDirector>();
            traffic.RandomizeSeed = false; traffic.Seed = 1701; traffic.AutoGenerationEnabled = false;
            host.Recorder.RecordingEnabled = false;
            var company = new SerializedObject(host.GetComponent<CompanyOperationsDirector>());
            company.FindProperty("mode").enumValueIndex = (int)CompanyOperationsMode.Disabled;
            company.ApplyModifiedPropertiesWithoutUndo();
            var view = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")); view.Focus();
            SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Performance optimization Play witness").AddComponent<PerformanceOptimizationPlayRunner>();
        }
    }
    public sealed class PerformanceOptimizationPlayRunner : MonoBehaviour
    {
        private readonly List<string> checks = new();
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private void Check(bool okay, string label)
        { checks.Add((okay ? "PASS " : "FAIL ") + label); if (!okay) throw new Exception(label); }
        private static int Solves(LogicalPathPresenter p) => ((RouteLaneOrder)typeof(LogicalPathPresenter).GetField("laneOrder", Private).GetValue(p)).SolveCount;
        private static Dictionary<LogicalConnectionState, LogicalPathView> Views(LogicalPathPresenter p) =>
            (Dictionary<LogicalConnectionState, LogicalPathView>)typeof(LogicalPathPresenter).GetField("views", Private).GetValue(p);
        private static int Summaries(IdentityPresenter p)
        {
            object[] counts = { 0, 0 };
            typeof(IdentityPresenter).GetMethod("PerformanceCounts", Private).Invoke(p, counts); return (int)counts[1];
        }
        private IEnumerator Start()
        {
            Application.runInBackground = true; Application.targetFrameRate = 60; Time.timeScale = 1;
            yield return null;
            var routine = Exercise(); Exception failure = null;
            while (true)
            {
                bool more; try { more = routine.MoveNext(); } catch (Exception e) { failure = e; break; }
                if (!more) break; yield return routine.Current;
            }
            string root = "Docs/Review/ConnectionsPerformanceV1"; Directory.CreateDirectory(root);
            if (failure != null) checks.Add(failure.ToString());
            File.WriteAllLines(root + "/play-checks.txt", checks);
            if (failure != null) Debug.LogException(failure);
            EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Exercise()
        {
            var host = FindFirstObjectByType<SimulationHost>(); host.SetRunMode(ConnectionRunMode.Generated); host.ResetSimulation();
            yield return null;
            var paths = FindFirstObjectByType<LogicalPathPresenter>();
            var identities = FindFirstObjectByType<IdentityPresenter>();
            var nodes = host.Nodes.Select(n => n.View).ToArray();
            var positions = nodes.Select(n => ((RectTransform)n.transform).anchoredPosition).ToArray();
            var sizes = nodes.Select(n => ((RectTransform)n.transform).rect.size).ToArray();
            var links = host.PhysicalLinks.Select(e => e.View).ToArray();
            NodeView[] route = PerformanceOptimizationWitness.Route(host.FindNodeResources("EXT1").View, host.FindNodeResources("DB").View, links);
            int before = Solves(paths);
            var jobs = new List<LogicalConnectionState>();
            for (int i = 0; i < 24; i++)
            {
                var plan = new ConnectionSpawnPlan(host.SimulationTimeSeconds, "v" + i, route,
                    "product-lookup", "Coalescing witness", new[] { new OperationStage(OperationKind.Read, 10000, 1, "Read") });
                jobs.Add(host.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan)));
            }
            Check(Solves(paths) == before, "24 admissions defer redundant immediate solves");
            yield return null;
            Check(Solves(paths) == before + 1, "24 admissions produce one membership solve before the next rendered frame");
            Check(Views(paths).Count == 24 && Views(paths).Values.All(v => v.TryGetVisualLane(0, out var points, out _, out float width) &&
                points.Length >= 2 && width > 0 && points.All(p => !float.IsNaN(p.x) && !float.IsNaN(p.y))),
                "all new logical paths have finite initial geometry on their first rendered frame");
            Check(Summaries(identities) > 0, "crowded links enter summary presentation");
            var payload = host.Payloads.Spawn("DB", PayloadMotionProfile.Steady, "API", new[] { 5f });
            yield return null;
            Check(FindFirstObjectByType<PayloadPresenter>().TryGetVisualSegment(payload, out _, out _), "Payload receives shared layout before automatic rendering");
            var outbreak = host.Worms.Spawn("API", WormEffect.ScanJammed, new WormTuning {
                propagationProbability = 1, maximumNodes = 2, actionSeconds = .2f,
                establishSeconds = .4f, travelSeconds = 2, conditionSeconds = 2 });
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            bool wormVisible = false;
            while (Time.realtimeSinceStartupAsDouble < deadline && !wormVisible)
            {
                yield return null;
                wormVisible = outbreak.Branches.Any(b => b.HasHop && FindFirstObjectByType<WormPresenter>().TryGetVisualSegment(b, out _, out _, out _));
            }
            Check(wormVisible, "Worm hop receives shared layout before automatic rendering");
            // A real READ->WRITE operation route change retains its model identity/deadline.
            host.KillConnection(jobs[0].ConnectionId);
            var arc = RouteTransitionWitness.Arc(host, "CACHE", "DB", firstWork: 4f);
            double until = Time.realtimeSinceStartupAsDouble + 12;
            while (!arc.HasEstablished && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Check(arc.HasEstablished && arc.CurrentOperationIndex == 0, "route witness establishes before deadline capture");
            float deadlineAtStart = arc.ServiceDeadlineSeconds;
            double valueAtStart = arc.BusinessWorkValue;
            bool rerouted = false;
            while (Time.realtimeSinceStartupAsDouble < until && arc.CurrentOperationIndex == 0)
            { yield return null; }
            rerouted = arc.CurrentOperationIndex == 1;
            Check(rerouted && host.FindConnection("r0") == arc && Views(paths).ContainsKey(arc), "operation route change retains logical view and identity");
            Check(arc.BusinessWorkValue == valueAtStart && deadlineAtStart > 0 && arc.ServiceDeadlineSeconds == deadlineAtStart, "route change retains service deadline and value");
            foreach (var job in jobs) if (job.IsLive) host.KillConnection(job.ConnectionId);
            if (arc.IsLive) host.KillConnection(arc.ConnectionId);
            until = Time.realtimeSinceStartupAsDouble + 8;
            while (Views(paths).Count != 0 && Time.realtimeSinceStartupAsDouble < until) yield return null;
            Check(Views(paths).Count == 0 && jobs.All(j => j.Resolution == ConnectionResolution.Killed), "burst departure retires every logical view without changing simulation outcomes");
            until = Time.realtimeSinceStartupAsDouble + 5;
            while ((host.Payloads.Payloads.Any(p => p.Phase != PayloadPhase.Resolved) ||
                host.Worms.Outbreaks.Any(o => o.Branches.Any(b => b.HasHop))) && Time.realtimeSinceStartupAsDouble < until) yield return null;
            yield return null;
            Check(Summaries(identities) == 0, "summary presentation recovers after departure");
            Check(nodes.Select((n, i) => ((RectTransform)n.transform).anchoredPosition == positions[i] && ((RectTransform)n.transform).rect.size == sizes[i]).All(s => s), "node footprints and authored positions remain unchanged");
        }
    }
}
