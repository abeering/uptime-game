using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class InfrastructureWitness
    {
        public const string Evidence = "Docs/Review/ConnectionsInfrastructureSshDbV1";
        private static readonly List<string> checks = new();
        internal static void Set(object o, string field, object value) => o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);
        internal static void Efficiency(DatabaseTable t, float value) => typeof(DatabaseTable).GetProperty("Efficiency").SetValue(t, value);
        private static void Check(bool ok, string text) { checks.Add((ok ? "PASS " : "FAIL ") + text); if (!ok) throw new Exception(text); }
        private static void Near(double actual, double expected, string text, double epsilon = .003) => Check(Math.Abs(actual - expected) < epsilon, text + $" expected {expected:0.######}, observed {actual:0.######}");
        internal static SimulationHost Open(string scene = "Connections")
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            var h = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            Set(h, "shiftEnabled", false); Set(h, "serviceTimeoutsEnabled", false); Set(h, "naturalLoadNoiseEnabled", false);
            Set(h, "connectionTravelSecondsPerLink", .000001f);
            var integrity = new SerializedObject(h); integrity.FindProperty("integrityTuning.enabled").boolValue = false; integrity.ApplyModifiedPropertiesWithoutUndo();
            Set(h.GetComponent<CompanyOperationsDirector>(), "mode", CompanyOperationsMode.Disabled);
            h.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled = false;
            h.GetComponent<ConnectionTrafficDirector>().RandomizeSeed = false;
            h.GetComponent<ConnectionTrafficDirector>().Seed = 1701;
            h.SetRunMode(ConnectionRunMode.Generated); h.Recorder.BeginRun();
            h.DatabaseTuning.readWearPerWork = h.DatabaseTuning.writeWearPerWork = h.DatabaseTuning.executeWearPerWork = 0;
            return h;
        }
        internal static LogicalConnectionState Add(SimulationHost h, string id, string target = "DB", string purpose = "product-lookup", float load = 2, float work = 100,
            OperationKind kind = OperationKind.Read, DatabaseBehavior behavior = null, bool hostile = false, OperationStage[] stages = null)
        {
            var route = PerformanceOptimizationWitness.Route(h.Nodes.First(n => n.View.NodeId.StartsWith("EXT")).View,
                h.FindNodeResources(target).View, h.PhysicalLinks.Select(l => l.View).ToArray());
            return h.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(h.SimulationTimeSeconds, id, route, purpose,
                h.GetComponent<ConnectionTrafficDirector>().Profiles.FirstOrDefault(p => p.id == purpose)?.claimedPurpose ?? purpose, stages ?? new[] {
                    new OperationStage(kind, work, load, "Infrastructure witness", databaseBehavior: behavior) }, hostile)));
        }
        public static void Run()
        {
            checks.Clear(); Directory.CreateDirectory(Evidence);
            try
            {
                var h = Open(); var c = Add(h, "wear1"); var db = h.DatabaseFor(c.TargetNode); var table = c.Routing.DatabaseAccess.Table;
                Check(c.Routing.DatabaseAccess.BeganAtSeconds == null && db.Activity.Count == 0, "committed access is planned before processing");
                h.DatabaseTuning.readWearPerWork = .01f; h.StepSimulation(.5f);
                Near(c.CompletedWork, 1, "one productive READ WORK"); Near(table.Efficiency, .99, "READ wear counts actual WORK once");
                Check(db.Activity.Count == 1 && db.Activity[0] == c.Routing.DatabaseAccess, "observed access begins on processing");
                h.KillConnection(c.ConnectionId); float retained = table.Efficiency; h.StepSimulation(2);
                Near(table.Efficiency, retained, "killing releases demand, retains wear, idle has no wear");
                h.ResetSimulation(); h.DatabaseTuning.readWearPerWork = 0; h.DatabaseTuning.writeWearPerWork = .02f;
                c = Add(h, "write1", kind: OperationKind.Write); table = c.Routing.DatabaseAccess.Table; h.StepSimulation(.5f);
                Near(table.Efficiency, .98, "WRITE contribution greater than READ for same productive WORK");
                h.ResetSimulation(); h.DatabaseTuning.writeWearPerWork = 0;
                c = Add(h, "half1"); table = c.Routing.DatabaseAccess.Table; Efficiency(table, .5f); h.StepSimulation(.5f);
                Near(c.CompletedWork, .5, "50 percent efficiency halves throughput"); Near(c.DesiredLoad, 2, "positive efficiency preserves demand");
                var requirement = c.CurrentTotalWork; var credit = c.BusinessWorkValue; var deadline = c.ServiceDeadlineSeconds;
                Efficiency(table, 0); h.RefreshPayloadAllocations(); float before = c.CompletedWork; h.StepSimulation(1);
                Near(c.DesiredLoad, 0, "zero table requests zero LOAD"); Near(c.AllocatedLoad, 0, "zero table consumes zero LOAD"); Near(c.CompletedWork, before, "zero table produces no WORK");
                Check(c.IsActive && c.CurrentTotalWork == requirement && c.BusinessWorkValue == credit && c.ServiceDeadlineSeconds == deadline, "waiting preserves operation, value and original deadline");
                db = h.DatabaseFor(c.TargetNode); var other = db.Tables.First(t => t != table); Efficiency(other, .4f);
                Check(h.TryStartVacuum(c.TargetNode, table.Id, out _), "VACUUM can start at zero");
                Check(!h.TryStartVacuum(c.TargetNode, other.Id, out _), "one VACUUM per DB");
                h.StepSimulation(1); Near(db.Vacuum.CompletedWork, 3, "uncontended VACUUM advances from granted LOAD"); Near(table.Efficiency, 0, "VACUUM has no gradual restoration");
                Check(h.TryCancelVacuum(c.TargetNode, out _), "explicit cancellation"); h.StepSimulation(.1f);
                Near(table.Efficiency, 0, "cancellation restores nothing"); Near(db.Resources.MaintenanceRequestedLoad, 0, "cancel releases maintenance demand at boundary");
                h.DatabaseTuning.vacuumWork = 3; h.TryStartVacuum(c.TargetNode, table.Id, out _); h.StepSimulation(1.02f);
                Check(db.Vacuum == null, "zero-efficiency VACUUM completes independently"); Near(table.Efficiency, 1, "atomic restoration to 100 percent"); Near(other.Efficiency, .4, "only selected table restored");
                h.StepSimulation(.02f); Near(c.DesiredLoad, 2, "surviving operation resumes demand at boundary"); Check(c.CompletedWork > before, "surviving operation resumes WORK");

                h = Open(); c = Add(h, "priority1", load: 8); var peer = Add(h, "ordinary1", purpose: "sales-export", load: 8);
                h.TrySetApiPurpose("product-lookup", out _); h.TryStartVacuum(c.TargetNode, c.Routing.DatabaseAccess.Table.Id, out _); h.StepSimulation(.1f);
                Near(c.AllocatedLoad, 160.0 / 27, "weighted connection shares capacity with neutral VACUUM"); Near(peer.AllocatedLoad, 80.0 / 27, "ordinary peer allocation");
                db = h.DatabaseFor(c.TargetNode); Near(db.Resources.MaintenanceAllocatedLoad, 30.0 / 27, "maintenance neutral weighted share"); Near(db.Resources.AllocatedLoad, 10, "total LOAD capacity respected");
                h.TrySetApiPurpose(null, out _); h.StepSimulation(.1f); Near(c.AllocatedLoad, 80.0 / 19, "empty policy proportional allocation");
                Set(db.Resources, "baselineLoad", 2f); h.StepSimulation(.1f); Near(c.AllocatedLoad, 64.0 / 19, "baseline reserved before maintenance and ordinary demand");
                h.KillConnection(c.ConnectionId); h.KillConnection(peer.ConnectionId); h.StepSimulation(.1f); Near(db.Resources.MaintenanceAllocatedLoad, 3, "released connection capacity redistributed to VACUUM");

                h = Open(); c = Add(h, "redirect1", purpose: "product-lookup"); table = c.Routing.DatabaseAccess.Table;
                h.DatabaseTuning.readWearPerWork = .01f; h.StepSimulation(.5f); retained = table.Efficiency;
                var access = c.Routing.DatabaseAccess; credit = c.BusinessWorkValue; deadline = c.ServiceDeadlineSeconds;
                h.TrySetCachePurpose("product-lookup", out _); h.StepSimulation(.1f);
                Check(c.IsCached && c.Routing.DatabaseAccess == null, "actual CACHE READ has no DB access"); Near(table.Efficiency, retained, "redirect retains prior wear and causes no bypassed DB wear");
                Efficiency(table, 0); h.TrySetCachePurpose(null, out _); h.StepSimulation(.1f);
                Check(c.Routing.DatabaseAccess == access && c.DatabaseAccesses.Count == 1, "return to same DB preserves committed actual table and observation");
                Near(c.CompletedWork, 0, "redirect discards current processing WORK"); Near(c.DesiredLoad, 0, "return to degraded table waits with zero demand");
                Check(c.BusinessWorkValue == credit && c.ServiceDeadlineSeconds == deadline, "CACHE intervention retains business value and deadline");

                h = Open(); c = Add(h, "accelerated1", behavior: new DatabaseBehavior(.1f), hostile: true); table = c.Routing.DatabaseAccess.Table; h.StepSimulation(.5f);
                Near(table.Efficiency, .9, "independent accelerated wear follows productive WORK"); h.KillConnection(c.ConnectionId); retained = table.Efficiency; h.StepSimulation(1); Near(table.Efficiency, retained, "kill stops accelerated wear, damage persists");
                c = Add(h, "damage1", work: 2, behavior: new DatabaseBehavior(damage: 1), hostile: true); table = c.Routing.DatabaseAccess.Table; Efficiency(table, 1);
                h.StepSimulation(.2f); Near(table.Efficiency, 1, "completion damage absent before completion"); h.KillConnection(c.ConnectionId); h.StepSimulation(2); Near(table.Efficiency, 1, "kill prevents completion chunk");
                c = Add(h, "damage2", work: 1, behavior: new DatabaseBehavior(damage: 1), hostile: true); table = c.Routing.DatabaseAccess.Table; Efficiency(table, 1); h.StepSimulation(1);
                Near(table.Efficiency, 0, "completed hostile operation atomically zeros its committed table"); h.StepSimulation(1); Near(table.Efficiency, 0, "completion damage applied only once");
                c = Add(h, "unexpected1", purpose: "sales-export", behavior: new DatabaseBehavior(unexpected: true), hostile: true); access = c.Routing.DatabaseAccess;
                Check(!DatabaseSchema.Expected("sales-export", OperationKind.Read).Contains(access.Table.Id), "unexpected access uses existing table outside expected set");
                h.StepSimulation(.1f); Check(h.DatabaseFor(c.TargetNode).Activity[0] == access, "unexpected actual access appears in activity without hostile classification");
                foreach (var profile in h.GetComponent<ConnectionTrafficDirector>().Profiles)
                    foreach (OperationKind kind in Enum.GetValues(typeof(OperationKind)))
                        Check(DatabaseSchema.Expected(profile.id, kind).All(DatabaseSchema.TableIds.Contains), "mapping coverage " + profile.id + "/" + kind);
                h.Recorder.CaptureSnapshot(h.SimulationTimeSeconds); var log = h.Recorder.CurrentLog;
                Check(log.events.Any(e => e.type == "db_access_began" && e.connectionId == c.ConnectionId && e.database.tableId == access.Table.Id), "recorder and ACTIVITY agree about actual table");
                Check(log.snapshots.Last().databases.Length == h.Databases.Count && log.run.databaseSchemaPolicy == "company_tables_v1", "recorded table efficiencies, maintenance, bounded history and tuning");
                h.Recorder.EndRun();
                h.ResetSimulation(); Check(h.Databases.All(d => d.Vacuum == null && d.Tables.All(t => t.Efficiency == 1) && d.Activity.Count == 0), "new shift resets healthy independent tables and VACUUM");
                Check(ConnectionsSshOverlay.SearchKey("Customer Authentications").Contains(ConnectionsSshOverlay.SearchKey("customer-auth")), "search ignores case and separators");
                h = Open(); c = Add(h, "lastWear1"); table = c.Routing.DatabaseAccess.Table;
                Efficiency(table, .0001f); h.DatabaseTuning.readWearPerWork = 1; h.StepSimulation(.6f);
                Near(table.Efficiency, 0, "ordinary productive wear reaches exact zero at basis-point precision", .000001);
                Near(c.AllocatedLoad, 0, "wear reaching zero releases current allocation on publication");
                h = Open(); Set(h, "serviceTimeoutsEnabled", true); Set(h, "serviceTimeoutTolerance", .1f);
                c = Add(h, "timeout1"); Efficiency(c.Routing.DatabaseAccess.Table, 0); h.StepSimulation(6);
                Check(c.Resolution == ConnectionResolution.TimedOut && c.CompletedWork == 0, "fully degraded waiting operation retains ordinary timeout lifecycle");
                h = Open(); c = Add(h, "arc1", purpose: "inventory-sync", stages: new[] {
                    new OperationStage(OperationKind.Read, 1, 2, "Read"), new OperationStage(OperationKind.Write, 1, 2, "Write") });
                h.StepSimulation(.6f); Check(c.CurrentOperationIndex == 1 && c.IsTransitioning, "operation transition releases first demand and defers next processing");
                h.StepSimulation(.1f); Check(c.Routing.DatabaseAccess.Kind == OperationKind.Write && c.Routing.DatabaseAccess.Table.Id == "inventory" && c.DatabaseAccesses.Count == 2, "each arc operation commits one kind-compatible table");
                h = Open(); c = Add(h, "small1", load: 1); peer = Add(h, "small2", purpose: "sales-export", load: 2);
                db = h.DatabaseFor(c.TargetNode); h.TrySetApiPurpose("product-lookup", out _); h.TryStartVacuum(c.TargetNode, db.Tables[0].Id, out _); h.StepSimulation(.1f);
                Near(c.AllocatedLoad, 1, "uncontended weighted request capped at demand"); Near(peer.AllocatedLoad, 2, "spare weighted share redistributes"); Near(db.Resources.MaintenanceAllocatedLoad, 3, "uncontended neutral maintenance receives full demand");
                float maintenanceWork = db.Vacuum.CompletedWork;
                h.TryInjectInfection(c.TargetNode.NodeId, InfectionKind.Blackout, 0, out _); h.StepSimulation(.2f);
                Near(db.Resources.MaintenanceRequestedLoad, 0, "offline node maintenance requests no LOAD"); Near(db.Vacuum.CompletedWork, maintenanceWork, "offline maintenance pauses without restoration");
                h = Open(); var traffic = h.GetComponent<ConnectionTrafficDirector>();
                h.DatabaseTuning.acceleratedChance = h.DatabaseTuning.completionChance = h.DatabaseTuning.unexpectedChance = 1;
                var generated = traffic.QueueProfile("basic-threat");
                Check(generated.Operations.All(o => o.DatabaseBehavior.ExtraWearPerWork > 0 && o.DatabaseBehavior.CompletionDamage > 0 && o.DatabaseBehavior.UnexpectedAccess), "generator can independently compose all DB behaviors without new PURPOSEs");
                var copied = LogicalConnectionDefinition.FromPlan(generated);
                Check(copied.DatabaseBehaviorAt(0).UnexpectedAccess, "concrete plan copy retains DB variation");
                h = Open(); c = Add(h, "same1", purpose: "customer-login"); peer = Add(h, "same2", purpose: "customer-login");
                h.DatabaseTuning.readWearPerWork = .1f; h.StepSimulation(.5f);
                Near(c.CompletedWork, peer.CompletedWork, "same-table peers use one pre-wear throughput snapshot");
                Near(c.Routing.DatabaseAccess.Table.Efficiency, .8f, "shared table receives both actual WORK contributions");
                h = Open(); c = Add(h, "during1"); db = h.DatabaseFor(c.TargetNode); table = c.Routing.DatabaseAccess.Table;
                Efficiency(table, .5f); h.DatabaseTuning.readWearPerWork = .01f; h.DatabaseTuning.vacuumWork = 1.5f;
                h.TryStartVacuum(c.TargetNode, table.Id, out _); h.StepSimulation(.2f);
                Check(table.Efficiency < .5f && c.CompletedWork > 0 && db.Vacuum != null, "operations keep processing and wearing during VACUUM");
                for (int i = 0; i < 100 && db.Vacuum != null; i++) h.StepSimulation(.02f);
                Near(table.Efficiency, 1, "completion atomically replaces all wear accumulated during VACUUM", .000001);
                h = Open();
                for (int i = 0; i < 33; i++) Add(h, "history" + i);
                h.StepSimulation(.1f); db = h.Databases[0];
                Check(db.Activity.Count == 32 && db.Activity.All(a => a.ConnectionId != "history0"), "activity keeps bounded latest 32 actual accesses");
                string firstPage = InfrastructureReadout.Activity(h, db.Resources.View, 0, 5), lastPage = InfrastructureReadout.Activity(h, db.Resources.View, 27, 5);
                Check(firstPage != lastPage && lastPage.Split(new[] { " WORK" }, StringSplitOptions.None).Length - 1 == 5, "activity overflow is reachable in bounded five-row pages");
                h = Open(); var concealedPlan = new ConnectionSpawnPlan(0, "hidden1", ApiConfigurationWitness.Route(h), "sales-export", "Sales Report Export",
                    new[] { new OperationStage(OperationKind.Read, 100, 2, "Report") }, true, identityMode: ConnectionIdentityMode.Masked);
                c = h.RegisterConnection(LogicalConnectionDefinition.FromPlan(concealedPlan)); h.StepSimulation(.1f);
                Check(c.KnownIdentity == "??" && !InfrastructureReadout.Activity(h, c.TargetNode, 0, 5).Contains("hidden1"), "ACTIVITY preserves masked identity instead of revealing canonical ID");
                Duplicate();
            }
            finally { File.WriteAllLines(Evidence + "/mechanical-checks.txt", checks); }
        }
        private static void Duplicate()
        {
            var h = Open(); var original = h.FindNodeResources("DB");
            var clone = UnityEngine.Object.Instantiate(original.View, original.View.transform.parent);
            Set(clone, "nodeId", "DB2");
            Set(h, "nodes", h.Nodes.Concat(new[] { new NodeResources(clone, 10) }).ToArray());
            var edge = UnityEngine.Object.Instantiate(h.PhysicalLinks.First(e => e.View.NodeA == original.View || e.View.NodeB == original.View).View);
            var source = edge.NodeA == original.View ? edge.NodeB : edge.NodeA;
            Set(edge, "nodeA", source); Set(edge, "nodeB", clone); Set(edge, "linkId", "DB2test");
            Set(h, "physicalLinks", h.PhysicalLinks.Concat(new[] { new PhysicalLinkReference(edge) }).ToArray());
            h.ResetSimulation(); var a = Add(h, "db1"); var b = Add(h, "db2", target: "DB2");
            Check(h.Databases.Count == 2 && !ReferenceEquals(a.Routing.DatabaseAccess.Table, b.Routing.DatabaseAccess.Table), "duplicate DB schemas have independent table objects");
            Efficiency(a.Routing.DatabaseAccess.Table, 0); h.StepSimulation(.1f);
            Near(a.DesiredLoad, 0, "DB1 waiting demand"); Near(b.AllocatedLoad, 2, "DB2 unaffected independent target allocation");
            h.TryStartVacuum(a.TargetNode, a.Routing.DatabaseAccess.Table.Id, out _); h.TryStartVacuum(b.TargetNode, b.Routing.DatabaseAccess.Table.Id, out _); h.StepSimulation(.1f);
            Check(h.Databases.All(d => d.Vacuum != null && d.Resources.MaintenanceAllocatedLoad == 3), "independent VACUUM per duplicate DB");
        }
        public static void TargetedCorrections()
        {
            checks.Clear(); string folder = Evidence + "/Followup"; Directory.CreateDirectory(folder);
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ApiConfigurationAuthoring.Prefab);
                Vector2 expected = ((RectTransform)prefab.transform).sizeDelta;
                foreach (string scene in InfrastructureAuthoring.Scenes)
                {
                    EditorSceneManager.OpenScene(scene);
                    var shell = UnityEngine.Object.FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);
                    Near(((RectTransform)shell.transform).rect.width, expected.x, scene + " inherits SSH width");
                    Near(((RectTransform)shell.transform).rect.height, expected.y, scene + " inherits SSH height");
                }
                var h = Open(); Set(h, "serviceTimeoutsEnabled", true); Set(h, "serviceTimeoutTolerance", 100f);
                var ext = h.FindNodeResources("EXT1").View; var api = h.ApiConfigurationNode;
                var auth = h.FindNodeResources("AUTH").View; var db = h.FindNodeResources("DB").View;
                var cache = h.CacheConfigurationNode;
                // EXT--AUTH--DB bypasses API; EXT--AUTH--API--CACHE uses it.
                // DB and CACHE remain leaves. Only this temporary witness graph changes.
                foreach (var link in h.PhysicalLinks)
                {
                    if (link.View.NodeA == ext || link.View.NodeB == ext)
                    { Set(link.View, "nodeA", ext); Set(link.View, "nodeB", auth); }
                    else if (link.View.NodeA == db || link.View.NodeB == db)
                    { Set(link.View, "nodeA", auth); Set(link.View, "nodeB", db); }
                }
                h.ResetSimulation();
                bool Offered(string id) => h.ApiPurposeChoices.Any(p => p.id == id);
                var ordinary = PerformanceOptimizationWitness.Route(ext, db, h.PhysicalLinks.Select(l => l.View).ToArray());
                var cached = PerformanceOptimizationWitness.Route(ext, cache, h.PhysicalLinks.Select(l => l.View).ToArray());
                Check(!ordinary.Contains(api) && cached.Contains(api), "fixture ordinary DB route bypasses API while CACHE route traverses it");
                Check(h.CachePurposeId == "" && Offered("product-lookup") && Offered("sales-export") && Offered("inventory-sync"), "API offers compatible READ purposes before CACHE selection");
                Check(!Offered("customer-login"), "EXECUTE-only purpose bypassing API does not qualify through CACHE");
                Check(Offered("cart-pricing"), "ordinary API route eligibility retained");
                var ids = h.ApiPurposeChoices.Select(p => p.id).ToArray();
                Check(ids.SequenceEqual(ids.OrderBy(id => id, StringComparer.Ordinal)) && ids.Distinct().Count() == ids.Length, "API choices retain canonical deterministic order without duplicates");
                Check(h.TrySetApiPurpose("product-lookup", out _), "CACHE-route-eligible API purpose can be selected");
                var c = Add(h, "cacheapi1", load: 8); var peer = Add(h, "dbpeer1", purpose: "sales-export", load: 8);
                h.StepSimulation(.1f); Near(c.AllocationWeight, 1, "selection alone does not grant API weight on a bypass route");
                Near(c.AllocatedLoad, 5, "ordinary bypass request remains proportional"); Near(peer.AllocatedLoad, 5, "ordinary bypass peer remains proportional");
                double value = c.BusinessWorkValue; float deadline = c.ServiceDeadlineSeconds;
                Check(h.TrySetCachePurpose("product-lookup", out _), "existing reactive CACHE selection succeeds");
                var cachePeer = Add(h, "cachepeer1", target: "CACHE", purpose: "sales-export", load: 8);
                h.StepSimulation(.1f);
                Check(c.IsCached && c.TargetNode == cache && c.Route.Any(stop => stop.Node == api), "READ commits actual CACHE route through API");
                Near(c.AllocationWeight, 2, "committed CACHE route receives existing live API weight");
                Near(c.DesiredLoad, 4, "existing CACHE requested LOAD factor retained"); Near(c.AllocatedLoad, 4, "favored request caps at actual demand");
                Near(cachePeer.AllocatedLoad, 6, "weighted excess redistributes to neutral CACHE peer");
                Near(peer.AllocatedLoad, 8, "independent ordinary DB target receives released capacity");
                Near(h.FindNodeResources("API").RequestedLoad, 0, "API transit still has no LOAD charge");
                Check(c.BusinessWorkValue == value && c.ServiceDeadlineSeconds == deadline, "catalog correction preserves value and original deadline");
                h.TrySetCachePurpose(null, out _); h.StepSimulation(.1f);
                Check(!c.IsCached && c.TargetNode == db, "clearing CACHE returns READ to its ordinary destination");
                Near(c.AllocationWeight, 1, "API weight removed when committed route bypasses it again");
                Near(c.AllocatedLoad, 5, "restored DB bypass request shares proportionally");
                h.TrySetApiPurpose(null, out _); Check(h.ApiFavoredPurposeId == "", "existing explicit priority clearing retained");
                Set(h, "cacheConfigurationNode", null); Check(!Offered("product-lookup"), "missing CACHE cannot make a bypass purpose eligible");
                Set(h, "cacheConfigurationNode", cache);
                var cacheLink = h.PhysicalLinks.First(l => l.View.NodeA == cache || l.View.NodeB == cache).View;
                Set(cacheLink, "nodeA", auth); Set(cacheLink, "nodeB", cache);
                Check(!Offered("product-lookup"), "CACHE route that also bypasses API does not make a purpose eligible");
                Check(Offered("cart-pricing"), "ordinary API eligibility remains after CACHE route changes");
                ApiConfigurationWitness.Run(); checks.Add("PASS existing ApiConfigurationWitness");
                OperationRoutingCacheWitness.Run(); checks.Add("PASS existing OperationRoutingCacheWitness");
            }
            finally { File.WriteAllLines(folder + "/mechanical-checks.txt", checks); }
        }
        public static void Validate() { Run(); Regressions(); }
        public static void Regressions()
        {
            Directory.CreateDirectory(Evidence); var results = new List<string>();
            // Historical exact-rate fixtures explicitly isolate their existing contract from V1 wear.
            void Isolate(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
            { var h = UnityEngine.Object.FindFirstObjectByType<SimulationHost>(); if (h == null) return; h.DatabaseTuning.readWearPerWork = h.DatabaseTuning.writeWearPerWork = h.DatabaseTuning.executeWearPerWork = 0; }
            EditorSceneManager.sceneOpened += Isolate;
            try
            {
                foreach (Action run in new Action[] { ResourceWitness.Run, OrthogonalEdgeWitness.Run, OrthogonalEdgeFollowupWitness.Run, FixedBoardIdentityStabilityWitness.Run, WormWitness.Run, ApiConfigurationWitness.Run, OperationRoutingCacheWitness.Run,
                    RecorderWitness.Run, RunDirectorDiagnosticsWitness.Run, PerformanceOptimizationWitness.Validate,
                    RouteTransitionWitness.Run, SummaryPresentationWitness.Run, PayloadLauncherWitness.Run, ConnectionPresentationWitness.Run })
                { try { run(); results.Add("PASS " + run.Method.DeclaringType.Name); } catch (Exception e) { results.Add("FAIL " + run.Method.DeclaringType.Name + " " + e); } }
            }
            finally { EditorSceneManager.sceneOpened -= Isolate; File.WriteAllLines(Evidence + "/regressions.txt", results); }
        }
    }
}
