using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Focused, deterministic presentation witness; it never advances simulation time.
    public static class OrthogonalEdgeWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsOrthogonalEdgeV0";

        public static void CaptureRenderer()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            UnityEngine.Object.FindFirstObjectByType<GeometryPreview>().enabled = false;
            var link = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(FindObjectsSortMode.None)
                .Single(item => item.LinkId == "E6");
            var canvas = identity.GetComponentInParent<Canvas>();
            var camera = new GameObject("Orthogonal edge renderer camera", typeof(Camera)).GetComponent<Camera>();
            var clock = new GameObject("Orthogonal edge heartbeat", typeof(ConnectionHeartbeat)).GetComponent<ConnectionHeartbeat>();
            var target = new RenderTexture(1920, 1080, 24);
            var prefab = AssetDatabase.LoadAssetAtPath<LogicalPathView>(
                "Assets/Prefabs/Connections/Display/GameplayConnection.prefab");
            string folder = Evidence + "/Captures";
            Directory.CreateDirectory(folder);
            var results = new List<string>();
            try
            {
                camera.orthographic = true;
                camera.backgroundColor = new Color(.025f, .065f, .08f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.transform.position = new Vector3(0f, 0f, -100f);
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 1000f;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                clock.externallyDriven = true;
                clock.SetReviewTime(1.3);
                Canvas.ForceUpdateCanvases();
                link.AdvanceVisual(.5f);
                Save("E6-empty", camera, target, folder);
                results.Add("PASS empty Advanced E6 board");
                foreach (int count in new[] { 1, 8, 12 })
                {
                    var views = new List<LogicalPathView>();
                    identity.BeginFrame();
                    try
                    {
                        var layout = identity.ResolveLayout(link, count,
                            presenter.MaxLineWidth, presenter.MinLineWidth,
                            presenter.MinLineGap);
                        var lines = new List<IdentityPresenter.LiveLine>();
                        var geometry = link.Geometry(presenter.NetworkArea);
                        for (int i = 0; i < count; i++)
                        {
                            float offset = EdgeGeometry.Offset(i, count,
                                layout.LineWidth, layout.LineGap);
                            Vector2[] points = geometry.Lane(offset, offset, layout.LineWidth);
                            var view = UnityEngine.Object.Instantiate(prefab, presenter.PathLayer, false);
                            views.Add(view);
                            view.SharedDisplay.path = UnityEngine.Object.Instantiate(
                                view.SharedPathPrefab, view.transform, false);
                            var starts = new Vector2[points.Length - 1];
                            var ends = new Vector2[starts.Length];
                            var widths = new float[starts.Length];
                            for (int segment = 0; segment < starts.Length; segment++)
                            { starts[segment] = points[segment]; ends[segment] = points[segment + 1]; widths[segment] = layout.LineWidth; }
                            view.SharedDisplay.path.SetGeometry(starts, ends, widths);
                            var state = new ConnectionDisplayState
                            {
                                identity = "c" + i, identitySlot = i % 6,
                                operation = OperationKind.Read, requestedLoad = 2f,
                                productiveSpeed = 1f, workProgress = .5f,
                                resolution = DisplayResolution.Active
                            };
                            view.SharedDisplay.Render(state, clock);
                            lines.Add(new IdentityPresenter.LiveLine(state.identity,
                                layout.Lanes[i].Start, layout.Lanes[i].End,
                                layout.Lanes[i].Start, layout.Lanes[i].End,
                                view.SharedDisplay.style.IdentityColor(state),
                                1f, layout.LineWidth, displayState: state));
                        }
                        identity.PresentEdge(link, lines);
                        identity.EndFrame();
                        Canvas.ForceUpdateCanvases();
                        int visible = identity.GetComponentsInChildren<IdentityPillView>(true)
                            .Count(pill => pill.gameObject.activeInHierarchy &&
                                pill.name.StartsWith("E6 identity "));
                        if (visible != layout.Schedule[0].Count)
                            throw new InvalidOperationException("E6/" + count +
                                " actual pills " + visible + " expected " + layout.Schedule[0].Count);
                        Save("E6-" + count, camera, target, folder);
                        results.Add("PASS E6/" + count + ": " + visible +
                            " production pills, " + count + " bent shared rails");
                    }
                    finally
                    {
                        identity.BeginFrame(); identity.EndFrame();
                        foreach (var view in views) UnityEngine.Object.DestroyImmediate(view.gameObject);
                    }
                }
                File.WriteAllLines(Path.Combine(Evidence, "renderer-samples.txt"), results);
                Debug.Log("OrthogonalEdgeWitness renderer: " + results.Count + " captures passed.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(clock.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void Save(string name, Camera camera, RenderTexture target, string folder)
        {
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        public static void RunRegressions()
        {
            Directory.CreateDirectory(Evidence);
            var results = new List<string>();
            var runs = new (string name, Action run)[]
            {
                ("CanonicalScene", CanonicalSceneWitness.Run),
                ("Traffic", TrafficWitness.Run),
                ("OperationRoutingCache", OperationRoutingCacheWitness.Run),
                ("Payload", PayloadWitness.Run),
                ("Worm", WormWitness.Run),
                ("Integrity", IntegrityWitness.Run),
                ("FixedBoard", FixedBoardWitness.Run),
                ("Geometry", GeometryWitness.Run)
            };
            foreach (var test in runs)
            {
                try
                {
                    test.run();
                    results.Add("PASS " + test.name);
                }
                catch (Exception error)
                {
                    results.Add("FAIL " + test.name + ": " + error.GetType().Name +
                        ": " + error.Message);
                }
            }
            File.WriteAllLines(Path.Combine(Evidence, "regressions.txt"), results);
            Debug.Log("Orthogonal edge regressions: " + string.Join("; ", results));
        }

        public static void Run()
        {
            Directory.CreateDirectory(Evidence);
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            var links = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(FindObjectsSortMode.None);
            var e6 = links.Single(link => link.LinkId == "E6");
            var straight = links.Single(link => link.LinkId == "E2");
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var canvas = identity.GetComponentInParent<Canvas>();
            var camera = new GameObject("Orthogonal edge witness camera", typeof(Camera)).GetComponent<Camera>();
            var texture = new RenderTexture(1920, 1080, 24);
            var checks = new List<string>();
            var rows = new List<string> { "edge,count,width,gap,visible_ids,phases,stage,path_length,degenerate_corners,pill_corner_overlaps" };
            try
            {
                camera.orthographic = true;
                camera.targetTexture = texture;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                RectTransform area = presenter.NetworkArea;
                Check(e6.NodeA.NodeId == "API" && e6.NodeB.NodeId == "JOBS" &&
                    e6.WaypointCount == 1, "E6 endpoints and authored elbow", checks);
                Check(straight.WaypointCount == 0, "E2 remains straight", checks);
                foreach (PhysicalLinkView link in new[] { straight, e6 })
                {
                    PhysicalEdgePath geometry = link.Geometry(area);
                    Vector2[] center = geometry.Lane(0f, 0f, 0f, false);
                    Check(center.Length == link.WaypointCount + 2,
                        link.LinkId + " point count", checks);
                    Vector2[] forward = geometry.LaneFrom(link.NodeA, 7f, 7f, 6f);
                    Vector2[] reverse = geometry.LaneFrom(link.NodeB, -7f, -7f, 6f);
                    Check(forward.Length == reverse.Length &&
                        Enumerable.Range(0, forward.Length).All(i =>
                            (forward[i] - reverse[reverse.Length - 1 - i]).sqrMagnitude < .01f),
                        link.LinkId + " reverse lane", checks);
                    float pathLength = PhysicalEdgePath.Length(center);
                    Check(pathLength >= Vector2.Distance(center[0], center[center.Length - 1]) - .01f,
                        link.LinkId + " path length", checks);
                    Vector2 tangent;
                    Vector2 midpoint = PhysicalEdgePath.PointAt(center, .5f, out tangent);
                    Check(Finite(midpoint.x) && Finite(midpoint.y) &&
                        tangent.sqrMagnitude > .9f, link.LinkId + " distance sample", checks);
                    foreach (int count in new[] { 1, 4, 8, 12, 20 })
                    {
                        var layout = identity.ResolveLayout(link, count,
                            presenter.MaxLineWidth, presenter.MinLineWidth,
                            presenter.MinLineGap);
                        Check(layout != null && layout.Lanes.Length == count &&
                            layout.LineWidth > 0f, link.LinkId + "/" + count + " lanes", checks);
                        int cornerConflicts = 0, pillCornerOverlaps = 0;
                        if (geometry.IsBent)
                        {
                            for (int lane = 0; lane < count; lane++)
                            {
                                float offset = EdgeGeometry.Offset(lane, count,
                                    layout.LineWidth, layout.LineGap);
                                Vector2[] points = geometry.Lane(offset, offset,
                                    layout.LineWidth, false);
                                for (int corner = 1; corner < points.Length - 1; corner++)
                                    if (!Finite(points[corner].x) ||
                                        !Finite(points[corner].y) ||
                                        Vector2.Distance(points[corner - 1], points[corner]) < 1f ||
                                        Vector2.Distance(points[corner], points[corner + 1]) < 1f)
                                        cornerConflicts++;
                            }
                            int chosen = geometry.LongestSegment();
                            foreach (var phase in layout.Schedule)
                                foreach (var pill in phase)
                                    for (int lane = 0; lane < count; lane++)
                                    {
                                        float offset = EdgeGeometry.Offset(lane, count,
                                            layout.LineWidth, layout.LineGap);
                                        Vector2[] points = geometry.Lane(offset, offset,
                                            layout.LineWidth, false);
                                        for (int segment = 0; segment < points.Length - 1; segment++)
                                        {
                                            if (segment == chosen) continue;
                                            var rail = new IdentityPacking.PillBounds(
                                                (points[segment] + points[segment + 1]) * .5f,
                                                (points[segment + 1] - points[segment]).normalized,
                                                new Vector2(Vector2.Distance(points[segment], points[segment + 1]),
                                                    layout.LineWidth));
                                            if (IdentityPacking.Intersects(pill.Bounds, rail, 0f))
                                                pillCornerOverlaps++;
                                        }
                                    }
                        }
                        int visible = layout.Schedule.Count > 0 ? layout.Schedule[0].Count : 0;
                        rows.Add(string.Join(",", link.LinkId, count,
                            layout.LineWidth.ToString("0.##"), layout.LineGap.ToString("0.##"),
                            visible, layout.Schedule.Count, layout.Stage,
                            pathLength.ToString("0.##"), cornerConflicts, pillCornerOverlaps));
                        Check(cornerConflicts == 0, link.LinkId + "/" + count + " corners", checks);
                    }
                }
                Vector2[] e6Center = e6.Geometry(area).Lane(0f, 0f, 0f, false);
                Check(e6Center.Length == 3 &&
                    Mathf.Abs(e6Center[0].x - e6Center[1].x) < 1f &&
                    Mathf.Abs(e6Center[1].y - e6Center[2].y) < 1f,
                    "E6 orthogonal centerline", checks);
                var multiTurn = new PhysicalEdgePath(e6.NodeA, e6.NodeB, area,
                    new[] { new Vector2(116f, -366f), new Vector2(210f, -366f),
                        new Vector2(210f, -330f) });
                Check(multiTurn.Lane(0f, 0f, 0f).Length == 5 &&
                    PhysicalEdgePath.Length(multiTurn.Lane(0f, 0f, 0f)) > 0f,
                    "disposable multi-turn path", checks);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(texture);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            File.WriteAllLines(Path.Combine(Evidence, "geometry-checks.txt"), checks);
            File.WriteAllLines(Path.Combine(Evidence, "capacity.csv"), rows);
            Debug.Log("OrthogonalEdgeWitness: " + checks.Count + " checks passed.");
        }

        private static void Check(bool condition, string label, List<string> checks)
        {
            checks.Add((condition ? "PASS " : "FAIL ") + label);
            if (!condition) throw new InvalidOperationException(label);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
