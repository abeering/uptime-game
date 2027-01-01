using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class HostileActivityDirector
    {
        [Header("DB coordinated attacks (provisional, same optional event slot)")]
        [SerializeField, Min(0)] private float corruptionEventWeight = .5f, sabotageEventWeight = .5f;
        [SerializeField, Min(0)] private float corruptionDelayMin = 2, corruptionDelayMax = 4;
        [SerializeField, Min(0)] private float sabotageDelayMin = 4, sabotageDelayMax = 6;
        [SerializeField, Min(.01f)] private float dbCarrierWork = 24, dbCarrierLoad = 2;
        [SerializeField, Min(.01f)] private float dbSabotageCarrierWork = 16;
        [SerializeField, Min(.01f)] private float dbExploitationWork = 48, dbExploitationLoad = 3;
        [SerializeField, Range(1, 2)] private int dbExploitationMaxParticipants = 2;
        [SerializeField, Range(0, 1)] private float dbSabotageDamage = .3f;

        private void CaptureDatabaseAttackTuning(TrafficConfiguration r)
        {
            r.corruptionEventWeight = corruptionEventWeight; r.sabotageEventWeight = sabotageEventWeight;
            r.corruptionDelayMin = corruptionDelayMin; r.corruptionDelayMax = corruptionDelayMax;
            r.sabotageDelayMin = sabotageDelayMin; r.sabotageDelayMax = sabotageDelayMax;
            r.dbSabotageCarrierWork = dbSabotageCarrierWork; r.dbCarrierWork = dbCarrierWork; r.dbCarrierLoad = dbCarrierLoad;
            r.dbExploitationWork = dbExploitationWork; r.dbExploitationLoad = dbExploitationLoad;
            r.dbExploitationMaxParticipants = dbExploitationMaxParticipants; r.dbSabotageDamage = dbSabotageDamage;
        }
        private bool StartDatabaseAttack(AttackEvent item, string targetId, AmbientHostileActivityResult result)
        {
            var candidates = new List<(NodeView node, string table)>();
            foreach (var db in host.Databases)
                if (targetId == null || string.Equals(db.Resources.View.NodeId, targetId, StringComparison.OrdinalIgnoreCase))
                    foreach (string table in traffic.DatabaseAttackTables(db.Resources.View)) candidates.Add((db.Resources.View, table));
            candidates.Sort((a, b) => { int order = string.CompareOrdinal(a.node.NodeId, b.node.NodeId); return order != 0 ? order : string.CompareOrdinal(a.table, b.table); });
            if (candidates.Count == 0) { result.Reason = "no_compatible_db"; return false; }
            // One bounded candidate, same availability/fallback policy as existing recipes.
            var selected = candidates[attackRandom.Next(candidates.Count)];
            var target = selected.node; item.Table = selected.table;
            bool delivery = item.Kind == "corruption";
            var plan = traffic.GenerateDatabaseAttackPlan(host.SimulationTimeSeconds, target, item.Table,
                dbCarrierWork, dbCarrierLoad, delivery, delivery ? 0 : dbSabotageDamage, attackRandom);
            if (plan == null) { result.Reason = "compatible_db_participant_unavailable"; return false; }
            item.Target = target.NodeId; item.Origin = plan.Route[0].NodeId;
            item.Variant = delivery ? "productive_exploitation" : "damage_then_corruptor";
            item.SampledOffset = delivery ? AttackRange(corruptionDelayMin, corruptionDelayMax) : AttackRange(sabotageDelayMin, sabotageDelayMax);
            plan = plan.ForEvent(item.Id);
            traffic.QueueSpawnPlan(plan, "db_attack_opening");
            item.OpeningConnection = plan.ConnectionId; item.Participants.Add(plan.ConnectionId); item.Emitted = 1;
            result.ConnectionPlan = plan; result.OriginNodeId = item.Origin; result.TargetNodeId = item.Target;
            return true;
        }
        private void TickDatabaseAttack(AttackEvent item, float now)
        {
            var target = host.FindNodeResources(item.Target)?.View;
            var opening = host.FindConnection(item.OpeningConnection);
            if (host.DatabaseFor(target)?.FindTable(item.Table) == null)
            { FinishAttack("abandoned", "db_target_unavailable", now); return; }
            if (item.FollowupAt < 0)
            {
                // A queued opener may not have dispatched yet. It is never regenerated.
                if (opening == null || !opening.Resolution.HasValue) return;
                bool success = opening.Resolution == ConnectionResolution.Completed;
                if (item.Kind == "corruption")
                {
                    item.InstalledCorruptor = host.CorruptorFor(target);
                    success &= item.InstalledCorruptor?.SourceConnectionId == item.OpeningConnection &&
                        item.InstalledCorruptor.TableId == item.Table;
                }
                else success &= opening.Routing?.DatabaseAccess?.Table.Id == item.Table &&
                    opening.Routing.DatabaseAccess.CompletionDamageApplied > 0;
                if (!success) { FinishAttack("abandoned", "opening_effect_not_applied", now); return; }
                item.FollowupAt = opening.ResolvedAtSeconds + item.SampledOffset;
                host.Recorder?.RecordAttackEvent("attack_followup_scheduled", item.Id, item.Kind, item.Variant,
                    now, item.Origin, item.Target, null, item.SampledOffset, item.Opportunity,
                    item.Participants.ToArray(), item.Emitted, "actual_opening_effect", item.FollowupAt,
                    item.Target, tableId: item.Table, infection: item.InstalledCorruptor);
            }
            if (now + .00001f < item.FollowupAt) return;
            if (item.Kind == "corruption" && host.CorruptorFor(target) != item.InstalledCorruptor)
            { FinishAttack("abandoned", "installed_corruptor_removed", now); return; }
            int count = item.Kind == "sabotage" ? 1 : attackRandom.Next(1, Mathf.Clamp(dbExploitationMaxParticipants, 1, 2) + 1);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    bool delivery = item.Kind == "sabotage";
                    var plan = traffic.GenerateDatabaseAttackPlan(now, target, item.Table,
                        delivery ? dbSabotageCarrierWork : dbExploitationWork, delivery ? dbCarrierLoad : dbExploitationLoad,
                        delivery, 0, attackRandom);
                    if (plan == null) { FinishAttack("abandoned", "db_followup_unavailable", now); return; }
                    plan = plan.ForEvent(item.Id); traffic.QueueSpawnPlan(plan, delivery ? "sabotage_carrier" : "corruption_exploitation");
                    item.Participants.Add(plan.ConnectionId); item.Emitted++;
                }
                FinishAttack("dispatched", null, now);
            }
            catch (InvalidOperationException error) { FinishAttack("abandoned", "db_followup_unavailable: " + error.Message, now); }
        }
    }
}
