using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class AttackEventWitness
    {
        [MenuItem("Tools/Connections/Run Attack Event Comparison")]
        public static void Compare()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            SimulationHost host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            ConnectionTrafficDirector traffic = host.GetComponent<ConnectionTrafficDirector>();
            HostileActivityDirector activity = host.GetComponent<HostileActivityDirector>();
            ConnectionsRunRecorder recorder = host.Recorder;
            var settings = new SerializedObject(host);
            settings.FindProperty("shiftEnabled").boolValue = false;
            settings.FindProperty("integrityTuning.enabled").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            traffic.RandomizeSeed = false;
            traffic.AutoGenerationEnabled = true;
            traffic.HostileGenerationEnabled = true;
            host.SetRunMode(ConnectionRunMode.Generated);
            // Edit Mode scene loading does not call this runtime subscription.
            var duelOnEnable = typeof(ConnectionsDuelDirector).GetMethod("OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var duelOnDisable = typeof(ConnectionsDuelDirector).GetMethod("OnDisable",
                BindingFlags.Instance | BindingFlags.NonPublic);
            duelOnEnable.Invoke(host.GetComponent<ConnectionsDuelDirector>(), null);
            float sceneMean = traffic.HostileMeanIntervalSeconds;
            var csv = new StringBuilder("scene,seed,configuration,hostile_mean,observed_seconds,opportunities,event_selections,event_starts,event_fallbacks,event_participants,hostile_connections,payloads,worm_outbreaks,emitted_entities,direct_duels,connection_duels,descendant_connections,descendant_payloads,quiet_gaps_30s,peak_hostile_entities,infections,conditions,health\n");
            foreach (string scene in new[] { "Small", "Advanced" })
            foreach (int seed in new[] { 1701, 1702, 3141, 9001 })
                foreach (string configuration in new[] { "ordinary", "coordinated", "volume_control" })
                {
                    if (scene == "Advanced" && seed == 1701 && configuration == "ordinary")
                    {
                        duelOnDisable.Invoke(host.GetComponent<ConnectionsDuelDirector>(), null);
                        EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
                        host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                        traffic = host.GetComponent<ConnectionTrafficDirector>();
                        activity = host.GetComponent<HostileActivityDirector>();
                        recorder = host.Recorder;
                        settings = new SerializedObject(host);
                        settings.FindProperty("shiftEnabled").boolValue = false;
                        settings.FindProperty("integrityTuning.enabled").boolValue = false;
                        settings.ApplyModifiedPropertiesWithoutUndo();
                        traffic.RandomizeSeed = false;
                        traffic.AutoGenerationEnabled = true;
                        traffic.HostileGenerationEnabled = true;
                        host.SetRunMode(ConnectionRunMode.Generated);
                        duelOnEnable.Invoke(host.GetComponent<ConnectionsDuelDirector>(), null);
                        sceneMean = traffic.HostileMeanIntervalSeconds;
                    }
                    activity.CoordinatedEventsEnabled = configuration == "coordinated";
                    traffic.HostileMeanIntervalSeconds = configuration == "volume_control" ?
                        (scene == "Small" ? 42f : 23f) : sceneMean;
                    traffic.Seed = seed;
                    host.ResetSimulation();
                    recorder.BeginRun();
                    int peak = 0;
                    int observed = 0;
                    for (; observed < 180 && !host.RunEnded; observed++)
                    {
                        host.StepSimulation(1f);
                        int concurrent = host.RuntimeConnections.Count(c => c.IsHostile &&
                            (c.IsActive || c.IsConnecting)) +
                            host.Payloads.Payloads.Count(p => p.Phase != PayloadPhase.Resolved) +
                            host.Worms.Outbreaks.Sum(w => w.Branches.Count(b =>
                                b.Phase != WormPhase.Resolved));
                        peak = Math.Max(peak, concurrent);
                    }
                    RunEvent[] records = recorder.CurrentLog.events.ToArray();
                    RunEvent[] opportunities = records.Where(e =>
                        e.type == "hostile_opportunity").OrderBy(e => e.timeSeconds).ToArray();
                    int quiet = 0;
                    for (int i = 1; i < opportunities.Length; i++)
                        if (opportunities[i].scheduledSpawnTime -
                            opportunities[i - 1].scheduledSpawnTime >= 30f) quiet++;
                    int connections = records.Count(e => e.type == "connection_spawned" &&
                        e.definition != null && e.definition.isHostile);
                    int payloads = records.Count(e => e.type == "payload_created");
                    int worms = records.Count(e => e.type == "worm_outbreak_started");
                    string[] spawnedIds = records.Where(e => e.type == "connection_spawned" &&
                        e.definition != null && e.definition.isHostile)
                        .Select(e => e.connectionId).ToArray();
                    int descendantConnections = records.Count(e => e.type == "plan_queued" &&
                        !string.IsNullOrEmpty(e.parentConnectionId) &&
                        spawnedIds.Contains(e.connectionId));
                    int descendantPayloads = records.Where(e => e.type == "payload_spawner_attempt" &&
                        !string.IsNullOrEmpty(e.payloadId)).Select(e => e.payloadId).Distinct()
                        .Count(id => records.Any(e => e.type == "payload_created" && e.payloadId == id));
                    RunEvent[] selections = records.Where(e => e.type == "hostile_activity_selected" &&
                        e.hostileActivity == "coordinated_event").ToArray();
                    int eventParticipants = records.Where(e => e.hostileEventId != null &&
                        (e.type == "attack_event_selected" || e.type == "attack_event_retired" ||
                        e.type == "attack_followup_scheduled"))
                        .GroupBy(e => e.hostileEventId)
                        .Sum(group => group.Max(e => e.attackEmittedParticipants));
                    csv.Append(scene).Append(',').Append(seed).Append(',')
                        .Append(configuration).Append(',')
                        .Append(traffic.HostileMeanIntervalSeconds).Append(',')
                        .Append(observed).Append(',').Append(opportunities.Length).Append(',')
                        .Append(selections.Length).Append(',')
                        .Append(records.Count(e => e.type == "attack_event_selected")).Append(',')
                        .Append(selections.Count(e => e.reason != null &&
                            e.reason.Contains("fallback_"))).Append(',')
                        .Append(eventParticipants).Append(',')
                        .Append(connections).Append(',').Append(payloads).Append(',')
                        .Append(worms).Append(',').Append(connections + payloads + worms)
                        .Append(',').Append(records.Count(e => e.type == "duel_scheduled" &&
                            e.duelSource == "ambient_direct_duel")).Append(',')
                        .Append(records.Count(e => e.type == "duel_scheduled" &&
                            e.duelSource != null && e.duelSource.StartsWith("connection:")))
                        .Append(',').Append(descendantConnections).Append(',')
                        .Append(descendantPayloads).Append(',')
                        .Append(quiet).Append(',').Append(peak).Append(',')
                        .Append(records.Count(e => e.type == "infection_applied")).Append(',')
                        .Append(records.Count(e => e.type == "condition_applied")).Append(',')
                        .Append(host.Health.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        .Append('\n');
                    recorder.EndRun();
                }
            duelOnDisable.Invoke(host.GetComponent<ConnectionsDuelDirector>(), null);
            string path = Path.Combine(ConnectionsRunRecorder.LogDirectory,
                "attack-event-comparison.csv");
            Directory.CreateDirectory(ConnectionsRunRecorder.LogDirectory);
            File.WriteAllText(path, csv.ToString());
            Debug.Log("AttackEventComparison PASS: " + path + "\n" + csv);
        }

        [MenuItem("Tools/Connections/Run Attack Event Witness")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            SimulationHost host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            LegacyMechanicWitness.Configure(host);
            ConnectionTrafficDirector traffic = host.GetComponent<ConnectionTrafficDirector>();
            HostileActivityDirector activity = host.GetComponent<HostileActivityDirector>();
            ConnectionsRunRecorder recorder = host.Recorder;
            traffic.AutoGenerationEnabled = false;
            traffic.RandomizeSeed = false;
            host.SetRunMode(ConnectionRunMode.Generated);

            Reset(host, traffic, recorder);
            Check(!activity.CoordinatedEventsEnabled, "canonical default retains old ambient selector");
            string id = activity.ForceAttackEvent("formation", "converging", "DB");
            PayloadState[] pair = host.Payloads.Payloads.ToArray();
            Check(pair.Length == 2 && pair[0].FinalNode == pair[1].FinalNode &&
                pair[0].Route.SequenceEqual(pair[1].Route) &&
                pair[0].TravelSeconds.SequenceEqual(pair[1].TravelSeconds),
                "converging shares route and sampled timing");
            float arrival = Arrival(pair[0]);
            host.StepSimulation(arrival - 1f);
            Check(host.Payloads.TryIntercept(null, "DB", out _), "node-wide interception arms");
            host.StepSimulation(2f);
            Check(pair.All(p => p.Intercepted) &&
                host.Payloads.InterceptorAt(host.FindNodeResources("DB").View).CaughtCount == 2 &&
                host.Infections.Count == 0, "one interception catches both arrivals");
            Check(recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                e.hostileEventId == id && e.attackEmittedParticipants == 2 &&
                e.attackParticipantIds.Length == 2), "saved event participant provenance");

            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "converging", "DB");
            pair = host.Payloads.Payloads.ToArray();
            arrival = Arrival(pair[0]);
            host.StepSimulation(arrival - 1f);
            Check(host.Payloads.TryIntercept(pair[0].Id, "DB", out _),
                "targeted interception arms");
            host.StepSimulation(2f);
            Check(pair[0].Intercepted && !pair[1].Intercepted &&
                pair[1].EffectApplied, "targeted interception leaves second payload active");

            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "diverging");
            pair = host.Payloads.Payloads.ToArray();
            Check(pair.Length == 2 && pair[0].FinalNode != pair[1].FinalNode &&
                pair[0].Route[0] == pair[1].Route[0] &&
                pair[0].Route[1] == pair[1].Route[1] &&
                pair[0].TravelSeconds[0] == pair[1].TravelSeconds[0] &&
                pair.All(p => Physical(host, p.Route)),
                "diverging has a real shared prefix and distinct legal destinations");
            CheckDivergingRoutes(host, traffic, activity, recorder, "Small");

            Set(activity, "staggerMinSeconds", 4f);
            Set(activity, "staggerMaxSeconds", 4f);
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "staggered", "DB");
            PayloadState first = host.Payloads.Payloads.Single();
            arrival = Arrival(first);
            host.StepSimulation(arrival - first.TravelSeconds.Last());
            Check(host.Payloads.TryIntercept(null, "DB", out _), "early intercept arms");
            host.StepSimulation(first.TravelSeconds.Last() + 4.5f);
            pair = host.Payloads.Payloads.ToArray();
            Check(pair.Length == 2 && pair[0].Intercepted && !pair[1].Intercepted,
                "early interception can miss the staggered arrival");
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "staggered", "DB");
            first = host.Payloads.Payloads.Single();
            arrival = Arrival(first);
            host.StepSimulation(arrival - .5f);
            Check(host.Payloads.TryIntercept(null, "DB", out _), "timed intercept arms");
            host.StepSimulation(5f);
            Check(host.Payloads.Payloads.Count == 2 &&
                host.Payloads.Payloads.All(p => p.Intercepted),
                "one correctly timed window catches both staggered payloads");

            Set(host.Worms, "tuning.propagationProbability", 1f);
            Reset(host, traffic, recorder);
            id = activity.ForceAttackEvent("backdoor", targetId: "DB");
            Advance(host, 70f);
            Check(recorder.CurrentLog.events.Any(e => e.type == "condition_applied" &&
                e.targetNodeId == "DB" && e.sourceWormBranchId != null) &&
                recorder.CurrentLog.events.Any(e => e.type == "plan_queued" &&
                e.source == "backdoor_followup" && e.hostileEventId == id),
                "actual intended-target BACKDOOR schedules a target-matched carrier");
            Check(activity.ActiveAttackEventCount == 0, "dispatched event frees slot");

            Reset(host, traffic, recorder);
            id = activity.ForceAttackEvent("backdoor", targetId: "DB");
            for (int second = 0; second < 70 &&
                activity.ActiveAttackEventCount > 0; second++)
                host.StepSimulation(1f);
            string carrierId = recorder.CurrentLog.events.First(e =>
                e.type == "plan_queued" && e.source == "backdoor_followup").connectionId;
            Advance(host, 3f);
            LogicalConnectionState carrier = host.FindConnection(carrierId);
            Check(carrier != null && carrier.IsHostile && carrier.IsLive &&
                carrier.EffectiveWorkRateMultiplier >= 2f,
                "event carrier uses ordinary BACKDOOR acceleration");
            Check(host.KillConnection(carrierId), "event carrier has ordinary kill response");
            Advance(host, 20f);
            Check(!recorder.CurrentLog.events.Any(e => e.type == "infection_applied" &&
                e.sourceConnectionId == carrierId),
                "killed carrier does not deliver infection");

            Reset(host, traffic, recorder);
            id = activity.ForceAttackEvent("backdoor", targetId: "DB");
            string origin = recorder.CurrentLog.events.Last(e =>
                e.type == "attack_event_selected").activityOriginNodeId;
            Check(host.Worms.TryIsolate(origin, null, out _), "containment isolates origin");
            host.StepSimulation(1f);
            Check(activity.ActiveAttackEventCount == 0 &&
                !recorder.CurrentLog.events.Any(e => e.source == "backdoor_followup") &&
                recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                    e.hostileEventId == id && e.reason == "target_not_reached"),
                "contained outbreak abandons follow-up");

            Set(host.Worms, "tuning.backdoorConditionSeconds", .5f);
            Set(activity, "backdoorFollowupMinSeconds", 3f);
            Set(activity, "backdoorFollowupMaxSeconds", 3f);
            Reset(host, traffic, recorder);
            id = activity.ForceAttackEvent("backdoor", targetId: "DB");
            Advance(host, 70f);
            Check(recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                e.hostileEventId == id && e.reason == "backdoor_unavailable") &&
                !recorder.CurrentLog.events.Any(e => e.source == "backdoor_followup"),
                "expired prerequisite abandons follow-up");

            Set(host.Worms, "tuning.backdoorConditionSeconds", 45f);
            Reset(host, traffic, recorder);
            id = activity.ForceAttackEvent("backdoor", targetId: "DB");
            for (int second = 0; second < 70 &&
                host.ConditionFor(host.FindNodeResources("DB").View,
                    ConditionKind.Backdoor) == null; second++)
                host.StepSimulation(1f);
            var ids = typeof(ConnectionTrafficDirector).GetField("shuffledIds",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var cursor = typeof(ConnectionTrafficDirector).GetField("nextIdIndex",
                BindingFlags.Instance | BindingFlags.NonPublic);
            cursor.SetValue(traffic, ((string[])ids.GetValue(traffic)).Length);
            Advance(host, 4f);
            Check(recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                e.hostileEventId == id && e.reason == "carrier_unavailable"),
                "ID admission failure abandons follow-up");

            activity.FollowupChance = 0f;
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("recon", targetId: "DB");
            Advance(host, 30f);
            Check(recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                e.attackEventVariant == "no_followup") &&
                !recorder.CurrentLog.events.Any(e => e.source == "recon_followup"),
                "reconnaissance may have no follow-up");

            activity.FollowupChance = 1f;
            foreach (bool credible in new[] { false, true })
            {
                Set(activity, "credibleReconFollowupChance", credible ? 1f : 0f);
                Reset(host, traffic, recorder);
                id = activity.ForceAttackEvent("recon", targetId: "DB");
                Advance(host, 35f);
                RunEvent followup = recorder.CurrentLog.events.FirstOrDefault(e =>
                    e.type == "plan_queued" && e.source == "recon_followup");
                Check(followup != null && followup.hostileEventId == id &&
                    followup.definition != null &&
                    followup.generation.generationDecision ==
                        (credible ? "DELIVERY_SUBTLE" : "DELIVERY_ANOMALOUS"),
                    "recon follow-up cover is " + (credible ? "credible" : "overt"));
            }

            Set(activity, "reconProceedAfterKillChance", 0f);
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("recon", targetId: "DB");
            string scan = recorder.CurrentLog.events.Last(e =>
                e.type == "recon_planned").scanConnectionId;
            host.StepSimulation(.1f);
            Check(host.KillConnection(scan), "scan can be killed");
            Advance(host, 9f);
            Check(!recorder.CurrentLog.events.Any(e => e.source == "recon_followup") &&
                recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                    e.reason == "scan_Killed"), "killed scan can abandon");
            Set(activity, "reconProceedAfterKillChance", 1f);
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("recon", targetId: "DB");
            scan = recorder.CurrentLog.events.Last(e => e.type == "recon_planned").scanConnectionId;
            host.StepSimulation(.1f);
            Check(host.KillConnection(scan), "second scan can be killed");
            Advance(host, 9f);
            Check(recorder.CurrentLog.events.Any(e => e.source == "recon_followup"),
                "killed scan can intentionally proceed");

            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "staggered", "DB");
            Check(activity.ActiveAttackEventCount == 1, "stagger holds one slot");
            host.ResetSimulation();
            Check(activity.ActiveAttackEventCount == 0 && host.Payloads.Payloads.Count == 0,
                "reset clears pending event and participants");
            Check(recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" &&
                e.reason == "reset"), "reset records pending-event retirement");

            activity.OrdinaryWeight = activity.ReconnaissanceWeight =
                activity.PayloadWeight = activity.WormWeight =
                activity.PayloadLauncherWeight = activity.DirectDuelWeight =
                activity.ConnectionDuelWeight = 0f;
            activity.CoordinatedEventsEnabled = true;
            activity.CoordinatedEventWeight = 1f;
            Reset(host, traffic, recorder);
            AmbientHostileActivityResult selected = activity.QueueAmbientActivity(0f);
            Check(selected.Activity == "coordinated_event" && selected.Succeeded &&
                selected.EventId != null && selected.EventAdmissionRoll >= 0f &&
                recorder.CurrentLog.events.Any(e => e.type == "attack_event_selected" &&
                    e.hostileEventId == selected.EventId),
                "existing opportunity selects and records one event");
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "staggered", "DB");
            AmbientHostileActivityResult occupied = activity.QueueAmbientActivity(0f);
            Check(occupied.Reason.StartsWith("coordinated_slot_occupied") &&
                activity.ActiveAttackEventCount == 1,
                "occupied slot uses one bounded ordinary fallback");
            activity.CoordinatedEventsEnabled = false;
            activity.OrdinaryWeight = 1f;
            Reset(host, traffic, recorder);
            AmbientHostileActivityResult disabled = activity.QueueAmbientActivity(0f);
            Check(disabled.Activity == "ordinary" && disabled.EventAdmissionRoll < 0f &&
                activity.ActiveAttackEventCount == 0,
                "disabled selector retains ordinary category behavior");

            activity.OrdinaryWeight = 5f;
            activity.ReconnaissanceWeight = 2f;
            activity.PayloadWeight = 2f;
            activity.WormWeight = 1f;
            activity.PayloadLauncherWeight = 1f;
            activity.DirectDuelWeight = .25f;
            activity.ConnectionDuelWeight = 1f;
            Reset(host, traffic, recorder);
            string[] oldSequence = Enumerable.Range(0, 8).Select(i =>
            {
                AmbientHostileActivityResult result = activity.QueueAmbientActivity(i);
                return result.Activity + ":" + result.ConnectionId + ":" +
                    result.PayloadId + ":" + result.WormOutbreakId;
            }).ToArray();
            activity.CoordinatedEventsEnabled = true;
            activity.CoordinatedEventWeight = 0f;
            Reset(host, traffic, recorder);
            string[] zeroWeightSequence = Enumerable.Range(0, 8).Select(i =>
            {
                AmbientHostileActivityResult result = activity.QueueAmbientActivity(i);
                return result.Activity + ":" + result.ConnectionId + ":" +
                    result.PayloadId + ":" + result.WormOutbreakId;
            }).ToArray();
            Check(oldSequence.SequenceEqual(zeroWeightSequence),
                "zero event weight preserves seeded ambient category and identities");
            activity.CoordinatedEventsEnabled = false;
            activity.CoordinatedEventWeight = 1f;

            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "converging", "DB");
            string signature = string.Join("/", host.Payloads.Payloads[0].Route.Select(n => n.NodeId)) +
                ":" + string.Join("/", host.Payloads.Payloads[0].TravelSeconds);
            Reset(host, traffic, recorder);
            activity.ForceAttackEvent("formation", "converging", "DB");
            string replay = string.Join("/", host.Payloads.Payloads[0].Route.Select(n => n.NodeId)) +
                ":" + string.Join("/", host.Payloads.Payloads[0].TravelSeconds);
            Check(signature == replay && host.Payloads.Payloads[0].Id == "x1",
                "seeded event replay reproduces route, timing and identity");

            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            traffic = host.GetComponent<ConnectionTrafficDirector>();
            activity = host.GetComponent<HostileActivityDirector>();
            traffic.AutoGenerationEnabled = false;
            host.SetRunMode(ConnectionRunMode.Generated);
            Check(activity.ActiveAttackEventCount == 0, "topology transition has no stale event");
            activity.ForceAttackEvent("formation", "diverging");
            pair = host.Payloads.Payloads.ToArray();
            Check(pair.Length == 2 && pair[0].FinalNode != pair[1].FinalNode &&
                pair.All(p => Physical(host, p.Route)),
                "Advanced topology supplies a valid diverging formation");
            CheckDivergingRoutes(host, traffic, activity, recorder, "Advanced");
            Debug.Log("AttackEventWitness PASS: formation timing, interception, BACKDOOR gates, " +
                "recon branches, admission, recorder linkage, selection, replay and reset.");
        }

        private static void Reset(SimulationHost host, ConnectionTrafficDirector traffic,
            ConnectionsRunRecorder recorder)
        {
            traffic.Seed = 1701;
            host.ResetSimulation();
            recorder.BeginRun();
        }

        private static void CheckDivergingRoutes(SimulationHost host,
            ConnectionTrafficDirector traffic, HostileActivityDirector activity,
            ConnectionsRunRecorder recorder, string scene)
        {
            var eligibility = typeof(HostileActivityDirector).GetMethod(
                "DivergingSharedPrefixLinks", BindingFlags.Static | BindingFlags.NonPublic);
            Check(eligibility != null, scene + " route eligibility seam exists");
            int rejectedPrefixes = 0;
            foreach (NodeResources origin in host.Nodes)
            foreach (NodeResources first in host.Nodes)
            foreach (NodeResources second in host.Nodes)
            {
                if (origin == first || origin == second || first == second) continue;
                NodeView[] a = host.Payloads.RouteFor(origin.View, first.View);
                NodeView[] b = host.Payloads.RouteFor(origin.View, second.View);
                if (a == null || b == null || a.Length == b.Length) continue;
                NodeView[] shortRoute = a.Length < b.Length ? a : b;
                NodeView[] longRoute = a.Length < b.Length ? b : a;
                if (!shortRoute.SequenceEqual(longRoute.Take(shortRoute.Length))) continue;
                Check((int)eligibility.Invoke(null, new object[] { a, b }) == 0,
                    scene + " rejects prefix-only route pair");
                rejectedPrefixes++;
            }
            Check(rejectedPrefixes > 0, scene + " contains prefix-only route pairs");
            foreach (int seed in new[] { 1701, 1702, 3141, 9001 })
            {
                traffic.Seed = seed;
                host.ResetSimulation();
                recorder.BeginRun();
                activity.ForceAttackEvent("formation", "diverging");
                PayloadState[] pair = host.Payloads.Payloads.ToArray();
                Check(pair.Length == 2 && pair[0].FinalNode != pair[1].FinalNode &&
                    pair.All(p => Physical(host, p.Route)),
                    scene + "/" + seed + " has two legal physical routes");
                int commonNodes = 0;
                while (commonNodes < pair[0].Route.Length &&
                    commonNodes < pair[1].Route.Length &&
                    pair[0].Route[commonNodes] == pair[1].Route[commonNodes]) commonNodes++;
                Check(commonNodes >= 2 && commonNodes < pair[0].Route.Length &&
                    commonNodes < pair[1].Route.Length &&
                    pair[0].Route[commonNodes] != pair[1].Route[commonNodes] &&
                    (int)eligibility.Invoke(null, new object[] { pair[0].Route, pair[1].Route }) ==
                        commonNodes - 1,
                    scene + "/" + seed + " has two distinct onward links");
                for (int hop = 0; hop < commonNodes - 1; hop++)
                    Check(pair[0].TravelSeconds[hop] == pair[1].TravelSeconds[hop],
                        scene + "/" + seed + " correlates every shared traversal");
                Check(pair.All(p => p.TravelSeconds.Last() >= host.Payloads.FinalHopMinSeconds &&
                    p.TravelSeconds.Last() <= host.Payloads.FinalHopMaxSeconds),
                    scene + "/" + seed + " preserves both ordinary final-hop durations");
            }
        }

        private static void Set(UnityEngine.Object target, string path, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(path).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static float Arrival(PayloadState payload) =>
            payload.EstablishSeconds * (payload.Route.Length - 1) +
            payload.TravelSeconds.Sum();

        private static void Advance(SimulationHost host, float seconds)
        {
            while (seconds > .00001f)
            {
                float step = Mathf.Min(1f, seconds);
                host.StepSimulation(step);
                seconds -= step;
            }
        }

        private static bool Physical(SimulationHost host, NodeView[] route)
        {
            for (int i = 0; i < route.Length - 1; i++)
                if (!host.PhysicalLinks.Any(edge =>
                    edge.View.NodeA == route[i] && edge.View.NodeB == route[i + 1] ||
                    edge.View.NodeB == route[i] && edge.View.NodeA == route[i + 1]))
                    return false;
            return route.Length > 1;
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("AttackEventWitness: " + message);
        }
    }
}
