using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class ConnectionTrafficDirector
    {
        [Header("Generated hostile LOGS (provisional)")]
        [SerializeField, Range(0f, 1f)] private float hostileLogReplacementChance = .1f;
        [SerializeField, Min(0f)] private float blatantLogWeight = 50f;
        [SerializeField, Min(0f)] private float recognizableLogWeight = 30f;
        [SerializeField, Min(0f)] private float subtleLogWeight = 15f;
        [SerializeField, Min(0f)] private float contextualLogWeight = 5f;

        private enum LogDifficulty { Blatant, Recognizable, Subtle, Contextual }

        private readonly struct Evidence
        {
            public readonly LogDifficulty Difficulty;
            public readonly string Activity, Result, Objective, OtherPurpose;
            public readonly InfectionKind? Infection;
            public readonly OperationKind? Operation;

            public Evidence(LogDifficulty difficulty, string activity, string result,
                string objective = null, InfectionKind? infection = null,
                OperationKind? operation = null, string otherPurpose = null)
            {
                Difficulty = difficulty; Activity = activity; Result = result;
                Objective = objective; Infection = infection;
                Operation = operation; OtherPurpose = otherPurpose;
            }

            public bool Fits(LogDifficulty difficulty, string objective, InfectionKind? infection,
                OperationKind operation, string claimedPurposeId) =>
                Difficulty == difficulty &&
                (Objective == null || Objective == objective) &&
                (!Infection.HasValue || Infection == infection) &&
                (!Operation.HasValue || Operation == operation) &&
                (OtherPurpose == null || OtherPurpose != claimedPurposeId);
        }

        // Fictional observations only. START/PREPARE do not assert that a completion effect occurred.
        // Each contextual line borrows an ordinary activity from a different business PURPOSE.
        private static readonly Evidence[] HostileEvidence =
        {
            new Evidence(LogDifficulty.Blatant, "denial.of.service.execute", "START", "LOADER"),
            new Evidence(LogDifficulty.Blatant, "attack.payload.prepare", "OK", "LOADER"),
            new Evidence(LogDifficulty.Blatant, "resource.attack.arm", "START", "LOADER"),
            new Evidence(LogDifficulty.Blatant, "malware.install", "START", "DELIVERY"),
            new Evidence(LogDifficulty.Blatant, "virus.deploy", "START", "DELIVERY"),
            new Evidence(LogDifficulty.Blatant, "attack.payload.prepare", "OK", "DELIVERY"),
            new Evidence(LogDifficulty.Blatant, "blackout.trigger.prepare", "START", "DELIVERY", InfectionKind.Blackout),
            new Evidence(LogDifficulty.Blatant, "spawner.seed.prepare", "START", "DELIVERY", InfectionKind.Spawner),
            new Evidence(LogDifficulty.Blatant, "payload.spawner.prepare", "START", "DELIVERY", InfectionKind.PayloadSpawner),
            new Evidence(LogDifficulty.Blatant, "backdoor.install", "START", "DELIVERY", InfectionKind.Backdoor),
            new Evidence(LogDifficulty.Blatant, "resource.drain.install", "START", "DELIVERY", InfectionKind.PhantomLoad),

            new Evidence(LogDifficulty.Recognizable, "security.policy.bypass", "OK"),
            new Evidence(LogDifficulty.Recognizable, "credentials.bulk.export", "START", "DELIVERY"),
            new Evidence(LogDifficulty.Recognizable, "service.shutdown.prepare", "START", "DELIVERY", InfectionKind.Blackout),
            new Evidence(LogDifficulty.Recognizable, "worker.capacity.override", "START", "LOADER"),
            new Evidence(LogDifficulty.Recognizable, "replica.scheduler.register", "START", "DELIVERY", InfectionKind.Spawner),
            new Evidence(LogDifficulty.Recognizable, "remote.access.grant", "START", "DELIVERY", InfectionKind.Backdoor),

            new Evidence(LogDifficulty.Subtle, "worker.pool.expand", "OK", "LOADER"),
            new Evidence(LogDifficulty.Subtle, "persistent.task.register", "OK", "DELIVERY"),
            new Evidence(LogDifficulty.Subtle, "session.scope.extend", "OK", "DELIVERY"),
            new Evidence(LogDifficulty.Subtle, "worker.rebalance.defer", "OK", "LOADER"),
            new Evidence(LogDifficulty.Subtle, "replica.interval.set", "OK", "DELIVERY", InfectionKind.Spawner),
            new Evidence(LogDifficulty.Subtle, "session.lease.extend", "OK", "DELIVERY", InfectionKind.Backdoor),

            new Evidence(LogDifficulty.Contextual, "receipt.fetch", "OK", operation: OperationKind.Read, otherPurpose: "order-submit"),
            new Evidence(LogDifficulty.Contextual, "inventory.stock.read", "OK", operation: OperationKind.Read, otherPurpose: "inventory-sync"),
            new Evidence(LogDifficulty.Contextual, "report.chunk.read", "OK", operation: OperationKind.Read, otherPurpose: "sales-export"),
            new Evidence(LogDifficulty.Contextual, "checkout.commit", "OK", operation: OperationKind.Write, otherPurpose: "order-submit"),
            new Evidence(LogDifficulty.Contextual, "inventory.reconcile", "OK", operation: OperationKind.Write, otherPurpose: "inventory-sync"),
            new Evidence(LogDifficulty.Contextual, "report.archive.write", "OK", operation: OperationKind.Write, otherPurpose: "sales-export"),
            new Evidence(LogDifficulty.Contextual, "cart.price.calculate", "OK", operation: OperationKind.Execute, otherPurpose: "cart-pricing"),
            new Evidence(LogDifficulty.Contextual, "login.challenge.verify", "OK", operation: OperationKind.Execute, otherPurpose: "customer-login"),
            new Evidence(LogDifficulty.Contextual, "report.aggregate.compute", "OK", operation: OperationKind.Execute, otherPurpose: "sales-export")
        };

        // This plan-local stream never advances recipe, schedule, identity or benign streams.
        // Future threat sophistication can tune evidence frequency and difficulty independently.
        private void ComposeHostileLogs(List<OperationStage> stages, string connectionId,
            string claimedPurposeId, string objective, InfectionKind? infection)
        {
            if (hostileLogReplacementChance <= 0f) return;
            float[] weights = { Mathf.Max(0f, blatantLogWeight),
                Mathf.Max(0f, recognizableLogWeight), Mathf.Max(0f, subtleLogWeight),
                Mathf.Max(0f, contextualLogWeight) };
            float total = weights[0] + weights[1] + weights[2] + weights[3];
            if (total <= 0f) return;
            var evidenceRandom = new System.Random(HostileLogSeed(seed, connectionId));
            for (int operationIndex = 0; operationIndex < stages.Count; operationIndex++)
            {
                OperationStage stage = stages[operationIndex];
                PlannedOperationLog[] original = stage.PlannedLogs;
                if (original.Length == 0) continue;
                var composed = new PlannedOperationLog[original.Length];
                for (int entryIndex = 0; entryIndex < original.Length; entryIndex++)
                {
                    PlannedOperationLog entry = original[entryIndex];
                    if (entry == null || evidenceRandom.NextDouble() >= hostileLogReplacementChance)
                    { composed[entryIndex] = entry; continue; }
                    double draw = evidenceRandom.NextDouble() * total;
                    int difficulty = 0;
                    while (difficulty < 3 && (draw -= weights[difficulty]) >= 0d) difficulty++;
                    var candidates = new List<Evidence>();
                    foreach (Evidence option in HostileEvidence)
                        if (option.Fits((LogDifficulty)difficulty, objective, infection,
                            stage.Operation, claimedPurposeId)) candidates.Add(option);
                    Evidence chosen = candidates[evidenceRandom.Next(candidates.Count)];
                    composed[entryIndex] = new PlannedOperationLog(entry.WorkFraction,
                        chosen.Activity, chosen.Result);
                }
                stages[operationIndex] = new OperationStage(stage.Operation, stage.TotalWork,
                    stage.DesiredLoad, stage.ActivityDescription, stage.EffectOnCompletion,
                    stage.Behaviors, stage.InfectionPayload, stage.ConditionPayload,
                    stage.LaunchSpec, composed, stage.IntendedDestination);
            }
        }

        private static int HostileLogSeed(int runSeed, string connectionId)
        {
            int hash = unchecked(runSeed ^ (int)0x4C4F4753);
            foreach (char character in connectionId)
                hash = unchecked((hash ^ character) * 16777619);
            return hash;
        }
    }
}
