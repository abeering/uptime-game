using System;

namespace Uptime.Connections
{
    [Serializable] public sealed class DatabaseRecord
    {
        public string nodeId, tableId, connectionId, operationKind, vacuumTable;
        public string[] tableIds;
        public float[] efficiencies;
        public int operationIndex;
        public float completionDamageApplied;
        public float productiveWork, beganAtSeconds = -1, committedAtSeconds;
        public float vacuumRequiredWork, vacuumCompletedWork, vacuumRequestedLoad, vacuumAllocatedLoad;
        public DatabaseAccessRecord[] activity;
        public static DatabaseRecord Capture(DatabaseState db, DatabaseAccess access = null)
        {
            var r = new DatabaseRecord { nodeId = db.Resources.View.NodeId, tableId = access?.Table.Id,
                connectionId = access?.ConnectionId, operationIndex = access?.OperationIndex ?? -1,
                completionDamageApplied = access?.CompletionDamageApplied ?? 0,
                operationKind = access?.Kind.ToString(), productiveWork = access?.ProductiveWork ?? 0,
                committedAtSeconds = access?.CommittedAtSeconds ?? 0, beganAtSeconds = access?.BeganAtSeconds ?? -1,
                tableIds = new string[db.Tables.Count], efficiencies = new float[db.Tables.Count],
                activity = new DatabaseAccessRecord[db.Activity.Count], vacuumTable = db.Vacuum?.Table.Id,
                vacuumRequiredWork = db.Vacuum?.RequiredWork ?? 0, vacuumCompletedWork = db.Vacuum?.CompletedWork ?? 0,
                vacuumRequestedLoad = db.Resources.MaintenanceRequestedLoad, vacuumAllocatedLoad = db.Resources.MaintenanceAllocatedLoad };
            for (int i = 0; i < db.Tables.Count; i++) { r.tableIds[i] = db.Tables[i].Id; r.efficiencies[i] = db.Tables[i].Efficiency; }
            for (int i = 0; i < r.activity.Length; i++)
            { var a = db.Activity[i]; r.activity[i] = new DatabaseAccessRecord { connectionId = a.ConnectionId, observedIdentity = a.ObservedIdentity, tableId = a.Table.Id,
                operationIndex = a.OperationIndex, kind = a.Kind.ToString(), beganAtSeconds = a.BeganAtSeconds ?? -1, productiveWork = a.ProductiveWork }; }
            return r;
        }
    }
    [Serializable] public sealed class DatabaseAccessRecord
    { public string connectionId, observedIdentity, tableId, kind; public int operationIndex; public float beganAtSeconds, productiveWork; }
}
