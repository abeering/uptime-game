using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class FixedBoardWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsFixedBoardV0";
        public static void Run()
        {
            Directory.CreateDirectory(Evidence);
            var rows = new List<string> { "scene,link,orientation,count,visible_corridor,budget,line_width,line_gap,visible_ids,phases,stage,pill_collisions,neighbor_lane_obstructions,node_conflicts" };
            var checks = new List<string>();
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                EditorSceneManager.OpenScene(scene);
                var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
                var paths = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
                var canvas = identity.GetComponentInParent<Canvas>();
                var camera = new GameObject("Fixed board measurement camera", typeof(Camera)).GetComponent<Camera>();
                var target = new RenderTexture(1920, 1080, 24);
                try
                {
                    camera.orthographic = true;
                    camera.targetTexture = target;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                    Canvas.ForceUpdateCanvases();
                    var area = identity.NetworkArea;
                    Check(Mathf.Abs(area.rect.width - 1241.6f) < 1f && Mathf.Abs(area.rect.height - 940f) < 1f,
                        scene + " reference viewport", checks);
                    Check(identity.PillSize == new Vector2(56f, 29f) &&
                        Mathf.Abs(paths.MinLineGap - 5f) < .01f,
                        scene + " network pill and line-gap tuning", checks);
                    var nodes = UnityEngine.Object.FindObjectsByType<NodeView>(FindObjectsSortMode.None);
                    foreach (var node in nodes)
                    {
                        var rect = (RectTransform)node.transform;
                        bool external = node.NodeId.StartsWith("EXT", StringComparison.Ordinal);
                        Vector2 expected = external ? new Vector2(40, 192) : new Vector2(192, 192);
                        Check((rect.rect.size - expected).sqrMagnitude < .01f, scene + "/" + node.NodeId + " dimensions", checks);
                        if (external)
                        {
                            var role = node.transform.Find("NodeHeading/NodeRole")?.GetComponent<TMP_Text>();
                            Check(role != null && role.gameObject.activeSelf && !string.IsNullOrWhiteSpace(role.text),
                                scene + "/" + node.NodeId + " ingress role retained", checks);
                        }
                        else
                        {
                            Check(node.GetComponentInChildren<NodeIntegrityGauge>(true) != null,
                                scene + "/" + node.NodeId + " integrity clamp", checks);
                            Check(node.transform.Find("NodeHeading/NodeRole")?.gameObject.activeSelf == false,
                                scene + "/" + node.NodeId + " role subtitle hidden", checks);
                            var title = node.transform.Find("NodeHeading/NodeId") as RectTransform;
                            var load = node.GetComponentsInChildren<TMP_Text>(true)
                                .FirstOrDefault(label => label.name == "Load Label")?.rectTransform;
                            Check(title != null && load != null &&
                                RectTransformUtility.CalculateRelativeRectTransformBounds(area, title).min.y >=
                                RectTransformUtility.CalculateRelativeRectTransformBounds(area, load).max.y + 2f,
                                scene + "/" + node.NodeId + " heading clears LOAD label", checks);
                        }
                    }
                    foreach (var link in UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(FindObjectsSortMode.None).OrderBy(l => l.LinkId))
                    {
                        Rect a = EdgeGeometry.CardRect(link.NodeA, area);
                        Rect b = EdgeGeometry.CardRect(link.NodeB, area);
                        Vector2 delta = b.center - a.center;
                        string orientation = Mathf.Abs(delta.y) < .1f ? "horizontal" :
                            Mathf.Abs(delta.x) < .1f ? "vertical" : "diagonal";
                        if (orientation == "diagonal") continue;
                        Vector2 direction = delta.normalized;
                        float visible = Vector2.Distance(EdgeGeometry.CardEdge(a, direction, 0),
                            EdgeGeometry.CardEdge(b, -direction, 0));
                        float budget = link.BundleWidth(area);
                        for (int count = 1; count <= 12; count++)
                        {
                            var layout = identity.ResolveLayout(link, count, paths.MaxLineWidth,
                                paths.MinLineWidth, paths.MinLineGap);
                            int collisions = 0, obstructions = 0, nodeConflicts = 0;
                            foreach (var phase in layout.Schedule)
                            {
                                for (int i = 0; i < phase.Count; i++)
                                {
                                    var pill = phase[i];
                                    for (int j = 0; j < i; j++)
                                        if (IdentityPacking.Intersects(pill.Bounds, phase[j].Bounds, identity.MinimumPillGap)) collisions++;
                                    for (int j = 0; j < layout.Lanes.Length; j++)
                                    {
                                        if (j == pill.LaneIndex) continue;
                                        var lane = layout.Lanes[j];
                                        var strip = new IdentityPacking.PillBounds((lane.Start + lane.End) * .5f,
                                            (lane.End - lane.Start).normalized,
                                            new Vector2(Vector2.Distance(lane.Start, lane.End), layout.LineWidth));
                                        if (IdentityPacking.Intersects(pill.Bounds, strip, 0f)) obstructions++;
                                    }
                                    foreach (var node in nodes)
                                    {
                                        Rect card = EdgeGeometry.CardRect(node, area);
                                        var obstacle = new IdentityPacking.PillBounds(card.center, Vector2.right, card.size);
                                        if (IdentityPacking.Intersects(pill.Bounds, obstacle, 0f)) nodeConflicts++;
                                    }
                                }
                            }
                            int shown = layout.Schedule.Count == 0 ? 0 : layout.Schedule[0].Count;
                            rows.Add(string.Join(",", scene.Replace("Assets/Scenes/", ""), link.LinkId, orientation,
                                count, visible.ToString("0.##"), budget.ToString("0.##"),
                                layout.LineWidth.ToString("0.##"), layout.LineGap.ToString("0.##"),
                                shown, layout.Schedule.Count, layout.Stage, collisions, obstructions, nodeConflicts));
                            Check(collisions == 0 && nodeConflicts == 0, scene + "/" + link.LinkId + "/" + count + " pill clearance", checks);
                        }
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(camera.gameObject);
                    UnityEngine.Object.DestroyImmediate(target);
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            File.WriteAllLines(Evidence + "/capacity.csv", rows);
            File.WriteAllLines(Evidence + "/geometry-checks.txt", checks);
            Debug.Log("FixedBoardWitness PASS: " + checks.Count + " geometry and pill checks; capacity.csv recorded.");
        }
        public static void Regressions()
        {
            Directory.CreateDirectory(Evidence);
            var results = new List<string>();
            var cases = new (string name, Action run)[]
            {
                ("CanonicalScene", CanonicalSceneWitness.Run),
                ("Geometry", GeometryWitness.Run),
                ("Traffic", TrafficWitness.Run),
                ("Resource", ResourceWitness.Run),
                ("NodeStatus", NodeStatusWitness.Run),
                ("Integrity", IntegrityWitness.Run),
                ("OperationRoutingCache", OperationRoutingCacheWitness.Run),
                ("RunDirector", RunDirectorWitness.Run),
                ("AdvancedScene", AdvancedSceneWitness.Run)
            };
            foreach (var item in cases)
            {
                try { item.run(); results.Add("PASS " + item.name); }
                catch (Exception error)
                {
                    results.Add("FAIL " + item.name + ": " + error);
                    Debug.LogException(error);
                }
            }
            File.WriteAllLines(Evidence + "/regressions.txt", results);
            if (results.Any(line => line.StartsWith("FAIL", StringComparison.Ordinal)))
                throw new InvalidOperationException("Fixed board regressions failed; see regressions.txt");
            Debug.Log("FixedBoardWitness regressions PASS: " + results.Count);
        }
        public static void Focused()
        {
            Directory.CreateDirectory(Evidence);
            var results = new List<string>();
            foreach (var item in new (string name, Action run)[]
            {
                ("Resource", ResourceWitness.Run),
                ("Payload", PayloadWitness.Run),
                ("Worm", WormWitness.Run)
            })
            {
                try { item.run(); results.Add("PASS " + item.name); }
                catch (Exception error) { results.Add("FAIL " + item.name + ": " + error); Debug.LogException(error); }
            }
            File.WriteAllLines(Evidence + "/focused-regressions.txt", results);
            if (results.Any(line => line.StartsWith("FAIL", StringComparison.Ordinal)))
                throw new InvalidOperationException("Focused fixed board checks failed");
            Debug.Log("FixedBoardWitness focused regressions PASS: " + results.Count);
        }
        public static void RendererSamples()
        {
            const string scene = "Assets/Scenes/ConnectionsAdvanced.unity";
            EditorSceneManager.OpenScene(scene);
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var paths = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var preview = UnityEngine.Object.FindFirstObjectByType<GeometryPreview>();
            preview.enabled = false;
            var canvas = identity.GetComponentInParent<Canvas>();
            var camera = new GameObject("Fixed board rail camera", typeof(Camera)).GetComponent<Camera>();
            var clock = new GameObject("Fixed board heartbeat", typeof(ConnectionHeartbeat)).GetComponent<ConnectionHeartbeat>();
            var target = new RenderTexture(1920, 1080, 24);
            var prefab = AssetDatabase.LoadAssetAtPath<LogicalPathView>(
                "Assets/Prefabs/Connections/Display/GameplayConnection.prefab");
            Directory.CreateDirectory(Evidence + "/Captures/Capacity");
            var results = new List<string>();
            try
            {
                camera.orthographic = true;
                camera.backgroundColor = new Color(.025f, .065f, .08f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.transform.position = new Vector3(0, 0, -100);
                camera.nearClipPlane = .1f; camera.farClipPlane = 1000;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10;
                clock.externallyDriven = true;
                clock.SetReviewTime(1.3);
                Canvas.ForceUpdateCanvases();
                foreach (string linkId in new[] { "E2", "E3" })
                {
                    var link = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(FindObjectsSortMode.None)
                        .Single(item => item.LinkId == linkId);
                    foreach (int count in new[] { 8, 12 })
                    {
                        var views = new List<LogicalPathView>();
                        identity.BeginFrame();
                        try
                        {
                            var layout = identity.ResolveLayout(link, count, paths.MaxLineWidth,
                                paths.MinLineWidth, paths.MinLineGap);
                            var lines = new List<IdentityPresenter.LiveLine>();
                            for (int i = 0; i < count; i++)
                            {
                                var lane = layout.Lanes[i];
                                var view = UnityEngine.Object.Instantiate(prefab, paths.PathLayer, false);
                                views.Add(view);
                                view.SharedDisplay.path = UnityEngine.Object.Instantiate(view.SharedPathPrefab,
                                    view.transform, false);
                                view.SharedDisplay.path.SetGeometry(new[] { lane.Start }, new[] { lane.End },
                                    new[] { lane.Width });
                                var state = new ConnectionDisplayState
                                {
                                    identity = "c" + i, identitySlot = i % 6,
                                    operation = OperationKind.Read, requestedLoad = 2,
                                    productiveSpeed = 1, workProgress = .5f,
                                    resolution = DisplayResolution.Active
                                };
                                view.SharedDisplay.Render(state, clock);
                                lines.Add(new IdentityPresenter.LiveLine(state.identity, lane.Start, lane.End,
                                    lane.Start, lane.End, view.SharedDisplay.style.IdentityColor(state),
                                    1f, lane.Width, displayState: state));
                            }
                            identity.PresentEdge(link, lines);
                            identity.EndFrame();
                            Canvas.ForceUpdateCanvases();
                            int actual = identity.GetComponentsInChildren<IdentityPillView>(true)
                                .Count(pill => pill.gameObject.activeInHierarchy && pill.name.StartsWith(linkId + " identity "));
                            int expected = layout.Schedule[0].Count;
                            if (actual != expected)
                                throw new InvalidOperationException($"{linkId}/{count}: {actual} actual pills, expected {expected}");
                            camera.Render();
                            RenderTexture previous = RenderTexture.active;
                            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                            try
                            {
                                RenderTexture.active = target;
                                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                                image.Apply();
                                File.WriteAllBytes($"{Evidence}/Captures/Capacity/{linkId}-{count}.png", image.EncodeToPNG());
                            }
                            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image); }
                            results.Add($"PASS {linkId}/{count}: {actual} actual visible production pills, {count} shared rails, {layout.Stage}");
                        }
                        finally
                        {
                            identity.BeginFrame(); identity.EndFrame();
                            foreach (var view in views) UnityEngine.Object.DestroyImmediate(view.gameObject);
                        }
                    }
                }
                File.WriteAllLines(Evidence + "/renderer-samples.txt", results);
                Debug.Log("FixedBoardWitness renderer samples PASS: " + results.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(clock.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
        private static void Check(bool value, string description, List<string> checks)
        {
            if (!value) throw new InvalidOperationException("FixedBoardWitness FAIL: " + description);
            checks.Add("PASS " + description);
        }
    }
}
