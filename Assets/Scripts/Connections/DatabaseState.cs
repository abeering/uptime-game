using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    [Serializable]
    public sealed class DatabaseTuning
    {
        [Min(0)] public float readWearPerWork = .00004f;
        [Min(0)] public float writeWearPerWork = .00012f;
        [Min(0)] public float executeWearPerWork = .00008f;
        [Range(0, 1)] public float attentionEfficiency = .7f;
        [Min(.001f)] public float vacuumLoad = 3f, vacuumWork = 60f;
        [Range(0, 1)] public float acceleratedChance = .03f, completionChance = .025f, unexpectedChance = .03f;
        [Min(0)] public float acceleratedWearPerWork = .003f;
        [Min(0)] public float corruptorWearPerWork = .003f;
        [Range(0, 1)] public float completionDamage = .35f;
        public void Validate()
        {
            foreach (float value in new[] { readWearPerWork, writeWearPerWork, executeWearPerWork,
                attentionEfficiency, acceleratedWearPerWork, corruptorWearPerWork, acceleratedChance, completionChance, unexpectedChance, completionDamage })
                if (!float.IsFinite(value) || value < 0) throw new InvalidOperationException("Invalid DB tuning");
            if (attentionEfficiency > 1 || acceleratedChance > 1 || completionChance > 1 || unexpectedChance > 1 || completionDamage > 1)
                throw new InvalidOperationException("DB probabilities and efficiency fractions must be at most 1");
            if (!float.IsFinite(vacuumLoad) || !float.IsFinite(vacuumWork) || vacuumLoad <= 0 || vacuumWork <= 0)
                throw new InvalidOperationException("VACUUM requires positive finite LOAD and WORK");
        }
        public float Wear(OperationKind kind) => kind == OperationKind.Write ? writeWearPerWork :
            kind == OperationKind.Read ? readWearPerWork : executeWearPerWork;
    }

    // Independently composable plan data, copied with the concrete operation. Never exposes intent in access UI.
    [Serializable]
    public sealed class DatabaseBehavior
    {
        [SerializeField, Min(0)] private float extraWearPerWork;
        [SerializeField, Range(0, 1)] private float completionDamage;
        [SerializeField] private bool unexpectedAccess;
        // Narrow authored attack access; ordinary generation leaves this empty.
        [SerializeField] private string authoredTableId;
        public string AuthoredTableId => authoredTableId;
        public float ExtraWearPerWork => extraWearPerWork;
        public float CompletionDamage => completionDamage;
        public bool UnexpectedAccess => unexpectedAccess;
        public bool IsValid => float.IsFinite(extraWearPerWork) && extraWearPerWork >= 0 &&
            float.IsFinite(completionDamage) && completionDamage >= 0 && completionDamage <= 1 &&
            (string.IsNullOrEmpty(authoredTableId) || Array.IndexOf(DatabaseSchema.TableIds, authoredTableId) >= 0);
        public DatabaseBehavior(float extraWear = 0, float damage = 0, bool unexpected = false, string tableId = null)
        {
            if (!string.IsNullOrEmpty(tableId) && Array.IndexOf(DatabaseSchema.TableIds, tableId) < 0) throw new ArgumentException("Unknown authored table");
            authoredTableId = tableId;
            if (!float.IsFinite(extraWear) || extraWear < 0 || !float.IsFinite(damage) || damage < 0 || damage > 1)
                throw new ArgumentOutOfRangeException(nameof(damage));
            extraWearPerWork = extraWear; completionDamage = damage; unexpectedAccess = unexpected;
        }
        public DatabaseBehavior Copy() => new(extraWearPerWork, completionDamage, unexpectedAccess, authoredTableId);
    }

    public sealed class DatabaseTable
    {
        public string Id { get; }
        // One basis-point precision lets ordinary WORK-driven wear reach exactly zero
        // without an asymptotic, permanently nonzero tail. Fractional wear is retained.
        private int efficiencyBasisPoints = 10000;
        private double wearRemainder;
        public float Efficiency
        {
            get => efficiencyBasisPoints / 10000f;
            internal set { efficiencyBasisPoints = Mathf.RoundToInt(Mathf.Clamp01(value) * 10000); wearRemainder = 0; }
        }
        internal void Degrade(float amount)
        {
            if (amount <= 0 || efficiencyBasisPoints == 0) return;
            wearRemainder += amount;
            int points = (int)Math.Min(efficiencyBasisPoints, Math.Floor(wearRemainder * 10000 + .00001));
            efficiencyBasisPoints -= points; wearRemainder -= points / 10000.0;
            if (efficiencyBasisPoints == 0) wearRemainder = 0;
        }
        internal DatabaseTable(string id) => Id = id;
    }
    public sealed class DatabaseAccess
    {
        public DatabaseState Database { get; }
        public DatabaseTable Table { get; }
        public string ConnectionId { get; }
        public int OperationIndex { get; }
        public OperationKind Kind { get; }
        public float CommittedAtSeconds { get; }
        public float? BeganAtSeconds { get; internal set; }
        public string ObservedIdentity { get; internal set; }
        public float ProductiveWork { get; internal set; }
        internal bool CompletionApplied;
        public float CompletionDamageApplied { get; internal set; }
        internal DatabaseBehavior Behavior { get; }
        internal DatabaseAccess(DatabaseState db, DatabaseTable table, LogicalConnectionState c, float time)
        { Database = db; Table = table; ConnectionId = c.ConnectionId; OperationIndex = c.CurrentOperationIndex;
            Kind = c.CurrentOperation; CommittedAtSeconds = time; Behavior = c.Definition.DatabaseBehaviorAt(c.CurrentOperationIndex); }
    }
    public sealed class DatabaseVacuum
    {
        public DatabaseTable Table { get; }
        public float RequestedLoad { get; }
        public float RequiredWork { get; }
        public float CompletedWork { get; internal set; }
        public float AllocatedLoad { get; internal set; }
        internal DatabaseVacuum(DatabaseTable table, DatabaseTuning tuning)
        { Table = table; RequestedLoad = tuning.vacuumLoad; RequiredWork = tuning.vacuumWork; }
    }
    public sealed class DatabaseState
    {
        public NodeResources Resources { get; }
        private readonly DatabaseTable[] tables;
        private readonly List<DatabaseAccess> activity = new();
        public IReadOnlyList<DatabaseTable> Tables => tables;
        public IReadOnlyList<DatabaseAccess> Activity => activity;
        public DatabaseVacuum Vacuum { get; internal set; }
        public string InterruptedVacuumTable { get; internal set; }
        internal DatabaseState(NodeResources resources)
        { Resources = resources; tables = Array.ConvertAll(DatabaseSchema.TableIds, id => new DatabaseTable(id)); }
        public DatabaseTable FindTable(string id) => Array.Find(tables, t => t.Id == id);
        internal void Observe(DatabaseAccess access, float time, string identity)
        {
            if (access.BeganAtSeconds.HasValue) return;
            access.BeganAtSeconds = time; access.ObservedIdentity = identity; activity.Insert(0, access);
            if (activity.Count > 32) activity.RemoveAt(activity.Count - 1);
        }
    }
    public static class DatabaseSchema
    {
        // Company schema, copied per instance. Unknown/authored/fallback PURPOSEs use the explicit kind defaults.
        public static readonly string[] TableIds = { "products", "customers", "orders", "inventory" };
        public static bool IsDatabase(NodeView node) => node != null &&
            (node.NodeId.Equals("DB", StringComparison.OrdinalIgnoreCase) ||
             node.NodeId.StartsWith("DB", StringComparison.OrdinalIgnoreCase) && int.TryParse(node.NodeId.Substring(2), out _));
        public static string[] Expected(string purpose, OperationKind kind)
        {
            switch ((purpose ?? "").ToLowerInvariant())
            {
                case "product-lookup": return kind == OperationKind.Write ? new[] { "products" } : new[] { "products", "inventory" };
                case "customer-login": return new[] { "customers" };
                case "cart-pricing": return kind == OperationKind.Read ? new[] { "products", "inventory" } : new[] { "orders" };
                case "order-submit": case "logs-checkout-evidence": return kind == OperationKind.Read ? new[] { "orders", "customers" } : new[] { "orders" };
                case "inventory-sync": return kind == OperationKind.Read ? new[] { "inventory", "products" } : new[] { "inventory" };
                case "sales-export": return kind == OperationKind.Write ? new[] { "orders" } : new[] { "orders", "products" };
                case "queue-dispatch": case "file-archive": return kind == OperationKind.Read ? new[] { "orders", "inventory" } : new[] { "inventory" };
                default: return kind == OperationKind.Read ? new[] { "products", "orders" } :
                    kind == OperationKind.Write ? new[] { "orders", "inventory" } : new[] { "inventory" };
            }
        }
        // Stable across processes and independent of traffic/company scheduling RNGs.
        public static int Hash(string text)
        { unchecked { uint h = 2166136261; foreach (char c in text) h = (h ^ c) * 16777619; return (int)(h & 0x7fffffff); } }
    }
}
