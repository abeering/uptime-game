using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Uptime.Connections
{
    // Explicit command-line invocation only, on scenes prepared in a disposable project.
    [DefaultExecutionOrder(-1500)]
    public sealed partial class PerformanceInvestigationRunner : MonoBehaviour
    {
        private SimulationHost host;
        private PerformanceDiagnostics capture;
        private int action;
        private bool exercising;
        private int longJobs;
        private readonly List<string> outcomes = new();
        private readonly List<string> events = new();
        private readonly List<LogicalConnectionState> jobs = new();
        private string variant;
        public static string Arg(string name, string fallback)
        { var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback; }
        public static bool Requested => Environment.GetCommandLineArgs().Contains("-uptimePerformance");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Requested || FindFirstObjectByType<PerformanceInvestigationRunner>() != null) return;
            new GameObject("Automated performance investigation").AddComponent<PerformanceInvestigationRunner>();
        }
        private static void Set(object target, string field, object value)
        {
            var info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (info == null) throw new MissingFieldException(target.GetType().Name, field);
            info.SetValue(target, value);
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; Time.timeScale = 1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            var routine = Run(); Exception failure = null;
            while (true)
            {
                bool more;
                try { more = routine.MoveNext(); } catch (Exception error) { failure = error; break; }
                if (!more) break; yield return routine.Current;
            }
            if (capture != null) capture.StopCapture();
            PerformanceProbe.Enabled = PerformanceProbe.SuppressLayout = PerformanceProbe.SuppressPayload = false;
            string root = Arg("-performanceOutput", Path.Combine(Application.persistentDataPath, "PerformanceV0"));
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "result.txt"), failure == null ? "PASS\n" : failure.ToString());
            if (failure != null) Debug.LogException(failure);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failure == null ? 0 : 1);
#else
            Application.Quit(failure == null ? 0 : 1);
#endif
        }
        private IEnumerator Run()
        {
            string root = Arg("-performanceOutput", Path.Combine(Application.persistentDataPath, "PerformanceV0"));
            Directory.CreateDirectory(root);
            string[] variants = Arg("-performanceVariants", "full,no-layout,no-payload,no-identity,no-recording,no-scopes").Split(',');
            string[] sizes = Arg("-performanceSizes", "3,5,9").Split(',');
            int repeats = int.Parse(Arg("-performanceRepeats", "1"), CultureInfo.InvariantCulture);
            longJobs = int.Parse(Arg("-performanceOccupancy", "24"), CultureInfo.InvariantCulture);
            if (longJobs < 3 || longJobs > 24) throw new ArgumentOutOfRangeException("performanceOccupancy", "Use 3 to 24 long jobs.");
            for (int repeat = 0; repeat < repeats; repeat++)
            foreach (string size in sizes)
            foreach (string test in variants)
            {
                variant = test;
                // Skip benchmark teardown work, including retained views from the no-layout control.
                // The separately measured Employment transition below retains ordinary teardown.
                PerformanceProbe.SuppressLayout = true; PerformanceProbe.SuppressPayload = false;
                yield return SceneManager.LoadSceneAsync("Performance" + size);
                yield return null;
                host = FindFirstObjectByType<SimulationHost>();
                if (host == null || !host.enabled) throw new Exception("No working simulation in Performance" + size);
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                traffic.RandomizeSeed = false; traffic.Seed = 1701; traffic.AutoGenerationEnabled = false;
                Set(host, "shiftEnabled", false);
                // Controlled occupancy must survive long enough to measure recovery/departure.
                ((IntegrityTuning)typeof(SimulationHost).GetField("integrityTuning",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host)).enabled = false;
                host.Recorder.RecordingEnabled = test != "no-recording";
                var paths = FindFirstObjectByType<LogicalPathPresenter>();
                if (test == "no-identity") Set(paths, "identityPresenter", null);
                host.ResetSimulation();
                if (test == "no-identity") FindFirstObjectByType<IdentityPresenter>().enabled = false;
                PerformanceProbe.SuppressLayout = test == "no-layout";
                PerformanceProbe.SuppressPayload = test == "no-payload";
                action = 0; jobs.Clear(); outcomes.Clear(); events.Clear(); ResetInfrastructureWorkload();
                string prefix = Path.Combine(root, "n" + size + "-" + test + "-r" + repeat);
                capture = gameObject.AddComponent<PerformanceDiagnostics>();
                capture.Instrumentation = test != "no-scopes" && test != "wall-only";
                capture.Lightweight = test == "wall-only";
                capture.BeginCapture(host, prefix + ".csv");
                exercising = true;
                double deadline = Time.realtimeSinceStartupAsDouble + 150;
                while (host.SimulationTimeSeconds < 30 && !host.RunEnded)
                {
                    if (Time.realtimeSinceStartupAsDouble > deadline) throw new Exception("Scenario timed out: " + prefix);
                    yield return null;
                }
                exercising = false;
                if (host.RunEnded) throw new Exception("Scenario ended unexpectedly: " + host.Ending);
                capture.StopCapture(); Destroy(capture); capture = null;
                host.Recorder.EndRun();
                WriteInfrastructureWorkload(prefix);
                File.WriteAllLines(prefix + ".events.csv", new[] { "simulation_s,frame,event" }.Concat(events));
                File.WriteAllLines(prefix + ".outcomes.txt", outcomes);
                File.WriteAllText(prefix + ".workload.json", JsonUtility.ToJson(new Workload {
                    seed = 1701, internalNodes = int.Parse(size), jobs = jobs.Count, longJobs = longJobs,
                    completed = jobs.Count(j => j.Resolution == ConnectionResolution.Completed),
                    payloads = host.Payloads.Payloads.Count,
                    resolvedPayloads = host.Payloads.Payloads.Count(p => p.Phase == PayloadPhase.Resolved),
                    ending = host.Ending.ToString(), recorderError = host.Recorder.LastError
                }, true));
                Debug.Log("Performance scenario complete: " + prefix);
            }
            if (Arg("-performanceTransition", "true") == "true")
            {
                PerformanceProbe.SuppressLayout = PerformanceProbe.SuppressPayload = false;
                string prefix = Path.Combine(root, "employment-transition");
                // Sample frame intervals and topology allocation even across the scene reload.
                capture = gameObject.AddComponent<PerformanceDiagnostics>();
                capture.BeginCapture(null, prefix + ".csv"); capture.Stage = "cold-tree-load";
                yield return SceneManager.LoadSceneAsync("PerformanceRun"); yield return null;
                var run = FindFirstObjectByType<RunDirector>();
                if (run?.IsActiveShift != true || run.State.topologyStateId != "r") throw new Exception("Employment root failed");
                capture.Stage = "root-shift";
                double until = Time.realtimeSinceStartupAsDouble + 3;
                while (Time.realtimeSinceStartupAsDouble < until) yield return null;
                var oldRun = run;
                capture.Stage = "finish-and-preparation";
                typeof(SimulationHost).GetMethod("FinishRun", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(run.GetComponent<SimulationHost>(), new object[] { RunEnding.ShiftComplete });
                double deadline = Time.realtimeSinceStartupAsDouble + 40;
                while ((FindFirstObjectByType<RunDirector>() == oldRun || FindFirstObjectByType<RunDirector>()?.Mode != EmploymentMode.Preparation) &&
                    Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                run = FindFirstObjectByType<RunDirector>();
                if (run?.Mode != EmploymentMode.Preparation) throw new Exception("Preparation timed out");
                capture.Stage = "offer-preview";
                if (!run.TryHandlePreparationCommand(new[] { "offer", "1" })) throw new Exception("Offer failed");
                yield return null; yield return null;
                run = FindFirstObjectByType<RunDirector>();
                capture.Stage = "confirm";
                if (!run.TryHandlePreparationCommand(new[] { "confirm" }) || !run.IsActiveShift || run.State.currentShift != 2)
                    throw new Exception("Confirmation did not start shift two");
                until = Time.realtimeSinceStartupAsDouble + 4;
                while (Time.realtimeSinceStartupAsDouble < until) yield return null;
                File.WriteAllText(prefix + ".state.json", JsonUtility.ToJson(run.State, true));
                capture.StopCapture(); Destroy(capture); capture = null;
            }
            if (Arg("-performancePassive", "true") == "true")
            {
                host = FindFirstObjectByType<SimulationHost>();
                string prior = null;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    Set(host.Recorder, "performanceDiagnostics", true);
                    double until = Time.realtimeSinceStartupAsDouble + 2;
                    while (Time.realtimeSinceStartupAsDouble < until) yield return null;
                    var passive = host.GetComponent<PerformanceDiagnostics>();
                    if (passive == null || !passive.enabled) throw new Exception("Passive setting did not enable capture");
                    string path = passive.OutputPath;
                    Set(host.Recorder, "performanceDiagnostics", false);
                    yield return null; yield return null;
                    if (!File.Exists(path) || path == prior) throw new Exception("Passive stop/toggle did not create distinct evidence");
                    string destination = Path.Combine(root, "passive-toggle-" + attempt + ".csv");
                    File.Copy(path, destination, true);
                    File.Copy(path + ".environment.json", destination + ".environment.json", true);
                    File.Copy(path + ".capture.json", destination + ".capture.json", true);
                    prior = path;
                }
                File.WriteAllText(Path.Combine(root, "passive-checks.txt"), "PASS setting enable, buffered capture, disable export, re-enable distinct filename\n");
            }
        }
        [Serializable] private sealed class Workload
        { public int seed, internalNodes, jobs, longJobs, completed, payloads, resolvedPayloads; public string ending, recorderError; }
        private void FixedUpdate()
        {
            if (!exercising || host == null) return;
            float now = host.SimulationTimeSeconds;
            FixedInfrastructureWorkload(now);
            // Decisions are made before the authoritative fixed step, independent of render cadence.
            if (action == 0 && now >= 3) { SpawnJobs(3, 1000, 1); Event("ordinary-created"); action++; }
            if (action == 1 && now >= 7) { SpawnJobs(longJobs - 3, 1000, 2); Event("heavy-created"); action++; }
            if (action == 2 && now >= 10) { SpawnPayload(); Event("payload-one"); action++; }
            if (action == 3 && now >= 18) { SpawnPayload(); Event("payload-two"); action++; }
            if (action == 4 && now >= 20)
            {
                foreach (var job in jobs) if (job.IsLive) host.KillConnection(job.ConnectionId);
                Event("departures"); action++;
            }
            if (action == 5 && now >= 24) { SpawnJobs(3, 1, 1); Event("short-jobs-created"); action++; }
            if (capture != null) capture.Stage = now < 3 ? "quiet" : now < 7 ? "ordinary" :
                now < 10 ? "heavy" : now < 18 ? "payload-one" : now < 20 ? "payload-two" : now < 24 ? "departures" : "completion";
            // Fixed-step snapshots compare workload and outcome across all diagnostic switches.
            if (Mathf.Abs(now - Mathf.Round(now)) < .005f)
            {
                var line = new StringBuilder(now.ToString("F2", CultureInfo.InvariantCulture));
                foreach (var job in jobs)
                    line.Append('|').Append(job.ConnectionId).Append(':').Append(job.Lifecycle).Append(':')
                        .Append(job.Resolution).Append(':').Append(job.CompletedWork.ToString("F4", CultureInfo.InvariantCulture));
                foreach (var p in host.Payloads.Payloads)
                    line.Append('|').Append(p.Id).Append(':').Append(p.Phase).Append(':').Append(p.Hop).Append(':')
                        .Append(p.PhaseElapsed.ToString("F4", CultureInfo.InvariantCulture)).Append(':').Append(p.EffectApplied);
                line.Append("|infections:").Append(host.Infections.Count);
                foreach (var node in host.Nodes)
                    line.Append('|').Append(node.View.NodeId).Append(':')
                        .Append(node.RequestedLoad.ToString("F4", CultureInfo.InvariantCulture)).Append(':')
                        .Append(node.AllocatedLoad.ToString("F4", CultureInfo.InvariantCulture));
                AppendInfrastructureOutcome(line);
                outcomes.Add(line.ToString());
            }
        }
        private void Event(string name) => events.Add(host.SimulationTimeSeconds.ToString("F6", CultureInfo.InvariantCulture) + "," + Time.frameCount + "," + name);
        private void SpawnPayload()
        {
            // Existing deterministic witness override; one real 1.2s establishment and 5s traversal.
            var api = host.FindNodeResources("API1").View;
            var target = host.PhysicalLinks.Select(e => e.View.NodeA == api ? e.View.NodeB :
                e.View.NodeB == api ? e.View.NodeA : null).First(n => n != null && !n.NodeId.StartsWith("EXT", StringComparison.Ordinal));
            host.Payloads.Spawn(target.NodeId, PayloadMotionProfile.Steady, api.NodeId, new[] { 5f });
        }
        private void SpawnJobs(int count, float work, float load)
        {
            var targets = host.Nodes.Select(n => n.View).Where(n => !n.NodeId.StartsWith("EXT", StringComparison.Ordinal)).ToArray();
            var origin = host.Nodes.First(n => n.View.NodeId == "EXT1").View;
            for (int i = 0; i < count; i++)
            {
                var route = Route(origin, targets[i % targets.Length]);
                var plan = new ConnectionSpawnPlan(host.SimulationTimeSeconds, "perf" + jobs.Count,
                    route, infrastructureWorkload=="ordinary"?"performance-controlled":i%3==0?"inventory-sync":i%3==1?"cart-pricing":"sales-export", "Controlled performance workload",
                    new[] { new OperationStage(OperationKind.Read, work, load, "Performance witness") });
                jobs.Add(host.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan)));
            }
        }
        private NodeView[] Route(NodeView origin, NodeView target)
        {
            var prior = new Dictionary<NodeView, NodeView> { [origin] = null };
            var queue = new Queue<NodeView>(); queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue(); if (node == target) break;
                foreach (var edge in host.PhysicalLinks)
                {
                    var next = edge.View.NodeA == node ? edge.View.NodeB : edge.View.NodeB == node ? edge.View.NodeA : null;
                    if (next == null || prior.ContainsKey(next)) continue;
                    prior.Add(next, node); queue.Enqueue(next);
                }
            }
            var nodes = new List<NodeView>();
            for (var node = target; node != null; node = prior[node]) nodes.Add(node);
            nodes.Reverse(); return nodes.ToArray();
        }
    }
}
