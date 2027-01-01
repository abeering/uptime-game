using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // Small recipes around authoritative entity directors. The active slot only covers
    // dispatch; emitted participants remain independent after the recipe retires.
    public sealed partial class HostileActivityDirector
    {
        [Header("Coordinated attack events (experimental)")]
        [SerializeField] private bool coordinatedEventsEnabled;
        [SerializeField, Min(0f)] private float coordinatedEventWeight = 1f;
        [SerializeField, Min(0f)] private float formationEventWeight = 3f;
        [SerializeField, Min(0f)] private float backdoorEventWeight = 2f;
        [SerializeField, Min(0f)] private float reconEventWeight = 2f;
        [SerializeField, Min(0f)] private float convergingWeight = 1f;
        [SerializeField, Min(0f)] private float divergingWeight = 1f;
        [SerializeField, Min(0f)] private float staggeredWeight = 1f;
        [SerializeField, Range(0f, 1f)] private float credibleReconFollowupChance = .5f;
        [SerializeField, Range(0f, 1f)] private float reconProceedAfterKillChance = .5f;
        [SerializeField, Min(0f)] private float staggerMinSeconds = 2f;
        [SerializeField, Min(0f)] private float staggerMaxSeconds = 4f;
        [SerializeField, Min(0f)] private float backdoorFollowupMinSeconds = 1f;
        [SerializeField, Min(0f)] private float backdoorFollowupMaxSeconds = 3f;

        private sealed class AttackEvent
        {
            public string Id, Kind, Variant, Origin, Target, OtherTarget, WormId;
            public float SelectedAt, OpportunityDueAt, FollowupAt = -1f,
                SampledOffset;
            public int Opportunity, Emitted;
            public string OpeningFailure;
            public string Table, OpeningConnection;
            public NodeInfection InstalledCorruptor;
            public readonly List<string> Participants = new();
        }

        private AttackEvent activeAttack;
        private System.Random attackRandom;
        private int nextAttackId;
        public bool CoordinatedEventsEnabled { get => coordinatedEventsEnabled;
            set => coordinatedEventsEnabled = value; }
        public float CoordinatedEventWeight { get => coordinatedEventWeight;
            set => coordinatedEventWeight = Mathf.Max(0f, value); }
        public int ActiveAttackEventCount => activeAttack == null ? 0 : 1;

        public void CaptureAttackTuning(TrafficConfiguration record)
        {
            CaptureDatabaseAttackTuning(record);
            record.formationEventWeight = formationEventWeight;
            record.backdoorEventWeight = backdoorEventWeight;
            record.reconEventWeight = reconEventWeight;
            record.convergingWeight = convergingWeight;
            record.divergingWeight = divergingWeight;
            record.staggeredWeight = staggeredWeight;
            record.credibleReconFollowupChance = credibleReconFollowupChance;
            record.reconProceedAfterKillChance = reconProceedAfterKillChance;
            record.staggerMinSeconds = staggerMinSeconds;
            record.staggerMaxSeconds = staggerMaxSeconds;
            record.backdoorFollowupMinSeconds = backdoorFollowupMinSeconds;
            record.backdoorFollowupMaxSeconds = backdoorFollowupMaxSeconds;
        }

        private void ResetAttackEvents(int seed)
        {
            activeAttack = null;
            nextAttackId = 0;
            attackRandom = new System.Random(unchecked(seed ^ (int)0x4E73A1C9));
        }

        private float AttackRange(float min, float max) => Mathf.Max(0f, min) +
            (float)attackRandom.NextDouble() * Mathf.Max(0f, max - min);

        private void SelectAttackEvent(AmbientHostileActivityResult result, float atTime)
        {
            if (activeAttack != null)
            {
                result.Reason = "coordinated_slot_occupied";
                FallbackOrdinary(result, atTime);
                return;
            }
            float total = Mathf.Max(0f, formationEventWeight) +
                Mathf.Max(0f, backdoorEventWeight) + Mathf.Max(0f, reconEventWeight) +
                Mathf.Max(0f, corruptionEventWeight) + Mathf.Max(0f, sabotageEventWeight);
            if (total <= 0f)
            {
                result.Reason = "no_event_weight";
                FallbackOrdinary(result, atTime);
                return;
            }
            float roll = (float)attackRandom.NextDouble() * total;
            string kind = roll < formationEventWeight ? "formation" :
                roll < formationEventWeight + backdoorEventWeight ? "backdoor" :
                roll < formationEventWeight + backdoorEventWeight + reconEventWeight ? "recon" :
                roll < formationEventWeight + backdoorEventWeight + reconEventWeight + corruptionEventWeight ? "corruption" : "sabotage";
            string variant = null;
            if (kind == "formation")
            {
                float sum = Mathf.Max(0f, convergingWeight) +
                    Mathf.Max(0f, divergingWeight) + Mathf.Max(0f, staggeredWeight);
                if (sum > 0f)
                {
                    float v = (float)attackRandom.NextDouble() * sum;
                    variant = v < convergingWeight ? "converging" :
                        v < convergingWeight + divergingWeight ? "diverging" : "staggered";
                }
            }
            bool started;
            try { started = StartAttack(kind, variant, null, atTime, result); }
            catch (InvalidOperationException error)
            {
                started = false;
                result.Reason = "event_unavailable: " + error.Message;
            }
            if (!started)
            {
                host.Recorder?.RecordAttackEvent("attack_event_unavailable",
                    result.AttackEventId, kind, variant, host.SimulationTimeSeconds,
                    null, null, null, 0f, traffic.HostileOpportunityCount,
                    Array.Empty<string>(), 0, result.Reason,
                    opportunityDueAt: atTime);
                FallbackOrdinary(result, atTime);
            }
        }

        // One bounded fallback, never a retry loop over recipes or topologies.
        private void FallbackOrdinary(AmbientHostileActivityResult result, float atTime)
        {
            string eventReason = result.Reason;
            result.Activity = "ordinary";
            try { result.ConnectionPlan = PreferPlan(traffic.GenerateHostilePlan(atTime),
                result, atTime); }
            finally { result.Activity = "coordinated_event"; }
            if (result.ConnectionPlan != null)
                traffic.QueueSpawnPlan(result.ConnectionPlan, "coordinated_fallback_ordinary");
            result.Reason = eventReason + (result.ConnectionPlan == null ? ";fallback_unavailable" : ";fallback_ordinary");
        }

        // Editor/development command and witness seam. A forced recipe still obeys
        // topology, director and active-slot rules.
        public string ForceAttackEvent(string kind, string variant = null, string targetId = null)
        {
            if (random == null) ResetActivity(traffic.Seed);
            if (activeAttack != null) throw new InvalidOperationException("Coordinated event already active.");
            var result = new AmbientHostileActivityResult { Activity = "coordinated_event" };
            bool started;
            try { started = StartAttack(kind?.ToLowerInvariant(), variant?.ToLowerInvariant(),
                targetId, host.SimulationTimeSeconds, result); }
            catch (InvalidOperationException error)
            {
                started = false;
                result.Reason = "event_unavailable: " + error.Message;
            }
            if (!started)
            {
                host.Recorder?.RecordAttackEvent("attack_event_unavailable",
                    result.AttackEventId, kind, variant, host.SimulationTimeSeconds,
                    null, targetId, null, 0f, traffic.HostileOpportunityCount,
                    Array.Empty<string>(), 0, result.Reason);
                throw new InvalidOperationException(result.Reason ?? "Attack event unavailable.");
            }
            return result.EventId;
        }

        private bool StartAttack(string kind, string variant, string targetId,
            float atTime, AmbientHostileActivityResult result)
        {
            var item = new AttackEvent { Id = "attack-" + (++nextAttackId),
                Kind = kind, Variant = variant,
                SelectedAt = host.SimulationTimeSeconds, OpportunityDueAt = atTime,
                Opportunity = traffic.HostileOpportunityCount };
            result.AttackEventId = item.Id;
            if (kind == "formation")
            {
                if (variant != "converging" && variant != "diverging" &&
                    variant != "staggered") { result.Reason = "invalid_formation_variant"; return false; }
                if (!StartFormation(item, targetId, result)) return false;
            }
            else if (kind == "backdoor")
            {
                item.Variant = "worm_condition";
                if (!StartBackdoor(item, targetId, result)) return false;
            }
            else if (kind == "corruption" || kind == "sabotage")
            {
                if (!StartDatabaseAttack(item, targetId, result)) return false;
            }
            else if (kind == "recon")
            {
                ConnectionSpawnPlan scan = QueueReconnaissance(targetId, atTime,
                    result, coordinated: true);
                if (scan == null) { result.Reason = "scan_plan_unavailable"; return false; }
                result.ConnectionPlan = scan;
                result.AttackEventId = activeAttack?.Id;
                return true;
            }
            else { result.Reason = "unknown_event_type"; return false; }
            activeAttack = item;
            result.AttackEventId = item.Id;
            host.Recorder?.RecordAttackEvent("attack_event_selected", item.Id,
                item.Kind, item.Variant, item.SelectedAt, item.Origin, item.Target,
                item.OtherTarget, item.SampledOffset, item.Opportunity,
                item.Participants.ToArray(), item.Emitted, null,
                opportunityDueAt: item.OpportunityDueAt, tableId: item.Table);
            if (item.OpeningFailure != null)
                FinishAttack("abandoned", item.OpeningFailure,
                    host.SimulationTimeSeconds);
            else if (item.Kind == "formation" && item.FollowupAt < 0f)
                FinishAttack("dispatched", null, host.SimulationTimeSeconds);
            return true;
        }

        private bool StartFormation(AttackEvent item, string targetId,
            AmbientHostileActivityResult result)
        {
            if (host.Payloads == null) { result.Reason = "payload_director_unavailable"; return false; }
            var choices = new List<(NodeView origin, NodeView first, NodeView second)>();
            foreach (var entry in EligibleOrigins(false))
            {
                List<NodeView> targets = ReachableInternalTargets(entry.node);
                foreach (NodeView first in targets)
                {
                    if (targetId != null && !string.Equals(first.NodeId, targetId,
                        StringComparison.OrdinalIgnoreCase)) continue;
                    NodeView[] route = host.Payloads.RouteFor(entry.node, first);
                    if (route == null) continue;
                    if (item.Variant != "diverging") choices.Add((entry.node, first, first));
                    else foreach (NodeView second in targets)
                    {
                        if (second == first) continue;
                        NodeView[] other = host.Payloads.RouteFor(entry.node, second);
                        if (DivergingSharedPrefixLinks(route, other) > 0)
                            choices.Add((entry.node, first, second));
                    }
                }
            }
            if (choices.Count == 0) { result.Reason = "no_legal_formation_route"; return false; }
            var selected = choices[attackRandom.Next(choices.Count)];
            NodeView[] firstRoute = host.Payloads.RouteFor(selected.origin, selected.first);
            NodeView[] secondRoute = host.Payloads.RouteFor(selected.origin, selected.second);
            PayloadMotionProfile profile = attackRandom.NextDouble() < variablePayloadChance ?
                PayloadMotionProfile.Variable : PayloadMotionProfile.Steady;
            float[] firstTimes = SampleTravel(firstRoute, profile);
            float[] secondTimes = selected.first == selected.second ? (float[])firstTimes.Clone() :
                SampleTravel(secondRoute, profile);
            if (selected.first != selected.second)
            {
                int sharedLinks = DivergingSharedPrefixLinks(firstRoute, secondRoute);
                for (int hop = 0; hop < sharedLinks; hop++)
                    secondTimes[hop] = firstTimes[hop];
            }
            item.Origin = selected.origin.NodeId;
            item.Target = selected.first.NodeId;
            item.OtherTarget = selected.second.NodeId;
            PayloadState firstPayload = host.Payloads.Spawn(item.Target, profile,
                item.Origin, firstTimes);
            item.Participants.Add(firstPayload.Id);
            item.Emitted = 1;
            result.PayloadId = firstPayload.Id;
            result.OriginNodeId = item.Origin;
            result.TargetNodeId = item.Target;
            result.PayloadProfile = profile.ToString();
            if (item.Variant == "staggered")
            {
                float offset = AttackRange(staggerMinSeconds, staggerMaxSeconds);
                // The two arrivals must fit an existing interception window and leave
                // at least one fixed-step reaction margin.
                item.SampledOffset = Mathf.Min(offset,
                    Mathf.Max(0f, host.Payloads.InterceptWindowSeconds - 1f));
                item.FollowupAt = host.SimulationTimeSeconds + item.SampledOffset;
                pendingFormationTimes = secondTimes;
                pendingFormationProfile = profile;
            }
            else
            {
                try
                {
                    PayloadState secondPayload = host.Payloads.Spawn(item.OtherTarget,
                        profile, item.Origin, secondTimes);
                    item.Participants.Add(secondPayload.Id);
                    item.Emitted = 2;
                }
                catch (InvalidOperationException error)
                { item.OpeningFailure = "second_payload_unavailable: " + error.Message; }
            }
            return true;
        }

        private float[] pendingFormationTimes;
        private PayloadMotionProfile pendingFormationProfile;

        // A split needs two onward links after at least one shared physical link.
        // Prefix-only routes cannot qualify: one participant would stop at the split.
        private static int DivergingSharedPrefixLinks(NodeView[] first, NodeView[] second)
        {
            if (first == null || second == null) return 0;
            int commonNodes = 0;
            while (commonNodes < first.Length && commonNodes < second.Length &&
                first[commonNodes] == second[commonNodes]) commonNodes++;
            return commonNodes >= 2 && commonNodes < first.Length &&
                commonNodes < second.Length ? commonNodes - 1 : 0;
        }

        private float[] SampleTravel(NodeView[] route, PayloadMotionProfile profile)
        {
            var times = new float[route.Length - 1];
            for (int i = 0; i < times.Length; i++)
                times[i] = i == times.Length - 1 ?
                    AttackRange(host.Payloads.FinalHopMinSeconds,
                        host.Payloads.FinalHopMaxSeconds) :
                    profile == PayloadMotionProfile.Steady ? AttackRange(15f, 20f) :
                        AttackRange(7f, 25f);
            return times;
        }

        private bool StartBackdoor(AttackEvent item, string targetId,
            AmbientHostileActivityResult result)
        {
            if (host.Worms == null) { result.Reason = "worm_director_unavailable"; return false; }
            var choices = new List<(NodeView origin, NodeView target)>();
            foreach (var entry in EligibleOrigins(true))
                foreach (NodeView target in ReachableInternalTargets(entry.node))
                    if (targetId == null || string.Equals(target.NodeId, targetId,
                        StringComparison.OrdinalIgnoreCase))
                        choices.Add((entry.node, target));
            if (choices.Count == 0) { result.Reason = "no_reachable_internal_target"; return false; }
            var selected = choices[attackRandom.Next(choices.Count)];
            item.Origin = selected.origin.NodeId;
            item.Target = selected.target.NodeId;
            item.SampledOffset = AttackRange(backdoorFollowupMinSeconds,
                backdoorFollowupMaxSeconds);
            WormOutbreak worm = host.Worms.Spawn(item.Origin, WormEffect.Backdoor);
            item.WormId = worm.Id;
            item.Participants.Add(worm.Id);
            item.Emitted = 1;
            result.WormOutbreakId = worm.Id;
            result.WormEffect = WormEffect.Backdoor.ToString();
            result.OriginNodeId = item.Origin;
            result.TargetNodeId = item.Target;
            return true;
        }

        private void BeginReconAttack(ReconEvent recon, float atTime)
        {
            activeAttack = new AttackEvent { Id = recon.Id, Kind = "recon",
                Variant = !recon.FollowupSelected ? "no_followup" :
                    recon.Credible ? "credible" : "overt",
                Target = recon.Target, SelectedAt = host.SimulationTimeSeconds,
                OpportunityDueAt = atTime,
                Opportunity = traffic.HostileOpportunityCount, Emitted = 1 };
            activeAttack.Participants.Add(recon.ScanId);
            host.Recorder?.RecordAttackEvent("attack_event_selected", activeAttack.Id,
                activeAttack.Kind, activeAttack.Variant, activeAttack.SelectedAt, null,
                activeAttack.Target, null, followupDelaySeconds,
                activeAttack.Opportunity, activeAttack.Participants.ToArray(), 1, null,
                opportunityDueAt: activeAttack.OpportunityDueAt);
        }

        private void OnAttackConditionApplied(NodeCondition condition)
        {
            AttackEvent item = activeAttack;
            if (item == null || item.Kind != "backdoor" ||
                condition.Kind != ConditionKind.Backdoor ||
                condition.Target.View.NodeId != item.Target ||
                condition.SourceWormBranchId == null ||
                !condition.SourceWormBranchId.StartsWith(item.WormId + ".",
                    StringComparison.Ordinal)) return;
            if (item.FollowupAt >= 0f) return;
            item.FollowupAt = host.SimulationTimeSeconds + item.SampledOffset;
            host.Recorder?.RecordAttackEvent("attack_followup_scheduled", item.Id,
                item.Kind, item.Variant, host.SimulationTimeSeconds, item.Origin,
                item.Target, null, item.SampledOffset, item.Opportunity,
                item.Participants.ToArray(), item.Emitted, condition.SourceWormBranchId,
                item.FollowupAt, item.Target);
        }

        public float TimeToNextAttackBoundary(float now)
        {
            float next = activeAttack != null && activeAttack.FollowupAt >= 0f ?
                Mathf.Max(.000001f, activeAttack.FollowupAt - now) : float.PositiveInfinity;
            foreach (ReconEvent recon in events)
                if (recon.Coordinated && !recon.Retired && recon.FollowupAt >= 0f &&
                    recon.FollowupId == null)
                    next = Mathf.Min(next, Mathf.Max(.000001f, recon.FollowupAt - now));
            return next;
        }

        internal void TickAttackEvents(float now)
        {
            AttackEvent item = activeAttack;
            if (item == null) return;
            if (host.RunEnded) { FinishAttack("abandoned", "run_ended", now); return; }
            if (item.Kind == "corruption" || item.Kind == "sabotage")
            { TickDatabaseAttack(item, now); return; }
            if (item.Kind == "backdoor")
            {
                WormOutbreak outbreak = null;
                foreach (WormOutbreak candidate in host.Worms.Outbreaks)
                    if (candidate.Id == item.WormId) { outbreak = candidate; break; }
                if (item.FollowupAt < 0f)
                {
                    if (outbreak == null || outbreak.IsComplete)
                        FinishAttack("abandoned", "target_not_reached", now);
                    return;
                }
                if (now + .00001f < item.FollowupAt) return;
                NodeResources target = host.FindNodeResources(item.Target);
                NodeCondition condition = target == null ? null :
                    host.ConditionFor(target.View, ConditionKind.Backdoor);
                if (condition == null || condition.ExpiresAtSeconds <= now + .00001f)
                { FinishAttack("abandoned", "backdoor_unavailable", now); return; }
                try
                {
                    ConnectionSpawnPlan plan = traffic.GenerateTargetedInfectorPlan(now,
                        item.Target, InfectorSignature.HighLoad);
                    if (plan == null)
                    { FinishAttack("abandoned", "carrier_unavailable", now); return; }
                    plan = plan.ForEvent(item.Id);
                    traffic.QueueSpawnPlan(plan, "backdoor_followup");
                    FinishAttack("dispatched", null, now, plan.ConnectionId);
                }
                catch (InvalidOperationException error)
                { FinishAttack("abandoned", "carrier_unavailable: " + error.Message, now); }
            }
            else if (item.Kind == "formation" && item.Variant == "staggered" &&
                now + .00001f >= item.FollowupAt)
            {
                try
                {
                    PayloadState payload = host.Payloads.Spawn(item.Target,
                        pendingFormationProfile, item.Origin, pendingFormationTimes);
                    FinishAttack("dispatched", null, now, payload.Id);
                }
                catch (InvalidOperationException error)
                { FinishAttack("abandoned", "second_payload_unavailable: " + error.Message, now); }
            }
        }

        private void FinishAttack(string outcome, string reason, float now,
            string newParticipant = null)
        {
            AttackEvent item = activeAttack;
            if (item == null) return;
            if (newParticipant != null) { item.Participants.Add(newParticipant); item.Emitted++; }
            host.Recorder?.RecordAttackEvent("attack_event_retired", item.Id,
                item.Kind, item.Variant, now, item.Origin, item.Target,
                item.OtherTarget, item.SampledOffset, item.Opportunity,
                item.Participants.ToArray(), item.Emitted, reason ?? outcome,
                item.FollowupAt, outcome == "dispatched" ? item.Target : null, tableId: item.Table, infection: item.InstalledCorruptor);
            activeAttack = null;
            pendingFormationTimes = null;
        }

        private void OnAttackRunFinished()
        {
            if (activeAttack != null)
                FinishAttack("abandoned", "run_ended", host.SimulationTimeSeconds);
        }

        internal void RetireAttackForReset(float now)
        {
            if (activeAttack != null)
                FinishAttack("abandoned", "reset", now);
        }
    }
}
