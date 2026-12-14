using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Uptime.Connections;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Focused synthetic plates using the production link, rail, pill, summary,
// PROBE, and socket components on the authored Endgame scene.
public static class EndgameEdgeExperimentCapture
{
    const string Folder = "Docs/Review/ConnectionsEndgameEdgeExperiment/Captures";
    static readonly (string name, string spec, bool probe, bool sockets,
        bool reverseSockets)[] Cases =
    {
        ("one", "E2:1,E3:1,E6:1,E9:1", false, true, false),
        ("three", "E2:3,E3:3,E6:3,E9:3", false, true, false),
        ("six", "E2:6,E3:6,E6:6,E9:6", false, true, false),
        ("unequal-offset-heavy", "E2:1,E3:6,E6:1,E9:6", false, true, false),
        ("unequal-cardinal-heavy", "E2:6,E3:1,E6:6,E9:1", false, true, false),
        ("summary-pressure", "E2:12,E3:12,E6:12,E9:12", false, true, false),
        ("probe", "E2:3,E3:3,E6:3,E9:3", true, true, false),
        ("reverse-sockets", "E2:3,E3:3,E6:3,E9:3", false, true, true)
    };

    public static void Run()
    {
        Directory.CreateDirectory(Folder);
        var rows = new List<string>();
        foreach (int width in new[] { 1920, 1280 })
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsEndgame.unity");
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var preview = UnityEngine.Object.FindFirstObjectByType<GeometryPreview>();
            if (preview != null) preview.enabled = false;
            var links = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(
                FindObjectsSortMode.None).ToDictionary(link => link.LinkId);
            var canvas = identity.GetComponentInParent<Canvas>();
            var displayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Connections/Display/ConnectionDisplay.prefab")
                .GetComponent<ConnectionDisplayView>();
            var camera = new GameObject("Endgame capture camera", typeof(Camera))
                .GetComponent<Camera>();
            var heartbeat = new GameObject("Endgame capture heartbeat",
                typeof(ConnectionHeartbeat)).GetComponent<ConnectionHeartbeat>();
            var target = new RenderTexture(width, width * 9 / 16, 24);
            try
            {
                camera.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -100);
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 1000;
                camera.backgroundColor = new Color(.025f, .065f, .08f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                heartbeat.externallyDriven = true;
                heartbeat.SetReviewTime(1.3);
                foreach (var sample in Cases)
                {
                    var counts = new Dictionary<PhysicalLinkView, int>();
                    foreach (string entry in sample.spec.Split(new[] { ',' },
                        StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] pair = entry.Split(':');
                        counts[links[pair[0]]] = int.Parse(pair[1]);
                    }
                    var ports = NodePortPacking.Plan(counts, presenter.NetworkArea,
                        presenter.MaxLineWidth, presenter.MinLineGap);
                    foreach (var link in links.Values)
                    {
                        if (ports.TryGetValue(link, out var port))
                            link.SetAttachmentOffsets(port.AtA, port.AtB, 0);
                        else link.ClearAttachmentOffsets(0);
                        link.AdvanceVisual(1f);
                    }
                    Canvas.ForceUpdateCanvases();
                    var rails = new List<ConnectionDisplayGraphic>();
                    var sockets = new List<TerminalMarkerStyle>();
                    try
                    {
                        identity.BeginFrame();
                        foreach (var pair in counts.OrderBy(p => int.Parse(p.Key.LinkId.Substring(1))))
                        {
                            var link = pair.Key;
                            int count = pair.Value;
                            var port = ports[link];
                            var layout = identity.ResolveLayout(link, count,
                                presenter.MaxLineWidth, presenter.MinLineWidth,
                                presenter.MinLineGap, port);
                            var lines = new List<IdentityPresenter.LiveLine>();
                            var geometry = link.Geometry(presenter.NetworkArea);
                            for (int i = 0; i < count; i++)
                            {
                                float offset = EdgeGeometry.Offset(i, count,
                                    layout.RenderLineWidth, layout.RenderGap);
                                Vector2[] points = geometry.Lane(offset + port.AtA,
                                    offset + port.AtB, 0f, false);
                                var rail = UnityEngine.Object.Instantiate(displayPrefab.path,
                                    presenter.NetworkArea, false);
                                rail.name = "Endgame synthetic rail " + link.LinkId + " " + i;
                                rail.transform.SetAsFirstSibling();
                                var starts = new Vector2[points.Length - 1];
                                var ends = new Vector2[starts.Length];
                                for (int segment = 0; segment < starts.Length; segment++)
                                { starts[segment] = points[segment]; ends[segment] = points[segment + 1]; }
                                rail.SetGeometry(starts, ends,
                                    Enumerable.Repeat(layout.RenderLineWidth, starts.Length).ToArray());
                                rail.SetSummarySegments(Enumerable.Repeat(layout.SummaryActive,
                                    starts.Length).ToArray());
                                bool probe = sample.probe &&
                                    (link.LinkId == "E3" || link.LinkId == "E6");
                                if (probe)
                                {
                                    var clips = new ProbeClip[starts.Length];
                                    for (int segment = 0; segment < clips.Length; segment++)
                                        clips[segment] = new ProbeClip(segment,
                                            (starts[segment] + ends[segment]) * .5f,
                                            (ends[segment] - starts[segment]).normalized,
                                            new Vector2(36f, 60f));
                                    rail.SetProbeClips(clips, Color.cyan);
                                }
                                var state = new ConnectionDisplayState
                                {
                                    identity = link.LinkId + "c" + (i + 1),
                                    identitySlot = i % 6,
                                    trafficClass = i == 0 ? DisplayTrafficClass.Important :
                                        DisplayTrafficClass.Ordinary,
                                    operation = i % 3 == 0 ? OperationKind.Execute :
                                        i % 3 == 1 ? OperationKind.Read : OperationKind.Write,
                                    requestedLoad = 1.8f,
                                    productiveSpeed = i % 5 == 0 ? .4f : 1f,
                                    workProgress = (i % 4 + 1) * .2f,
                                    dangerSeverity = i % 7 == 0 ? .8f : 0f
                                };
                                rail.Render(state, displayPrefab.style, heartbeat);
                                rails.Add(rail);
                                if (sample.sockets &&
                                    (link.LinkId == "E3" || link.LinkId == "E6"))
                                {
                                    var socket = UnityEngine.Object.Instantiate(
                                        displayPrefab.terminalMarker,
                                        presenter.NetworkArea, false);
                                    socket.gameObject.SetActive(true);
                                    socket.name = "Synthetic destination " + state.identity;
                                    Vector2 towardSource = sample.reverseSockets ?
                                        (points[1] - points[0]).normalized :
                                        (points[points.Length - 2] -
                                        points[points.Length - 1]).normalized;
                                    Vector2 border = sample.reverseSockets ?
                                        points[0] : points[points.Length - 1];
                                    socket.rectTransform.anchoredPosition = border +
                                        towardSource * socket.BorderOutset;
                                    socket.SetAccent(displayPrefab.style.IdentityColor(state));
                                    sockets.Add(socket);
                                }
                                lines.Add(new IdentityPresenter.LiveLine(state.identity,
                                    points[0], points[points.Length - 1],
                                    points[0], points[points.Length - 1],
                                    displayPrefab.style.IdentityColor(state), 1f,
                                    layout.RenderLineWidth, displayState: state,
                                    targetPoints: points, visualPoints: points,
                                    probed: probe, probeColor: Color.cyan,
                                    displayBeats: heartbeat.Beats));
                            }
                            identity.PresentEdge(link, lines);
                        }
                        identity.EndFrame();
                        foreach (var socket in sockets)
                        {
                            float nearest = float.PositiveInfinity;
                            string edgeId = socket.name.Contains(" E3c") ? " E3c" : " E6c";
                            foreach (var other in sockets)
                                if (other != socket &&
                                    other.name.Contains(edgeId))
                                    nearest = Mathf.Min(nearest, Vector2.Distance(
                                        socket.rectTransform.anchoredPosition,
                                        other.rectTransform.anchoredPosition));
                            socket.SetMaximumDiameter(Mathf.Min(32f,
                                nearest - socket.SocketClearance), 0f);
                        }
                        Canvas.ForceUpdateCanvases();
                        string file = Path.Combine(Folder, sample.name + "-" + width + ".png");
                        Save(file, camera, target);
                        rows.Add(sample.name + " " + width + "x" + target.height +
                            " " + identity.StageDiagnostic);
                        foreach (var edge in new[] { "E2", "E3", "E6", "E9" })
                            if (counts.TryGetValue(links[edge], out int count))
                            {
                                var port = ports[links[edge]];
                                var layout = identity.ResolveLayout(links[edge], count,
                                    presenter.MaxLineWidth, presenter.MinLineWidth,
                                    presenter.MinLineGap, port);
                                rows.Add("  " + edge + " count=" + count +
                                    " portBudget=" + port.Budget.ToString("F1") +
                                    " atA=" + port.AtA.ToString("F1") +
                                    " atB=" + port.AtB.ToString("F1") +
                                    " line=" + layout.RenderLineWidth.ToString("F1") +
                                    " summary=" + layout.SummaryActive);
                                var path = links[edge].Geometry(presenter.NetworkArea);
                                float low = EdgeGeometry.Offset(0, count,
                                    layout.RenderLineWidth, layout.RenderGap);
                                float high = EdgeGeometry.Offset(count - 1, count,
                                    layout.RenderLineWidth, layout.RenderGap);
                                Vector2[] lowLane = path.Lane(low + port.AtA,
                                    low + port.AtB, 0f, false);
                                Vector2[] highLane = path.Lane(high + port.AtA,
                                    high + port.AtB, 0f, false);
                                rows.Add("    first=" + lowLane[0].ToString("F1") +
                                    " last=" + highLane[0].ToString("F1") +
                                    " arrivals=" + lowLane[lowLane.Length - 1].ToString("F1") +
                                    ", " + highLane[highLane.Length - 1].ToString("F1"));
                            }
                    }
                    finally
                    {
                        foreach (var rail in rails) UnityEngine.Object.DestroyImmediate(rail.gameObject);
                        foreach (var socket in sockets) UnityEngine.Object.DestroyImmediate(socket.gameObject);
                        identity.BeginFrame(); identity.EndFrame();
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(heartbeat.gameObject);
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
        File.WriteAllLines("Docs/Review/ConnectionsEndgameEdgeExperiment/diagnostics.txt", rows);
        Debug.Log("EndgameEdgeExperimentCapture PASS " + Cases.Length * 2 +
            " synthetic production-component plates");
    }

    static void Save(string path, Camera camera, RenderTexture target)
    {
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
