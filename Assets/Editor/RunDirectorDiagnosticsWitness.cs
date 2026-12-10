using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Deterministic no-intervention model observation, not Play Mode or human balance evidence.
    public static class RunDirectorDiagnosticsWitness
    {
        [MenuItem("Tools/Connections/Capture Run V0 Generated Diagnostics")]
        public static void Run()
        {
            const int runSeed = 1701;
            var rows = new List<string> {
                "topology,shift,run_seed,shift_seed,legitimate_mean_s,hostile_mean_s,event_gap_min_s,event_gap_max_s,credit_target,ordinary_arrivals,ordinary_admissions,event_requests,hostile_opportunities,hostile_activities,peak_active_connections,peak_requested_load,peak_load_shortfall,credit,credit_per_min,failed_jobs,failure_units,simulation_seconds,ending"
            };
            Observe("Assets/Scenes/Connections.unity", 1, RunTopologyPolicy.FixedSmall, runSeed, rows);
            Observe("Assets/Scenes/Connections.unity", 5, RunTopologyPolicy.FixedSmall, runSeed, rows);
            Observe("Assets/Scenes/ConnectionsAdvanced.unity", 5, RunTopologyPolicy.FixedAdvanced, runSeed, rows);
            string directory = "Docs/Review/ConnectionsEmploymentRunV0";
            Directory.CreateDirectory(directory);
            File.WriteAllLines(directory + "/diagnostics.csv", rows);
            Debug.Log("Run V0 generated diagnostics written: " + directory + "/diagnostics.csv");
        }

        private static void Observe(string scene, int shift, RunTopologyPolicy policy, int runSeed,
            List<string> rows)
        {
            EditorSceneManager.OpenScene(scene);
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var traffic = host.GetComponent<ConnectionTrafficDirector>();
            var company = host.GetComponent<CompanyOperationsDirector>();
            var config = new RunConfiguration { topologyPolicy = policy };
            ShiftSettings settings = RunDirector.Resolve(config, runSeed, shift);
            traffic.SetRunDemand(settings.legitimateMeanSeconds, settings.hostileMeanSeconds,
                settings.shiftSeed);
            host.SetShiftWorkTarget(settings.creditTarget);
            company.ApplyRunSettings(settings);
            host.ResetSimulation();
            int peakConnections = 0;
            float peakRequested = 0, peakShortfall = 0;
            while (!host.RunEnded && host.SimulationTimeSeconds < 480f)
            {
                host.StepSimulation(Time.fixedDeltaTime);
                int active = 0;
                foreach (LogicalConnectionState connection in host.RuntimeConnections)
                    if (connection.IsLive) active++;
                peakConnections = Math.Max(peakConnections, active);
                float requested = 0, shortfall = 0;
                foreach (NodeResources node in host.Nodes)
                {
                    requested += node.RequestedLoad;
                    shortfall += Math.Max(0f, node.RequestedLoad - node.AllocatedLoad);
                }
                peakRequested = Math.Max(peakRequested, requested);
                peakShortfall = Math.Max(peakShortfall, shortfall);
            }
            var result = host.Shift;
            string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
            rows.Add(string.Join(",", new[] {
                settings.topology.ToString(), shift.ToString(), runSeed.ToString(),
                settings.shiftSeed.ToString(), F(settings.legitimateMeanSeconds),
                F(settings.hostileMeanSeconds), F(settings.eventGapMinSeconds),
                F(settings.eventGapMaxSeconds), F(settings.creditTarget),
                traffic.BusinessDemand.arrived.ToString(), traffic.BusinessDemand.admitted.ToString(),
                company.GeneratedRequestCount.ToString(), traffic.HostileOpportunityCount.ToString(),
                traffic.HostileActivityCount.ToString(), peakConnections.ToString(),
                F(peakRequested), F(peakShortfall), F(result.credited),
                F(result.timeSeconds > 0 ? result.credited * 60 / result.timeSeconds : 0),
                result.failedJobs.ToString(), result.failures.ToString(), F(result.timeSeconds),
                host.RunEnded ? result.ending : "observation_limit" }));
        }
    }
}
