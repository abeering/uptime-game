using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Deterministic host stepping for long-run diagnostics when the Editor cannot enter Play Mode.
    // It does not stand in for FixedUpdate, UI, sound, or a human operator.
    public static class ContinuousCompanyOperationsSimulationWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsContinuousCompanyOperationsV0";
        [MenuItem("Tools/Connections/Run Continuous Company Operations Long Simulation")]
        public static void Run()
        {
            Directory.CreateDirectory(Evidence);
            var summary = new List<string> {
                "scene,seed,circumstance,simulated_seconds,ending,credit,legitimate_completions,business_failures,failure_units,first_connection_seconds,first_ambient_seconds,company_events_announced,company_requests_generated,company_requests_admitted,company_completions,company_unresolved,last_company_dispatch_seconds,max_spawn_quiet_seconds,gaps_over_30s"
            };
            var timeline = new List<string> { "scene,seed,time_seconds,type,event_id,event_type_id,connection_id,credit,detail" };
            foreach (var fixture in new[] {
                (CanonicalSceneAuthoring.Scenes[0], 961175309),
                (CanonicalSceneAuthoring.Scenes[1], 961175309),
                (CanonicalSceneAuthoring.Scenes[1], 1215891385) })
            {
                EditorSceneManager.OpenScene(fixture.Item1);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                host.enabled = false;
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                var company = host.GetComponent<CompanyOperationsDirector>();
                traffic.RandomizeSeed = false;
                traffic.Seed = fixture.Item2;
                CompanyShiftCompositionWitness.Set(company, "mode", CompanyOperationsMode.ProceduralShift);
                host.ResetSimulation();
                host.Recorder.BeginRun();
                company.BeginRun();
                if (company.CurrentShiftPlan.Events.Count != 20) throw new Exception("Expected 20 planned company events.");
                int policy = 0;
                for (int step = 0; step < 30000 && !host.RunEnded; step++)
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
                    host.StepSimulation(.02f);
                }
                host.Recorder.EndRun();
                var log = host.Recorder.CurrentLog;
                var spawned = log.events.Where(e => e.type == "connection_spawned").ToArray();
                var ambient = log.events.FirstOrDefault(e => e.type == "business_demand_arrived");
                var generated = log.events.Where(e => e.type == "company_request_generated").ToArray();
                var admitted = log.events.Where(e => e.type == "company_request_admitted").ToArray();
                var resolutions = log.events.Where(e => e.type == "connection_resolved").ToArray();
                var companyIds = new HashSet<string>(admitted.Select(e => e.connectionId));
                int companyCompletions = resolutions.Count(e => companyIds.Contains(e.connectionId) && e.resolutionReason == "Completed");
                int unresolved = companyIds.Count(id => !resolutions.Any(e => e.connectionId == id));
                double maxQuiet = 0;
                int over30 = 0;
                for (int i = 1; i < spawned.Length; i++)
                {
                    double gap = spawned[i].timeSeconds - spawned[i - 1].timeSeconds;
                    maxQuiet = Math.Max(maxQuiet, gap);
                    if (gap > 30) over30++;
                }
                string scene = host.gameObject.scene.name;
                summary.Add(FormattableString.Invariant($"{scene},{fixture.Item2},{company.CurrentShiftPlan.CircumstanceId},{host.SimulationTimeSeconds},{host.Ending},{host.CreditedWork},{host.WorkCreditCount},{host.LegitimateFailureCount},{host.BusinessFailureUnits},{spawned.FirstOrDefault()?.timeSeconds},{ambient?.timeSeconds},{log.events.Count(e => e.type == "company_instruction_executed" && e.companyOperation?.kind == "InstantMessage")},{generated.Length},{admitted.Length},{companyCompletions},{unresolved},{generated.LastOrDefault()?.timeSeconds},{maxQuiet},{over30}"));
                foreach (var e in log.events.Where(e => e.type == "connection_spawned" || e.type == "business_demand_arrived" ||
                    e.type == "company_instruction_executed" && e.companyOperation?.kind == "InstantMessage" ||
                    e.type == "company_request_generated" || e.type == "company_request_admitted" ||
                    e.type == "business_work_credit" || e.type == "business_failure" || e.type == "shift_ended"))
                    timeline.Add(FormattableString.Invariant($"{scene},{fixture.Item2},{e.timeSeconds},{e.type},{e.companyEventId},{e.companyEventTypeId},{e.connectionId},{e.creditedWork},{e.resolutionReason}"));
            }
            File.WriteAllLines(Evidence + "/simulation-summary.csv", summary);
            File.WriteAllLines(Evidence + "/simulation-timeline.csv", timeline);
            Debug.Log("ContinuousCompanyOperationsSimulationWitness PASS: three ordinary scene configurations stepped without Play Mode.");
        }
    }
}
