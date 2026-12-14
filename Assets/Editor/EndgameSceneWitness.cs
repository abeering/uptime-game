using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Checks the authored production scene and samples its actual generated model.
    public static class EndgameSceneWitness
    {
        const string Scene = "Assets/Scenes/ConnectionsEndgame.unity";
        const string Output = "Docs/Review/ConnectionsEndgameV0/generated-shift.txt";
        static readonly string[] ExpectedNodes =
            { "AUTH", "CACHE", "RPT", "WEB", "API", "DB", "JOBS", "QUEUE", "FILES",
              "EXT1", "EXT2", "EXT3" };
        static readonly string[] ExpectedEdges =
            { "EXT1-WEB", "WEB-API", "WEB-AUTH", "API-DB", "DB-RPT", "API-JOBS",
              "EXT2-JOBS", "API-CACHE", "API-QUEUE", "JOBS-QUEUE", "QUEUE-FILES",
              "DB-FILES", "EXT3-AUTH" };

        public static void Run()
        {
            EditorSceneManager.OpenScene(Scene);
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var traffic = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var recorder = UnityEngine.Object.FindFirstObjectByType<ConnectionsRunRecorder>();
            var preview = UnityEngine.Object.FindFirstObjectByType<GeometryPreview>();
            if (preview != null) preview.enabled = false;
            presenter?.SetPreviewMode(false);
            Check(host != null && traffic != null && presenter != null && identity != null &&
                recorder != null, "production host, traffic, path, identity and recorder");
            var nodes = host.Nodes.ToDictionary(n => n.View.NodeId, n => n.View);
            var links = host.PhysicalLinks.ToDictionary(l => l.View.LinkId, l => l.View);
            Check(nodes.Count == 12 && nodes.Keys.OrderBy(x => x).SequenceEqual(
                ExpectedNodes.OrderBy(x => x)), "exact nine internal and three ingress IDs");
            Check(links.Count == 13 && links.Keys.OrderBy(x => x).SequenceEqual(
                Enumerable.Range(1, 13).Select(i => "E" + i).OrderBy(x => x)),
                "exact thirteen edge IDs");
            for (int i = 1; i <= 13; i++)
            {
                var link = links["E" + i];
                string actual = link.NodeA.NodeId + "-" + link.NodeB.NodeId;
                string reverse = link.NodeB.NodeId + "-" + link.NodeA.NodeId;
                Check(actual == ExpectedEdges[i - 1] || reverse == ExpectedEdges[i - 1],
                    "E" + i + " endpoints");
                Check(link.ResourceLabel != null, "E" + i + " authored label");
            }
            Check(links.Count - nodes.Count + 1 == 2, "two independent graph cycles");
            foreach (var source in nodes.Values)
            {
                var reached = new HashSet<NodeView> { source };
                var pending = new Queue<NodeView>();
                pending.Enqueue(source);
                while (pending.Count > 0)
                {
                    var node = pending.Dequeue();
                    foreach (var link in links.Values)
                    {
                        NodeView next = link.NodeA == node ? link.NodeB :
                            link.NodeB == node ? link.NodeA : null;
                        if (next != null && reached.Add(next)) pending.Enqueue(next);
                    }
                }
                Check(reached.Count == 12, "graph reachable from " + source.NodeId);
            }
            foreach (var pair in nodes)
            {
                var card = (RectTransform)pair.Value.transform;
                Vector2 expected = pair.Key.StartsWith("EXT", StringComparison.Ordinal) ?
                    new Vector2(40, 192) : new Vector2(192, 192);
                Check((card.rect.size - expected).sqrMagnitude < .01f,
                    pair.Key + " fixed footprint");
                Check(pair.Value.GetComponentInChildren<NodeInstrumentView>(true) != null,
                    pair.Key + " authored instrument");
            }
            var area = presenter.NetworkArea;
            var e6 = links["E6"];
            var e3 = links["E3"];
            Check(e6.WaypointCount == 1 && e6.NodeA == nodes["API"] &&
                e6.NodeB == nodes["JOBS"], "E6 near-corner diagonal link");
            Check(e3.WaypointCount == 3, "E3 offset orthogonal link");
            var paths = links.ToDictionary(p => p.Key,
                p => p.Value.Geometry(area).Lane(0, 0, 0, false));
            foreach (var pair in paths)
            {
                var points = pair.Value;
                for (int i = 0; i + 1 < points.Length; i++)
                    Check(pair.Key == "E6" ?
                        Mathf.Abs(points[i].x - points[i + 1].x) > 20f &&
                        Mathf.Abs(points[i].y - points[i + 1].y) > 20f :
                        Mathf.Abs(points[i].x - points[i + 1].x) < .02f ||
                        Mathf.Abs(points[i].y - points[i + 1].y) < .02f,
                        pair.Key + " authored segment " + i);
                var link = links[pair.Key];
                var reverse = link.Geometry(area).LaneFrom(link.NodeB, 0, 0, 0, false);
                for (int i = 0; i < points.Length; i++)
                    Check(Vector2.Distance(points[i], reverse[reverse.Length - 1 - i]) < .02f,
                        pair.Key + " reversible geometry " + i);
            }
            Check(paths["E6"].Length == 3, "E6 continuous diagonal with one collinear joint");
            Check(paths["E3"].Length == 5, "E3 four orthogonal sections");
            Check(Mathf.Abs(paths["E6"][0].x - paths["E9"][0].x) > 100f,
                "E6 and E9 leave distinct API bottom regions");
            Check(Mathf.Abs(paths["E3"][0].y - paths["E2"][0].y) > 50f,
                "E3 and E2 use distinct WEB right-face regions");
            foreach (var pair in paths)
                foreach (var other in nodes)
                {
                    var edge = links[pair.Key];
                    if (other.Value == edge.NodeA || other.Value == edge.NodeB) continue;
                    Rect card = EdgeGeometry.CardRect(other.Value, area);
                    for (int i = 0; i + 1 < pair.Value.Length; i++)
                        Check(!SegmentCrossesRect(pair.Value[i], pair.Value[i + 1], card),
                            pair.Key + " avoids " + other.Key);
                }
            foreach (var left in paths)
                foreach (var right in paths)
                {
                    if (string.CompareOrdinal(left.Key, right.Key) >= 0) continue;
                    for (int i = 0; i + 1 < left.Value.Length; i++)
                        for (int j = 0; j + 1 < right.Value.Length; j++)
                            Check(!SegmentsCross(left.Value[i], left.Value[i + 1],
                                right.Value[j], right.Value[j + 1]),
                                left.Key + "/" + right.Key + " no ordinary crossing");
                }
            var alone = NodePortPacking.Plan(new Dictionary<PhysicalLinkView, int>
                { [e6] = 1 }, area, 12, 6)[e6];
            var e6Start = e6.Geometry(area).Lane(alone.AtA, alone.AtB, 12, false)[0];
            Check(Mathf.Abs(e6Start.x - 65.255f) < .1f &&
                Mathf.Abs(e6Start.y + 96f) < .1f,
                "E6 preserves authored near-corner departure when uncontested");
            var singleNeighbors = NodePortPacking.Plan(new Dictionary<PhysicalLinkView, int>
            {
                [links["E2"]] = 1, [e3] = 1, [e6] = 1, [links["E9"]] = 1
            }, area, 12, 6);
            var e3Port = singleNeighbors[e3];
            var e3Start = e3.Geometry(area).Lane(e3Port.AtA, e3Port.AtB, 12, false)[0];
            Check(Mathf.Abs(e3Start.y - 65f) < .1f,
                "E3 retains authored WEB face offset beside E2");
            var e9Port = singleNeighbors[links["E9"]];
            var e9Start = links["E9"].Geometry(area).Lane(e9Port.AtA,
                e9Port.AtB, 12, false)[0];
            Check(Mathf.Abs(e9Start.x - 166f) < .1f,
                "E9 retains cardinal authored translation beside E6");
            var threeNeighbors = NodePortPacking.Plan(new Dictionary<PhysicalLinkView, int>
            {
                [links["E2"]] = 3, [e3] = 3, [e6] = 3, [links["E9"]] = 3
            }, area, 12, 6);
            Rect apiFaceCard = EdgeGeometry.CardRect(nodes["API"], area);
            var e9Three = links["E9"];
            for (int index = 0; index < 3; index++)
            {
                float offset = EdgeGeometry.Offset(index, 3, 12, 6);
                var port = threeNeighbors[e9Three];
                Vector2 start = e9Three.Geometry(area).Lane(offset + port.AtA,
                    offset + port.AtB, 12, false)[0];
                Check(Mathf.Abs(start.y - apiFaceCard.yMin) < .5f &&
                    start.x > apiFaceCard.xMin && start.x < apiFaceCard.xMax,
                    "E9 three lanes remain on API bottom face");
            }
            var counts = new Dictionary<PhysicalLinkView, int>
                { [links["E6"]] = 5, [links["E9"]] = 5 };
            var ports = NodePortPacking.Plan(counts, area, 12, 6);
            var p6 = links["E6"].Geometry(area).Lane(ports[links["E6"]].AtA,
                ports[links["E6"]].AtB, 12, false);
            var p9 = links["E9"].Geometry(area).Lane(ports[links["E9"]].AtA,
                ports[links["E9"]].AtB, 12, false);
            Check(Mathf.Abs(p6[0].x - p9[0].x) > 30f,
                "busy E6/E9 remain distinct at API");

            traffic.RandomizeSeed = false;
            traffic.Seed = 1701;
            host.SetRunMode(ConnectionRunMode.Generated);
            recorder.BeginRun();
            int peak = 0, summaries = 0, recoveries = 0;
            bool priorSummary = false;
            try
            {
                for (int second = 0; second < 1800 && !host.RunEnded; second++)
                {
                    host.StepSimulation(1f);
                    peak = Mathf.Max(peak, host.RuntimeConnections.Count(c => c.IsLive));
                    if (second % 3 != 0) continue;
                    presenter.RefreshLayouts();
                    bool active = identity.StageDiagnostic.Contains("active: True");
                    if (active && !priorSummary) summaries++;
                    if (!active && priorSummary) recoveries++;
                    priorSummary = active;
                }
                var events = recorder.CurrentLog.events;
                var arrivals = events.Where(e => e.type == "plan_queued" &&
                    e.definition != null && e.source != "spawner").ToArray();
                var nodeUse = ExpectedNodes.ToDictionary(id => id, _ => 0);
                var edgeUse = links.Keys.ToDictionary(id => id, _ => 0);
                foreach (var arrival in arrivals)
                {
                    foreach (string id in arrival.definition.route) nodeUse[id]++;
                    for (int i = 0; i + 1 < arrival.definition.route.Length; i++)
                    {
                        string a = arrival.definition.route[i];
                        string b = arrival.definition.route[i + 1];
                        string id = links.First(p => p.Value.NodeA.NodeId == a &&
                            p.Value.NodeB.NodeId == b || p.Value.NodeA.NodeId == b &&
                            p.Value.NodeB.NodeId == a).Key;
                        edgeUse[id]++;
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                File.WriteAllLines(Output, new[]
                {
                    "Unity Editor generated simulation, seed 1701; scene defaults except fixed seed; no player commands.",
                    "sim_seconds=" + host.SimulationTimeSeconds + " ending=" + host.Ending +
                        " credited=" + host.CreditedWork + "/" + host.ShiftWorkTarget,
                    "arrivals=" + arrivals.Length + " peak_live=" + peak +
                        " summary_enters=" + summaries + " summary_recovers=" + recoveries,
                    "node_route_uses=" + string.Join(", ", nodeUse.Select(p => p.Key + ":" + p.Value)),
                    "edge_route_uses=" + string.Join(", ", edgeUse.OrderBy(p =>
                        int.Parse(p.Key.Substring(1))).Select(p => p.Key + ":" + p.Value)),
                    "last_stage=" + identity.StageDiagnostic
                });
                Check(arrivals.Length > 0 &&
                    new[] { "EXT1", "EXT2", "EXT3" }.All(id => nodeUse[id] > 0),
                    "generated traffic uses all three ingress nodes");
                Debug.Log("ENDGAME GENERATED: " + File.ReadAllText(Output));
            }
            finally { recorder.EndRun(); }
            // CACHE has an empty selection by default. Exercise its physical leaf
            // with the existing player policy, without changing the scene default.
            traffic.AutoGenerationEnabled = false;
            traffic.HostileGenerationEnabled = false;
            host.SetRunMode(ConnectionRunMode.Generated);
            Check(host.TrySetCachePurpose("product-lookup", out _),
                "existing CACHE purpose selectable");
            var plan = new ConnectionSpawnPlan(0f, "cache-witness",
                new[] { nodes["EXT1"], nodes["WEB"], nodes["API"], nodes["DB"] },
                "product-lookup", "Product Detail Lookups",
                new[] { new OperationStage(OperationKind.Read, 100, 5, "Read") });
            var cached = host.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
            Check(cached.IsCached && cached.TargetNode == nodes["CACHE"] &&
                cached.Route.Any(step => step.Node == nodes["CACHE"]),
                "targeted E8 route reaches CACHE under selected READ policy");
            host.SetRunMode(ConnectionRunMode.Generated);
            var e6Plan = new ConnectionSpawnPlan(0f, "endgame-e6",
                new[] { nodes["EXT2"], nodes["JOBS"], nodes["API"], nodes["DB"] },
                "endgame-e6", "E6 presentation witness",
                new[] { new OperationStage(OperationKind.Write, 500, 1, "Write") });
            var e6State = host.RegisterConnection(LogicalConnectionDefinition.FromPlan(e6Plan));
            host.StepSimulation(5f);
            Check(e6State.IsActive, "reverse JOBS to API traversal establishes");
            presenter.Bind(host.RuntimeConnections.ToArray());
            presenter.RefreshLayouts();
            var pathView = presenter.PathLayer.GetComponentsInChildren<LogicalPathView>(true)
                .Single(v => v.name == "Logical path endgame-e6");
            pathView.AdvanceVisual(.5f);
            presenter.SetProbe(e6);
            presenter.RefreshLayouts();
            var clips = typeof(LogicalPathView).GetField("probeClips",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pathView) as ProbeClip[];
            Check(clips != null && clips.Length == 2,
                "production PROBE clips both E6 diagonal sections");
            presenter.SetProbe(null);

            var e3Plan = new ConnectionSpawnPlan(0f, "endgame-e3",
                new[] { nodes["EXT3"], nodes["AUTH"], nodes["WEB"], nodes["API"] },
                "endgame-e3", "E3 presentation witness",
                new[] { new OperationStage(OperationKind.Write, 500, 1, "Write") });
            var e3State = host.RegisterConnection(LogicalConnectionDefinition.FromPlan(e3Plan));
            host.StepSimulation(5f);
            Check(e3State.IsActive, "reverse AUTH to WEB traversal establishes");
            presenter.Bind(host.RuntimeConnections.ToArray());
            presenter.RefreshLayouts();
            var e3PathView = presenter.PathLayer.GetComponentsInChildren<LogicalPathView>(true)
                .Single(v => v.name == "Logical path endgame-e3");
            e3PathView.AdvanceVisual(.5f);
            presenter.SetProbe(e3);
            presenter.RefreshLayouts();
            var e3Clips = typeof(LogicalPathView).GetField("probeClips",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(e3PathView) as ProbeClip[];
            Check(e3Clips != null && e3Clips.Length == 4,
                "production PROBE clips all four E3 orthogonal sections");
            presenter.SetProbe(null);

            CheckSocket("endgame-e3-socket",
                new[] { nodes["EXT1"], nodes["WEB"], nodes["AUTH"] },
                nodes["AUTH"], host, presenter, area);
            CheckSocket("endgame-e6-socket",
                new[] { nodes["EXT1"], nodes["WEB"], nodes["API"], nodes["JOBS"] },
                nodes["JOBS"], host, presenter, area);

            var payload = host.Payloads.Spawn("API", PayloadMotionProfile.Steady,
                "JOBS", new[] { 20f });
            presenter.RefreshLayouts();
            var payloadPresenter = UnityEngine.Object.FindFirstObjectByType<PayloadPresenter>();
            payloadPresenter.RenderNow();
            Check(payloadPresenter.TryGetVisualSegment(payload, out var payloadStart,
                out var payloadEnd) && payloadStart.y < payloadEnd.y &&
                Mathf.Abs(payloadStart.x + 264) < 100f,
                "production Payload presenter follows reverse E6 geometry");
            var payloadVisuals = (IDictionary)typeof(PayloadPresenter).GetField("visuals",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(payloadPresenter);
            var payloadVisual = payloadVisuals[payload];
            var payloadSocket = (Vector2)payloadVisual.GetType().GetField("SocketPoint")
                .GetValue(payloadVisual);
            Rect apiCard = EdgeGeometry.CardRect(nodes["API"], area);
            Check(Vector2.Distance(payloadSocket, payloadEnd) < 20f &&
                Mathf.Abs(payloadSocket.y - apiCard.yMin) < 15f &&
                payloadSocket.x >= apiCard.xMin - 5f &&
                payloadSocket.x <= apiCard.xMax + 5f,
                "production Payload socket follows reverse E6 bottom-face arrival");

            var tuning = host.Worms.DefaultTuning;
            tuning.propagationProbability = 1f;
            tuning.maximumNodes = 9;
            tuning.actionSeconds = .2f;
            var worm = host.Worms.Spawn("JOBS", WormEffect.PortScanned, tuning);
            host.StepSimulation(.5f);
            var branch = worm.Branches.FirstOrDefault(b => b.Link == e6 && b.HasHop);
            Check(branch != null, "Worm chooses E6 from JOBS");
            presenter.RefreshLayouts();
            var wormPresenter = UnityEngine.Object.FindFirstObjectByType<WormPresenter>();
            wormPresenter.RenderNow();
            Check(wormPresenter.TryGetVisualSegment(branch, out var wormStart,
                out var wormEnd, out _) && wormStart.y < wormEnd.y &&
                Mathf.Abs(wormStart.x + 264) < 100f,
                "production Worm presenter follows reverse E6 geometry");
            Debug.Log("EndgameSceneWitness PASS: authored topology, diagonal/orthogonal geometry and generated shift sample.");
        }

        static bool SegmentCrossesRect(Vector2 a, Vector2 b, Rect r)
        {
            const float epsilon = .5f;
            Vector2 delta = b - a;
            float enter = 0f, leave = 1f;
            return Clip(-delta.x, a.x - r.xMin - epsilon, ref enter, ref leave) &&
                Clip(delta.x, r.xMax - epsilon - a.x, ref enter, ref leave) &&
                Clip(-delta.y, a.y - r.yMin - epsilon, ref enter, ref leave) &&
                Clip(delta.y, r.yMax - epsilon - a.y, ref enter, ref leave) &&
                enter <= leave;
        }
        static bool Clip(float p, float q, ref float enter, ref float leave)
        {
            if (Mathf.Abs(p) < .0001f) return q >= 0f;
            float t = q / p;
            if (p < 0f) enter = Mathf.Max(enter, t);
            else leave = Mathf.Min(leave, t);
            return enter <= leave;
        }
        static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2 first = b - a, second = d - c;
            float denominator = Cross(first, second);
            if (Mathf.Abs(denominator) < .001f)
            {
                if (Mathf.Abs(Cross(c - a, first)) > .5f * first.magnitude)
                    return false;
                Vector2 axis = first.normalized;
                float c0 = Vector2.Dot(c - a, axis), c1 = Vector2.Dot(d - a, axis);
                return Mathf.Min(first.magnitude, Mathf.Max(c0, c1)) -
                    Mathf.Max(0f, Mathf.Min(c0, c1)) > .5f;
            }
            float t = Cross(c - a, second) / denominator;
            float u = Cross(c - a, first) / denominator;
            return t > .0001f && t < .9999f && u > .0001f && u < .9999f;
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static void CheckSocket(string id, NodeView[] route, NodeView target,
            SimulationHost host, LogicalPathPresenter presenter, RectTransform area)
        {
            var plan = new ConnectionSpawnPlan(0f, id, route, id,
                "Near-corner socket witness",
                new[] { new OperationStage(OperationKind.Write, 500, 1, "Write") });
            var state = host.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
            host.StepSimulation(10f);
            Check(state.IsActive, id + " route establishes");
            presenter.Bind(host.RuntimeConnections.ToArray());
            presenter.RefreshLayouts();
            var view = presenter.PathLayer.GetComponentsInChildren<LogicalPathView>(true)
                .Single(v => v.name == "Logical path " + id);
            view.AdvanceVisual(1f);
            var marker = view.TerminalMarker;
            Check(marker != null && marker.gameObject.activeSelf,
                id + " production destination socket visible");
            Vector2 position = area.InverseTransformPoint(marker.transform.position);
            Check(view.TryGetVisualLane(view.PresentationRoute.Length - 2,
                out Vector2[] lane, out _, out _),
                id + " established final lane visible");
            Vector2 border = lane[lane.Length - 1];
            Vector2 towardSource = (lane[lane.Length - 2] - border).normalized;
            Check(Vector2.Distance(position,
                border + towardSource * marker.BorderOutset) < .5f,
                id + " socket follows rendered border endpoint");
            Rect card = EdgeGeometry.CardRect(target, area);
            Vector2 corner = new Vector2(card.xMax,
                target.NodeId == "AUTH" ? card.yMin : card.yMax);
            Debug.Log(id + " socket=" + position + " corner=" + corner +
                " target=" + state.TargetNode.NodeId);
            Check(Vector2.Distance(position, corner) < 40f,
                id + " socket remains near intended card corner");
        }
        static void Check(bool okay, string name)
        { if (!okay) throw new InvalidOperationException("Endgame: " + name); }
    }
}
