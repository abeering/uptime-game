using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using Uptime.Connections;
using Uptime.Connections.Display;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // In-memory production-component review; never modifies the authored scene.
    public static class SummaryPresentationWitness
    {
        private const string Output = "Docs/Review/ConnectionsSummaryPresentationV1";
        private static readonly int[] Counts = { 6, 8, 9, 12, 16, 20, 30 };

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Path.Combine(Output, "Captures"));
            CheckTransition();
            var rows = new List<string> { "scene,edge,resolution,count,cause,active,rail_width,rail_gap,attachment_used,visible,total,panel_width,panel_height,node_overlaps,probe" };
            foreach (string sceneName in new[] { "Connections", "ConnectionsAdvanced" })
                foreach (int width in new[] { 1920, 1280 })
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity");
                    var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
                    var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
                    var canvas = identity.GetComponentInParent<Canvas>();
                    var displayPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/Prefabs/Connections/Display/ConnectionDisplay.prefab")
                        .GetComponent<ConnectionDisplayView>();
                    var camera = new GameObject("Summary witness camera", typeof(Camera)).GetComponent<Camera>();
                    var target = new RenderTexture(width, width * 9 / 16, 24);
                    var heartbeat = new GameObject("Summary witness heartbeat", typeof(ConnectionHeartbeat))
                        .GetComponent<ConnectionHeartbeat>();
                    try
                    {
                        camera.orthographic = true;
                        camera.transform.position = new Vector3(0, 0, -100);
                        camera.nearClipPlane = .1f; camera.farClipPlane = 1000f;
                        camera.backgroundColor = new Color(.025f, .065f, .08f);
                        camera.clearFlags = CameraClearFlags.SolidColor;
                        camera.targetTexture = target;
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = camera;
                        canvas.planeDistance = 10f;
                        heartbeat.externallyDriven = true;
                        heartbeat.SetReviewTime(1.3);
                        Canvas.ForceUpdateCanvases();
                        PhysicalLinkView link = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(
                            FindObjectsSortMode.None).Single(x => x.LinkId ==
                                (sceneName == "ConnectionsAdvanced" ? "E6" : "E4"));
                        foreach (int count in Counts)
                        {
                            bool probe = count == 12;
                            IdentityPacking.Layout layout = identity.ResolveLayout(link, count,
                                presenter.MaxLineWidth, presenter.MinLineWidth,
                                presenter.MinLineGap);
                            if (layout == null) throw new InvalidOperationException("Missing layout");
                            var lines = new List<IdentityPresenter.LiveLine>();
                            var rails = new List<ConnectionDisplayGraphic>();
                            PhysicalEdgePath edge = link.Geometry(presenter.NetworkArea);
                            try
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    float offset = EdgeGeometry.Offset(i, count,
                                        layout.RenderLineWidth, layout.RenderGap);
                                    Vector2[] points = edge.Lane(offset, offset, 0f, false);
                                    var state = new ConnectionDisplayState {
                                        identity = "c" + (i + 1), identitySlot = i,
                                        trafficClass = i == 0 ? DisplayTrafficClass.Important :
                                            DisplayTrafficClass.Ordinary,
                                        operation = OperationKind.Read,
                                        requestedLoad = 2f, productiveSpeed = i % 5 == 0 ? .35f : 1f,
                                        workProgress = (i % 5) * .2f,
                                        dangerSeverity = i % 7 == 0 ? 1f : 0f
                                    };
                                    var rail = UnityEngine.Object.Instantiate(displayPrefab.path,
                                        presenter.NetworkArea, false);
                                    rail.name = "Summary witness rail " + i;
                                    rail.transform.SetAsFirstSibling();
                                    var starts = new Vector2[points.Length - 1];
                                    var ends = new Vector2[starts.Length];
                                    for (int j = 0; j < starts.Length; j++)
                                    { starts[j] = points[j]; ends[j] = points[j + 1]; }
                                    rail.SetGeometry(starts, ends,
                                        Enumerable.Repeat(layout.RenderLineWidth, starts.Length).ToArray());
                                    rail.SetSummarySegments(Enumerable.Repeat(layout.SummaryActive,
                                        starts.Length).ToArray());
                                    if (probe)
                                        rail.SetProbeClips(new[] { new ProbeClip(0,
                                            (points[0] + points[1]) * .5f,
                                            (points[1] - points[0]).normalized,
                                            new Vector2(35f, 60f)) },
                                            i % 7 == 0 ? Color.red : Color.gray);
                                    rail.Render(state, displayPrefab.style, heartbeat);
                                    rails.Add(rail);
                                    lines.Add(new IdentityPresenter.LiveLine(state.identity,
                                        points[0], points[points.Length - 1],
                                        points[0], points[points.Length - 1],
                                        displayPrefab.style.IdentityColor(state), 1f,
                                        layout.RenderLineWidth, displayId: i == 1 ? "alias" : state.identity,
                                        displayState: state, targetPoints: points, visualPoints: points,
                                        probed: probe, probeColor: i % 7 == 0 ? Color.red : Color.gray,
                                        displayBeats: heartbeat.Beats));
                                }
                                identity.BeginFrame();
                                identity.PresentEdge(link, lines);
                                identity.EndFrame();
                                Canvas.ForceUpdateCanvases();
                                var panel = identity.GetComponentInChildren<SummaryIdentityPanel>(true);
                                int visible = identity.GetComponentsInChildren<IdentityPillView>(true)
                                    .Count(p => p.gameObject.activeInHierarchy);
                                if (layout.SummaryActive && (panel == null || visible < 1))
                                    throw new InvalidOperationException(sceneName + "/" + count +
                                        " summary panel or identities missing");
                                if (!layout.SummaryActive && visible != count)
                                    throw new InvalidOperationException(sceneName + "/" + count +
                                        " ordinary identities missing: " + visible);
                                Rect panelRect = panel != null && layout.SummaryActive ?
                                    panel.Rect.rect : new Rect();
                                int nodeOverlaps = 0;
                                if (layout.SummaryActive)
                                {
                                    Rect bounds = PanelBounds(panel);
                                    foreach (NodeView node in presenter.NetworkArea.GetComponentsInChildren<NodeView>(true))
                                        if (bounds.Overlaps(EdgeGeometry.CardRect(node,
                                            presenter.NetworkArea))) nodeOverlaps++;
                                    if (nodeOverlaps != 0)
                                        throw new InvalidOperationException("Panel overlaps node: " +
                                            sceneName + "/" + count);
                                }
                                IdentityPillView alias = identity.GetComponentsInChildren<IdentityPillView>(true)
                                    .Single(p => p.name == link.LinkId + " identity c2");
                                if (alias.DisplayedId != "alias" ||
                                    !alias.RenderedLabel.StartsWith("alias", StringComparison.Ordinal))
                                    throw new InvalidOperationException("Alias exposed canonical identity");
                                IdentityPillView important = identity.GetComponentsInChildren<IdentityPillView>(true)
                                    .Single(p => p.name == link.LinkId + " identity c1");
                                if (!important.IsImportant ||
                                    Mathf.Abs(alias.ProgressPlate.progress - .2f) > .001f)
                                    throw new InvalidOperationException("Summary identity state lost");
                                if (probe && layout.SummaryActive &&
                                    important.GetComponentInChildren<TMP_Text>(true).color != Color.red)
                                    throw new InvalidOperationException("PROBE identity text missing");
                                float used = count * layout.RenderLineWidth +
                                    (count - 1) * layout.RenderGap;
                                rows.Add(string.Join(",", sceneName, link.LinkId,
                                    width + "x" + target.height, count, layout.SummaryRequired,
                                    layout.SummaryActive, N(layout.RenderLineWidth), N(layout.RenderGap),
                                    N(used), visible, count, N(panelRect.width),
                                    N(panelRect.height), nodeOverlaps, probe));
                                if (count == 6 || count == 8 || count == 12 ||
                                    count == 20 || count == 30)
                                    Save(Path.Combine(Output, "Captures",
                                        sceneName + "-" + count + "-" + width + ".png"),
                                        camera, target);
                            }
                            finally
                            {
                                foreach (ConnectionDisplayGraphic rail in rails)
                                    UnityEngine.Object.DestroyImmediate(rail.gameObject);
                                identity.BeginFrame(); identity.EndFrame();
                            }
                        }
                        if (width == 1920)
                            CaptureAdjacent(sceneName, presenter, identity,
                                displayPrefab, heartbeat, camera, target, link);
                        if (sceneName == "ConnectionsAdvanced")
                            CaptureRecovery(presenter, identity, displayPrefab,
                                heartbeat, camera, target, link, width);
                        if (sceneName == "ConnectionsAdvanced")
                            CaptureMixed(presenter, identity, displayPrefab,
                                heartbeat, camera, target, link, width);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(heartbeat.gameObject);
                        UnityEngine.Object.DestroyImmediate(camera.gameObject);
                        UnityEngine.Object.DestroyImmediate(target);
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                }
            File.WriteAllLines(Path.Combine(Output, "capacity.csv"), rows);
            Debug.Log("SummaryPresentationWitness PASS " + (rows.Count - 1) + " cases");
        }

        private static void CheckTransition()
        {
            var transition = new SummaryTransition();
            if (!transition.Update(false, 0f, 1.5f) ||
                !transition.Update(true, .5f, 1.5f) ||
                !transition.Update(false, 1f, 1.5f) ||
                !transition.Update(true, 2f, 1.5f) ||
                !transition.Update(true, 3.4f, 1.5f) ||
                transition.Update(true, 3.6f, 1.5f))
                throw new InvalidOperationException("Summary hysteresis failed");
        }

        private static void CaptureAdjacent(string sceneName,
            LogicalPathPresenter presenter, IdentityPresenter identity,
            ConnectionDisplayView displayPrefab, ConnectionHeartbeat heartbeat,
            Camera camera, RenderTexture target, PhysicalLinkView first)
        {
            PhysicalLinkView second = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(
                FindObjectsSortMode.None).Single(x => x.LinkId ==
                    (sceneName == "ConnectionsAdvanced" ? "E4" : "E2"));
            var rails = new List<ConnectionDisplayGraphic>();
            try
            {
                identity.BeginFrame();
                foreach (PhysicalLinkView link in new[] { first, second })
                {
                    const int count = 12;
                    IdentityPacking.Layout layout = identity.ResolveLayout(link, count,
                        presenter.MaxLineWidth, presenter.MinLineWidth,
                        presenter.MinLineGap);
                    if (!layout.SummaryActive)
                        throw new InvalidOperationException("Adjacent fixture did not summarize " +
                            link.LinkId);
                    PhysicalEdgePath edge = link.Geometry(presenter.NetworkArea);
                    var lines = new List<IdentityPresenter.LiveLine>();
                    for (int i = 0; i < count; i++)
                    {
                        float offset = EdgeGeometry.Offset(i, count,
                            layout.RenderLineWidth, layout.RenderGap);
                        Vector2[] points = edge.Lane(offset, offset, 0f, false);
                        string id = (link == first ? "a" : "b") + (i + 1);
                        var state = new ConnectionDisplayState {
                            identity = id, identitySlot = i,
                            operation = OperationKind.Read, requestedLoad = 2f,
                            productiveSpeed = 1f, workProgress = i * .06f
                        };
                        var rail = UnityEngine.Object.Instantiate(displayPrefab.path,
                            presenter.NetworkArea, false);
                        rail.transform.SetAsFirstSibling();
                        var starts = new Vector2[points.Length - 1];
                        var ends = new Vector2[starts.Length];
                        for (int j = 0; j < starts.Length; j++)
                        { starts[j] = points[j]; ends[j] = points[j + 1]; }
                        rail.SetGeometry(starts, ends, Enumerable.Repeat(
                            layout.RenderLineWidth, starts.Length).ToArray());
                        rail.SetSummarySegments(Enumerable.Repeat(true, starts.Length).ToArray());
                        rail.Render(state, displayPrefab.style, heartbeat);
                        rails.Add(rail);
                        lines.Add(new IdentityPresenter.LiveLine(id, points[0],
                            points[points.Length - 1], points[0], points[points.Length - 1],
                            displayPrefab.style.IdentityColor(state), 1f,
                            layout.RenderLineWidth, displayState: state,
                            targetPoints: points, visualPoints: points,
                            displayBeats: heartbeat.Beats));
                    }
                    identity.PresentEdge(link, lines);
                }
                identity.EndFrame();
                Canvas.ForceUpdateCanvases();
                SummaryIdentityPanel[] panels = identity.GetComponentsInChildren<SummaryIdentityPanel>(true)
                    .Where(p => p.gameObject.activeInHierarchy).ToArray();
                if (panels.Length != 2)
                    throw new InvalidOperationException("Adjacent panels missing: " + panels.Length);
                Rect a = PanelBounds(panels[0]), b = PanelBounds(panels[1]);
                if (a.Overlaps(b))
                    throw new InvalidOperationException("Adjacent panels overlap");
                Save(Path.Combine(Output, "Captures", sceneName + "-adjacent-1920.png"),
                    camera, target);
            }
            finally
            {
                foreach (ConnectionDisplayGraphic rail in rails)
                    UnityEngine.Object.DestroyImmediate(rail.gameObject);
                identity.BeginFrame(); identity.EndFrame();
            }
        }

        private static Rect PanelBounds(SummaryIdentityPanel panel)
        {
            RectTransform rect = panel.Rect;
            return new Rect(rect.anchoredPosition - rect.rect.size * .5f,
                rect.rect.size);
        }

        private static void CaptureRecovery(LogicalPathPresenter presenter,
            IdentityPresenter identity, ConnectionDisplayView displayPrefab,
            ConnectionHeartbeat heartbeat, Camera camera, RenderTexture target,
            PhysicalLinkView link, int width)
        {
            var rails = new List<ConnectionDisplayGraphic>();
            try
            {
                IdentityPacking.Layout ordinary = PresentFixture(presenter, identity,
                    displayPrefab, heartbeat, link, 9);
                if (ordinary.SummaryActive)
                    throw new InvalidOperationException("Recovery fixture did not begin ordinary");
                IdentityPillView original = identity.GetComponentsInChildren<IdentityPillView>(true)
                    .Single(p => p.name == "E6 identity c1");
                IdentityPacking.Layout crowded = PresentFixture(presenter, identity,
                    displayPrefab, heartbeat, link, 12);
                if (!crowded.SummaryActive ||
                    identity.GetComponentsInChildren<IdentityPillView>(true)
                        .Single(p => p.name == "E6 identity c1") != original)
                    throw new InvalidOperationException("Ordinary-to-summary recreated identity");
                IdentityPacking.Layout settling = PresentFixture(presenter, identity,
                    displayPrefab, heartbeat, link, 9);
                if (!settling.SummaryActive)
                    throw new InvalidOperationException("Summary recovery did not dwell");
                System.Threading.Thread.Sleep(1700);
                IdentityPacking.Layout recovered = PresentFixture(presenter, identity,
                    displayPrefab, heartbeat, link, 9);
                if (recovered.SummaryActive ||
                    identity.GetComponentsInChildren<IdentityPillView>(true)
                        .Single(p => p.name == "E6 identity c1") != original ||
                    identity.GetComponentsInChildren<IdentityPillView>(true)
                        .Count(p => p.gameObject.activeInHierarchy) != 9)
                    throw new InvalidOperationException("Summary-to-ordinary recovery failed");
                PhysicalEdgePath edge = link.Geometry(presenter.NetworkArea);
                for (int i = 0; i < 9; i++)
                {
                    float offset = EdgeGeometry.Offset(i, 9,
                        recovered.RenderLineWidth, recovered.RenderGap);
                    Vector2[] points = edge.Lane(offset, offset, 0f, false);
                    var starts = new Vector2[points.Length - 1];
                    var ends = new Vector2[starts.Length];
                    for (int j = 0; j < starts.Length; j++)
                    { starts[j] = points[j]; ends[j] = points[j + 1]; }
                    var rail = UnityEngine.Object.Instantiate(displayPrefab.path,
                        presenter.NetworkArea, false);
                    rail.transform.SetAsFirstSibling();
                    rail.SetGeometry(starts, ends, Enumerable.Repeat(
                        recovered.RenderLineWidth, starts.Length).ToArray());
                    rail.SetSummarySegments(new bool[starts.Length]);
                    rail.Render(new ConnectionDisplayState {
                        identity = "c" + (i + 1), identitySlot = i,
                        operation = OperationKind.Read, requestedLoad = 2f,
                        productiveSpeed = 1f, workProgress = .5f
                    }, displayPrefab.style, heartbeat);
                    rails.Add(rail);
                }
                Canvas.ForceUpdateCanvases();
                Save(Path.Combine(Output, "Captures",
                    "ConnectionsAdvanced-recovery-" + width + ".png"), camera, target);
            }
            finally
            {
                foreach (ConnectionDisplayGraphic rail in rails)
                    UnityEngine.Object.DestroyImmediate(rail.gameObject);
                identity.BeginFrame(); identity.EndFrame();
            }
        }

        private static IdentityPacking.Layout PresentFixture(
            LogicalPathPresenter presenter, IdentityPresenter identity,
            ConnectionDisplayView displayPrefab, ConnectionHeartbeat heartbeat,
            PhysicalLinkView link, int count)
        {
            IdentityPacking.Layout layout = identity.ResolveLayout(link, count,
                presenter.MaxLineWidth, presenter.MinLineWidth, presenter.MinLineGap);
            PhysicalEdgePath edge = link.Geometry(presenter.NetworkArea);
            var lines = new List<IdentityPresenter.LiveLine>();
            for (int i = 0; i < count; i++)
            {
                float offset = EdgeGeometry.Offset(i, count,
                    layout.RenderLineWidth, layout.RenderGap);
                Vector2[] points = edge.Lane(offset, offset, 0f, false);
                var state = new ConnectionDisplayState {
                    identity = "c" + (i + 1), identitySlot = i,
                    operation = OperationKind.Read, productiveSpeed = 1f,
                    workProgress = .5f, requestedLoad = 2f
                };
                lines.Add(new IdentityPresenter.LiveLine(state.identity,
                    points[0], points[points.Length - 1], points[0],
                    points[points.Length - 1], displayPrefab.style.IdentityColor(state),
                    1f, layout.RenderLineWidth, displayState: state,
                    targetPoints: points, visualPoints: points,
                    displayBeats: heartbeat.Beats));
            }
            identity.BeginFrame(); identity.PresentEdge(link, lines); identity.EndFrame();
            return layout;
        }

        private static void CaptureMixed(LogicalPathPresenter presenter,
            IdentityPresenter identity, ConnectionDisplayView displayPrefab,
            ConnectionHeartbeat heartbeat, Camera camera, RenderTexture target,
            PhysicalLinkView e6, int width)
        {
            PhysicalLinkView e4 = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(
                FindObjectsSortMode.None).Single(x => x.LinkId == "E4");
            ConnectionDisplayGraphic rail = null;
            try
            {
                IdentityPacking.Layout summary = PresentFixture(presenter, identity,
                    displayPrefab, heartbeat, e6, 12);
                IdentityPacking.Layout quiet = identity.ResolveLayout(e4, 1,
                    presenter.MaxLineWidth, presenter.MinLineWidth,
                    presenter.MinLineGap);
                if (!summary.SummaryActive || quiet.SummaryActive)
                    throw new InvalidOperationException("Mixed route modes missing");
                NodeView jobs = e6.NodeA.NodeId == "JOBS" ? e6.NodeA : e6.NodeB;
                NodeView api = e4.NodeA.NodeId == "API" ? e4.NodeA : e4.NodeB;
                Vector2[] crowdedPoints = e6.Geometry(presenter.NetworkArea).LaneFrom(
                    jobs, 0f, 0f, 0f, false);
                Vector2[] quietPoints = e4.Geometry(presenter.NetworkArea).LaneFrom(
                    api, 0f, 0f, 0f, false);
                int segments = crowdedPoints.Length + quietPoints.Length - 2;
                var starts = new Vector2[segments];
                var ends = new Vector2[segments];
                var widths = new float[segments];
                var flags = new bool[segments];
                int index = 0;
                foreach (Vector2[] points in new[] { crowdedPoints, quietPoints })
                    for (int j = 0; j + 1 < points.Length; j++)
                    {
                        starts[index] = points[j]; ends[index] = points[j + 1];
                        flags[index] = points == crowdedPoints;
                        widths[index] = flags[index] ? summary.RenderLineWidth :
                            quiet.RenderLineWidth;
                        index++;
                    }
                rail = UnityEngine.Object.Instantiate(displayPrefab.path,
                    presenter.NetworkArea, false);
                rail.transform.SetAsFirstSibling();
                rail.SetGeometry(starts, ends, widths);
                rail.SetSummarySegments(flags);
                rail.Render(new ConnectionDisplayState {
                    identity = "c1", identitySlot = 0,
                    operation = OperationKind.Read, requestedLoad = 2f,
                    productiveSpeed = 1f, workProgress = .5f
                }, displayPrefab.style, heartbeat);
                Canvas.ForceUpdateCanvases();
                Save(Path.Combine(Output, "Captures",
                    "ConnectionsAdvanced-mixed-" + width + ".png"), camera, target);
            }
            finally
            {
                if (rail != null) UnityEngine.Object.DestroyImmediate(rail.gameObject);
                identity.BeginFrame(); identity.EndFrame();
            }
        }

        private static string N(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static void Save(string file, Camera camera, RenderTexture target)
        {
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(file, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
