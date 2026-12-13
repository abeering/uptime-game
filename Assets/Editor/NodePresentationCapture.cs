using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections.EditorTools
{
    // Static Editor plates for layout review. Synthetic statuses are clearly
    // labeled in the accompanying review document; Play Mode is reviewed separately.
    public static class NodePresentationCapture
    {
        private const string Folder = "Docs/Review/ConnectionsNodePresentationV1/Captures";

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                EditorSceneManager.OpenScene(scene);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                host.ResetSimulation();
                var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
                var presenter = UnityEngine.Object.FindFirstObjectByType<NodeStatusPresenter>();
                var canvas = terminal.GetComponentInParent<Canvas>();
                var camera = new GameObject("Node presentation review camera", typeof(Camera))
                    .GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.025f, .065f, .08f);
                camera.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -100);
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 1000f;
                var originalMode = canvas.renderMode;
                var originalCamera = canvas.worldCamera;
                try
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 10f;
                    presenter.RenderNow(0f, 1f);
                    foreach (NodeResources resource in host.Nodes)
                        resource.View.GetComponentInChildren<NodeInstrumentView>(true)
                            .Render(resource, host.Integrity?.For(resource),
                                presenter.StateFor(resource.View), 0f);
                    Frames(camera, canvas, scene, "empty");

                    NodeResources db = host.FindNodeResources("DB");
                    var synthetic = new NodeResources(db.View, 10f, 10f);
                    typeof(NodeResources).GetField("requestedByConnections",
                        BindingFlags.Instance | BindingFlags.NonPublic).SetValue(synthetic, 6f);
                    var statuses = new NodeStatusState { Overloaded = true,
                        OverloadRemainingSeconds = 7f };
                    var instrument = db.View.GetComponentInChildren<NodeInstrumentView>(true);
                    instrument.SetViewport(presenter.NetworkArea);
                    instrument.Render(synthetic, host.Integrity?.For(db), statuses, 0f);
                    Frames(camera, canvas, scene, "one-status");
                    statuses.ScanResult(NodeScanResult.Infected, 0f, 2f);
                    statuses.SetScanJammed(new NodeCondition(synthetic,
                        new ConditionPayload(ConditionKind.ScanJammed, 12f), 0f, "c1", 0), 0f);
                    instrument.Render(synthetic, host.Integrity?.For(db), statuses, 0f);
                    Frames(camera, canvas, scene, "three-status");
                    statuses.SetPortScanned(new NodeCondition(synthetic,
                        new ConditionPayload(ConditionKind.PortScanned, 4f), 0f, "c1", 0), 0f);
                    statuses.SetOverclock(synthetic, synthetic, 8f);
                    instrument.Render(synthetic, host.Integrity?.For(db), statuses, 0f);
                    Frames(camera, canvas, scene, "overflow");
                    instrument.OnPointerEnter(null);
                    Frames(camera, canvas, scene, "overflow-hover");
                    instrument.OnPointerExit(null);

                    // The terminal path uses the real scene host and its known state.
                    var inspect = typeof(Terminal).GetMethod("InspectNode",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    inspect.Invoke(terminal, new object[] { db });
                    inspect.Invoke(terminal, new object[] { host.FindNodeResources("EXT1") });
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)new SerializedObject(terminal)
                        .FindProperty("historyContent").objectReferenceValue);
                    Frames(camera, canvas, scene, "node-inspect");
                    host.DamageIntegrity(db, "capture", "visible-damage", overt: true,
                        completeBoundary: false);
                    host.DamageIntegrity(db, "capture", "visible-damage", overt: true,
                        completeBoundary: false);
                    instrument.Render(db, host.Integrity.For(db), presenter.StateFor(db.View), 0f);
                    Frames(camera, canvas, scene, "compromised");
                }
                finally
                {
                    canvas.renderMode = originalMode;
                    canvas.worldCamera = originalCamera;
                    UnityEngine.Object.DestroyImmediate(camera.gameObject);
                }
            }
            Debug.Log("NodePresentationCapture PASS: static Editor plates at both 16:9 sizes.");
        }

        private static void Frames(Camera camera, Canvas canvas, string scene, string name)
        {
            foreach (Vector2Int size in new[] { new Vector2Int(1920, 1080),
                new Vector2Int(1280, 720) })
            {
                var target = new RenderTexture(size.x, size.y, 24);
                var picture = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                RenderTexture old = RenderTexture.active;
                try
                {
                    camera.targetTexture = target;
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = target;
                    picture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                    picture.Apply();
                    File.WriteAllBytes(Folder + "/" +
                        (scene == CanonicalSceneAuthoring.Scenes[0] ? "Small" : "Advanced") +
                        "-" + name + "-" + size.x + "x" + size.y + ".png",
                        picture.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = old;
                    camera.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(picture);
                    UnityEngine.Object.DestroyImmediate(target);
                }
            }
        }
    }
}
