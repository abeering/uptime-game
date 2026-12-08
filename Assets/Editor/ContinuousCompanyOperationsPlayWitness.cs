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
    public static class ContinuousCompanyOperationsPlayWitness
    {
        private const string Pending = "Uptime.ContinuousCompanyOperationsPlay";
        static ContinuousCompanyOperationsPlayWitness() => EditorApplication.update += Launch;
        [MenuItem("Tools/Connections/Capture Continuous Company Operations Play Review")]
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
            new GameObject("Continuous company operations Play witness").AddComponent<ContinuousCompanyOperationsPlayRunner>();
        }
    }

    public sealed class ContinuousCompanyOperationsPlayRunner : MonoBehaviour
    {
        private const string Evidence = "Docs/Review/ConnectionsContinuousCompanyOperationsV0";
        private readonly List<string> summary = new() {
            "scene,seed,circumstance,simulation_seconds,ending,credit,legitimate_completions,business_failures,first_connection_seconds,first_ambient_seconds,company_events_announced,company_requests_generated,company_requests_admitted,company_requests_unresolved,last_company_dispatch_seconds,max_spawn_quiet_seconds,duel_concessions"
        };
        private readonly List<string> timeline = new() {
            "scene,seed,time_seconds,type,event_id,event_type_id,connection_id,credit,detail"
        };
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 0;
            Exception failure = null;
            var capture = Capture();
            while (true)
            {
                bool more;
                try { more = capture.MoveNext(); }
                catch (Exception error) { failure = error; break; }
                if (!more) break;
                yield return capture.Current;
            }
            Directory.CreateDirectory(Evidence);
            File.WriteAllLines(Evidence + "/play-summary.csv", summary);
            File.WriteAllLines(Evidence + "/play-timeline.csv", timeline);
            if (failure != null) Debug.LogException(failure);
            else Debug.Log("ContinuousCompanyOperationsPlayWitness PASS: actual generated Play Mode at 8x; human acceptance remains separate.");
            EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Capture()
        {
            foreach (var fixture in new[] {
                (CanonicalSceneAuthoring.Scenes[0], 961175309),
                (CanonicalSceneAuthoring.Scenes[1], 961175309),
                (CanonicalSceneAuthoring.Scenes[1], 1215891385) })
            {
                Time.timeScale = 0;
                EditorSceneManager.LoadSceneInPlayMode(fixture.Item1, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                var host = FindFirstObjectByType<SimulationHost>();
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                var company = host.GetComponent<CompanyOperationsDirector>();
                traffic.RandomizeSeed = false;
                traffic.Seed = fixture.Item2;
                CompanyShiftCompositionWitness.Set(company, "mode", CompanyOperationsMode.ProceduralShift);
                host.ResetSimulation();
                if (company.CurrentShiftPlan?.Events.Count != 20 || traffic.OpeningArrivalPolicy != BusinessOpeningArrivalPolicy.UniformWindow)
                    throw new Exception("Expected authored 20-event and uniform opening policies in generated Play Mode.");
                int concessions = 0, policy = 0;
                Time.timeScale = 8;
                double deadline = Time.realtimeSinceStartupAsDouble + 180;
                while (!host.RunEnded && host.SimulationTimeSeconds < 600 && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    if (policy == 0 && host.SimulationTimeSeconds >= 6)
                    {
                        host.TrySetApiPurpose("product-lookup", out _);
                        host.TrySetCachePurpose("product-lookup", out _);
                        policy++;
                    }
                    if (policy == 1 && host.SimulationTimeSeconds >= 95)
                    {
                        host.TrySetCachePurpose(company.CurrentShiftPlan.CircumstanceId == "financial-audit" ? "sales-export" : "product-lookup", out _);
                        policy++;
                    }
                    var overlay = FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                    if (overlay != null && overlay.IsOpen) { overlay.DismissFromEscape(); concessions++; }
                    yield return null;
                }
                Time.timeScale = 0;
                host.Recorder.EndRun();
                var log = host.Recorder.CurrentLog;
                var spawned = log.events.Where(e => e.type == "connection_spawned").ToArray();
                var ambient = log.events.FirstOrDefault(e => e.type == "business_demand_arrived");
                var generated = log.events.Where(e => e.type == "company_request_generated").ToArray();
                var admitted = log.events.Where(e => e.type == "company_request_admitted").ToArray();
                var resolutions = log.events.Where(e => e.type == "connection_resolved").ToArray();
                var companyIds = new HashSet<string>(admitted.Select(e => e.connectionId));
                int unresolved = companyIds.Count(id => !resolutions.Any(e => e.connectionId == id));
                double maxQuiet = 0;
                for (int i = 1; i < spawned.Length; i++) maxQuiet = Math.Max(maxQuiet, spawned[i].timeSeconds - spawned[i - 1].timeSeconds);
                string scene = host.gameObject.scene.name;
                summary.Add(FormattableString.Invariant($"{scene},{fixture.Item2},{company.CurrentShiftPlan.CircumstanceId},{host.SimulationTimeSeconds},{host.Ending},{host.CreditedWork},{host.WorkCreditCount},{host.LegitimateFailureCount},{spawned.FirstOrDefault()?.timeSeconds},{ambient?.timeSeconds},{log.events.Count(e => e.type == "company_instruction_executed" && e.companyOperation?.kind == "InstantMessage")},{generated.Length},{admitted.Length},{unresolved},{generated.LastOrDefault()?.timeSeconds},{maxQuiet},{concessions}"));
                foreach (var e in log.events.Where(e => e.type == "connection_spawned" || e.type == "business_demand_arrived" ||
                    e.type == "company_instruction_executed" && e.companyOperation?.kind == "InstantMessage" ||
                    e.type == "company_request_generated" || e.type == "company_request_admitted" ||
                    e.type == "business_work_credit" || e.type == "business_failure" || e.type == "shift_ended"))
                    timeline.Add(FormattableString.Invariant($"{scene},{fixture.Item2},{e.timeSeconds},{e.type},{e.companyEventId},{e.companyEventTypeId},{e.connectionId},{e.creditedWork},{e.resolutionReason}"));
                Directory.CreateDirectory(Evidence);
                using (var source = File.OpenRead(host.Recorder.OutputPath))
                using (var dest = File.Create(Evidence + "/" + scene + "-" + fixture.Item2 + ".json.gz"))
                using (var zip = new GZipStream(dest, System.IO.Compression.CompressionLevel.Optimal)) source.CopyTo(zip);
                yield return null;
            }
        }
    }
}
