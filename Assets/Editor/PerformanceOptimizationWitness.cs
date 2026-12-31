using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Same fixtures run against merged #182 and optimized code in disposable copies.
    // Golden outputs freeze search results, not timings or intermediate invisible layouts.
    public static class PerformanceOptimizationWitness
    {
        [Serializable] private sealed class Entry { public string key, value; }
        [Serializable] private sealed class Results { public string baseline = "72c7f79"; public List<Entry> entries = new(); }
        private const string Evidence = "Docs/Review/ConnectionsPerformanceV1/Evidence";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static void Capture() => Exercise(true);
        public static void Validate() => Exercise(false);
        public static void ValidateAndBuild() { Validate(); PerformanceInvestigation.Build(); }
        public static void ValidateAndRegressions() { Validate(); Regressions(); }
        public static void Regressions()
        {
            Directory.CreateDirectory(Evidence);
            var results = new List<string>(); bool failed = false;
            foreach (Action run in new Action[] { OrthogonalEdgeWitness.Run, OrthogonalEdgeFollowupWitness.Run,
                FixedBoardIdentityStabilityWitness.Run, WormWitness.Run, PayloadLauncherWitness.Run,
                RouteTransitionWitness.Run, SummaryPresentationWitness.Run, ConnectionPresentationWitness.Run })
            {
                string filter = PerformanceInvestigationRunner.Arg("-performanceRegressionFilter", "");
                if (filter.Length > 0 && !filter.Split(',').Contains(run.Method.DeclaringType.Name)) continue;
                try { run(); results.Add("PASS " + run.Method.DeclaringType.Name); }
                catch (Exception error) { failed = true; results.Add("FAIL " + run.Method.DeclaringType.Name + "\n" + error); }
            }
            File.WriteAllLines(Evidence + "/regressions.txt", results);
            if (failed) throw new Exception("Presentation witness failures: see " + Evidence + "/regressions.txt");
        }

        private static void Exercise(bool capture)
        {
            Directory.CreateDirectory(Evidence);
            var result = new Results();
            foreach (string sceneName in new[] { "Connections", "ConnectionsAdvanced", "ConnectionsEndgame" })
            {
                EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity");
                var paths = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
                var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                var canvas = paths.GetComponentInParent<Canvas>();
                var camera = new GameObject("Performance fidelity camera", typeof(Camera)).GetComponent<Camera>();
                var texture = new RenderTexture(1920, 1080, 24);
                try
                {
                    camera.orthographic = true; camera.targetTexture = texture;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1f;
                    Canvas.ForceUpdateCanvases();
                    var links = host.PhysicalLinks.Select(l => l.View).OrderBy(l => l.LinkId, StringComparer.Ordinal).ToArray();
                    var samples = new List<PhysicalLinkView> { links[0], links[links.Length - 1] };
                    foreach (var link in links)
                    {
                        var p = link.Geometry(paths.NetworkArea);
                        if (p.IsBent || Mathf.Abs(p.EntryDirection.x) < .01f || Mathf.Abs(p.EntryDirection.y) < .01f)
                            if (!samples.Any(e => e.IsBent == link.IsBent &&
                                Vector2.Dot(e.Geometry(paths.NetworkArea).EntryDirection, p.EntryDirection) > .99f)) samples.Add(link);
                    }
                    foreach (var link in samples.Distinct())
                    foreach (int count in new[] { 1, 3, 6, 9, 12, 24 })
                    foreach (bool pillless in new[] { false, true })
                    {
                        bool[] eligible = Enumerable.Range(0, count).Select(i => !pillless || i % 4 != 0).ToArray();
                        var layout = identity.ResolveLayout(link, count, paths.MaxLineWidth, paths.MinLineWidth,
                            paths.MinLineGap, default, eligible);
                        result.entries.Add(new Entry { key = sceneName + "/packing/" + link.LinkId + "/" + count + "/" + pillless,
                            value = Fingerprint(layout) });
                    }
                    var random = new System.Random(1701);
                    var routes = new List<RouteLaneOrder.Route>();
                    var nodes = host.Nodes.Select(n => n.View).OrderBy(n => n.NodeId, StringComparer.Ordinal).ToArray();
                    for (int i = 0; i < 24; i++)
                    {
                        int a = random.Next(nodes.Length), b = random.Next(nodes.Length - 1);
                        if (b >= a) b++;
                        NodeView[] route = Route(nodes[a], nodes[b], links);
                        var edges = new PhysicalLinkView[route.Length - 1];
                        for (int hop = 0; hop < edges.Length; hop++) edges[hop] = links.First(l =>
                            l.NodeA == route[hop] && l.NodeB == route[hop + 1] || l.NodeB == route[hop] && l.NodeA == route[hop + 1]);
                        routes.Add(new RouteLaneOrder.Route("f" + i, route, edges));
                    }
                    var order = new RouteLaneOrder();
                    void Record(string key, List<RouteLaneOrder.Route> active)
                    {
                        order.Update(active, paths.NetworkArea);
                        result.entries.Add(new Entry { key = sceneName + "/lanes/" + key,
                            value = order.SolveCount + ":" + string.Join(";", order.Orders.OrderBy(p => p.Key.LinkId, StringComparer.Ordinal)
                                .Select(p => p.Key.LinkId + "=" + string.Join(",", p.Value))) });
                    }
                    foreach (int count in new[] { 1, 3, 6, 9, 16, 24 }) Record("add-" + count, routes.Take(count).ToList());
                    var retained = routes.Where((r, i) => i % 4 != 0).ToList();
                    Record("depart", retained);
                    retained.Reverse(); Record("unchanged-reverse-input", retained);
                    var nodeRect = (RectTransform)nodes[0].transform;
                    Vector2 prior = nodeRect.anchoredPosition;
                    nodeRect.anchoredPosition += new Vector2(.75f, .25f);
                    Record("node-move", retained);
                    nodeRect.anchoredPosition = prior; Record("node-restore", retained);
                    retained[0] = new RouteLaneOrder.Route(retained[0].Id, routes[0].Nodes, routes[0].Links);
                    Record("route-change", retained);
                }
                finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); texture.Release(); UnityEngine.Object.DestroyImmediate(texture); }
            }
            string path = Evidence + "/fidelity-baseline.json";
            if (capture) File.WriteAllText(path, JsonUtility.ToJson(result, true));
            else
            {
                var expected = JsonUtility.FromJson<Results>(File.ReadAllText(path));
                if (expected.entries.Count != result.entries.Count) throw new Exception("Fidelity fixture count changed");
                for (int i = 0; i < expected.entries.Count; i++)
                    if (expected.entries[i].key != result.entries[i].key || expected.entries[i].value != result.entries[i].value)
                        throw new Exception("Presentation fidelity changed: " + expected.entries[i].key + "\nexpected " + expected.entries[i].value + "\nobserved " + result.entries[i].value);
                File.WriteAllText(Evidence + "/fidelity-checks.txt", "PASS " + result.entries.Count + " exact baseline packing and lane-order/cache results across three authored scenes\n");
            }
            Debug.Log("Performance optimization fidelity " + (capture ? "capture" : "validation") + " PASS: " + result.entries.Count);
        }
        private static string Fingerprint(IdentityPacking.Layout layout)
        {
            var text = new StringBuilder().Append(layout.Stage).Append('|').Append(layout.SummaryRequired);
            void Number(float n) => text.Append('|').Append(n.ToString("R", Inv));
            void Point(Vector2 p) { Number(p.x); Number(p.y); }
            Number(layout.LineWidth); Number(layout.LineGap);
            foreach (var section in layout.Segments)
            {
                text.Append("|section");
                foreach (var lane in section) { text.Append('|').Append(lane.Id); Point(lane.Start); Point(lane.End); Number(lane.Width); }
            }
            foreach (var page in layout.Schedule)
            {
                text.Append("|page");
                foreach (var p in page)
                {
                    text.Append('|').Append(p.LaneIndex).Append('|').Append(p.SegmentIndex); Number(p.Fraction);
                    Point(p.Bounds.Center); Point(p.Bounds.Along); Point(p.Bounds.Across); Point(p.Bounds.HalfSize);
                }
            }
            return text.ToString();
        }
        internal static NodeView[] Route(NodeView origin, NodeView target, PhysicalLinkView[] links)
        {
            var prior = new Dictionary<NodeView, NodeView> { [origin] = null };
            var queue = new Queue<NodeView>(); queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var node = queue.Dequeue(); if (node == target) break;
                foreach (var edge in links)
                {
                    var next = edge.NodeA == node ? edge.NodeB : edge.NodeB == node ? edge.NodeA : null;
                    if (next == null || prior.ContainsKey(next)) continue;
                    prior.Add(next, node); queue.Enqueue(next);
                }
            }
            var route = new List<NodeView>();
            for (var node = target; node != null; node = prior[node]) route.Add(node);
            route.Reverse(); return route.ToArray();
        }
    }
}
