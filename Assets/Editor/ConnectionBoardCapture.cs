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
    // Synthetic traffic, authored Advanced board, production path and pill prefabs.
    public static class ConnectionBoardCapture
    {
        public static void Run()
        {
            const string folder = "Docs/Review/ConnectionsIndividualPresentationV1/Captures";
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            UnityEngine.Object.FindFirstObjectByType<GeometryPreview>().enabled = false;
            var links = UnityEngine.Object.FindObjectsByType<PhysicalLinkView>(FindObjectsSortMode.None);
            var canvas = identity.GetComponentInParent<Canvas>();
            var camera = new GameObject("Connection board capture camera", typeof(Camera))
                .GetComponent<Camera>();
            var clock = new GameObject("Connection board capture heartbeat",
                typeof(ConnectionHeartbeat)).GetComponent<ConnectionHeartbeat>();
            var target = new RenderTexture(1920, 1080, 24);
            var prefab = AssetDatabase.LoadAssetAtPath<LogicalPathView>(
                "Assets/Prefabs/Connections/Display/GameplayConnection.prefab");
            try
            {
                camera.orthographic = true;
                camera.backgroundColor = new Color(.025f, .065f, .08f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.transform.position = new Vector3(0f, 0f, -100f);
                camera.nearClipPlane = .1f; camera.farClipPlane = 1000f;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                clock.externallyDriven = true;
                clock.SetReviewTime(1.3);
                foreach (var sample in new[] { ("E2", 6), ("E2", 8),
                    ("E6", 8), ("E6", 12) })
                    foreach (var resolution in new[] { (1920, 1080), (1280, 720) })
                    {
                        target.Release(); target.width = resolution.Item1;
                        target.height = resolution.Item2; target.Create();
                        Canvas.ForceUpdateCanvases();
                        PhysicalLinkView link = links.Single(item => item.LinkId == sample.Item1);
                        link.AdvanceVisual(.5f);
                        IdentityPacking.Layout layout = identity.ResolveLayout(link,
                            sample.Item2, presenter.MaxLineWidth,
                            presenter.MinLineWidth, presenter.MinLineGap);
                        var views = new List<LogicalPathView>();
                        var lines = new List<IdentityPresenter.LiveLine>();
                        identity.BeginFrame();
                        try
                        {
                            PhysicalEdgePath geometry = link.Geometry(presenter.NetworkArea);
                            for (int lane = 0; lane < sample.Item2; lane++)
                            {
                                float offset = EdgeGeometry.Offset(lane, sample.Item2,
                                    layout.LineWidth, layout.LineGap);
                                Vector2[] points = geometry.Lane(offset, offset,
                                    layout.LineWidth);
                                var view = UnityEngine.Object.Instantiate(prefab,
                                    presenter.PathLayer, false);
                                views.Add(view);
                                view.SharedDisplay.path = UnityEngine.Object.Instantiate(
                                    view.SharedPathPrefab, view.transform, false);
                                var starts = new Vector2[points.Length - 1];
                                var ends = new Vector2[starts.Length];
                                var widths = new float[starts.Length];
                                for (int segment = 0; segment < starts.Length; segment++)
                                { starts[segment] = points[segment];
                                  ends[segment] = points[segment + 1];
                                  widths[segment] = layout.LineWidth; }
                                view.SharedDisplay.path.SetGeometry(starts, ends, widths);
                                var state = new ConnectionDisplayState {
                                    identity = "c" + (lane + 1), identitySlot = lane % 6,
                                    operation = lane % 2 == 0 ? OperationKind.Read : OperationKind.Write,
                                    requestedLoad = 2, productiveSpeed = lane == 1 ? .45f :
                                        lane == 2 ? 0f : 1f, workProgress = .45f,
                                    dangerSeverity = lane == 3 ? 1f : 0f,
                                    resolution = DisplayResolution.Active };
                                view.SharedDisplay.Render(state, clock);
                                lines.Add(new IdentityPresenter.LiveLine(state.identity,
                                    points[0], points[points.Length - 1], points[0],
                                    points[points.Length - 1],
                                    view.SharedDisplay.style.IdentityColor(state), 1f,
                                    layout.LineWidth, displayState: state,
                                    targetPoints: points, visualPoints: points));
                            }
                            identity.PresentEdge(link, lines);
                            identity.EndFrame();
                            Canvas.ForceUpdateCanvases();
                            int visible = identity.GetComponentsInChildren<IdentityPillView>(true)
                                .Count(pill => pill.gameObject.activeInHierarchy &&
                                    pill.name.StartsWith(sample.Item1 + " identity "));
                            if (layout.SummaryRequired == IdentityPacking.SummaryCause.None &&
                                visible != sample.Item2)
                                throw new InvalidOperationException(sample.Item1 + "/" +
                                    sample.Item2 + " rendered " + visible + " identities");
                            Save(Path.Combine(folder, $"{sample.Item1}-{sample.Item2}-" +
                                $"{resolution.Item1}x{resolution.Item2}.png"), camera, target);
                        }
                        finally
                        {
                            identity.BeginFrame(); identity.EndFrame();
                            foreach (LogicalPathView view in views)
                                UnityEngine.Object.DestroyImmediate(view.gameObject);
                        }
                    }
                Debug.Log("ConnectionBoardCapture PASS: eight Advanced renderer plates.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(clock.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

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
