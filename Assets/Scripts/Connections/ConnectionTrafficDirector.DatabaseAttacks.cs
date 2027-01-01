using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class ConnectionTrafficDirector
    {
        internal List<string> DatabaseAttackTables(NodeView target)
        {
            var tables = new List<string>();
            if (host.DatabaseFor(target) == null) return tables;
            foreach (string table in DatabaseSchema.TableIds)
                foreach (var purpose in profiles)
                    if (purpose != null && purpose.purposeTemplate && IsPurposeAvailable(purpose.id) &&
                        Array.Exists(EffectiveTargetIds(purpose), id => id == target.NodeId) &&
                        Array.Exists(purpose.operations, op => Array.IndexOf(DatabaseSchema.Expected(purpose.id, op.operation), table) >= 0))
                    { tables.Add(table); break; }
            return tables;
        }
        // Authored recipe participants use existing compatible PURPOSE/operation pairs.
        // The table is fixed in the concrete stage before route commitment; CACHE still wins.
        public ConnectionSpawnPlan GenerateDatabaseAttackPlan(float atTime, NodeView target,
            string tableId, float work, float load, bool delivery, float damage, System.Random stream)
        {
            if (host.DatabaseFor(target)?.FindTable(tableId) == null) return null;
            var choices = new List<(ConnectionTrafficProfile purpose, ConnectionOperationProfile operation, NodeView[] route)>();
            foreach (var purpose in profiles)
            {
                if (purpose == null || !purpose.purposeTemplate || !IsPurposeAvailable(purpose.id) ||
                    !Array.Exists(EffectiveTargetIds(purpose), id => id == target.NodeId)) continue;
                foreach (var operation in purpose.operations)
                {
                    if (Array.IndexOf(DatabaseSchema.Expected(purpose.id, operation.operation), tableId) < 0) continue;
                    foreach (var node in host.Nodes)
                    {
                        if (!IsAmbientOrigin(node.View.NodeId)) continue;
                        try { choices.Add((purpose, operation, FindRoute(node.View, target))); }
                        catch (InvalidOperationException) { }
                    }
                }
            }
            if (choices.Count == 0) return null;
            var selected = choices[stream.Next(choices.Count)];
            string id = NewId(); if (id == null) return null;
            var stage = new OperationStage(selected.operation.operation, work, load,
                selected.operation.activityDescription,
                delivery ? CompletionEffect.InfectionDelivery : CompletionEffect.None,
                payload: delivery ? new InfectionPayload(InfectionKind.Corruptor, 0, 0) : null,
                databaseBehavior: new DatabaseBehavior(damage: damage, tableId: tableId));
            return new ConnectionSpawnPlan(atTime, id, selected.route, selected.purpose.id,
                selected.purpose.claimedPurpose, new[] { stage }, true,
                generationTrace: new ConnectionGenerationTrace {
                    purposeId = selected.purpose.id, objective = delivery ? "DELIVERY" : "DB_WORK",
                    generationDecision = "AUTHORED_DB_ATTACK", selectedInfectionKind = delivery ? "Corruptor" : null,
                    originalDestinationId = target.NodeId, finalDestinationId = target.NodeId,
                    legitimateDestinationIds = (string[])EffectiveTargetIds(selected.purpose).Clone(),
                    finalRouteNodeIds = Array.ConvertAll(selected.route, n => n.NodeId),
                    normalOperations = ConnectionGenerationTrace.Capture(new[] { stage }),
                    finalOperations = ConnectionGenerationTrace.Capture(new[] { stage }) });
        }
    }
}
