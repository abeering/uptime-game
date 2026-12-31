using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // Presentation-only ordering in each physical link's NodeA-to-NodeB frame.
    // Routes are small in the current scene, so a bounded global adjacent-swap search is sufficient.
    public sealed class RouteLaneOrder
    {
        public sealed class Route
        {
            public readonly string Id;
            public readonly NodeView[] Nodes;
            public readonly PhysicalLinkView[] Links;

            public Route(string id, NodeView[] nodes, PhysicalLinkView[] links)
            {
                Id = id;
                Nodes = nodes;
                Links = links;
            }
        }

        private readonly Dictionary<PhysicalLinkView, List<string>> orders =
            new Dictionary<PhysicalLinkView, List<string>>();
        private readonly List<Route> previousRoutes = new List<Route>();
        private readonly Dictionary<NodeView, Vector2> previousPositions =
            new Dictionary<NodeView, Vector2>();
        private readonly Dictionary<PhysicalLinkView, List<string>> previousOrders =
            new Dictionary<PhysicalLinkView, List<string>>();

        public IReadOnlyDictionary<PhysicalLinkView, List<string>> Orders => orders;
        public int SolveCount { get; private set; }

        public void Clear()
        {
            orders.Clear();
            previousRoutes.Clear();
            previousPositions.Clear();
            previousOrders.Clear();
            SolveCount = 0;
        }

        public void Update(IReadOnlyList<Route> routes, RectTransform area)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.LaneOrder);
            var active = new List<Route>(routes);
            active.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            if (!Changed(active, area))
                return;

            previousOrders.Clear();
            foreach (var entry in orders)
                previousOrders.Add(entry.Key, new List<string>(entry.Value));
            orders.Clear();
            previousRoutes.Clear();
            previousPositions.Clear();
            foreach (Route route in active)
            {
                previousRoutes.Add(new Route(route.Id, (NodeView[])route.Nodes.Clone(),
                    (PhysicalLinkView[])route.Links.Clone()));
                foreach (NodeView node in route.Nodes)
                    previousPositions[node] = Position(node, area);
                foreach (PhysicalLinkView link in route.Links)
                {
                    if (!orders.TryGetValue(link, out List<string> users))
                    {
                        users = new List<string>();
                        orders.Add(link, users);
                    }
                    if (!users.Contains(route.Id))
                        users.Add(route.Id);
                }
            }

            var links = new List<PhysicalLinkView>(orders.Keys);
            links.Sort((a, b) => StringComparer.Ordinal.Compare(a.LinkId, b.LinkId));
            foreach (PhysicalLinkView link in links)
            {
                List<string> users = orders[link];
                if (!previousOrders.TryGetValue(link, out List<string> old))
                    continue;
                users.Sort((a, b) =>
                {
                    int rank = PreviousRank(old, a).CompareTo(PreviousRank(old, b));
                    return rank != 0 ? rank : StringComparer.Ordinal.Compare(a, b);
                });
            }

            // The score considers all occupied links after each candidate change. Repeatedly
            // take the best improvement, with stable link/ID order resolving exact ties.
            int placements = 0;
            foreach (PhysicalLinkView link in links) placements += orders[link].Count;
            int limit = Mathf.Min(256, Mathf.Max(16, placements * 8));
            var scoring = new ScoringContext(active, links, orders, previousOrders, area);
            for (int pass = 0; pass < limit; pass++)
            {
                float baseline = scoring.Score();
                float best = baseline - 0.001f;
                PhysicalLinkView bestLink = null;
                int bestIndex = -1, bestLinkIndex = -1;
                for (int linkIndex = 0; linkIndex < links.Count; linkIndex++)
                {
                    PhysicalLinkView link = links[linkIndex];
                    List<string> users = orders[link];
                    for (int i = 0; i + 1 < users.Count; i++)
                    {
                        Swap(users, i);
                        scoring.Swap(linkIndex, i);
                        float candidate = scoring.Score();
                        scoring.Swap(linkIndex, i);
                        Swap(users, i);
                        if (candidate < best - 0.0001f)
                        {
                            best = candidate;
                            bestLink = link;
                            bestIndex = i;
                            bestLinkIndex = linkIndex;
                        }
                    }
                }
                if (bestLink == null)
                    break;
                Swap(orders[bestLink], bestIndex);
                scoring.Swap(bestLinkIndex, bestIndex);
            }
            SolveCount++;
        }

        private bool Changed(List<Route> active, RectTransform area)
        {
            if (active.Count != previousRoutes.Count)
                return true;
            for (int i = 0; i < active.Count; i++)
            {
                Route a = active[i];
                Route b = previousRoutes[i];
                if (a.Id != b.Id || a.Nodes.Length != b.Nodes.Length ||
                    a.Links.Length != b.Links.Length)
                    return true;
                for (int n = 0; n < a.Nodes.Length; n++)
                    if (a.Nodes[n] != b.Nodes[n] ||
                        !previousPositions.TryGetValue(a.Nodes[n], out Vector2 old) ||
                        (Position(a.Nodes[n], area) - old).sqrMagnitude > 0.25f)
                        return true;
                for (int n = 0; n < a.Links.Length; n++)
                    if (a.Links[n] != b.Links[n])
                        return true;
            }
            return false;
        }

        // Immutable geometry/topology for one membership-change search. Candidate swaps
        // only change integer orders/ranks. Keep the original addition order, constants,
        // search limit and tie thresholds, including repeated .55f group penalties.
        private sealed class ScoringContext
        {
            private sealed class LinkData
            {
                public int[] Users, Ranks, Previous, AtA, AtB;
                public float[] SideA, SideB;
                public Vector2 NormalA, NormalB, DirectionA, DirectionB;
                public float Step;
            }
            private struct Continuity
            { public int First, Second, A, B; public float Sign; }
            private struct Transit
            { public int First, Second, Route; public float Sign; }
            private readonly LinkData[] data;
            private readonly List<Continuity> continuity = new List<Continuity>();
            private readonly List<Transit> transits = new List<Transit>();

            public ScoringContext(List<Route> routes, List<PhysicalLinkView> links,
                Dictionary<PhysicalLinkView, List<string>> orders,
                Dictionary<PhysicalLinkView, List<string>> previous, RectTransform area)
            {
                var routeIndex = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < routes.Count; i++) routeIndex.Add(routes[i].Id, i);
                var linkIndex = new Dictionary<PhysicalLinkView, int>();
                data = new LinkData[links.Count];
                for (int i = 0; i < links.Count; i++) linkIndex.Add(links[i], i);
                for (int i = 0; i < links.Count; i++)
                {
                    PhysicalLinkView link = links[i];
                    PhysicalEdgePath path = link.Geometry(area);
                    int count = routes.Count;
                    var d = new LinkData { Users = new int[orders[link].Count],
                        Ranks = new int[count], Previous = new int[count],
                        AtA = new int[count], AtB = new int[count],
                        SideA = new float[count], SideB = new float[count],
                        NormalA = new Vector2(-path.EntryDirection.y, path.EntryDirection.x),
                        NormalB = new Vector2(-path.ExitDirection.y, path.ExitDirection.x),
                        DirectionA = path.EntryDirection, DirectionB = -path.ExitDirection,
                        Step = Mathf.Min(17f, link.BundleWidth(area) / Mathf.Max(1, orders[link].Count)) };
                    previous.TryGetValue(link, out var old);
                    for (int r = 0; r < count; r++)
                    { d.Ranks[r] = -1; d.Previous[r] = old != null ? old.IndexOf(routes[r].Id) : -1; }
                    for (int u = 0; u < d.Users.Length; u++)
                    { int r = routeIndex[orders[link][u]]; d.Users[u] = r; d.Ranks[r] = u; }
                    data[i] = d;
                }
                for (int i = 0; i < links.Count; i++)
                    for (int r = 0; r < routes.Count; r++)
                    {
                        var d = data[i];
                        PhysicalLinkView a = OtherLink(routes[r], links[i], links[i].NodeA);
                        PhysicalLinkView b = OtherLink(routes[r], links[i], links[i].NodeB);
                        d.AtA[r] = a != null ? linkIndex[a] : -1;
                        d.AtB[r] = b != null ? linkIndex[b] : -1;
                        d.SideA[r] = a != null ? Vector2.Dot(Direction(linkIndex[a], links[i].NodeA, links), d.NormalA) : 0f;
                        d.SideB[r] = b != null ? Vector2.Dot(Direction(linkIndex[b], links[i].NodeB, links), d.NormalB) : 0f;
                    }
                for (int i = 0; i < routes.Count; i++)
                    for (int j = i + 1; j < routes.Count; j++)
                        foreach (PhysicalLinkView first in routes[i].Links)
                        {
                            int f = linkIndex[first];
                            if (data[f].Ranks[j] < 0) continue;
                            for (int end = 0; end < 2; end++)
                            {
                                NodeView node = end == 0 ? first.NodeA : first.NodeB;
                                int second = end == 0 ? data[f].AtA[i] : data[f].AtB[i];
                                int other = end == 0 ? data[f].AtA[j] : data[f].AtB[j];
                                if (second < 0 || second != other) continue;
                                float alignment = Vector2.Dot(Normal(f, node, links), Normal(second, node, links));
                                if (Mathf.Abs(alignment) < .15f) continue;
                                continuity.Add(new Continuity { First = f, Second = second,
                                    A = i, B = j, Sign = Mathf.Sign(alignment) });
                            }
                        }
                for (int r = 0; r < routes.Count; r++)
                    for (int hop = 0; hop + 1 < routes[r].Links.Length; hop++)
                    {
                        int a = linkIndex[routes[r].Links[hop]], b = linkIndex[routes[r].Links[hop + 1]];
                        NodeView node = routes[r].Nodes[hop + 1];
                        if (Vector2.Dot(Direction(a, node, links), Direction(b, node, links)) > -.97f) continue;
                        transits.Add(new Transit { First = a, Second = b, Route = r,
                            Sign = Mathf.Sign(Vector2.Dot(Normal(a, node, links), Normal(b, node, links))) });
                    }
            }
            private Vector2 Direction(int link, NodeView node, List<PhysicalLinkView> links) =>
                node == links[link].NodeA ? data[link].DirectionA : data[link].DirectionB;
            private Vector2 Normal(int link, NodeView node, List<PhysicalLinkView> links) =>
                node == links[link].NodeA ? data[link].NormalA : data[link].NormalB;
            public void Swap(int link, int index)
            {
                var d = data[link]; int a = d.Users[index], b = d.Users[index + 1];
                d.Users[index] = b; d.Users[index + 1] = a;
                d.Ranks[a] = index + 1; d.Ranks[b] = index;
            }
            public float Score()
            {
                float score = 0f;
                foreach (var d in data)
                    for (int i = 0; i < d.Users.Length; i++)
                    {
                        int a = d.Users[i];
                        for (int j = i + 1; j < d.Users.Length; j++)
                        {
                            int b = d.Users[j];
                            if (d.Previous[a] >= 0 && d.Previous[b] >= 0 && d.Previous[a] > d.Previous[b]) score += .15f;
                            EndPenalty(ref score, d.Users, d.AtA, d.SideA, i, j, a, b);
                            EndPenalty(ref score, d.Users, d.AtB, d.SideB, i, j, a, b);
                        }
                    }
                foreach (var c in continuity)
                {
                    int first = Math.Sign(data[c.First].Ranks[c.A] - data[c.First].Ranks[c.B]);
                    int second = Math.Sign(data[c.Second].Ranks[c.A] - data[c.Second].Ranks[c.B]);
                    if (first * second * c.Sign < 0f) score += 8f;
                }
                foreach (var t in transits)
                {
                    var a = data[t.First]; var b = data[t.Second];
                    float left = (a.Ranks[t.Route] - (a.Users.Length - 1) * .5f) * a.Step;
                    float right = (b.Ranks[t.Route] - (b.Users.Length - 1) * .5f) * b.Step * t.Sign;
                    score += .035f * Mathf.Abs(left - right);
                }
                return score;
            }
            private static void EndPenalty(ref float score, int[] users, int[] branches,
                float[] sides, int i, int j, int a, int b)
            {
                if (branches[a] == branches[b])
                {
                    if (branches[a] >= 0)
                        for (int between = i + 1; between < j; between++)
                            if (branches[users[between]] != branches[a]) score += .55f;
                }
                else if (sides[a] > sides[b] + .1f) score += 2f;
            }
        }

        private static PhysicalLinkView OtherLink(Route route, PhysicalLinkView link, NodeView node)
        {
            for (int i = 0; i < route.Links.Length; i++)
                if (route.Links[i] == link)
                {
                    if (route.Nodes[i] == node && i > 0) return route.Links[i - 1];
                    if (route.Nodes[i + 1] == node && i + 1 < route.Links.Length)
                        return route.Links[i + 1];
                }
            return null;
        }

        private static Vector2 Position(NodeView node, RectTransform area) =>
            area.InverseTransformPoint(node.transform.position);

        private static int PreviousRank(List<string> old, string id)
        {
            int rank = old.IndexOf(id);
            return rank >= 0 ? rank : old.Count;
        }

        private static void Swap(List<string> users, int index)
        {
            string item = users[index];
            users[index] = users[index + 1];
            users[index + 1] = item;
        }
    }
}
