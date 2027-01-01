using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class CorruptorWitness
    {
        public const string Evidence = "Docs/Review/ConnectionsCorruptorDbAttacksV1";
        private static readonly List<string> checks = new();
        private static void Check(bool ok, string message)
        { checks.Add((ok ? "PASS " : "FAIL ") + message); if (!ok) throw new Exception(message); }
        private static void Near(float actual, float expected, string label, float tolerance = .0003f) =>
            Check(Math.Abs(actual - expected) < tolerance, label + $" expected {expected:0.######}, observed {actual:0.######}");
        internal static SimulationHost Open(string scene = "Connections")
        {
            var h = InfrastructureWitness.Open(scene); h.DatabaseTuning.corruptorWearPerWork = 0;
            InfrastructureWitness.Set(h, "serviceTimeoutsEnabled", true);
            InfrastructureWitness.Set(h, "serviceTimeoutTolerance", 100f);
            return h;
        }
        internal static void Advance(SimulationHost h, float seconds)
        { for (float left = seconds; left > .00001f; left -= .02f) h.StepSimulation(Math.Min(.02f, left)); }
        internal static LogicalConnectionState Carrier(SimulationHost h, string id, string table = "inventory", OperationKind kind = OperationKind.Write,
            float work = .1f, string target = "DB") => InfrastructureWitness.Add(h, id, target, "inventory-sync", 2, work, kind,
                new DatabaseBehavior(tableId: table), true, new[] { new OperationStage(kind, work, 2, "Synchronizing inventory",
                    CompletionEffect.InfectionDelivery, payload: new InfectionPayload(InfectionKind.Corruptor, 0, 0),
                    databaseBehavior: new DatabaseBehavior(tableId: table)) });
        private static void Until(SimulationHost h, Func<bool> condition)
        { for (int i = 0; i < 1000 && !condition(); i++) Advance(h, .1f); Check(condition(), "bounded expected simulation boundary"); }
        private static void Clean(SimulationHost h, string target = "DB")
        {
            Check(h.StartClean(target, "clean " + target, out var session) == CleanStartResult.Started, "ordinary PID CLEAN starts");
            Check(h.SelectCleanPid(session.Processes.Single(p => p.CpuPercent >= 82).Pid, out _) == CleanSelectionResult.Success, "ordinary captured PID CLEAN succeeds");
        }
        [MenuItem("Tools/Connections/Run CORRUPTOR Witness")]
        public static void Run()
        {
            checks.Clear(); Directory.CreateDirectory(Evidence);
            try { Delivery(); WearAndMaintenance(); Independence(); Recipes(); RecipePrevention(); RealServiceWindows(); Binding(); }
            finally { File.WriteAllLines(Evidence + "/mechanical-checks.txt", checks); }
        }
        private static void Delivery()
        {
            foreach (OperationKind kind in Enum.GetValues(typeof(OperationKind)))
            {
                var h = Open(); var c = Carrier(h, "deliver1", kind: kind); Advance(h, .2f);
                var infection = h.CorruptorFor(c.TargetNode);
                Check(infection != null && infection.TableId == c.Routing.DatabaseAccess.Table.Id &&
                    infection.SourceConnectionId == c.ConnectionId && infection.SourceOperationIndex == 0, kind + " delivers to actual committed table with provenance");
                Check(infection.Payload.RequestedLoad == 0 && c.Resolution == ConnectionResolution.Completed, "covert infection persists after carrier completion with no LOAD");
                float applied = infection.AppliedAtSeconds; Carrier(h, "duplicate1", "orders"); Advance(h, .2f);
                Check(h.CorruptorFor(c.TargetNode) == infection && infection.AppliedAtSeconds == applied && infection.TableId == "inventory", "duplicate kind on another table neither retargets nor refreshes");
                Check(!h.KillConnection(c.ConnectionId) && h.CorruptorFor(c.TargetNode) == infection, "retired carrier cannot remove installed infection");
            }
            var integrityHost = Open(); var settings = new SerializedObject(integrityHost);
            settings.FindProperty("integrityTuning.enabled").boolValue = true; settings.ApplyModifiedPropertiesWithoutUndo(); integrityHost.ResetSimulation();
            var integrityCarrier = Carrier(integrityHost, "noIntegrity1"); float priorHealth = integrityHost.Health.Value; Advance(integrityHost, .2f);
            Check(integrityHost.Integrity.For(integrityCarrier.TargetResources).Value == 2, "successful CORRUPTOR has no immediate Integrity damage");
            Near(integrityHost.Health.Value, priorHealth, "successful CORRUPTOR has no immediate Health penalty");
            var host = Open(); var stopped = Carrier(host, "stopped1", work: 10); Advance(host, .1f);
            Check(host.KillConnection(stopped.ConnectionId), "carrier intercepted before completion"); Advance(host, 1);
            Check(host.Infections.Count == 0, "kill prevents CORRUPTOR installation");
            host = Open(); var read = Carrier(host, "cached1", kind: OperationKind.Read, work: 10);
            Advance(host, .1f); var table = read.Routing.DatabaseAccess.Table;
            Check(host.TrySetCachePurpose("inventory-sync", out _), "existing READ CACHE redirect accepted"); Advance(host, 3);
            Check(read.IsCached && read.Resolution == ConnectionResolution.Completed && host.Infections.Count == 0 && table.Efficiency == 1,
                "actual CACHE completion rejects CORRUPTOR without remote DB damage");
            Check(host.Recorder.CurrentLog.events.Any(e => e.type == "infection_rejected" && e.reason == "actual_db_table_required" && e.targetNodeId == "CACHE"), "CACHE rejection recorded at actual destination");
            var traffic = host.GetComponent<ConnectionTrafficDirector>();
            var forced = traffic.QueueProfile("inventory-sync", new ConnectionSpawnOverrides(ManualObjective.Delivery, InfectionKind.Corruptor));
            Check(forced.Operations.Last().InfectionPayload.Kind == InfectionKind.Corruptor && DatabaseSchema.IsDatabase(forced.Target), "forced existing-purpose generation creates eligible concrete DB carrier");
            bool rejected = false;
            try { traffic.QueueProfile("customer-login", new ConnectionSpawnOverrides(ManualObjective.Delivery, InfectionKind.Corruptor)); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "forced non-DB purpose rejects before queuing");
            host = Open(); traffic = host.GetComponent<ConnectionTrafficDirector>(); traffic.CorruptorWeight = 100;
            var ambient = Enumerable.Range(0, 30).Select(_ => traffic.GenerateInfectorPlanForWitness(0)).ToArray();
            Check(ambient.Any(p => p.Operations.Last().InfectionPayload.Kind == InfectionKind.Corruptor) &&
                ambient.Where(p => p.Operations.Last().InfectionPayload.Kind == InfectionKind.Corruptor).All(p => DatabaseSchema.IsDatabase(p.Target)),
                "opt-in ambient admission creates CORRUPTOR only for concrete DB plans");
        }
        private static void WearAndMaintenance()
        {
            var h = Open(); Carrier(h, "seed1"); Advance(h, .2f);
            var db = h.Databases[0]; var infected = db.FindTable("inventory"); var cause = h.CorruptorFor(db.Resources.View);
            h.DatabaseTuning.corruptorWearPerWork = .1f; h.DatabaseTuning.writeWearPerWork = .02f;
            float health = h.Health.Value; Advance(h, 1);
            Near(infected.Efficiency, 1, "idle infection has no degradation"); Near(db.Resources.InfectionRequestedLoad, 0, "idle infection has no independent LOAD");
            Near(h.Health.Value, health, "idle infection has no direct Health damage");
            var legitimate = InfrastructureWitness.Add(h, "legit1", purpose: "inventory-sync", kind: OperationKind.Write, work: 100);
            Advance(h, .2f); Near(infected.Efficiency, 1 - legitimate.CompletedWork * .12f, "legitimate productive WORK composes ordinary and CORRUPTOR wear once");
            Check(cause.CorruptorProductiveWork > 0 && cause.CorruptorWear > 0, "aggregated attributable productive wear retained");
            var hostile = InfrastructureWitness.Add(h, "extra1", purpose: "inventory-sync", kind: OperationKind.Write, work: 100,
                behavior: new DatabaseBehavior(.03f, tableId: "inventory"), hostile: true);
            float before = infected.Efficiency, firstWork = legitimate.CompletedWork;
            Advance(h, .2f);
            Near(infected.Efficiency, before - (legitimate.CompletedWork - firstWork) * .12f - hostile.CompletedWork * .15f, "hostile extra wear and ordinary/CORRUPTOR contributions compose once");
            Check(!h.TryStartVacuum(db.Resources.View, "inventory", out var blocked) && blocked.Contains("VACUUM BLOCKED") && db.Vacuum == null, "affected table refuses maintenance without allocation or job");
            Check(h.TryStartVacuum(db.Resources.View, "orders", out _), "other table VACUUM remains available"); h.TryCancelVacuum(db.Resources.View, out _);
            InfrastructureWitness.Efficiency(infected, 0); h.RefreshPayloadAllocations(); float work = legitimate.CompletedWork; Advance(h, .2f);
            Near(legitimate.DesiredLoad, 0, "zero infected table requests zero LOAD"); Near(legitimate.AllocatedLoad, 0, "zero table receives zero LOAD");
            Near(legitimate.CompletedWork, work, "zero infected table produces no WORK"); Check(legitimate.IsActive, "zero table retains ordinary waiting lifecycle/deadline");
            Clean(h); Near(infected.Efficiency, 0, "CLEAN removes cause without repairing accumulated damage");
            Check(h.CorruptorFor(db.Resources.View) == null && h.TryStartVacuum(db.Resources.View, "inventory", out _), "CLEAN unlocks real VACUUM");
            Advance(h, 20.1f); Check(infected.Efficiency > .9f && legitimate.CompletedWork > work, "atomic recovery restores productive demand and WORK");
            h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds);
            Check(h.Recorder.CurrentLog.events.Any(e => e.type == "infection_removed" && e.infectionTableId == "inventory" && e.corruptorProductiveWork > 0), "CLEAN removal records table and aggregated wear without per-step event spam");
            h = Open(); h.DatabaseTuning.vacuumWork = 6; db = h.Databases[0]; infected = db.FindTable("inventory");
            InfrastructureWitness.Efficiency(infected, .5f); h.TryStartVacuum(db.Resources.View, "inventory", out _); Advance(h, .5f);
            Carrier(h, "interrupt1"); Advance(h, .2f);
            Check(db.Vacuum == null && db.InterruptedVacuumTable == "inventory", "delivery immediately discards active maintenance progress");
            Near(infected.Efficiency, .5f, "interruption restores nothing"); Near(db.Resources.MaintenanceAllocatedLoad, 0, "interruption releases allocated LOAD");
            Check(InfrastructureReadout.Vacuum(db).Contains("VACUUM INTERRUPTED") && !InfrastructureReadout.Summary(h, db.Resources.View).Contains("INTERRUPTED") &&
                !InfrastructureReadout.Summary(h, db.Resources.View).Contains("BLOCKED"), "interruption retained for reopened SSH without infrastructure obstruction disclosure");
            Check(h.Recorder.CurrentLog.events.Any(e => e.type == "db_vacuum_interrupted" && e.infectionTableId == "inventory" && e.sourceConnectionId == "interrupt1" && e.database.vacuumCompletedWork > 0), "interrupt receipt links carrier, infection, table and discarded WORK");
            h = Open(); db = h.Databases[0]; InfrastructureWitness.Efficiency(db.FindTable("inventory"), .5f);
            h.DatabaseTuning.vacuumWork = .03f; h.TryStartVacuum(db.Resources.View, "inventory", out _);
            Carrier(h, "tie1", work: .02f); h.StepSimulation(.02f);
            Check(db.Vacuum == null && db.FindTable("inventory").Efficiency == 1 && h.CorruptorFor(db.Resources.View) != null && db.InterruptedVacuumTable == null,
                "same segment completion tie: VACUUM restoration precedes delivery and is not undone");
            h = Open(); db = h.Databases[0]; h.TryStartVacuum(db.Resources.View, "orders", out _); Carrier(h, "other1"); Advance(h, .2f);
            Check(db.Vacuum?.Table.Id == "orders", "different table active VACUUM is not interrupted");
            h = Open(); h.TryInjectInfection("DB", InfectionKind.Backdoor, 0, out _);
            h.StartClean("DB", "clean DB", out var captured); Carrier(h, "late1"); Advance(h, .2f);
            h.SelectCleanPid(captured.Processes.Single(p => p.CpuPercent >= 82).Pid, out var removed);
            Check(removed == 1 && h.CorruptorFor(h.Databases[0].Resources.View) != null, "infection arriving after CLEAN capture survives captured-instance removal");
            h.StartScan("DB", "scan DB", out var scan); Advance(h, h.ScanDurationSeconds + .1f);
            Check(scan.Result == NodeScanResult.Infected, "ordinary scan reports only generic infection state");
            Clean(h); h.StartScan("DB", "scan DB", out scan); Advance(h, h.ScanDurationSeconds + .1f); Check(scan.Result == NodeScanResult.Clean, "post-CLEAN scan becomes generic CLEAN");
        }
        private static void Independence()
        {
            var h = Open(); var original = h.FindNodeResources("DB");
            var clone = UnityEngine.Object.Instantiate(original.View, original.View.transform.parent);
            InfrastructureWitness.Set(clone, "nodeId", "DB2");
            InfrastructureWitness.Set(h, "nodes", h.Nodes.Concat(new[] { new NodeResources(clone, 10) }).ToArray());
            var edge = UnityEngine.Object.Instantiate(h.PhysicalLinks.First(e => e.View.NodeA == original.View || e.View.NodeB == original.View).View);
            var source = edge.NodeA == original.View ? edge.NodeB : edge.NodeA;
            InfrastructureWitness.Set(edge, "nodeA", source); InfrastructureWitness.Set(edge, "nodeB", clone); InfrastructureWitness.Set(edge, "linkId", "DB2test");
            InfrastructureWitness.Set(h, "physicalLinks", h.PhysicalLinks.Concat(new[] { new PhysicalLinkReference(edge) }).ToArray());
            h.ResetSimulation();
            Check(h.Databases.Count == 2, "temporary duplicate-DB fixture owns independent instances");
            var first = h.Databases[0]; var second = h.Databases[1];
            h.TryStartVacuum(second.Resources.View, "inventory", out _);
            Carrier(h, "independent1", target: first.Resources.View.NodeId); Advance(h, .2f);
            Check(h.CorruptorFor(first.Resources.View) != null && h.CorruptorFor(second.Resources.View) == null && second.Vacuum != null, "infection and interruption are independent across duplicate DBs");
            h.DatabaseTuning.corruptorWearPerWork = .1f;
            var cleanTableWork = InfrastructureWitness.Add(h, "otherTable1", target: first.Resources.View.NodeId, purpose: "order-submit", kind: OperationKind.Write, work: 100);
            var otherDbWork = InfrastructureWitness.Add(h, "otherDb1", target: second.Resources.View.NodeId, purpose: "inventory-sync", kind: OperationKind.Write, work: 100);
            Advance(h, .2f); Near(first.FindTable("orders").Efficiency, 1, "productive work on another table has no CORRUPTOR wear");
            Near(second.FindTable("inventory").Efficiency, 1, "productive work on another DB has no CORRUPTOR wear");
            Carrier(h, "independent2", "orders", target: second.Resources.View.NodeId); Advance(h, .2f);
            Check(h.CorruptorFor(second.Resources.View)?.TableId == "orders", "each DB can own one independent CORRUPTOR");
            h.ResetSimulation(); Check(h.Infections.Count == 0 && h.Databases.All(d => d.Vacuum == null && d.InterruptedVacuumTable == null && d.Tables.All(t => t.Efficiency == 1)), "reset clears infections, obstructions, notices, jobs and damage");
        }
        private static RunEvent Selected(SimulationHost h) => h.Recorder.CurrentLog.events.Last(e => e.type == "attack_event_selected");
        private static void Recipes()
        {
            foreach (string kind in new[] { "corruption", "sabotage" })
            {
                var h = Open(); var director = h.GetComponent<HostileActivityDirector>();
                string eventId = director.ForceAttackEvent(kind, targetId: "DB"); var selected = Selected(h);
                Check(selected.attackTableId != null && selected.targetNodeId == "DB", kind + " freezes real DB/table and concrete participant provenance");
                Advance(h, .1f); var opener = h.FindConnection(selected.attackParticipantIds[0]);
                Check(opener != null && opener.Routing.DatabaseAccess.Table.Id == selected.attackTableId, kind + " actual access matches authored compatible table");
                Advance(h, 35);
                var log = h.Recorder.CurrentLog;
                Check(log.events.Any(e => e.type == "attack_event_retired" && e.hostileEventId == eventId && e.reason == "dispatched" && e.attackEmittedParticipants >= 2), kind + " actual successful opener dispatches bounded follow-up");
                var queued = log.events.Where(e => e.type == "plan_queued" && (e.source == "corruption_exploitation" || e.source == "sabotage_carrier")).ToArray();
                Check(queued.Length >= 1 && queued.Length <= 2 && queued.All(e => e.definition.operations[0].databaseBehavior.AuthoredTableId == selected.attackTableId), kind + " follow-up concrete plans retain same table");
                Check(h.CorruptorFor(h.Databases[0].Resources.View)?.TableId == selected.attackTableId, kind + " real persistent CORRUPTOR established");
                h = Open(); director = h.GetComponent<HostileActivityDirector>(); eventId = director.ForceAttackEvent(kind, targetId: "DB"); selected = Selected(h);
                Advance(h, .1f); h.KillConnection(selected.attackParticipantIds[0]); Advance(h, 35);
                Check(h.Infections.Count == 0 && h.Recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" && e.hostileEventId == eventId && e.reason == "opening_effect_not_applied"), kind + " killed opening prevents follow-up");
            }
            var host = Open(); var activity = host.GetComponent<HostileActivityDirector>(); activity.ForceAttackEvent("corruption", targetId: "DB");
            Until(host, () => host.Infections.Any());
            Clean(host); Advance(host, 10);
            Check(host.Recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" && e.reason == "installed_corruptor_removed") &&
                !host.Recorder.CurrentLog.events.Any(e => e.source == "corruption_exploitation"), "early CLEAN prevents undispatched exploitation tied to installed instance");
            host = Open(); activity = host.GetComponent<HostileActivityDirector>(); activity.ForceAttackEvent("sabotage", targetId: "DB"); var planned = Selected(host);
            Until(host, () => host.Recorder.CurrentLog.events.Any(e => e.type == "attack_followup_scheduled"));
            var database = host.Databases[0]; Check(host.TryStartVacuum(database.Resources.View, planned.attackTableId, out _), "sabotage damage leaves opportunity to begin maintenance");
            Advance(host, 30); Check(database.Vacuum == null && database.InterruptedVacuumTable == planned.attackTableId, "staggered sabotage carrier interrupts player-started maintenance");
            File.WriteAllText(Evidence + "/representative-run.json", JsonUtility.ToJson(host.Recorder.CurrentLog, true));
            host = Open(); activity = host.GetComponent<HostileActivityDirector>(); bool unavailable = false;
            try { activity.ForceAttackEvent("sabotage", targetId: "AUTH"); } catch (InvalidOperationException) { unavailable = true; }
            Check(unavailable && activity.ActiveAttackEventCount == 0, "non-DB target is bounded unavailable without active slot leak");
            activity.ForceAttackEvent("corruption", targetId: "DB"); host.ResetSimulation(); Check(activity.ActiveAttackEventCount == 0, "reset retires active DB sequence");
        }
        private static void RecipePrevention()
        {
            foreach (string kind in new[] { "corruption", "sabotage" })
            {
                var h = Open(); var traffic = h.GetComponent<ConnectionTrafficDirector>();
                foreach (var p in traffic.Profiles.Where(p => p.purposeTemplate))
                    p.operations = new[] { new ConnectionOperationProfile { operation = OperationKind.Read, activityDescription = "Reading business records" } };
                h.GetComponent<HostileActivityDirector>().ForceAttackEvent(kind, targetId: "DB");
                var opening = h.Recorder.CurrentLog.events.Last(e => e.type == "plan_queued");
                h.TrySetCachePurpose(opening.definition.profileId, out _); Advance(h, 35);
                Check(h.Infections.Count == 0 && h.Databases[0].Tables.All(t => t.Efficiency == 1) &&
                    h.Recorder.CurrentLog.events.Any(e => e.type == "attack_event_retired" && e.reason == "opening_effect_not_applied"), kind + " READ CACHE bypass prevents actual opening effect and follow-up");
            }
            var host = Open(); Carrier(host, "existing1"); Advance(host, .2f);
            host.GetComponent<HostileActivityDirector>().ForceAttackEvent("corruption", targetId: "DB"); Advance(host, 35);
            Check(host.Recorder.CurrentLog.events.Any(e => e.type == "infection_rejected" && e.reason == "already_active") &&
                !host.Recorder.CurrentLog.events.Any(e => e.source == "corruption_exploitation"), "duplicate installation cannot qualify exploitation");
            host = Open(); host.GetComponent<HostileActivityDirector>().ForceAttackEvent("sabotage", targetId: "DB");
            var selected = Selected(host); var table = host.Databases[0].FindTable(selected.attackTableId);
            InfrastructureWitness.Efficiency(table, .2f);
            Until(host, () => host.Recorder.CurrentLog.events.Any(e => e.source == "sabotage_carrier")); Advance(host, 2);
            var followup = host.Recorder.CurrentLog.events.Last(e => e.type == "plan_queued" && e.source == "sabotage_carrier");
            var carrier = host.FindConnection(followup.connectionId);
            Check(table.Efficiency == 0 && carrier.IsActive && carrier.DesiredLoad == 0 && carrier.CompletedWork == 0 && host.Infections.Count == 0,
                "damage reaching zero leaves second carrier waiting with zero LOAD/WORK; no protected floor");
            host.KillConnection(carrier.ConnectionId); host.DatabaseTuning.vacuumWork = 3;
            Check(host.TryStartVacuum(host.Databases[0].Resources.View, table.Id, out _), "intercepted second carrier leaves maintenance available");
            Advance(host, 1.1f); Near(table.Efficiency, 1, "repair after second-carrier interception is ordinary atomic recovery");
            host = Open(); Carrier(host, "captured1"); Advance(host, .2f);
            host.StartClean("DB", "clean DB", out var session); host.TryInjectInfection("DB", InfectionKind.PhantomLoad, 1, out _);
            host.SelectCleanPid(session.Processes.Single(p => p.CpuPercent >= 82).Pid, out var removed);
            Check(removed == 1 && host.CorruptorFor(host.Databases[0].Resources.View) == null && host.Infections.Single().Payload.Kind == InfectionKind.PhantomLoad,
                "captured CORRUPTOR removed while later coexisting infection remains");
            string first = Replay(), second = Replay(); Check(first == second, "concrete DB recipe targets, participants and offsets replay deterministically");
        }
        private static string Replay()
        {
            var h = Open(); h.GetComponent<HostileActivityDirector>().ForceAttackEvent("corruption", targetId: "DB");
            var e = Selected(h); var p = h.Recorder.CurrentLog.events.Last(x => x.type == "plan_queued");
            return e.attackTableId + ":" + e.attackSampledOffsetSeconds + ":" + string.Join(",", e.attackParticipantIds) + ":" + JsonUtility.ToJson(p.definition);
        }
        private static void RealServiceWindows()
        {
            foreach (string kind in new[] { "corruption", "sabotage" })
            {
                var h = Open(); InfrastructureWitness.Set(h, "serviceTimeoutTolerance", 1.5f);
                InfrastructureWitness.Set(h, "connectionTravelSecondsPerLink", .6f);
                h.DatabaseTuning.readWearPerWork = .00004f; h.DatabaseTuning.writeWearPerWork = .00012f;
                h.DatabaseTuning.executeWearPerWork = .00008f; h.DatabaseTuning.corruptorWearPerWork = .003f;
                var activity = h.GetComponent<HostileActivityDirector>(); activity.ForceAttackEvent(kind, targetId: "DB"); var selected = Selected(h);
                Until(h, () => h.Recorder.CurrentLog.events.Any(e => e.type == "attack_followup_scheduled"));
                if (kind == "sabotage") Check(h.TryStartVacuum(h.Databases[0].Resources.View, selected.attackTableId, out _), "authored-deadline sabotage permits maintenance after damage");
                Advance(h, 50);
                var participants = h.Recorder.CurrentLog.events.Last(e => e.type == "attack_event_retired").attackParticipantIds;
                Check(participants.Length >= 2 && participants.All(id => h.FindConnection(id)?.Resolution == ConnectionResolution.Completed),
                    kind + " completes with authored 1.5x deadline, 0.6s/link, ordinary wear and provisional tuning");
                if (kind == "sabotage") Check(h.Databases[0].InterruptedVacuumTable == selected.attackTableId,
                    "authored-deadline sabotage carrier can actually interrupt maintenance");
            }
        }
        private static void Binding()
        {
            foreach (string scene in new[] { "Connections", "ConnectionsAdvanced", "ConnectionsEndgame" })
            {
                var h = Open(scene); var activity = h.GetComponent<HostileActivityDirector>();
                Check(!activity.CoordinatedEventsEnabled && h.GetComponent<ConnectionTrafficDirector>().CorruptorWeight == 0, scene + " preserves opt-in coordinated and ambient defaults");
                var db = h.Databases[0]; Carrier(h, "binding1", target: db.Resources.View.NodeId); Advance(h, .2f);
                Check(h.CorruptorFor(db.Resources.View)?.TableId == "inventory", scene + " binds actual DB identity");
                h.ResetSimulation(); Check(h.Databases.All(d => d.Tables.All(t => t.Efficiency == 1)) && h.Infections.Count == 0, scene + " reset starts healthy without infection");
            }
        }
        public static void Build()
        {
            if (!Application.dataPath.Contains("/tmp/")) throw new Exception("Use a disposable project");
            Directory.CreateDirectory(Evidence);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = InfrastructureAuthoring.Scenes, target = BuildTarget.StandaloneOSX,
                locationPathName = "/tmp/uptime-corruptor/Uptime.app", options = BuildOptions.Development });
            File.WriteAllText(Evidence + "/build.txt", report.summary.result + " / Unity " + Application.unityVersion +
                " / StandaloneOSX Development / four Connections scenes / " + report.summary.totalSize + " bytes");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Development build failed");
        }
        public static void Regressions()
        {
            Directory.CreateDirectory(Evidence); var results = new List<string>();
            // Historical exact-rate fixtures predate #185 productive table wear.
            // Use #185's existing regression isolation; the DB witness tests wear itself.
            void Isolate(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
            { var h = UnityEngine.Object.FindFirstObjectByType<SimulationHost>(); if (h != null) h.DatabaseTuning.readWearPerWork = h.DatabaseTuning.writeWearPerWork = h.DatabaseTuning.executeWearPerWork = 0; }
            EditorSceneManager.sceneOpened += Isolate;
            try
            {
            foreach (Action test in new Action[] { InfectionWitness.Run, BackdoorWitness.Run, InfrastructureWitness.Run,
                OperationRoutingCacheWitness.Run, RecorderWitness.Run, AttackEventWitness.Run, PerformanceOptimizationWitness.Validate })
            { try { test(); results.Add("PASS " + test.Method.DeclaringType.Name); } catch (Exception e) { results.Add("FAIL " + test.Method.DeclaringType.Name + " " + e); } }
            }
            finally { EditorSceneManager.sceneOpened -= Isolate; File.WriteAllLines(Evidence + "/regressions.txt", results); }
            if (results.Any(r => r.StartsWith("FAIL"))) throw new Exception("Focused regression failure; see receipt");
        }
    }
}
