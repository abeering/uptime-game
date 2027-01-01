using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class SimulationHost
    {
        [Header("DB tables and shared-capacity maintenance")]
        [SerializeField] private DatabaseTuning databaseTuning = new();
        private readonly List<DatabaseState> databases = new();
        public DatabaseTuning DatabaseTuning => databaseTuning;
        public IReadOnlyList<DatabaseState> Databases => databases;
        public DatabaseState DatabaseFor(NodeView node)
        {
            for (int i = 0; i < databases.Count; i++) if (databases[i].Resources.View == node) return databases[i];
            return null;
        }
        private void ResetDatabases()
        {
            databaseTuning ??= new DatabaseTuning(); databaseTuning.Validate(); databases.Clear();
            foreach (var node in nodes) if (DatabaseSchema.IsDatabase(node.View)) databases.Add(new DatabaseState(node));
        }
        private DatabaseAccess ResolveDatabaseAccess(LogicalConnectionState c, NodeView actual)
        {
            var db = DatabaseFor(actual); if (db == null) return null;
            // Re-entering the same DB during a CACHE decision preserves the original actual access.
            var prior = c.DatabaseAccessAt(c.CurrentOperationIndex, actual);
            if (prior != null) return prior;
            string[] expected = DatabaseSchema.Expected(c.Definition.ProfileId, c.CurrentOperation);
            var candidates = new List<string>(expected);
            if (c.IsHostile && c.Definition.DatabaseBehaviorAt(c.CurrentOperationIndex)?.UnexpectedAccess == true)
            { candidates.Clear(); foreach (string id in DatabaseSchema.TableIds) if (Array.IndexOf(expected, id) < 0) candidates.Add(id); }
            string authored = c.IsHostile ? c.Definition.DatabaseBehaviorAt(c.CurrentOperationIndex)?.AuthoredTableId : null;
            if (!string.IsNullOrEmpty(authored) && db.FindTable(authored) != null)
                return new DatabaseAccess(db, db.FindTable(authored), c, simulationTimeSeconds);
            string key = c.ConnectionId + ":" + c.Definition.NaturalLoadSeed + ":" + c.CurrentOperationIndex + ":" + actual.NodeId;
            return new DatabaseAccess(db, db.FindTable(candidates[DatabaseSchema.Hash(key) % candidates.Count]), c, simulationTimeSeconds);
        }
        private void RefreshDatabaseAccess()
        {
            if (runtimeConnections == null) return;
            foreach (var c in runtimeConnections)
            {
                var access = c.Routing?.DatabaseAccess;
                if (access == null || !c.IsDemanding || access.BeganAtSeconds.HasValue) continue;
                access.Database.Observe(access, simulationTimeSeconds, c.KnownIdentity);
                recorder?.RecordDatabase("db_access_began", access.Database, access, simulationTimeSeconds);
            }
            foreach (var db in databases)
                db.Resources.SetMaintenanceUsage(db.Vacuum != null && !IsNodeOffline(db.Resources.View) ? db.Vacuum.RequestedLoad : 0, 0);
        }
        private void ApplyDatabaseWork(LogicalConnectionState c, float work)
        {
            var access = c.Routing?.DatabaseAccess;
            if (access == null || work <= 0) return;
            access.ProductiveWork += work;
            float extra = c.IsHostile ? access.Behavior?.ExtraWearPerWork ?? 0 : 0;
            var corruptor = CorruptorFor(access.Database.Resources.View);
            float corruption = corruptor?.TableId == access.Table.Id ? databaseTuning.corruptorWearPerWork : 0;
            access.Table.Degrade(work * (databaseTuning.Wear(access.Kind) + extra + corruption));
            if (corruption > 0) { corruptor.CorruptorProductiveWork += work; corruptor.CorruptorWear += work * corruption; }
        }
        private void ApplyDatabaseCompletion(LogicalConnectionState c, float time)
        {
            var access = c.Routing?.DatabaseAccess;
            if (access == null || access.CompletionApplied) return;
            access.CompletionApplied = true;
            float damage = c.IsHostile ? access.Behavior?.CompletionDamage ?? 0 : 0;
            float before = access.Table.Efficiency; access.Table.Degrade(damage);
            access.CompletionDamageApplied = before - access.Table.Efficiency;
            recorder?.RecordDatabase("db_operation_completed", access.Database, access, time);
        }
        private void StepVacuums(float delta)
        {
            foreach (var db in databases)
            {
                var job = db.Vacuum; if (job == null) continue;
                job.AllocatedLoad = db.Resources.MaintenanceAllocatedLoad;
                job.CompletedWork = Mathf.Min(job.RequiredWork, job.CompletedWork + job.AllocatedLoad * delta);
                if (job.CompletedWork < job.RequiredWork - .00001f) continue;
                job.Table.Efficiency = 1;
                recorder?.RecordDatabase("db_vacuum_completed", db, null, simulationTimeSeconds);
                db.Vacuum = null;
            }
        }
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool TryDatabaseScenario(string nodeId, string scenario, out string result)
        {
            var node = FindNodeResources(nodeId)?.View;
            if (RunEnded || DatabaseFor(node) == null) { result = "DB NOT AVAILABLE"; return false; }
            if (scenario == "corruptor")
            {
                var traffic = GetComponent<ConnectionTrafficDirector>();
                var carrierPlan = traffic.GenerateDatabaseAttackPlan(simulationTimeSeconds, node, "orders", 24, 2, true, 0, new System.Random(1701));
                if (carrierPlan == null) { result = "NO COMPATIBLE DB CARRIER"; return false; }
                traffic.QueueSpawnPlan(carrierPlan, "developer_corruptor"); result = "CORRUPTOR FIXTURE " + carrierPlan.ConnectionId + " / " + node.NodeId + "/orders · REAL COMPLETION REQUIRED"; return true;
            }
            if (scenario != "wear" && scenario != "damage" && scenario != "access" && scenario != "combined" && scenario != "zero")
            { result = "USAGE dbtest <db> wear|damage|access|combined|zero|corruptor"; return false; }
            NodeView origin = null; foreach (var n in nodes) if (n.View.NodeId.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) { origin = n.View; break; }
            var route = FindOperationRoute(origin, node, false); if (route == null) { result = "NO DB ROUTE"; return false; }
            string id = "dbtest1"; for (int i = 1; HasEverUsedId(id); i++) id = "dbtest" + (i + 1);
            var behavior = new DatabaseBehavior(scenario == "wear" || scenario == "combined" ? .025f : 0,
                scenario == "damage" || scenario == "combined" ? 1 : 0, scenario == "access" || scenario == "combined");
            var plan = new ConnectionSpawnPlan(simulationTimeSeconds, id, Array.ConvertAll(route, n => n.Node),
                "sales-export", "Sales Report Export", new[] { new OperationStage(OperationKind.Read, 24, 2,
                    "Exporting sales report", databaseBehavior: behavior) }, scenario != "zero");
            var state = RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
            if (scenario == "zero")
            { state.Routing.DatabaseAccess.Table.Efficiency = 0; recorder?.RecordDatabase("db_developer_zero", DatabaseFor(node), state.Routing.DatabaseAccess, simulationTimeSeconds); }
            result = $"DB FIXTURE {id} / {scenario} / {node.NodeId} / {state.Routing.DatabaseAccess.Table.Id} · INSPECT AND SSH ACTIVITY";
            return true;
        }
#endif
        public NodeInfection CorruptorFor(NodeView node)
        {
            // Called from productive WORK: avoid a capturing predicate allocation per step.
            foreach (var infection in infections)
                if (infection.Target.View == node && infection.Payload.Kind == InfectionKind.Corruptor) return infection;
            return null;
        }
        private void InterruptCorruptedVacuum(NodeInfection infection)
        {
            var db = DatabaseFor(infection.Target.View);
            if (db?.Vacuum?.Table.Id != infection.TableId) return;
            db.InterruptedVacuumTable = infection.TableId;
            recorder?.RecordDatabase("db_vacuum_interrupted", db, null, simulationTimeSeconds, infection, infection.TableId);
            db.Vacuum = null;
        }
        public bool TryStartVacuum(NodeView node, string tableId, out string result)
        {
            var db = DatabaseFor(node); var table = db?.FindTable(tableId);
            if (RunEnded || table == null || IsNodeOffline(node)) { result = "DB MAINTENANCE UNAVAILABLE"; return false; }
            var corruptor = CorruptorFor(node);
            if (corruptor?.TableId == table.Id)
            {
                recorder?.RecordDatabase("db_vacuum_refused", db, null, simulationTimeSeconds, corruptor, table.Id);
                result = "VACUUM BLOCKED / " + table.Id + " · CLEAN DB BEFORE RETRY"; return false;
            }
            if (db.Vacuum != null) { result = "VACUUM ALREADY ACTIVE · CANCEL BEFORE REPLACING"; return false; }
            db.InterruptedVacuumTable = null;
            db.Vacuum = new DatabaseVacuum(table, databaseTuning);
            recorder?.RecordDatabase("db_vacuum_started", db, null, simulationTimeSeconds);
            result = "VACUUM " + node.NodeId + "/" + table.Id + " STARTED"; return true;
        }
        public bool TryCancelVacuum(NodeView node, out string result)
        {
            var db = DatabaseFor(node);
            if (RunEnded || db?.Vacuum == null) { result = "NO ACTIVE VACUUM"; return false; }
            recorder?.RecordDatabase("db_vacuum_canceled", db, null, simulationTimeSeconds);
            db.Vacuum = null; result = "VACUUM CANCELED · NO RESTORATION"; return true;
        }
    }
}
