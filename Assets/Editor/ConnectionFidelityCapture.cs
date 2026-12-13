using System;
using System.IO;
using System.Linq;
using Uptime.Connections.Display;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // In-memory width comparison using the authored display lab and production renderer.
    public static class ConnectionFidelityCapture
    {
        public static void Run()
        {
            const string folder = "Docs/Review/ConnectionsIndividualPresentationV1/Captures";
            Directory.CreateDirectory(folder);
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsDisplayLab.unity");
            var lab = UnityEngine.Object.FindFirstObjectByType<ConnectionDisplayLab>();
            var canvas = lab.GetComponentInParent<Canvas>();
            var camera = new GameObject("Fidelity capture camera", typeof(Camera)).GetComponent<Camera>();
            var target = new RenderTexture(1920, 1080, 24);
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
                lab.heartbeat.externallyDriven = true;
                lab.heartbeat.SetReviewTime(1.3);
                if (lab.samples == null || lab.samples.Length < 4)
                    throw new InvalidOperationException("Display lab has fewer than four samples.");
                var states = new[]
                {
                    new ConnectionDisplayState { identity = "NORM", identitySlot = 0,
                        operation = OperationKind.Write, requestedLoad = 2,
                        productiveSpeed = 1f, workProgress = .45f },
                    new ConnectionDisplayState { identity = "SLOW", identitySlot = 1,
                        operation = OperationKind.Read, requestedLoad = 2,
                        productiveSpeed = .45f, workProgress = .45f },
                    new ConnectionDisplayState { identity = "STOP", identitySlot = 2,
                        operation = OperationKind.Read, requestedLoad = 2,
                        productiveSpeed = 0f, workProgress = .45f },
                    new ConnectionDisplayState { identity = "RISK", identitySlot = 3,
                        operation = OperationKind.Write, requestedLoad = 2,
                        productiveSpeed = .8f, workProgress = .45f,
                        dangerSeverity = 1f, exceedsNormalBudget = true,
                        normalBudgetWarningMix = 1f }
                };
                var starts = new Vector2[4][];
                var ends = new Vector2[4][];
                for (int i = 0; i < lab.samples.Length; i++)
                {
                    ConnectionDisplayLabSample sample = lab.samples[i];
                    sample.gameObject.SetActive(i < 4);
                    if (i >= 4) continue;
                    var serialized = new SerializedObject(sample.view.path);
                    starts[i] = ReadVectors(serialized.FindProperty("segmentStarts"));
                    ends[i] = ReadVectors(serialized.FindProperty("segmentEnds"));
                    sample.phases = new[] { new DisplayLabPhase {
                        label = states[i].identity, duration = 100f, state = states[i],
                        advanceWork = false, nominalWorkSeconds = 24f } };
                    sample.title.SetText(states[i].identity);
                }
                foreach (int width in new[] { 12, 10, 8, 6 })
                {
                    for (int i = 0; i < 4; i++)
                        lab.samples[i].view.path.SetGeometry(starts[i], ends[i],
                            Enumerable.Repeat((float)width, starts[i].Length).ToArray());
                    for (int resolution = 0; resolution < 2; resolution++)
                    {
                        int w = resolution == 0 ? 1920 : 1280;
                        int h = resolution == 0 ? 1080 : 720;
                        target.Release();
                        target.width = w; target.height = h; target.Create();
                        lab.RenderNow();
                        Canvas.ForceUpdateCanvases();
                        Save(Path.Combine(folder, $"width-{width}-{w}x{h}.png"),
                            camera, target);
                    }
                }
                Debug.Log("ConnectionFidelityCapture PASS: eight production display-lab width plates.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static Vector2[] ReadVectors(SerializedProperty property)
        {
            var values = new Vector2[property.arraySize];
            for (int i = 0; i < values.Length; i++)
                values[i] = property.GetArrayElementAtIndex(i).vector2Value;
            return values;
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
