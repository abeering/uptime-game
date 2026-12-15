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
    // Review plates from the real snapshot scene and production presentation objects.
    [InitializeOnLoad]
    public static class TopologySnapshotCapture
    {
        private const string Active = "Uptime.SnapshotCapture.Active";
        private const string Folder = "Docs/Review/ConnectionsTopologySnapshotV0/Captures";
        private static int stage;
        private static double recoveryAt;
        private static readonly List<string> ids = new List<string>();
        private static readonly List<string> notes = new List<string>();
        static TopologySnapshotCapture() => EditorApplication.update += Tick;

        public static void BindDiagnosticLabel()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
            var label = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,
                FindObjectsSortMode.None).Single(t => t.text == "NETWORK / PHYSICAL TOPOLOGY");
            var serialized = new SerializedObject(harness);
            serialized.FindProperty("diagnosticLabel").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Snapshot diagnostic label bound to authored network header.");
        }

        public static void Run()
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Run capture in one batch Editor.");
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            SessionState.SetBool(Active, true);
            stage = 0; ids.Clear(); notes.Clear();
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying) return;
            try
            {
                var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                if (harness?.Snapshot == null || host?.RuntimeConnections == null) return;
                host.enabled = false;
                host.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled = false;
                if (host.RuntimeConnections == null) host.StepSimulation(0.02f);
                if (stage == 0) { Capture("00-idle", harness, host); stage++; return; }
                if (stage == 1) { Add(host, "DB1", 1); Add(host, "DB2", 1); Capture("01-one-each", harness, host); stage++; return; }
                if (stage == 2) { Add(host, "DB1", 2); Capture("02-uneven-3-1", harness, host); stage++; return; }
                if (stage == 3) { Add(host, "DB2", 2); Capture("03-three-each", harness, host); stage++; return; }
                if (stage == 4) { Add(host, "DB1", 3); Add(host, "DB2", 3); Capture("04-six-each", harness, host); stage++; return; }
                if (stage == 5)
                {
                    if (!host.TryActivateProbe("E3", "probe e3", out string receipt))
                        throw new InvalidOperationException("Capture probe: " + receipt);
                    Capture("05-probe-clipping", harness, host); stage++; return;
                }
                if (stage == 6) { Add(host, "AUTH1", 12); Capture("06-neighbor-summaries", harness, host); stage++; return; }
                if (stage == 7)
                {
                    foreach (string id in ids.Skip(1).ToArray()) host.KillConnection(id);
                    host.StepSimulation(0.02f);
                    var paths = UnityEngine.Object.FindObjectsByType<LogicalPathView>(FindObjectsSortMode.None);
                    foreach (var path in paths) _ = path.DisplayState;
                    UnityEngine.Object.FindFirstObjectByType<ConnectionHeartbeat>().Advance(3);
                    foreach (var path in paths) path.AdvanceVisual(3f);
                    stage++; return;
                }
                if (stage == 8)
                {
                    foreach (var view in UnityEngine.Object.FindObjectsByType<LogicalPathView>(FindObjectsSortMode.None))
                        view.AdvanceVisual(3f);
                    UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>().RefreshLayouts();
                    UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>().Tick();
                    recoveryAt = EditorApplication.timeSinceStartup + 2.0;
                    stage++; return;
                }
                if (stage == 9)
                {
                    if (EditorApplication.timeSinceStartup < recoveryAt) return;
                    Capture("07-return-to-detail", harness, host); stage++; return;
                }
                if (stage == 10)
                {
                    File.WriteAllLines(Path.Combine(Folder, "measurements.txt"), notes);
                    SessionState.SetBool(Active, false);
                    Debug.Log("TopologySnapshotCapture PASS: eight states at two resolutions.");
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception ex)
            {
                SessionState.SetBool(Active, false);
                Debug.LogException(ex); EditorApplication.Exit(1);
            }
        }

        private static void Add(SimulationHost host, string target, int count)
        {
            var origin = host.FindNodeResources("API1").View;
            var destination = host.FindNodeResources(target).View;
            for (int i = 0; i < count; i++)
            {
                string id = "v" + (ids.Count + 1);
                host.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(
                    host.SimulationTimeSeconds, id, new[] { origin, destination },
                    "snapshot-visual-review", "Snapshot visual review",
                    new[] { new OperationStage(OperationKind.Read, 1000, 1, "Review") },
                    isHostile: true)));
                ids.Add(id);
            }
            host.StepSimulation(2f);
        }

        private static void Capture(string name, TopologySnapshotHarness harness, SimulationHost host)
        {
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            foreach (var link in harness.GeneratedLinks) link.AdvanceVisual(0.5f);
            presenter.SendMessage("UpdateLayouts");
            identity.Tick();
            Canvas.ForceUpdateCanvases();
            foreach (var size in new[] { (1920, 1080), (1280, 720) })
            {
                string label = name + "-" + size.Item1 + "x" + size.Item2;
                Render(Path.Combine(Folder, label + ".png"), presenter, size.Item1, size.Item2);
                var panels = UnityEngine.Object.FindObjectsByType<SummaryIdentityPanel>(FindObjectsSortMode.None)
                    .Where(p => p.gameObject.activeInHierarchy).ToArray();
                notes.Add(label + " t=" + host.SimulationTimeSeconds.ToString("0.00") +
                    " active=" + host.RuntimeConnections.Count(c => c.IsActive) +
                    " summaryPanels=" + panels.Length + " " + identity.StageDiagnostic.Replace('\n', ' '));
                foreach (var panel in panels)
                {
                    string edgeId = panel.name.Split(' ')[0];
                    var edge = harness.Snapshot.Edges.SingleOrDefault(e => e.CommandId == edgeId);
                    Rect actual = Bounds(panel.Rect, presenter.NetworkArea);
                    Rect expected = edge == null ? default : Rect.MinMaxRect(edge.Panel.xMin - 604,
                        506 - edge.Panel.yMax, edge.Panel.xMax - 604, 506 - edge.Panel.yMin);
                    notes.Add("  " + edgeId + " " + (edge?.Key ?? "unknown") +
                        " actual=" + actual + " lab=" + expected +
                        " intersection=" + actual.Overlaps(expected));
                }
            }
            Debug.Log("SNAPSHOT CAPTURE " + name);
        }

        private static Rect Bounds(RectTransform rect, RectTransform area)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            Vector2 a = area.InverseTransformPoint(corners[0]);
            Vector2 b = area.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static void Render(string file, LogicalPathPresenter presenter, int width, int height)
        {
            Canvas canvas = presenter.GetComponentInParent<Canvas>();
            var camera = new GameObject("Snapshot capture camera", typeof(Camera)).GetComponent<Camera>();
            var target = new RenderTexture(width, height, 24);
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldDistance = canvas.planeDistance;
            try
            {
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.028f, 0.075f, 0.09f);
                camera.transform.position = new Vector3(0, 0, -100);
                camera.nearClipPlane = .1f; camera.farClipPlane = 1000f;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                    try
                    {
                        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        image.Apply(); File.WriteAllBytes(file, image.EncodeToPNG());
                    }
                    finally { UnityEngine.Object.DestroyImmediate(image); }
                }
                finally { RenderTexture.active = previous; }
            }
            finally
            {
                canvas.renderMode = oldMode; canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldDistance;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}
