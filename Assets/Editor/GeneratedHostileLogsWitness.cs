using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class GeneratedHostileLogsWitness
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly string[] Weights = { "blatantLogWeight", "recognizableLogWeight",
            "subtleLogWeight", "contextualLogWeight" };

        [MenuItem("Tools/Connections/Run Generated Hostile LOGS Witness")]
        public static void Run()
        {
            var vocabulary = ReadVocabulary();
            foreach (string scene in new[] { "Assets/Scenes/Connections.unity",
                "Assets/Scenes/ConnectionsAdvanced.unity" })
            {
                EditorSceneManager.OpenScene(scene);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                var traffic = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
                var recorder = UnityEngine.Object.FindFirstObjectByType<ConnectionsRunRecorder>();
                Check(host != null && traffic != null && recorder != null, scene + " bindings");
                traffic.AutoGenerationEnabled = false;
                traffic.RandomizeSeed = false;
                host.SetRunMode(ConnectionRunMode.Generated);
                Check((float)Get(traffic, "hostileLogReplacementChance") == .1f &&
                    (float)Get(traffic, Weights[0]) == 50f &&
                    (float)Get(traffic, Weights[1]) == 30f &&
                    (float)Get(traffic, Weights[2]) == 15f &&
                    (float)Get(traffic, Weights[3]) == 5f,
                    scene + " provisional Inspector settings");

                // Every eligible entry is independently replaceable, with its original slot.
                traffic.Seed = 701;
                Set(traffic, "hostileLogReplacementChance", 0f);
                traffic.ResetDirector();
                var baseline = Enumerable.Range(0, 70).Select(i =>
                    traffic.GenerateHostilePlan(i)).ToArray();
                Set(traffic, "hostileLogReplacementChance", 1f);
                traffic.ResetDirector();
                var all = Enumerable.Range(0, 70).Select(i =>
                    traffic.GenerateHostilePlan(i)).ToArray();
                int eligible = 0;
                for (int i = 0; i < all.Length; i++)
                    eligible += Compare(baseline[i], all[i], vocabulary, true);
                Check(eligible > 1300, scene + " full replacement sample size");
                foreach (ConnectionSpawnPlan plan in baseline)
                {
                    var profile = traffic.Profiles.Single(p => p.id == plan.ProfileId);
                    Check(plan.Operations.All(s => s.PlannedLogs.All(l =>
                        profile.operations.Any(source => source.logs.Any(original =>
                            original.Activity == l.Activity && original.Result == l.Result &&
                            original.WorkFraction == l.WorkFraction)))),
                        scene + " zero chance keeps ordinary schedules");
                }

                // A single positive difficulty weight must choose that category for each entry.
                for (int category = 0; category < Weights.Length; category++)
                {
                    for (int i = 0; i < Weights.Length; i++)
                        Set(traffic, Weights[i], i == category ? 1f : 0f);
                    traffic.ResetDirector();
                    for (int i = 0; i < 30; i++)
                    {
                        var plan = traffic.GenerateHostilePlan(i);
                        Compare(baseline[i], plan, vocabulary, true, category);
                    }
                }
                SetDefaultWeights(traffic);

                // Benign schedules and all non-LOGS generation decisions replay identically.
                Set(traffic, "hostileLogReplacementChance", 0f);
                traffic.ResetDirector();
                var benignZero = Enumerable.Range(0, 60).Select(i =>
                    traffic.GenerateBenignPlan(i)).ToArray();
                Set(traffic, "hostileLogReplacementChance", .1f);
                traffic.ResetDirector();
                var benignDefault = Enumerable.Range(0, 60).Select(i =>
                    traffic.GenerateBenignPlan(i)).ToArray();
                for (int i = 0; i < benignZero.Length; i++)
                {
                    CompareNonLogs(benignZero[i], benignDefault[i]);
                    Check(LogSignature(benignZero[i]) == LogSignature(benignDefault[i]),
                        scene + " benign log schedule " + i);
                }

                int plans = 0, withoutEvidence = 0, entries = 0, replaced = 0;
                var byDifficulty = new int[4];
                var byObjective = new Dictionary<string, int>();
                for (int sampleSeed = 0; sampleSeed < 10; sampleSeed++)
                {
                    traffic.Seed = 8000 + sampleSeed;
                    Set(traffic, "hostileLogReplacementChance", 0f);
                    traffic.ResetDirector();
                    var ordinary = Enumerable.Range(0, 180).Select(i =>
                        traffic.GenerateHostilePlan(i)).ToArray();
                    Set(traffic, "hostileLogReplacementChance", .1f);
                    traffic.ResetDirector();
                    var generated = Enumerable.Range(0, 180).Select(i =>
                        traffic.GenerateHostilePlan(i)).ToArray();
                    for (int i = 0; i < generated.Length; i++)
                    {
                        ConnectionSpawnPlan plan = generated[i];
                        int count = Compare(ordinary[i], plan, vocabulary, false,
                            -1, byDifficulty);
                        plans++; replaced += count;
                        if (count == 0) withoutEvidence++;
                        entries += plan.Operations.Sum(s => s.PlannedLogs.Length);
                        string objective = plan.GenerationTrace.objective + "/" +
                            (plan.GenerationTrace.selectedInfectionKind ?? "none");
                        byObjective[objective] = byObjective.TryGetValue(objective,
                            out int prior) ? prior + 1 : 1;
                    }
                    // Replay the same seed and verify all concrete evidence positions/content.
                    traffic.ResetDirector();
                    for (int i = 0; i < 180; i++)
                        Check(LogSignature(generated[i]) ==
                            LogSignature(traffic.GenerateHostilePlan(i)),
                            scene + " seeded evidence replay " + sampleSeed + "/" + i);
                }
                Check(withoutEvidence > 0 && replaced > plans &&
                    byObjective.Keys.Any(k => k.StartsWith("LOADER/")) &&
                    byObjective.Keys.Count(k => k.StartsWith("DELIVERY/")) >= 3,
                    scene + " ordinary streams, multiple clues, and objective coverage");
                Debug.Log($"GeneratedHostileLogsWitness {scene}: {plans} hostile plans, " +
                    $"{entries} eligible entries, {replaced} replacements, " +
                    $"{withoutEvidence} plans with none ({100f * withoutEvidence / plans:0.0}%). " +
                    $"blatant/recognizable/subtle/contextual = " +
                    $"{string.Join("/", byDifficulty)}. Objectives = " +
                    string.Join(", ", byObjective.OrderBy(k => k.Key)
                        .Select(k => k.Key + ":" + k.Value)));
                Check(traffic.GeneratePayloadLauncherPlan(0f).Operations.All(s =>
                    s.PlannedLogs.Length == 0), scene + " launcher has no existing log schedule");
                Check(traffic.GeneratePortScanPlan(0f, 1f, 20f, 10f).Operations.All(s =>
                    s.PlannedLogs.Length == 0), scene + " Port Scan has no existing log schedule");
                Check(traffic.GenerateDuelCarrierPlan(0f).Operations.All(s =>
                    s.PlannedLogs.Length == 0), scene + " Duel carrier has no existing log schedule");
                if (scene.EndsWith("Connections.unity", StringComparison.Ordinal))
                    CheckEmissionAndRecorder(host, traffic, recorder, vocabulary);
            }
            Debug.Log("GeneratedHostileLogsWitness PASS");
        }

        public static void RunRegressionSuite()
        {
            Run();
            PurposeLogsWitness.Run();
            OperationLogsWitness.Run();
            TrafficWitness.Run();
            RecorderWitness.Run();
            Debug.Log("GeneratedHostileLogsWitness regression suite PASS");
        }

        private static void CheckEmissionAndRecorder(SimulationHost host,
            ConnectionTrafficDirector traffic, ConnectionsRunRecorder recorder,
            Dictionary<string, int> vocabulary)
        {
            Set(traffic, "hostileLogReplacementChance", 1f);
            SetDefaultWeights(traffic);
            traffic.Seed = 1771;
            host.ResetSimulation();
            var travel = typeof(SimulationHost).GetField(
                "connectionTravelSecondsPerLink", Private);
            travel.SetValue(host, .000001f);
            recorder.BeginRun();
            ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(0f,
                InfectorStructure.Standard, InfectorSignature.None,
                infection: InfectionKind.PhantomLoad);
            Check(plan != null && plan.IsHostile && plan.Operations[0].PlannedLogs.Length > 0,
                "generated infector has suspicious planned entries");
            traffic.QueueSpawnPlan(plan);
            var queued = recorder.CurrentLog.events.Single(e => e.type == "plan_queued" &&
                e.connectionId == plan.ConnectionId);
            Check(queued.definition.operations[0].plannedLogs.Length ==
                plan.Operations[0].PlannedLogs.Length &&
                vocabulary.ContainsKey(queued.definition.operations[0].plannedLogs[0].activity),
                "recorder captures concrete planned suspicious entry");
            host.StepSimulation(.01f);
            var state = host.FindConnection(plan.ConnectionId);
            Check(state.EmittedLogs.Count == 0, "planned evidence is not emitted at arrival");
            for (int i = 0; i < 200 && state.EmittedLogs.Count == 0; i++)
                host.StepSimulation(.25f);
            Check(state.EmittedLogs.Count > 0 && !state.IsComplete,
                "suspicious evidence emits only after WORK progresses");
            EmittedConnectionLog first = state.EmittedLogs[0];
            Check(first.Activity == plan.Operations[first.OperationIndex]
                    .PlannedLogs[first.AuthoredIndex].Activity &&
                first.WorkThreshold <= state.CompletedWork &&
                recorder.CurrentLog.events.Any(e => e.type == "connection_log_emitted" &&
                    e.connectionId == plan.ConnectionId && e.logActivity == first.Activity),
                "recorder captures emitted suspicious entry at earned WORK milestone");
            int emitted = state.EmittedLogs.Count;
            Check(host.KillConnection(plan.ConnectionId), "kill generated infector");
            host.StepSimulation(100f);
            Check(state.EmittedLogs.Count == emitted,
                "killed generated infector emits no unearned evidence");
            Check(recorder.FlushAndExportForDiagnostics(),
                "generated evidence recording saved");
            ConnectionsRunLog saved = JsonUtility.FromJson<ConnectionsRunLog>(
                File.ReadAllText(recorder.OutputPath));
            Check(saved.events.Any(e => e.type == "plan_queued" &&
                    e.connectionId == plan.ConnectionId &&
                    e.definition.operations[0].plannedLogs[0].activity ==
                    plan.Operations[0].PlannedLogs[0].Activity) &&
                saved.events.Any(e => e.type == "connection_log_emitted" &&
                    e.connectionId == plan.ConnectionId && e.logActivity == first.Activity) &&
                saved.events.Count(e => e.type == "connection_log_emitted" &&
                    e.connectionId == plan.ConnectionId) == emitted,
                "saved JSON preserves concrete planned and earned suspicious entries");

            // The same concrete plan under BACKDOOR's existing 2x WORK factor earns
            // its first entry sooner; emission itself still follows WORK.
            host.ResetSimulation();
            recorder.BeginRun();
            host.ApplyCondition(host.FindNodeResources(plan.Target.NodeId),
                new ConditionPayload(ConditionKind.Backdoor, 45f));
            traffic.QueueSpawnPlan(plan);
            host.StepSimulation(.01f);
            var accelerated = host.FindConnection(plan.ConnectionId);
            Check(accelerated.EmittedLogs.Count == 0 &&
                accelerated.EffectiveWorkRateMultiplier == 2f,
                "accelerated plan waits for WORK despite active condition");
            for (int i = 0; i < 200 && accelerated.EmittedLogs.Count == 0; i++)
                host.StepSimulation(.25f);
            Check(accelerated.EmittedLogs.Count > 0 &&
                accelerated.EmittedLogs[0].Activity == first.Activity &&
                accelerated.EmittedLogs[0].TimeSeconds < first.TimeSeconds,
                "accelerated WORK earns the same evidence earlier");
            Debug.Log($"GeneratedHostileLogsWitness timing: first ordinary/2x entry at " +
                $"{first.TimeSeconds:0.##}/{accelerated.EmittedLogs[0].TimeSeconds:0.##} " +
                "simulation seconds for the same plan");
        }

        private static int Compare(ConnectionSpawnPlan ordinary, ConnectionSpawnPlan generated,
            Dictionary<string, int> vocabulary, bool all, int onlyCategory = -1,
            int[] counts = null)
        {
            CompareNonLogs(ordinary, generated);
            int replaced = 0;
            for (int operation = 0; operation < ordinary.Operations.Length; operation++)
            {
                var before = ordinary.Operations[operation].PlannedLogs;
                var after = generated.Operations[operation].PlannedLogs;
                Check(before.Length == after.Length, "log count retained");
                for (int entry = 0; entry < before.Length; entry++)
                {
                    Check(before[entry].WorkFraction == after[entry].WorkFraction,
                        "WORK milestone retained");
                    if (before[entry].Activity == after[entry].Activity &&
                        before[entry].Result == after[entry].Result)
                    { Check(!all, "full replacement did not replace entry"); continue; }
                    Check(vocabulary.TryGetValue(after[entry].Activity, out int category),
                        "replacement belongs to authored vocabulary");
                    Check(onlyCategory < 0 || category == onlyCategory,
                        "difficulty weight selects configured category");
                    if (counts != null) counts[category]++;
                    replaced++;
                }
            }
            return replaced;
        }

        private static void CompareNonLogs(ConnectionSpawnPlan a, ConnectionSpawnPlan b)
        {
            Check(a.ConnectionId == b.ConnectionId && a.ProfileId == b.ProfileId &&
                a.IsHostile == b.IsHostile && a.IdentityMode == b.IdentityMode &&
                a.IdentitySeed == b.IdentitySeed && a.Importance == b.Importance &&
                a.BusinessWorkValue == b.BusinessWorkValue &&
                a.Route.Select(n => n.NodeId).SequenceEqual(b.Route.Select(n => n.NodeId)) &&
                JsonUtility.ToJson(a.GenerationTrace) == JsonUtility.ToJson(b.GenerationTrace) &&
                a.Operations.Length == b.Operations.Length,
                "unrelated generation decisions unchanged");
            for (int i = 0; i < a.Operations.Length; i++)
            {
                var x = a.Operations[i]; var y = b.Operations[i];
                Check(x.Operation == y.Operation && x.TotalWork == y.TotalWork &&
                    x.DesiredLoad == y.DesiredLoad &&
                    x.EffectOnCompletion == y.EffectOnCompletion &&
                    x.InfectionPayload?.Kind == y.InfectionPayload?.Kind &&
                    x.Behaviors.Select(z => z.Id).SequenceEqual(y.Behaviors.Select(z => z.Id)),
                    "operation recipe unaffected by LOGS generation");
            }
        }

        private static string LogSignature(ConnectionSpawnPlan plan) =>
            string.Join("|", plan.Operations.SelectMany(s => s.PlannedLogs)
                .Select(l => $"{l.WorkFraction:R}:{l.Activity}:{l.Result}"));

        private static Dictionary<string, int> ReadVocabulary()
        {
            var field = typeof(ConnectionTrafficDirector).GetField("HostileEvidence",
                BindingFlags.Static | BindingFlags.NonPublic);
            var values = (IEnumerable)field.GetValue(null);
            var result = new Dictionary<string, int>();
            foreach (object value in values)
            {
                Type type = value.GetType();
                string activity = (string)type.GetField("Activity").GetValue(value);
                int difficulty = (int)type.GetField("Difficulty").GetValue(value);
                if (result.TryGetValue(activity, out int prior))
                    Check(prior == difficulty, "vocabulary activity has one difficulty");
                result[activity] = difficulty;
            }
            Check(result.Count >= 20, "initial authored evidence variety");
            return result;
        }

        private static object Get(object target, string name) =>
            target.GetType().GetField(name, Private).GetValue(target);
        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);
        private static void SetDefaultWeights(ConnectionTrafficDirector traffic)
        {
            Set(traffic, Weights[0], 50f); Set(traffic, Weights[1], 30f);
            Set(traffic, Weights[2], 15f); Set(traffic, Weights[3], 5f);
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("GeneratedHostileLogsWitness: " + message);
        }
    }
}
