using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Uptime.Connections.Display;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Reproduces the reviewed E7 -> E6 -> E4 route using the production presenter.
    public static class OrthogonalEdgeFollowupWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsOrthogonalEdgeV0/followup-regressions.txt";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsAdvanced.unity");
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var director = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var canvas = presenter.GetComponentInParent<Canvas>();
            var camera = new GameObject("Orthogonal follow-up layout camera", typeof(Camera)).GetComponent<Camera>();
            var target = new RenderTexture(1920, 1080, 24);
            var checks = new List<string>();
            bool previousAuto = director.AutoGenerationEnabled;
            bool previousHostiles = director.HostileGenerationEnabled;
            try
            {
                camera.orthographic = true;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                Canvas.ForceUpdateCanvases();
                director.AutoGenerationEnabled = false;
                director.HostileGenerationEnabled = false;
                host.SetRunMode(ConnectionRunMode.Generated);
                NodeView Node(string id) => host.Nodes.Single(n => n.View.NodeId == id).View;
                PhysicalLinkView Link(string id) => host.PhysicalLinks.Select(l => l.View)
                    .Single(l => l.LinkId == id);
                NodeView ext2 = Node("EXT2"), jobs = Node("JOBS"), api = Node("API");
                NodeView db = Node("DB"), web = Node("WEB");
                PhysicalLinkView e7 = Link("E7"), e6 = Link("E6");
                PhysicalLinkView e4 = Link("E4"), e2 = Link("E2");
                var plan = new ConnectionSpawnPlan(0f, "orthogonal-probe",
                    new[] { ext2, jobs, api, db }, "orthogonal-probe",
                    "Orthogonal probe witness", new[] {
                        new OperationStage(OperationKind.Write, 500f, 1f, "Write") });
                LogicalConnectionState state = host.RegisterConnection(
                    LogicalConnectionDefinition.FromPlan(plan));
                host.StepSimulation(5f);
                Check(state.IsActive &&
                    string.Join(",", state.Route.Select(n => n.Node.NodeId)) == "EXT2,JOBS,API,DB",
                    "established EXT2 -> JOBS -> API -> DB route", checks);
                presenter.Bind(host.RuntimeConnections.ToArray());
                var view = presenter.PathLayer.GetComponentsInChildren<LogicalPathView>(true)
                    .Single(v => v.name == "Logical path orthogonal-probe");
                presenter.RefreshLayouts();
                view.AdvanceVisual(.5f);
                ConnectionDisplayGraphic graphic = view.SharedDisplay.path;
                Check(graphic.SegmentCount == 4, "E7, E6, E4 flatten to four segments", checks);

                presenter.SetProbe(e4);
                presenter.RefreshLayouts();
                Check((int)Field(graphic, "probeSegment") == 3 &&
                    Field(graphic, "probeClips") == null,
                    "E4 scans rendered segment 3 after bent E6", checks);
                view.AdvanceVisual(.1f);
                Check((int)Field(graphic, "probeSegment") == 3,
                    "E4 probe index survives visual update", checks);

                presenter.SetProbe(e6);
                presenter.RefreshLayouts();
                var clips = (ProbeClip[])Field(graphic, "probeClips");
                Check(clips != null && clips.Length == 2 &&
                    clips[0].segment == 1 && clips[1].segment == 2,
                    "E6 scans its two rendered segments", checks);
                presenter.SetProbe(null);
                presenter.RefreshLayouts();
                Check((int)Field(graphic, "probeSegment") == -1 &&
                    Field(graphic, "probeClips") == null,
                    "clearing probe removes straight and bent scan clips", checks);

                var solver = new RouteLaneOrder();
                solver.Update(new[] {
                    new RouteLaneOrder.Route("to-db", new[] { jobs, api, db },
                        new[] { e6, e4 }),
                    new RouteLaneOrder.Route("to-web", new[] { jobs, api, web },
                        new[] { e6, e2 })
                }, presenter.NetworkArea);
                Check(solver.Orders[e6].IndexOf("to-web") < solver.Orders[e6].IndexOf("to-db"),
                    "API endpoint sorts WEB left of DB in E6 canonical lanes", checks);
                solver.Update(new[] {
                    new RouteLaneOrder.Route("to-db", new[] { ext2, jobs, api },
                        new[] { e7, e6 }),
                    new RouteLaneOrder.Route("to-web", new[] { ext2, jobs, api },
                        new[] { e7, e6 })
                }, presenter.NetworkArea);
                Vector2 e7Direction = e7.NodeA == jobs ? e7.Geometry(presenter.NetworkArea).EntryDirection :
                    e7.Geometry(presenter.NetworkArea).ExitDirection;
                Vector2 e6Direction = e6.NodeA == jobs ? e6.Geometry(presenter.NetworkArea).EntryDirection :
                    e6.Geometry(presenter.NetworkArea).ExitDirection;
                float alignment = Vector2.Dot(e7Direction, e6Direction);
                int e7Sign = Math.Sign(solver.Orders[e7].IndexOf("to-db") -
                    solver.Orders[e7].IndexOf("to-web"));
                int e6Sign = Math.Sign(solver.Orders[e6].IndexOf("to-db") -
                    solver.Orders[e6].IndexOf("to-web"));
                Check(Mathf.Abs(alignment) > .9f &&
                    e7Sign * e6Sign * Mathf.Sign(alignment) > 0f,
                    "JOBS endpoint aligns E7/E6 canonical lane order", checks);
                Directory.CreateDirectory(Path.GetDirectoryName(Evidence));
                File.WriteAllLines(Evidence, checks);
                Debug.Log("OrthogonalEdgeFollowupWitness: " + checks.Count + " checks passed.");
            }
            finally
            {
                director.AutoGenerationEnabled = previousAuto;
                director.HostileGenerationEnabled = previousHostiles;
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(target);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static object Field(object target, string name) => target.GetType()
            .GetField(name, PrivateInstance).GetValue(target);

        private static void Check(bool condition, string label, List<string> checks)
        {
            checks.Add((condition ? "PASS " : "FAIL ") + label);
            if (!condition) throw new InvalidOperationException(label);
        }
    }
}
