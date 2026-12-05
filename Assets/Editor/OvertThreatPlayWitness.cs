using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class OvertThreatPlayWitness
    {
        private const string Pending = "Uptime.OvertThreatPlay";
        static OvertThreatPlayWitness() => EditorApplication.update += Launch;
        [MenuItem("Tools/Connections/Run Overt Threat Play Capture")]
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
            new GameObject("Overt threat Play witness").AddComponent<OvertThreatPlayRunner>();
        }
    }

    public sealed class OvertThreatPlayRunner : MonoBehaviour
    {
        private const string Evidence = "Docs/Review/ConnectionsOvertThreatsV1";
        private readonly List<string> summary = new List<string> {
            "scene,seed,company_mode,simulation_seconds,ending,credited_work,legitimate_successes,legitimate_failures,failure_units,hostile_completions,hostile_selected,temporal_infector_plans,temporal_carrier_plans,duel_concessions"
        };
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 0;
            Exception failure = null;
            var run = Capture();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception error) { failure = error; break; }
                if (!more) break;
                yield return run.Current;
            }
            Directory.CreateDirectory(Evidence);
            File.WriteAllLines(Evidence + "/play-summary.csv", summary);
            if (failure != null) Debug.LogException(failure);
            else Debug.Log("OvertThreatPlayWitness PASS: actual Play Mode FixedUpdate runs; human readability remains unverified.");
            EditorApplication.Exit(failure == null ? 0 : 1);
        }

        private IEnumerator Capture()
        {
            foreach (var fixture in new[] {
                (CanonicalSceneAuthoring.Scenes[0], 1701),
                (CanonicalSceneAuthoring.Scenes[1], 1061150862) })
            {
                Time.timeScale = 0;
                EditorSceneManager.LoadSceneInPlayMode(fixture.Item1,
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var host = FindFirstObjectByType<SimulationHost>();
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                var company = host.GetComponent<CompanyOperationsDirector>();
                traffic.RandomizeSeed = false;
                traffic.Seed = fixture.Item2;
                ThreatTuningWitness.Set(company, "mode", CompanyOperationsMode.ProceduralShift);
                host.ResetSimulation();
                Time.timeScale = 8;
                double deadline = Time.realtimeSinceStartupAsDouble + 180;
                int concessions = 0;
                while (!host.RunEnded && host.SimulationTimeSeconds < 600f &&
                    Time.realtimeSinceStartupAsDouble < deadline)
                {
                    var overlay = FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                    if (overlay != null && overlay.IsOpen)
                    {
                        overlay.DismissFromEscape();
                        concessions++;
                    }
                    yield return null;
                }
                Time.timeScale = 0;
                host.Recorder.EndRun();
                ConnectionsRunLog log = host.Recorder.CurrentLog;
                var resolutions = log.events.Where(e => e.type == "connection_resolved").ToArray();
                int successes = resolutions.Count(e => e.definition != null &&
                    !e.definition.isHostile && e.resolutionReason == "Completed");
                int failures = log.events.Count(e => e.type == "business_failure");
                int hostileCompletions = resolutions.Count(e => e.definition != null &&
                    e.definition.isHostile && e.resolutionReason == "Completed");
                int hostileSelected = log.events.Count(e => e.type == "hostile_activity_selected");
                int temporalInfectors = log.events.Count(e => e.type == "plan_queued" &&
                    e.generation != null && e.generation.hasInfector &&
                    e.generation.selectedKeywords != null &&
                    e.generation.selectedKeywords.Any(k => k.behaviorKind == "Spiking" ||
                        k.behaviorKind == "Overload" || k.behaviorKind == "Waving"));
                int temporalCarriers = log.events.Count(e => e.type == "plan_queued" &&
                    e.generation != null && e.generation.generationDecision ==
                    "AMBIENT_CARRIER_BEHAVIOR");
                summary.Add(FormattableString.Invariant($"{host.gameObject.scene.name},{fixture.Item2},ProceduralShift,{host.SimulationTimeSeconds},{host.Ending},{host.CreditedWork},{successes},{failures},{host.BusinessFailureUnits},{hostileCompletions},{hostileSelected},{temporalInfectors},{temporalCarriers},{concessions}"));
                if (File.Exists(host.Recorder.OutputPath))
                {
                    Directory.CreateDirectory(Evidence);
                    using (var source = File.OpenRead(host.Recorder.OutputPath))
                    using (var dest = File.Create(Evidence + "/" + host.gameObject.scene.name +
                        "-" + fixture.Item2 + ".json.gz"))
                    using (var zip = new GZipStream(dest, System.IO.Compression.CompressionLevel.Optimal))
                        source.CopyTo(zip);
                }
                if (log.snapshots.Count == 0 || log.run.seed != fixture.Item2)
                    throw new InvalidOperationException("Play Mode recording or seed missing.");
                yield return null;
            }
        }
    }
}
