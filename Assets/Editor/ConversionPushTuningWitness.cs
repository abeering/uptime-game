using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Paired Edit Mode observation at the recorded fifth-shift seed. Run Before on
    // the original recipe, then After on the proposed recipe; neither edits a scene.
    public static class ConversionPushTuningWitness
    {
        private const string Scene = "Assets/Scenes/ConnectionsAdvanced.unity";
        private const string Evidence = "Docs/Review/ConnectionsConversionPushTuning";
        private const int RunSeed = 835247259;
        private const int ShiftSeed = -859432796;
        private const int Seconds = 360;

        [MenuItem("Tools/Connections/Capture Conversion Push Before")]
        public static void Before() => Capture("before", 3, 2);

        [MenuItem("Tools/Connections/Capture Conversion Push After")]
        public static void After() => Capture("after", 2, 1);

        private static void Capture(string label, int checkouts, int carts)
        {
            Directory.CreateDirectory(Evidence);
            var rows = new System.Collections.Generic.List<string> {
                "recipe,hostiles,shift_seed,legitimate_mean_s,hostile_mean_s,credit_target,seconds,ending,conversion_starts,conversion_requests_admitted,conversion_noncacheable_planned_work,api_legitimate_requested_mean,api_legitimate_requested_peak,api_legitimate_allocated_mean,api_legitimate_shortfall_load_seconds,api_legitimate_shortfall_seconds,api_legitimate_longest_shortfall_seconds,api_total_shortfall_load_seconds,api_total_shortfall_seconds,interpush_gap_seconds,interpush_clear_seconds,completed_jobs,failed_jobs,important_failed_jobs,credit,credit_per_minute"
            };
            foreach (bool hostiles in new[] { false, true })
                rows.Add(Observe(label, hostiles, checkouts, carts));
            File.WriteAllLines(Path.Combine(Evidence, label + ".csv"), rows);
            Debug.Log("ConversionPushTuningWitness " + label + " PASS: " +
                Path.Combine(Evidence, label + ".csv"));
        }

        private static string Observe(string label, bool hostiles, int checkouts, int carts)
        {
            EditorSceneManager.OpenScene(Scene);
            SimulationHost host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            host.enabled = false;
            ConnectionTrafficDirector traffic = host.GetComponent<ConnectionTrafficDirector>();
            CompanyOperationsDirector company = host.GetComponent<CompanyOperationsDirector>();
            ConnectionsRunRecorder recorder = host.Recorder;
            var config = new RunConfiguration { randomizeRunSeed = false,
                fixedRunSeed = RunSeed, startingShiftNumber = 5,
                legitimateGrowth = .10f, hostileGrowth = .25f,
                eventGrowth = 0f, creditGrowth = .25f };
            ShiftSettings settings = RunDirector.Resolve(config, RunSeed, 5);
            Check(settings.shiftSeed == ShiftSeed && settings.topology == RunTopology.Advanced &&
                Mathf.Abs(settings.creditTarget - 1953.125f) < .001f,
                "recorded fifth-shift settings");
            Check(Mathf.Abs(traffic.LegitimateWorkloadMultiplier - 1.5f) < .0001f,
                "serialized Advanced workload multiplier is 1.5x");
            CheckRecipe(traffic, checkouts, carts);
            traffic.AutoGenerationEnabled = true;
            traffic.HostileGenerationEnabled = hostiles;
            traffic.SetRunDemand(settings.legitimateMeanSeconds,
                settings.hostileMeanSeconds, settings.shiftSeed);
            host.SetShiftWorkTarget(settings.creditTarget);
            company.ApplyRunSettings(settings);
            // Observation-only: retain actual WORK, deadlines and allocation, but
            // let both paired runs reach the same horizon without an early ending.
            Set(host, "shiftEnabled", false);
            Set(host, "integrityTuning.enabled", false);
            host.ResetSimulation();
            recorder.BeginRun();
            company.BeginRun();
            Check(company.CurrentShiftPlan.CircumstanceId == "product-launch" &&
                company.CurrentShiftPlan.Events.Count == 20,
                "recorded seed selects a 20-event Product Launch manifest");
            CompanyEventManifest[] conversion = company.CurrentShiftPlan.Record().events
                .Where(e => e.eventTypeId == "conversion-push").ToArray();
            NodeResources api = host.FindNodeResources("API");
            double requested = 0, allocated = 0, legitimateDeficit = 0, totalDeficit = 0;
            float peakRequested = 0f;
            int legitimateDeficitSeconds = 0, totalDeficitSeconds = 0;
            int currentDeficitStreak = 0, longestDeficitStreak = 0;
            int gapSeconds = 0, gapClearSeconds = 0, observed = 0;
            for (; observed < Seconds && !host.RunEnded; observed++)
            {
                host.StepSimulation(1f);
                float legitimateRequest = 0f, legitimateAllocation = 0f;
                foreach (LogicalConnectionState connection in host.RuntimeConnections)
                    if (!connection.IsHostile && connection.IsDemanding &&
                        connection.TargetResources == api)
                    {
                        legitimateRequest += connection.DesiredLoad;
                        legitimateAllocation += connection.AllocatedLoad;
                    }
                float shortfall = Mathf.Max(0f, legitimateRequest - legitimateAllocation);
                float totalShortfall = Mathf.Max(0f, api.RequestedLoad - api.AllocatedLoad);
                requested += legitimateRequest;
                allocated += legitimateAllocation;
                legitimateDeficit += shortfall;
                totalDeficit += totalShortfall;
                peakRequested = Mathf.Max(peakRequested, legitimateRequest);
                if (shortfall > .01f)
                {
                    legitimateDeficitSeconds++;
                    currentDeficitStreak++;
                    longestDeficitStreak = Math.Max(longestDeficitStreak, currentDeficitStreak);
                }
                else currentDeficitStreak = 0;
                if (totalShortfall > .01f) totalDeficitSeconds++;
                float at = host.SimulationTimeSeconds;
                for (int i = 1; i < conversion.Length; i++)
                    if (at > conversion[i - 1].lastTrafficAtSeconds &&
                        at < conversion[i].startsAtSeconds && at <= Seconds)
                    {
                        gapSeconds++;
                        if (shortfall <= .01f) gapClearSeconds++;
                        break;
                    }
            }
            RunEvent[] events = recorder.CurrentLog.events.ToArray();
            int started = events.Count(e => e.type == "company_instruction_executed" &&
                e.companyEventTypeId == "conversion-push" &&
                e.companyOperation?.kind == "InstantMessage");
            int admitted = events.Count(e => e.type == "company_request_admitted" &&
                e.companyEventTypeId == "conversion-push");
            double plannedNoncacheable = events.Where(e => e.type == "plan_queued" &&
                e.companyEventTypeId == "conversion-push" && e.definition != null)
                .Sum(e => e.definition.operations.Where(o => o.kind == "Write" ||
                    o.kind == "Execute").Sum(o => (double)o.totalWork));
            int importantFailed = host.BusinessFailures.Count(f =>
                f.Importance == BusinessImportance.Important);
            recorder.EndRun();
            string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
            return string.Join(",", new[] {
                label, hostiles ? "on" : "off", settings.shiftSeed.ToString(),
                F(settings.legitimateMeanSeconds), F(settings.hostileMeanSeconds),
                F(settings.creditTarget), observed.ToString(), host.Ending.ToString(),
                started.ToString(), admitted.ToString(), F(plannedNoncacheable),
                F(requested / Math.Max(1, observed)), F(peakRequested),
                F(allocated / Math.Max(1, observed)), F(legitimateDeficit),
                legitimateDeficitSeconds.ToString(), longestDeficitStreak.ToString(),
                F(totalDeficit), totalDeficitSeconds.ToString(), gapSeconds.ToString(),
                gapClearSeconds.ToString(), host.WorkCreditCount.ToString(),
                host.LegitimateFailureCount.ToString(), importantFailed.ToString(),
                F(host.CreditedWork), F(host.CreditedWork * 60 / Math.Max(1, observed)) });
        }

        private static void CheckRecipe(ConnectionTrafficDirector traffic, int checkouts, int carts)
        {
            CompanyEventPlan plan = CompanyBusinessEvents.Build("conversion-push", "check",
                50f, new System.Random(99), new PromotionalEmailSettings());
            CompanyEventInstruction[] requests = plan.Instructions.Where(i =>
                i.kind == CompanyInstructionKind.SpawnLegitimate).ToArray();
            Check(requests.Where(i => i.purposeId == "order-submit").Sum(i => i.quantity) == checkouts &&
                requests.Where(i => i.purposeId == "cart-pricing").Sum(i => i.quantity) == carts &&
                requests.Where(i => i.purposeId == "order-submit").All(i => i.importantChance == .75f) &&
                requests.Where(i => i.purposeId == "cart-pricing").All(i => i.importantChance == .5f) &&
                requests.Any(i => i.purposeId == "order-submit" && i.afterSeconds == 2f) &&
                requests.Where(i => i.purposeId == "order-submit" && i.afterSeconds != 2f)
                    .All(i => i.afterSeconds >= 15f && i.afterSeconds <= 52f) &&
                requests.Where(i => i.purposeId == "cart-pricing")
                    .All(i => i.afterSeconds >= 6f && i.afterSeconds <= 38f) &&
                plan.Instructions.Any(i => i.kind == CompanyInstructionKind.AcquireAmbientCap &&
                    i.capMeanSeconds == 60f) &&
                plan.Instructions.Any(i => i.kind == CompanyInstructionKind.ReleaseAmbientCap &&
                    i.afterSeconds == 55f) &&
                plan.Instructions.Any(i => i.kind == CompanyInstructionKind.InstantMessage),
                "Advanced Conversion Push composition, timing, importance and cap");
            CompanyEventPlan small = CompanyBusinessEvents.Build("conversion-push", "small",
                50f, new System.Random(99), new PromotionalEmailSettings(), CompanyContentVariant.Small);
            CompanyEventInstruction[] smallRequests = small.Instructions.Where(i =>
                i.kind == CompanyInstructionKind.SpawnLegitimate).ToArray();
            Check(smallRequests.Count(i => i.purposeId == "cart-pricing" &&
                i.quantity == 1 && i.importantChance == .5f) == 1 &&
                smallRequests.Count(i => i.purposeId == "order-submit" &&
                i.quantity == 1 && i.importantChance == .75f) == 1 &&
                smallRequests.Length == 2,
                "Small Conversion Push remains one cart and one checkout");
            ConnectionTrafficProfile checkout = traffic.Profiles.Single(p => p.id == "order-submit");
            ConnectionTrafficProfile cart = traffic.Profiles.Single(p => p.id == "cart-pricing");
            Check(checkout.eligibleTargetIds.SequenceEqual(new[] { "API" }) &&
                cart.eligibleTargetIds.SequenceEqual(new[] { "API" }) &&
                checkout.operations.Length == 2 &&
                checkout.operations[0].operation == OperationKind.Write &&
                checkout.operations[1].operation == OperationKind.Read &&
                cart.operations.Length == 1 && cart.operations[0].operation == OperationKind.Execute &&
                checkout.operations[0].meanWork == 120f &&
                checkout.operations[1].meanWork == 36f &&
                cart.operations[0].meanWork == 70f,
                "current API profile operation means and cacheable READ stage");
            Check(Mathf.Abs((checkouts * 120f + carts * 70f) *
                traffic.LegitimateWorkloadMultiplier - (checkouts == 3 ? 750f : 465f)) < .001f,
                "nominal noncacheable WORK at serialized 1.5x");
        }

        private static void Set(UnityEngine.Object target, string path, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(path).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Check(bool value, string message)
        { if (!value) throw new Exception("ConversionPushTuningWitness: " + message); }
    }
}
