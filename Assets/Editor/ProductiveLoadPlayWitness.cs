using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class ProductiveLoadPlayWitness
    {
        private const string Pending = "Uptime.ProductiveLoadPlay";
        static ProductiveLoadPlayWitness() => EditorApplication.update += Launch;
        public static void Run()
        {
            EditorSceneManager.OpenScene(CanonicalSceneAuthoring.Scenes[0]);
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Productive LOAD Play witness").AddComponent<ProductiveLoadPlayRunner>();
        }
    }

    public sealed class ProductiveLoadPlayRunner : MonoBehaviour
    {
        private readonly List<string> checks = new();
        private readonly List<string> samples = new()
        {
            "scene,fixture,phase,time,productive_request,nonproductive_request,total_request,total_allocation,productive_allocation,work_rate,heartbeat,at_risk,work"
        };
        private void Check(bool ok, string message)
        {
            checks.Add((ok ? "PASS " : "FAIL ") + message);
            if (!ok) throw new Exception(message);
        }
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 0;
            var run = Run();
            Exception failure = null;
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception e) { failure = e; break; }
                if (!more) break;
                yield return run.Current;
            }
            Directory.CreateDirectory(ProductiveLoadCapture.Evidence);
            File.WriteAllLines(ProductiveLoadCapture.Evidence + "/play-checks.txt", checks);
            File.WriteAllLines(ProductiveLoadCapture.Evidence + "/play-samples.csv", samples);
            if (failure != null) Debug.LogException(failure);
            else Debug.Log("ProductiveLoadPlayWitness PASS: actual FixedUpdate at 8x; human readability remains manual.");
            EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Run()
        {
            var style = AssetDatabase.LoadAssetAtPath<ConnectionDisplayStyle>("Assets/Prefabs/Connections/Display/DisplayStyle.asset");
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            foreach (bool contended in new[] { false, true })
            {
                Time.timeScale = 0;
                EditorSceneManager.LoadSceneInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                if (contended) ProductiveLoadCapture.Contended(); else ProductiveLoadCapture.Isolated();
                var h = FindFirstObjectByType<SimulationHost>();
                string fixture = contended ? "contended" : "isolated";
                Time.timeScale = 8;
                while (!h.RuntimeConnections.Any(a => a.Definition.LoaderAttack != null)) yield return null;
                var c = h.RuntimeConnections.Single(a => a.Definition.LoaderAttack != null);
                bool elevated = false, quiet = false;
                float spikeWork = 0;
                double deadline = Time.realtimeSinceStartupAsDouble + 30;
                Time.timeScale = 8;
                while ((!elevated || !quiet) && !c.IsComplete && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    bool isElevated = c.LoaderActivatedAtSeconds >= 0 && c.NonproductiveRequestedLoad > 0;
                    bool isQuiet = elevated && c.NonproductiveRequestedLoad == 0;
                    if ((!elevated && isElevated) || (!quiet && isQuiet))
                    {
                        var d = ConnectionGameplayDisplay.Map(c, style);
                        samples.Add(FormattableString.Invariant($"{h.gameObject.scene.name},{fixture},{(isElevated ? "elevated" : "quiet")},{h.SimulationTimeSeconds},{c.ProductiveRequestedLoad},{c.NonproductiveRequestedLoad},{c.DesiredLoad},{c.AllocatedLoad},{c.ProductiveAllocatedLoad},{c.ActualWorkRate},{d.productiveSpeed},{c.AtRisk},{c.CompletedWork}"));
                        Check(c.ActualWorkRate > 0 && c.EffectiveWorkRateMultiplier == 1, fixture + " productive in both phases: " + scene);
                        if (isElevated)
                        {
                            elevated = true; spikeWork = c.CompletedWork;
                            Check(contended ? c.AllocatedLoad < c.DesiredLoad && d.productiveSpeed < 1 : Math.Abs(d.productiveSpeed - 1) < .001f && !c.AtRisk,
                                fixture + " heartbeat/risk follows actual satisfaction: " + scene);
                            if (contended) Check(h.RuntimeConnections.Single(a => a.ConnectionId == "peer").ActualWorkRate < 6, "spike slows competing connection");
                        }
                        else { quiet = true; Check(c.CompletedWork > spikeWork, "WORK continues through full elevated interval: " + scene); }
                    }
                    yield return null;
                }
                Check(elevated && quiet, "observed elevated and quiet phases: " + fixture + "/" + scene);
                h.Recorder.EndRun();
            }
            Time.timeScale = 0;
            EditorSceneManager.LoadSceneInPlayMode(CanonicalSceneAuthoring.Scenes[1], new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var natural = FindFirstObjectByType<SimulationHost>();
            var traffic = natural.GetComponent<ConnectionTrafficDirector>();
            traffic.RandomizeSeed = false; traffic.Seed = 1745817519;
            FragilityWitness.Set(natural.GetComponent<CompanyOperationsDirector>(), "mode", CompanyOperationsMode.ProceduralShift);
            natural.ResetSimulation();
            Check(traffic.LegitimateWorkloadMultiplier == 1.5f && traffic.AutoGenerationEnabled && traffic.HostileGenerationEnabled && natural.ShiftEnabled && natural.IntegrityEnabled, "natural Advanced seed uses ordinary tuning and systems");
            int policy = 0, concessions = 0;
            Time.timeScale = 8;
            double end = Time.realtimeSinceStartupAsDouble + 180;
            while (!natural.RunEnded && natural.SimulationTimeSeconds < 600 && Time.realtimeSinceStartupAsDouble < end)
            {
                if (policy == 0 && natural.SimulationTimeSeconds >= 6) { natural.TrySetApiPurpose("product-lookup", out _); natural.TrySetCachePurpose("product-lookup", out _); policy++; }
                var overlay = FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                if (overlay != null && overlay.IsOpen) { overlay.DismissFromEscape(); concessions++; }
                yield return null;
            }
            Time.timeScale = 0;
            Check(natural.RunEnded, "natural Advanced seed reaches ordinary ending");
            natural.Recorder.EndRun();
            var log = natural.Recorder.CurrentLog;
            int excessSamples = log.snapshots.Sum(s => s.connections.Count(c => c.nonproductiveRequestedLoad > 0));
            Check(log.snapshots.Count > 0 && log.snapshots.All(s => s.connections.All(c => c.hasProductiveLoadBreakdown)), "natural recording retains productive breakdown for all observed connections");
            using (var source = File.OpenRead(natural.Recorder.OutputPath))
            using (var dest = File.Create(ProductiveLoadCapture.Evidence + "/ConnectionsAdvanced-1745817519.json.gz"))
            using (var zip = new GZipStream(dest, System.IO.Compression.CompressionLevel.Optimal)) source.CopyTo(zip);
            File.WriteAllText(ProductiveLoadCapture.Evidence + "/natural-summary.txt", FormattableString.Invariant($"Advanced seed 1745817519; actual FixedUpdate at 8x; API/CACHE product-lookup at 6s; duel overlays conceded ({concessions}); {natural.SimulationTimeSeconds}s; ending={natural.Ending}; creditedWORK={natural.CreditedWork}; failureUnits={natural.BusinessFailureUnits}; connection snapshots with excess={excessSamples}.\n"));
        }
    }
}
