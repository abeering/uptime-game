using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Measures the production packing component against authored scene geometry.
    public static class ConnectionPresentationWitness
    {
        private const string Output = "Docs/Review/ConnectionsIndividualPresentationV1";
        private static readonly int[] Counts = Enumerable.Range(1, 12)
            .Concat(new[] { 16, 20, 30 }).ToArray();

        public static void RunReview()
        {
            Run();
            ConnectionBoardCapture.Run();
        }

        public static void RunRegressions()
        {
            Directory.CreateDirectory(Output);
            var results = new List<string>();
            var suites = new (string name, Action run)[] {
                ("Geometry", GeometryWitness.Run),
                ("FixedBoard", FixedBoardWitness.Run),
                ("OrthogonalEdge", OrthogonalEdgeWitness.Run),
                ("OrthogonalEdgeFollowup", OrthogonalEdgeFollowupWitness.Run),
                ("FixedBoardIdentityStability", FixedBoardIdentityStabilityWitness.Run),
                ("GeneratedIdentity", GeneratedIdentityWitness.Run),
                ("Traffic", TrafficWitness.Run),
                ("Payload", PayloadWitness.Run),
                ("Worm", WormWitness.Run)
            };
            foreach (var suite in suites)
                try
                {
                    suite.run();
                    results.Add("PASS " + suite.name);
                }
                catch (Exception error)
                {
                    results.Add("FAIL " + suite.name + ": " +
                        error);
                }
            File.WriteAllLines(Path.Combine(Output, "regressions.txt"), results);
            Debug.Log("Connection presentation regressions: " +
                string.Join("; ", results));
        }

        public static void RunPayloadWorm()
        {
            PayloadWitness.Run();
            WormWitness.Run();
        }

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            var rows = new List<string> {
                "scene,edge,geometry,count,width,gap,footprint,visible,phases,stage,summary,other_rail_conflicts,pill_conflicts,node_conflicts,sections_used"
            };
            foreach (string scene in new[] { "Connections", "ConnectionsAdvanced" })
            {
                EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
                var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
                var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
                var canvas = identity.GetComponentInParent<Canvas>();
                var camera = new GameObject("Connection presentation witness camera", typeof(Camera))
                    .GetComponent<Camera>();
                var target = new RenderTexture(1920, 1080, 24);
                try
                {
                    camera.orthographic = true;
                    camera.targetTexture = target;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                    Canvas.ForceUpdateCanvases();
                    var links = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(
                        FindObjectsSortMode.None).OrderBy(link => link.LinkId).ToArray();
                    foreach (PhysicalLinkView link in links)
                    {
                        PhysicalEdgePath path = link.Geometry(presenter.NetworkArea);
                        string geometry = path.IsBent ? "bent" :
                            Mathf.Abs(path.EntryDirection.x) < .01f ? "vertical" :
                            Mathf.Abs(path.EntryDirection.y) < .01f ? "horizontal" : "diagonal";
                        foreach (int count in Counts)
                        {
                            IdentityPacking.Layout layout = identity.ResolveLayout(link, count,
                                presenter.MaxLineWidth, presenter.MinLineWidth,
                                presenter.MinLineGap);
                            if (layout == null || layout.Lanes.Length != count ||
                                layout.Segments.Length != path.SegmentCount)
                                throw new InvalidOperationException(scene + "/" + link.LinkId +
                                    "/" + count + " invalid layout");
                            int otherRails = 0, pills = 0, nodes = 0;
                            foreach (List<IdentityPacking.Placement> phase in layout.Schedule)
                                for (int p = 0; p < phase.Count; p++)
                                {
                                    var placement = phase[p];
                                    for (int q = 0; q < p; q++)
                                        if (IdentityPacking.Intersects(placement.Bounds,
                                            phase[q].Bounds, identity.MinimumPillGap)) pills++;
                                    foreach (IdentityPacking.Lane[] section in layout.Segments)
                                        for (int lane = 0; lane < section.Length; lane++)
                                        {
                                            int sectionIndex = Array.IndexOf(layout.Segments, section);
                                            if (lane == placement.LaneIndex &&
                                                sectionIndex == placement.SegmentIndex) continue;
                                            if (IdentityPacking.SegmentIntersects(placement.Bounds,
                                                section[lane].Start, section[lane].End,
                                                layout.LineWidth * .5f)) otherRails++;
                                        }
                                    foreach (NodeView node in new[] { link.NodeA, link.NodeB })
                                    {
                                        Rect rect = EdgeGeometry.CardRect(node, presenter.NetworkArea);
                                        if (IdentityPacking.Intersects(placement.Bounds,
                                            new IdentityPacking.PillBounds(rect.center,
                                                Vector2.right, rect.size), 0f)) nodes++;
                                    }
                                }
                            int visible = layout.Schedule.Count > 0 ? layout.Schedule[0].Count : 0;
                            string sections = layout.Schedule.Count > 0 ? string.Join("+",
                                layout.Schedule[0].Select(p => p.SegmentIndex).Distinct()
                                    .OrderBy(i => i)) : "";
                            rows.Add(string.Join(",", scene, link.LinkId, geometry, count,
                                Number(layout.LineWidth), Number(layout.LineGap),
                                Number(count * layout.LineWidth + (count - 1) * layout.LineGap),
                                visible, layout.Schedule.Count, layout.Stage,
                                layout.SummaryRequired, otherRails, pills, nodes, sections));
                            if (pills != 0 || nodes != 0)
                                throw new InvalidOperationException(rows.Last());
                            if (layout.SummaryRequired == IdentityPacking.SummaryCause.None &&
                                (visible != count || otherRails != 0 ||
                                 layout.LineWidth < identity.FullFidelityLineWidth - .01f))
                                throw new InvalidOperationException("False individual success: " + rows.Last());
                        }
                    }
                    if (scene == "ConnectionsAdvanced")
                    {
                        CheckStraightTransit(links, presenter.NetworkArea, identity);
                        // The capacity sweep above deliberately enters V1.1 summary.
                        // Reset its dwell before checking a fresh ordinary reverse route.
                        identity.BeginFrame(); identity.EndFrame();
                        CheckReversePills(links.Single(link => link.LinkId == "E6"),
                            presenter, identity);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(camera.gameObject);
                    UnityEngine.Object.DestroyImmediate(target);
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            File.WriteAllLines(Path.Combine(Output, "capacity.csv"), rows);
            Debug.Log("ConnectionPresentationWitness PASS: " + (rows.Count - 1) +
                " production edge/count layouts.");
        }

        private static string Number(float value) =>
            value.ToString("0.##", CultureInfo.InvariantCulture);

        private static void CheckReversePills(PhysicalLinkView link,
            LogicalPathPresenter presenter, IdentityPresenter identity)
        {
            const int count = 8;
            IdentityPacking.Layout layout = identity.ResolveLayout(link, count,
                presenter.MaxLineWidth, presenter.MinLineWidth, presenter.MinLineGap);
            var lines = new List<IdentityPresenter.LiveLine>();
            PhysicalEdgePath geometry = link.Geometry(presenter.NetworkArea);
            for (int lane = 0; lane < count; lane++)
            {
                float offset = EdgeGeometry.Offset(lane, count,
                    layout.LineWidth, layout.LineGap);
                Vector2[] reverse = geometry.LaneFrom(link.NodeB, -offset, -offset,
                    0f, false);
                lines.Add(new IdentityPresenter.LiveLine("c" + (lane + 1),
                    reverse[0], reverse[reverse.Length - 1], reverse[0],
                    reverse[reverse.Length - 1], Color.cyan, 1f,
                    layout.LineWidth, targetPoints: reverse,
                    visualPoints: reverse, reverse: true));
            }
            identity.BeginFrame();
            try
            {
                identity.PresentEdge(link, lines);
                foreach (IdentityPacking.Placement placement in layout.Schedule[0])
                {
                    string name = "E6 identity c" + (placement.LaneIndex + 1);
                    IdentityPillView pill = identity.GetComponentsInChildren<IdentityPillView>(true)
                        .SingleOrDefault(view => view.name == name);
                    if (pill == null || !pill.gameObject.activeInHierarchy ||
                        Vector2.Distance(((RectTransform)pill.transform).anchoredPosition,
                            placement.Bounds.Center) > 1f)
                        throw new InvalidOperationException("Reverse E6 pill position: " + name);
                }
            }
            finally
            {
                identity.BeginFrame(); identity.EndFrame();
            }
        }

        private static void CheckStraightTransit(PhysicalLinkView[] links,
            RectTransform area, IdentityPresenter identity)
        {
            PhysicalLinkView e1 = links.Single(link => link.LinkId == "E1");
            PhysicalLinkView e3 = links.Single(link => link.LinkId == "E3");
            NodeView ext = e1.NodeA.NodeId == "EXT1" ? e1.NodeA : e1.NodeB;
            NodeView web = e1.NodeA.NodeId == "WEB" ? e1.NodeA : e1.NodeB;
            NodeView auth = e3.NodeA.NodeId == "AUTH" ? e3.NodeA : e3.NodeB;
            if (ext.NodeId != "EXT1" || web.NodeId != "WEB" ||
                auth.NodeId != "AUTH" || e3.NodeA != web && e3.NodeB != web)
                throw new InvalidOperationException("Issue #138 route no longer matches E1/E3.");
            // The fixed-board scene rotates this old screenshot route. Reproduce
            // its straight-through geometry only in memory, then restore the scene.
            var extRect = (RectTransform)ext.transform;
            var authRect = (RectTransform)auth.transform;
            Vector2 oldExt = extRect.anchoredPosition;
            Vector2 oldAuth = authRect.anchoredPosition;
            Vector2 webPosition = ((RectTransform)web.transform).anchoredPosition;
            try
            {
                extRect.anchoredPosition = webPosition + Vector2.up * 300f;
                authRect.anchoredPosition = webPosition + Vector2.down * 300f;
                Canvas.ForceUpdateCanvases();
                if (Vector2.Dot(e1.ApproachDirection(web, area),
                    e3.ApproachDirection(web, area)) > -.99f)
                    throw new InvalidOperationException("b4 fixture is not collinear.");
                var routes = new List<RouteLaneOrder.Route> {
                    new RouteLaneOrder.Route("b4", new[] { ext, web, auth },
                        new[] { e1, e3 }),
                    new RouteLaneOrder.Route("a1", new[] { ext, web }, new[] { e1 }),
                    new RouteLaneOrder.Route("c2", new[] { ext, web }, new[] { e1 }),
                    new RouteLaneOrder.Route("d3", new[] { web, auth }, new[] { e3 }),
                    new RouteLaneOrder.Route("e4", new[] { web, auth }, new[] { e3 })
                };
                var order = new RouteLaneOrder();
                order.Update(routes, area);
                int solved = order.SolveCount;
                order.Update(routes, area);
                if (order.SolveCount != solved)
                    throw new InvalidOperationException("Unchanged b4 routes relaid out.");
                int rank1 = order.Orders[e1].IndexOf("b4");
                int rank3 = order.Orders[e3].IndexOf("b4");
                var counts = new Dictionary<PhysicalLinkView, int> {
                    { e1, 3 }, { e3, 3 } };
                var ports = NodePortPacking.Plan(counts, area, 12f, 5f);
                IdentityPacking.Layout first = identity.ResolveLayout(e1, 3,
                    12f, 2.5f, 5f, ports[e1]);
                IdentityPacking.Layout second = identity.ResolveLayout(e3, 3,
                    12f, 2.5f, 5f, ports[e3]);
                float offset1 = EdgeGeometry.Offset(rank1, 3, first.LineWidth,
                    first.LineGap) + (web == e1.NodeA ? ports[e1].AtA : ports[e1].AtB);
                float offset3 = (EdgeGeometry.Offset(rank3, 3,
                    second.LineWidth, second.LineGap) +
                    (web == e3.NodeA ? ports[e3].AtA : ports[e3].AtB)) *
                    Mathf.Sign(Vector2.Dot(
                    new Vector2(-e1.Geometry(area).EntryDirection.y,
                        e1.Geometry(area).EntryDirection.x),
                    new Vector2(-e3.Geometry(area).EntryDirection.y,
                        e3.Geometry(area).EntryDirection.x)));
                if (Mathf.Abs(offset1 - offset3) > .01f)
                    throw new InvalidOperationException("Issue #138 b4 straight transit misaligned: " +
                        offset1 + " vs " + offset3);
                File.WriteAllLines(Path.Combine(Output, "continuity.txt"), new[] {
                    "Issue #138: EXT1 -> WEB -> AUTH arranged collinearly in memory; scene restored afterward.",
                    "E1: width=" + Number(first.LineWidth) + ", gap=" +
                        Number(first.LineGap) + ", b4 WEB offset=" + Number(offset1),
                    "E3: width=" + Number(second.LineWidth) + ", gap=" +
                        Number(second.LineGap) + ", b4 WEB offset=" + Number(offset3),
                    "PASS matched actual offsets; unchanged route did not re-solve"
                });
                routes.RemoveAt(routes.Count - 1);
                order.Update(routes, area);
                if (!order.Orders[e1].Contains("b4") || !order.Orders[e3].Contains("b4"))
                    throw new InvalidOperationException("Issue #138 b4 lost after departure.");
                var congested = identity.ResolveLayout(e1, 20, 12f, 2.5f, 5f);
                var quiet = identity.ResolveLayout(e3, 1, 12f, 2.5f, 5f);
                if (congested.LineWidth >= identity.FullFidelityLineWidth ||
                    Mathf.Abs(quiet.LineWidth - 12f) > .01f)
                    throw new InvalidOperationException("Quiet downstream edge inherited congestion.");
            }
            finally
            {
                extRect.anchoredPosition = oldExt;
                authRect.anchoredPosition = oldAuth;
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
