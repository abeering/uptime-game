using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class PerformanceInvestigation
    {
        private const string Root = "Assets/PerformanceInvestigation";
        // Only generated in the disposable copy. Authored scenes remain byte-for-byte unchanged.
        public static void Prepare()
        {
            if (!Application.dataPath.StartsWith("/private/tmp/", StringComparison.Ordinal) &&
                !Application.dataPath.StartsWith("/tmp/", StringComparison.Ordinal))
                throw new InvalidOperationException("Use a disposable project under /tmp (see the review guide).");
            Directory.CreateDirectory(Root);
            for (int i = 0; i < 4; i++)
            {
                int size = i == 0 ? 3 : i == 1 ? 5 : 9;
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
                var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                var data = new SerializedObject(harness);
                data.FindProperty("pathExport").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/TopologySnapshots/" + (size == 9 ? "1701-r.1.1.1.2.3.1" : "1701-r.3.2.3") + ".json");
                data.FindProperty("stateId").stringValue = size == 3 ? "r" : size == 5 ? "r.3.2" : "r.1.1.1.2.3.1";
                data.FindProperty("trafficSeed").intValue = 1701;
                data.ApplyModifiedPropertiesWithoutUndo();
                var traffic = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
                traffic.RandomizeSeed = false; traffic.Seed = 1701; traffic.AutoGenerationEnabled = false;
                var company = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CompanyOperationsDirector>());
                company.FindProperty("mode").enumValueIndex = (int)CompanyOperationsMode.Disabled;
                company.ApplyModifiedPropertiesWithoutUndo();
                var run = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RunDirector>());
                run.FindProperty("runEnabled").boolValue = i == 3;
                run.FindProperty("topologyProgressionEnabled").boolValue = i == 3;
                run.FindProperty("configuration.randomizeRunSeed").boolValue = false;
                run.FindProperty("configuration.fixedRunSeed").intValue = 1701;
                run.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene, Root + "/Performance" + (i == 3 ? "Run" : size.ToString()) + ".unity");
            }
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(Root + "/Performance3.unity", true),
                new EditorBuildSettingsScene(Root + "/Performance5.unity", true),
                new EditorBuildSettingsScene(Root + "/Performance9.unity", true),
                new EditorBuildSettingsScene(Root + "/PerformanceRun.unity", true)
            };
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            Debug.Log("Performance investigation scenes prepared in disposable copy.");
        }
        public static void RunEditor()
        {
            Prepare();
            EditorSceneManager.OpenScene(Root + "/Performance3.unity");
            // A visible, focused Game view ensures this is a rendered interactive Editor loop.
            var view = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            view.position = new Rect(20, 40, 1920, 1120); view.Focus();
            try
            {
                // Fix the render surface independently of the desktop's window decorations/DPI.
                var assembly = typeof(EditorWindow).Assembly;
                Type sizes = assembly.GetType("UnityEditor.GameViewSizes");
                var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance").GetValue(null);
                Type groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType");
                var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { Enum.Parse(groupType, "Standalone") });
                int index = (int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group, null) +
                    (int)group.GetType().GetMethod("GetCustomCount").Invoke(group, null);
                var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                    new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), (object)1920, 1080, "Performance 1920x1080" });
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                view.GetType().GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(view, index);
            }
            catch (Exception error) { Debug.LogWarning("Game view size fallback; actual surface recorded in environment JSON: " + error.Message); }
            EditorApplication.isPlaying = true;
        }
        public static void Build()
        {
            Prepare();
            string output = PerformanceInvestigationRunner.Arg("-performanceBuild", "/tmp/uptime-performance-v0/Performance.app");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = output, target = BuildTarget.StandaloneOSX, options = BuildOptions.Development
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new Exception("Performance development build failed: " + result.summary.result);
            Debug.Log("Performance development build: " + output);
        }
        public static void Validate()
        {
            PerformanceProbe.Enabled = true;
            var results = new System.Collections.Generic.List<string>();
            bool failed = false;
            try
            {
                foreach (Action witness in new Action[] { ResourceWitness.Run, GeometryWitness.Run, PayloadWitness.Run, RecorderWitness.Run })
                {
                    try { witness(); results.Add("PASS " + witness.Method.DeclaringType.Name); }
                    catch (Exception error) { failed = true; results.Add("FAIL " + witness.Method.DeclaringType.Name + "\n" + error); }
                }
                File.WriteAllLines(PerformanceInvestigationRunner.Arg("-performanceValidation", "/tmp/uptime-performance-v0/regressions.txt"), results);
            }
            finally { PerformanceProbe.Enabled = false; }
            if (failed) throw new Exception("Regression witness failures: see regressions.txt");
            Debug.Log("Performance instrumentation regression witnesses PASS.");
        }
        public static void ValidateAndBuild()
        {
            try { Validate(); } catch (Exception error) { Debug.LogWarning(error.Message); }
            Build();
        }
    }
}
