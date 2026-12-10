using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // One hostile opportunity produces exactly one of these outcomes. Non-connection
    // identities stay distinct from connection plans in both scheduling and recording.
    public sealed class AmbientHostileActivityResult
    {
        public string Activity { get; internal set; }
        public float SelectionRoll { get; internal set; }
        public float EventAdmissionRoll { get; internal set; } = -1f;
        public ConnectionSpawnPlan ConnectionPlan { get; internal set; }
        public string ConnectionId => ConnectionPlan?.ConnectionId;
        public string EventId => AttackEventId ?? ConnectionPlan?.HostileEventId;
        public string AttackEventId { get; internal set; }
        public string PayloadId { get; internal set; }
        public string WormOutbreakId { get; internal set; }
        public string OriginNodeId { get; internal set; }
        public string TargetNodeId { get; internal set; }
        public string PayloadProfile { get; internal set; }
        public string WormEffect { get; internal set; }
        public int DuelId { get; internal set; }
        public string Reason { get; internal set; }
        internal HackerTargetDecision DirectiveDecision { get; set; }
        public bool Succeeded => ConnectionId != null || PayloadId != null ||
            WormOutbreakId != null || DuelId > 0;
    }

    // Chooses activity at the existing hostile opportunity; owns one short event lifecycle.
    public sealed partial class HostileActivityDirector : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private ConnectionTrafficDirector traffic;
        [SerializeField, Min(0f)] private float ordinaryWeight = 1f;
        [SerializeField, Min(0f)] private float reconnaissanceWeight;
        [SerializeField, Min(0f)] private float payloadWeight;
        [SerializeField, Min(0f)] private float wormWeight;
        [SerializeField, Min(0f)] private float payloadLauncherWeight;
        [SerializeField, Min(0f)] private float directDuelWeight;
        [SerializeField, Min(0f)] private float connectionDuelWeight;
        [SerializeField, Range(0f, 1f)] private float variablePayloadChance = .5f;
        [SerializeField, Range(0f, 1f)] private float scanJammedWormChance = .7f;
        [SerializeField, Range(0f, 1f)] private float backdoorWormChance;
        [SerializeField, Range(0f, 1f)] private float followupChance = .4f;
        [SerializeField, Min(0f)] private float followupDelaySeconds = 8f;
        [SerializeField, Min(.01f)] private float portScanLoad = 4f;
        [SerializeField, Min(.01f)] private float portScanWork = 28f;
        [SerializeField, Min(.01f)] private float portScannedSeconds = 20f;

        private sealed class ReconEvent
        {
            public string Id;
            public string Target;
            public string ScanId;
            public bool FollowupSelected;
            public float FollowupAt = -1f;
            public string FollowupId;
            public ConnectionResolution? ScanResolution;
            public ConnectionResolution? FollowupResolution;
            public bool Retired;
            public bool Coordinated;
            public bool Credible;
            public bool ProceedAfterKill;
        }

        private readonly List<ReconEvent> events = new();
        private System.Random random;
        private HackerDirectives directives;
        private int nextEventId;
        private bool visitingEvents;

        public float OrdinaryWeight { get => ordinaryWeight; set => ordinaryWeight = Mathf.Max(0f, value); }
        public float ReconnaissanceWeight { get => reconnaissanceWeight; set => reconnaissanceWeight = Mathf.Max(0f, value); }
        public float PayloadWeight { get => payloadWeight; set => payloadWeight = Mathf.Max(0f, value); }
        public float WormWeight { get => wormWeight; set => wormWeight = Mathf.Max(0f, value); }
        public float PayloadLauncherWeight { get => payloadLauncherWeight; set => payloadLauncherWeight = Mathf.Max(0f, value); }
        public float DirectDuelWeight { get => directDuelWeight; set => directDuelWeight = Mathf.Max(0f, value); }
        public float ConnectionDuelWeight { get => connectionDuelWeight; set => connectionDuelWeight = Mathf.Max(0f, value); }
        public float VariablePayloadChance { get => variablePayloadChance; set => variablePayloadChance = Mathf.Clamp01(value); }
        public float ScanJammedWormChance { get => scanJammedWormChance; set => scanJammedWormChance = Mathf.Clamp01(value); }
        public float BackdoorWormChance { get => backdoorWormChance; set => backdoorWormChance = Mathf.Clamp01(value); }
        public float FollowupChance { get => followupChance; set => followupChance = Mathf.Clamp01(value); }
        public float FollowupDelaySeconds { get => followupDelaySeconds; set => followupDelaySeconds = Mathf.Max(0f, value); }
        public float PortScanLoad => portScanLoad;
        public float PortScanWork => portScanWork;
        public float PortScannedSeconds => portScannedSeconds;
        public int ActiveReconnaissanceCount => events.Count;

        private void OnDisable()
        {
            if (host != null) host.ConnectionResolved -= OnConnectionResolved;
            if (host != null) host.ConditionApplied -= OnAttackConditionApplied;
            if (host != null) host.RunFinished -= OnAttackRunFinished;
        }

        public void ResetActivity(int seed)
        {
            if (host == null) host = GetComponent<SimulationHost>();
            if (traffic == null) traffic = GetComponent<ConnectionTrafficDirector>();
            if (host != null)
            {
                host.ConnectionResolved -= OnConnectionResolved;
                host.ConnectionResolved += OnConnectionResolved;
                host.ConditionApplied -= OnAttackConditionApplied;
                host.ConditionApplied += OnAttackConditionApplied;
                host.RunFinished -= OnAttackRunFinished;
                host.RunFinished += OnAttackRunFinished;
            }
            random = new System.Random(unchecked(seed ^ (int)0x7265636f));
            directives = GetComponent<HackerDirectives>();
            directives?.ResetDirective(seed);
            events.Clear();
            visitingEvents = false;
            nextEventId = 0;
            ResetAttackEvents(seed);
        }

        public AmbientHostileActivityResult QueueAmbientActivity(float atTime)
        {
            if (random == null) ResetActivity(traffic.Seed);
            float baseTotal = Mathf.Max(0f, ordinaryWeight) + Mathf.Max(0f, reconnaissanceWeight) +
                Mathf.Max(0f, payloadWeight) + Mathf.Max(0f, wormWeight) +
                Mathf.Max(0f, payloadLauncherWeight);
            baseTotal += Mathf.Max(0f, directDuelWeight) +
                Mathf.Max(0f, connectionDuelWeight);
            float eventWeight = coordinatedEventsEnabled ?
                Mathf.Max(0f, coordinatedEventWeight) : 0f;
            float total = baseTotal + eventWeight;
            var result = new AmbientHostileActivityResult();
            if (total <= 0f)
            {
                result.Activity = "none";
                result.Reason = "no_weighted_activity";
            }
            else
            {
                result.SelectionRoll = (float)random.NextDouble();
                if (eventWeight > 0f)
                    result.EventAdmissionRoll = (float)attackRandom.NextDouble();
                float choice = result.SelectionRoll * baseTotal;
                result.Activity = result.EventAdmissionRoll >= 0f &&
                    result.EventAdmissionRoll < eventWeight / total ?
                    "coordinated_event" : choice < ordinaryWeight ? "ordinary" :
                    choice < ordinaryWeight + reconnaissanceWeight ? "reconnaissance" :
                    choice < ordinaryWeight + reconnaissanceWeight + payloadWeight ?
                        "payload" :
                    choice < ordinaryWeight + reconnaissanceWeight + payloadWeight +
                        wormWeight ? "worm" :
                    choice < ordinaryWeight + reconnaissanceWeight + payloadWeight +
                        wormWeight + payloadLauncherWeight ? "payload_launcher" :
                    choice < baseTotal - connectionDuelWeight ? "direct_duel" :
                    "connection_duel";
                try
                {
                    switch (result.Activity)
                    {
                        case "ordinary":
                            result.ConnectionPlan = PreferPlan(traffic.GenerateHostilePlan(atTime), result, atTime);
                            if (result.ConnectionPlan != null)
                                traffic.QueueSpawnPlan(result.ConnectionPlan, "ambient_hostile");
                            else result.Reason = traffic.ConnectionIdsExhausted ?
                                "ids_exhausted" : "no_weighted_purpose";
                            break;
                        case "reconnaissance":
                            result.ConnectionPlan = QueueReconnaissance(null, atTime, result);
                            if (result.ConnectionPlan == null)
                                result.Reason = traffic.ConnectionIdsExhausted ?
                                    "ids_exhausted" : "no_scan_plan";
                            break;
                        case "payload":
                            SpawnAmbientPayload(result, atTime);
                            break;
                        case "worm":
                            SpawnAmbientWorm(result);
                            result.DirectiveDecision = directives?.Prefer(result.Activity, atTime, null, null, "propagating_worm");
                            break;
                        case "payload_launcher":
                            ConnectionSpawnPlan launcherPlan =
                                PreferPlan(traffic.GeneratePayloadLauncherPlan(atTime, overtBehavior: true), result, atTime, "fixed_launcher_destination");
                            if (launcherPlan != null)
                            {
                                traffic.QueueSpawnPlan(launcherPlan, "ambient_payload_launcher");
                                result.ConnectionPlan = launcherPlan;
                            }
                            else result.Reason = "ids_exhausted";
                            break;
                        case "direct_duel":
                            SpawnDirectDuel(result, atTime);
                            break;
                        case "connection_duel":
                            result.ConnectionPlan = PreferPlan(traffic.GenerateDuelCarrierPlan(atTime, overtBehavior: true), result, atTime);
                            if (result.ConnectionPlan != null)
                                traffic.QueueSpawnPlan(result.ConnectionPlan,
                                    "ambient_duel_carrier");
                            else result.Reason = "ids_exhausted";
                            break;
                        case "coordinated_event":
                            SelectAttackEvent(result, atTime);
                            break;
                    }
                }
                catch (InvalidOperationException error)
                {
                    result.Reason = "spawn_unavailable: " + error.Message;
                }
                if (result.ConnectionPlan != null)
                {
                    result.OriginNodeId = result.ConnectionPlan.Route[0].NodeId;
                    result.TargetNodeId = result.ConnectionPlan.Target.NodeId;
                }
            }
            if (result.DirectiveDecision == null && result.Activity != "coordinated_event")
                result.DirectiveDecision = directives?.Prefer(result.Activity, atTime,
                    host.FindNodeResources(result.TargetNodeId)?.View, null, result.Reason ?? "activity_unavailable");
            host.Recorder?.RecordHostileActivity(host.SimulationTimeSeconds, atTime,
                result, this);
            return result;
        }

        private ConnectionSpawnPlan PreferPlan(ConnectionSpawnPlan plan, AmbientHostileActivityResult result,
            float atTime, string unsupported = null)
        {
            if (directives == null) return plan;
            result.DirectiveDecision = directives.Prefer(result.Activity, atTime, plan?.Target,
                traffic.EligibleDirectiveTargets(plan), plan == null ? "no_plan" : unsupported,
                plan?.ConnectionId);
            return result.DirectiveDecision?.influenced == true ?
                traffic.RetargetHostilePlan(plan, result.DirectiveDecision.finalTarget) : plan;
        }

        private NodeView PreferNode(AmbientHostileActivityResult result, float atTime,
            NodeView ambient, List<NodeView> legal)
        {
            result.DirectiveDecision = directives?.Prefer(result.Activity, atTime, ambient, legal);
            return result.DirectiveDecision?.influenced == true ?
                host.FindNodeResources(result.DirectiveDecision.finalTarget).View : ambient;
        }

        private void SpawnDirectDuel(AmbientHostileActivityResult result, float atTime)
        {
            ConnectionsDuelDirector duels = host.GetComponent<ConnectionsDuelDirector>();
            if (duels == null)
            { result.Reason = "duel_unavailable"; return; }
            var targets = new List<NodeView>();
            foreach (NodeResources node in host.Nodes)
                if (node?.View != null && !IsAmbientOrigin(node.View.NodeId))
                    targets.Add(node.View);
            if (targets.Count == 0)
            { result.Reason = "no_internal_target"; return; }
            targets.Sort((a, b) => StringComparer.Ordinal.Compare(a.NodeId, b.NodeId));
            NodeView target = PreferNode(result, atTime, targets[random.Next(targets.Count)], targets);
            result.TargetNodeId = target.NodeId;
            if (duels.TrySchedule(target.NodeId, DuelVariant.CommandRace,
                duels.DefaultWarningSeconds, "ambient_direct_duel", out string reason))
                result.DuelId = duels.Current.Id;
            else result.Reason = reason;
        }

        private bool IsAmbientOrigin(string id)
        {
            foreach (AmbientOriginWeight entry in traffic.EffectiveAmbientOrigins)
                if (entry != null && string.Equals(entry.nodeId, id,
                    StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void SpawnAmbientPayload(AmbientHostileActivityResult result, float atTime)
        {
            if (host.Payloads == null)
            { result.Reason = "payload_director_unavailable"; return; }
            var origins = EligibleOrigins(requireWormAvailability: false);
            if (origins.Count == 0)
            { result.Reason = "no_reachable_internal_target"; return; }
            NodeView origin = ChooseOrigin(origins);
            var targets = ReachableInternalTargets(origin);
            NodeView target = PreferNode(result, atTime, targets[random.Next(targets.Count)], targets);
            PayloadMotionProfile profile = random.NextDouble() < variablePayloadChance ?
                PayloadMotionProfile.Variable : PayloadMotionProfile.Steady;
            result.OriginNodeId = origin.NodeId;
            result.TargetNodeId = target.NodeId;
            result.PayloadProfile = profile.ToString();
            result.PayloadId = host.Payloads.Spawn(target.NodeId, profile, origin.NodeId).Id;
        }

        private void SpawnAmbientWorm(AmbientHostileActivityResult result)
        {
            if (host.Worms == null)
            { result.Reason = "worm_director_unavailable"; return; }
            var origins = EligibleOrigins(requireWormAvailability: true);
            if (origins.Count == 0)
            { result.Reason = "no_available_ingress"; return; }
            NodeView origin = ChooseOrigin(origins);
            WormEffect effect = backdoorWormChance > 0f &&
                random.NextDouble() < backdoorWormChance ?
                WormEffect.Backdoor : random.NextDouble() < scanJammedWormChance ?
                WormEffect.ScanJammed : WormEffect.PortScanned;
            result.OriginNodeId = origin.NodeId;
            result.WormEffect = effect.ToString();
            result.WormOutbreakId = host.Worms.Spawn(origin.NodeId, effect).Id;
        }

        private List<(NodeView node, float weight)> EligibleOrigins(bool requireWormAvailability)
        {
            var result = new List<(NodeView, float)>();
            foreach (AmbientOriginWeight entry in traffic.EffectiveAmbientOrigins)
            {
                if (entry == null || entry.weight <= 0f) continue;
                NodeView node = host.FindNodeResources(entry.nodeId)?.View;
                if (node == null || requireWormAvailability &&
                    host.Worms.IsNodeIsolated(node)) continue;
                if (!requireWormAvailability && ReachableInternalTargets(node).Count == 0)
                    continue;
                result.Add((node, entry.weight));
            }
            return result;
        }

        private NodeView ChooseOrigin(List<(NodeView node, float weight)> choices)
        {
            float total = 0f;
            foreach (var choice in choices) total += choice.weight;
            float roll = (float)random.NextDouble() * total;
            foreach (var choice in choices)
            {
                roll -= choice.weight;
                if (roll < 0f) return choice.node;
            }
            return choices[choices.Count - 1].node;
        }

        private List<NodeView> ReachableInternalTargets(NodeView origin)
        {
            var visited = new HashSet<NodeView> { origin };
            var pending = new Queue<NodeView>();
            pending.Enqueue(origin);
            while (pending.Count > 0)
            {
                NodeView current = pending.Dequeue();
                foreach (PhysicalLinkReference edge in host.PhysicalLinks)
                {
                    NodeView next = edge?.View?.NodeA == current ? edge.View.NodeB :
                        edge?.View?.NodeB == current ? edge.View.NodeA : null;
                    if (next != null && visited.Add(next)) pending.Enqueue(next);
                }
            }
            var targets = new List<NodeView>();
            foreach (NodeView node in visited)
            {
                bool ingress = false;
                foreach (AmbientOriginWeight entry in traffic.EffectiveAmbientOrigins)
                    if (entry != null && string.Equals(entry.nodeId, node.NodeId,
                        StringComparison.OrdinalIgnoreCase)) { ingress = true; break; }
                if (!ingress) targets.Add(node);
            }
            targets.Sort((a, b) => StringComparer.Ordinal.Compare(a.NodeId, b.NodeId));
            return targets;
        }

        public ConnectionSpawnPlan QueuePortScan(string targetNodeId)
        {
            if (random == null) ResetActivity(traffic.Seed);
            ConnectionSpawnPlan plan = traffic.GeneratePortScanPlan(host.SimulationTimeSeconds,
                portScanLoad, portScanWork, portScannedSeconds, targetNodeId);
            if (plan != null) traffic.QueueSpawnPlan(plan, "manual_port_scan");
            return plan;
        }

        public ConnectionSpawnPlan QueueReconnaissance(string targetNodeId,
            float? atTime = null, AmbientHostileActivityResult ambientResult = null,
            bool coordinated = false)
        {
            if (random == null) ResetActivity(traffic.Seed);
            if (coordinated && activeAttack != null)
                throw new InvalidOperationException("Coordinated event already active.");
            float scheduled = atTime ?? host.SimulationTimeSeconds;
            ConnectionSpawnPlan scan = traffic.GeneratePortScanPlan(scheduled,
                portScanLoad, portScanWork, portScannedSeconds, targetNodeId,
                overtBehavior: atTime.HasValue);
            if (ambientResult != null) scan = PreferPlan(scan, ambientResult, scheduled);
            if (scan == null) return null;
            var item = new ReconEvent
            {
                Id = "recon-" + (++nextEventId), Target = scan.Target.NodeId,
                ScanId = scan.ConnectionId, FollowupSelected = random.NextDouble() < followupChance,
                Coordinated = coordinated,
                Credible = coordinated && random.NextDouble() < credibleReconFollowupChance,
                ProceedAfterKill = !coordinated || random.NextDouble() < reconProceedAfterKillChance
            };
            scan = scan.ForEvent(item.Id);
            traffic.QueueSpawnPlan(scan, atTime.HasValue ? "ambient_reconnaissance" : "explicit_reconnaissance");
            events.Add(item);
            if (coordinated) BeginReconAttack(item, scheduled);
            host.Recorder?.RecordReconnaissance("recon_planned", host.SimulationTimeSeconds,
                item.Id, item.Target, item.ScanId, item.FollowupSelected,
                followupDelaySeconds, null, null);
            return scan;
        }

        public void Tick(float now)
        {
            TickAttackEvents(now);
            visitingEvents = true;
            try
            {
                foreach (ReconEvent item in events)
                {
                    if (item.Retired || item.FollowupAt < 0f || item.FollowupId != null ||
                        now + .00001f < item.FollowupAt) continue;
                    try
                    {
                        ConnectionSpawnPlan plan = traffic.GenerateTargetedInfectorPlan(now,
                            item.Target, item.Coordinated ? item.Credible ?
                                InfectorSignature.None : InfectorSignature.HighLoad :
                                (InfectorSignature?)null);
                        if (plan == null)
                        {
                            RecordUnavailable(item, now, "no_plan");
                            continue;
                        }
                        plan = plan.ForEvent(item.Id);
                        traffic.QueueSpawnPlan(plan, "recon_followup");
                        item.FollowupId = plan.ConnectionId;
                        host.Recorder?.RecordReconnaissance("recon_followup_queued", now,
                            item.Id, item.Target, item.ScanId, true,
                            followupDelaySeconds, item.FollowupId, null);
                        if (item.Coordinated) FinishAttack("dispatched", null, now,
                            item.FollowupId);
                    }
                    catch (InvalidOperationException error)
                    {
                        RecordUnavailable(item, now, error.Message);
                    }
                }
            }
            finally { visitingEvents = false; RetireFinished(); }
        }

        private void RecordUnavailable(ReconEvent item, float now, string reason)
        {
            host.Recorder?.RecordReconnaissance("recon_followup_unavailable", now,
                item.Id, item.Target, item.ScanId, true,
                followupDelaySeconds, null, reason);
            item.Retired = true;
            if (item.Coordinated) FinishAttack("abandoned", reason, now);
        }

        private void OnConnectionResolved(LogicalConnectionState state,
            ConnectionResolution reason)
        {
            foreach (ReconEvent item in events)
            {
                if (item.Retired) continue;
                if (item.ScanId == state.ConnectionId && !item.ScanResolution.HasValue)
                {
                    item.ScanResolution = reason;
                    host.Recorder?.RecordReconnaissance("recon_scan_resolved",
                        host.SimulationTimeSeconds, item.Id, item.Target,
                        item.ScanId, item.FollowupSelected, followupDelaySeconds,
                        item.FollowupId, reason.ToString());
                    if (item.FollowupSelected)
                    {
                        if (item.Coordinated &&
                            (reason != ConnectionResolution.Completed &&
                             reason != ConnectionResolution.Killed ||
                             reason == ConnectionResolution.Killed &&
                             !item.ProceedAfterKill))
                        {
                            item.Retired = true;
                            FinishAttack("abandoned", "scan_" + reason, host.SimulationTimeSeconds);
                            continue;
                        }
                        item.FollowupAt = host.SimulationTimeSeconds + followupDelaySeconds;
                        if (item.Coordinated && activeAttack?.Id == item.Id)
                            activeAttack.FollowupAt = item.FollowupAt;
                        host.Recorder?.RecordReconnaissance("recon_followup_scheduled",
                            host.SimulationTimeSeconds, item.Id, item.Target,
                            item.ScanId, true, followupDelaySeconds, null,
                            reason.ToString(), item.FollowupAt);
                    }
                    else
                    {
                        item.Retired = true;
                        if (item.Coordinated) FinishAttack("no_followup", null,
                            host.SimulationTimeSeconds);
                    }
                }
                else if (item.FollowupId == state.ConnectionId &&
                    !item.FollowupResolution.HasValue)
                {
                    item.FollowupResolution = reason;
                    host.Recorder?.RecordReconnaissance("recon_followup_resolved",
                        host.SimulationTimeSeconds, item.Id, item.Target,
                        item.ScanId, true, followupDelaySeconds,
                        item.FollowupId, reason.ToString());
                    item.Retired = true;
                }
            }
            if (!visitingEvents) RetireFinished();
        }

        private void RetireFinished()
        {
            for (int i = events.Count - 1; i >= 0; i--)
                if (events[i].Retired) events.RemoveAt(i);
        }
    }
}
