using System;
using System.Collections.Generic;
using System.Text;

namespace Uptime.Connections
{
    // Truthful summaries shared by the two authored instruments. No hidden-hostility filtering.
    public static class InfrastructureReadout
    {
        public static string Vacuum(DatabaseState db) => db.Vacuum == null ? (db.InterruptedVacuumTable == null ? "VACUUM IDLE · ONE PER DB" : "VACUUM INTERRUPTED / " + db.InterruptedVacuumTable + "\nNO RESTORATION · SELECT TABLE TO RETRY") :
            $"VACUUM {db.Vacuum.Table.Id}  {db.Vacuum.CompletedWork:0.#}/{db.Vacuum.RequiredWork:0.#} WORK\nLOAD {db.Resources.MaintenanceAllocatedLoad:0.#}/{db.Vacuum.RequestedLoad:0.#} · CONTINUES AFTER CLOSE";
        public static bool PolicyRoute(LogicalConnectionState c, NodeView api)
        { foreach (var stop in c.Route) if (stop.Node == api) return true; return false; }
        public static string Summary(SimulationHost host, NodeView node)
        {
            var jobs = host.JobsFor(node);
            if (jobs != null)
            {
                int running = 0; JobsTask due = null;
                foreach(var t in jobs.Queue) { if(t.Execution?.IsLive==true) running++; if(due==null || t.Deadline<due.Deadline) due=t; }
                return (jobs.Paused?"PAUSED":"PLAYING")+$" · {running}/{jobs.Slots} RUNNING\n{jobs.Queue.Count-running} WAITING / SUSPENDED\n"+
                    (due==null?"NO TASK DEADLINE":$"NEXT {due.Target} {Math.Max(0,due.Deadline-host.SimulationTimeSeconds):0}s")+"\nSSH / CONTROL + QUEUE";
            }
            if (UserIdentity.IsType(node,"AUTH")) return host.AuthNodeUsable(node)?host.AuthSummary():"USER CAPABILITY UNAVAILABLE\nACCESS POLICIES RETAINED\nENFORCEMENT VIA USABLE AUTH";
            var db = host.DatabaseFor(node);
            if (db != null)
            {
                float lowest = 1; int attention = 0, stopped = 0;
                foreach (var table in db.Tables) { lowest = Math.Min(lowest, table.Efficiency); if (table.Efficiency < host.DatabaseTuning.attentionEfficiency) attention++; if (table.Efficiency == 0) stopped++; }
                string job = db.Vacuum == null ? "VACUUM IDLE" : $"VACUUM {db.Vacuum.Table.Id} {db.Vacuum.CompletedWork / db.Vacuum.RequiredWork:P0}";
                string recent = db.Activity.Count == 0 ? "NO TABLE ACCESS YET" : AccessIdentity(host, db.Activity[0]) + " " + db.Activity[0].Kind.ToString().ToUpperInvariant() + " " + db.Activity[0].Table.Id;
                return $"LOWEST {lowest * 100:0.##}% · CARE {attention}\n{stopped} TABLES AT ZERO\n{job}\n{recent}\nSSH {node.NodeId} / DETAILS";
            }
            int active = 0, matching = 0, redirected = 0;
            var destinations = new SortedSet<string>(StringComparer.Ordinal);
            string policy = node == host.CacheConfigurationNode ? host.CachePurposeId : host.ApiFavoredPurposeId;
            if (host.RuntimeConnections != null) foreach (var c in host.RuntimeConnections)
            {
                if (!c.IsLive) continue;
                bool relevant = node == host.ApiConfigurationNode ? PolicyRoute(c, node) : node == host.CacheConfigurationNode ? c.CurrentOperation == OperationKind.Read : c.TargetNode == node;
                if (!relevant) continue; active++;
                if (!string.IsNullOrEmpty(policy) && c.Definition.ProfileId == policy) matching++;
                if (c.IsCached && c.TargetNode == node) redirected++;
                destinations.Add(c.TargetNode.NodeId);
            }
            if (node == host.ApiConfigurationNode) return $"FAVORED {Empty(policy)}\n{active} LIVE · {matching} MATCHING\nWEIGHT ×{host.ApiAllocationWeight:G3} · DEST {destinations.Count}\nTO {Destinations(destinations)}\nSSH {node.NodeId} / DETAILS";
            if (node == host.CacheConfigurationNode) return $"CACHED {Empty(policy)}\n{active} READs · {matching} MATCHING\n{redirected} REDIRECTED\nWORK ×{host.CachedWorkMultiplier:G3} · LOAD ×{host.CachedLoadMultiplier:G3}\nSSH {node.NodeId} / DETAILS";
            return $"{active} LIVE DESTINATION OPS\nTO {Destinations(destinations)}\nINSPECT {node.NodeId} / STATUS\nNO LOCAL CONFIGURATION";
        }
        private static string AccessIdentity(SimulationHost host, DatabaseAccess access)
        {
            var c = host.FindConnection(access.ConnectionId);
            return c?.IsLive == true ? c.KnownIdentity : access.ObservedIdentity ?? "??";
        }
        private static string Destinations(SortedSet<string> nodes)
        {
            var list = new List<string>(nodes);
            return list.Count == 0 ? "NONE" : string.Join(", ", list.GetRange(0, Math.Min(2, list.Count))) + (list.Count > 2 ? " +" + (list.Count - 2) : "");
        }
        private static string Empty(string value) => string.IsNullOrEmpty(value) ? "NONE" : value;
        public static string Activity(SimulationHost host, NodeView node, int offset, int count)
        {
            var b = new StringBuilder(); var db = host.DatabaseFor(node);
            if (db != null)
            {
                b.AppendLine("OBSERVED TABLE ACCESS / MOST RECENT FIRST");
                b.AppendLine($"{db.Activity.Count} / 32 RETAINED · ↑↓ SCROLL · rows begin on processing");
                int start = Math.Min(offset, Math.Max(0, db.Activity.Count - count));
                for (int i = start; i < Math.Min(start + count, db.Activity.Count); i++)
                {
                    var a = db.Activity[i]; var c = host.FindConnection(a.ConnectionId);
                    string status = c?.IsDemanding == true && c.CurrentOperationIndex == a.OperationIndex && c.Routing?.DatabaseAccess == a ?
                        (a.Table.Efficiency == 0 ? "WAITING" : "PROCESSING") : c?.Resolution?.ToString().ToUpperInvariant() ?? "PRIOR ACCESS";
                    b.AppendLine($"{AccessIdentity(host, a)}  {a.Kind.ToString().ToUpperInvariant()} / {a.Table.Id}  {status}");
                    b.AppendLine($"{c?.Definition.ClaimedPurpose} · OP {a.OperationIndex + 1} · {a.ProductiveWork:0.#} WORK");
                }
                if (db.Activity.Count == 0) b.AppendLine("\nNo operation has begun DB processing.");
                b.Append($"\n{Math.Min(start + 1, db.Activity.Count)}–{Math.Min(start + count, db.Activity.Count)} / {db.Activity.Count}");
            }
            else
            {
                b.AppendLine("LIVE ACTUAL ROUTES / ID · PURPOSE · DESTINATION");
                int index = 0, shown = 0;
                if (host.RuntimeConnections != null) foreach (var c in host.RuntimeConnections)
                {
                    if (!c.IsLive || (node == host.ApiConfigurationNode ? !PolicyRoute(c, node) : c.CurrentOperation != OperationKind.Read)) continue;
                    if (index++ < offset || shown++ >= count) continue;
                    b.AppendLine($"{c.KnownIdentity} · {c.Definition.ClaimedPurpose}");
                    b.AppendLine($"{c.CurrentOperation.ToString().ToUpperInvariant()} → {c.TargetNode.NodeId} · {c.Lifecycle} · LOAD {c.AllocatedLoad:0.#}/{c.DesiredLoad:0.#}" + (c.IsCached ? " · CACHED" : ""));
                }
                b.Append($"\n{index} LIVE ROWS · ↑↓ SCROLL");
            }
            return b.ToString();
        }
    }
}
