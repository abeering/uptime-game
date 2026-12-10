using System;
using System.Linq;
using System.Reflection;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class MaskedIdentityWitness
    {
        [MenuItem("Tools/Connections/Run MASKED Identity Witness")]
        public static void Run()
        {
            foreach (string scene in new[] { "Connections", "ConnectionsAdvanced" })
                CheckScene(scene);
            Debug.Log("MaskedIdentityWitness PASS: simultaneous masks, presentation, " +
                "PROBE, commands, and recording in both scenes.");
        }

        private static void CheckScene(string scene)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var traffic = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
            var recorder = UnityEngine.Object.FindFirstObjectByType<ConnectionsRunRecorder>();
            var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
            var presenter = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
            var identities = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
            Check(host != null && traffic != null && recorder != null && terminal != null &&
                presenter != null && identities != null, scene + " bindings");
            Check(Terminal.TryParseSpawn(new[] { "spawn", "basic-threat", "idmask" },
                out string profile, out _, out _, out _, out bool masked, out _) &&
                profile == "basic-threat" && masked &&
                !Terminal.TryParseSpawn(new[] { "spawn", "basic-threat", "idhop", "idmask" },
                    out _, out _, out _, out _, out _, out _),
                scene + " developer syntax and exclusive identity selection");
            bool oldAuto = traffic.AutoGenerationEnabled;
            bool oldHostile = traffic.HostileGenerationEnabled;
            bool oldRecording = recorder.RecordingEnabled;
            GameObject panelRoot = null;
            try
            {
                traffic.AutoGenerationEnabled = false;
                traffic.HostileGenerationEnabled = false;
                recorder.RecordingEnabled = true;
                host.SetRunMode(ConnectionRunMode.Generated);
                recorder.BeginRun();
                ConnectionSpawnPlan firstPlan = traffic.QueueProfile("basic-threat", idMasked: true);
                ConnectionSpawnPlan secondPlan = traffic.QueueProfile("basic-threat", idMasked: true);
                host.StepSimulation(.01f);
                var first = host.FindConnection(firstPlan.ConnectionId);
                var second = host.FindConnection(secondPlan.ConnectionId);
                Check(first != null && second != null && first != second &&
                    first.Identity != second.Identity && first.KnownIdentity == "??" &&
                    second.KnownIdentity == "??" && first.Identity.HopCount == 0 &&
                    second.Identity.HopCount == 0 && host.FindConnection("??") == null,
                    scene + " two independent masks from first appearance");

                Submit(terminal, "inspect " + first.ConnectionId);
                Check(terminal.GetComponentsInChildren<InspectOutput>(true).Any(),
                    scene + " canonical inspection before PROBE");
                int inspections = terminal.GetComponentsInChildren<InspectOutput>(true).Length;
                Submit(terminal, "inspect ??");
                Check(terminal.GetComponentsInChildren<InspectOutput>(true).Length == inspections,
                    scene + " ?? cannot inspect");
                Submit(terminal, "kill ??");
                Check(!first.IsComplete && !second.IsComplete,
                    scene + " ?? cannot kill or act as wildcard");

                host.StepSimulation(host.ConnectionTravelSecondsPerLink *
                    (firstPlan.Route.Length - 1) + .02f);
                presenter.Bind(host.RuntimeConnections.ToArray());
                presenter.RefreshLayouts();
                Check(Pills(identities, first.ConnectionId).Any() &&
                    Pills(identities, first.ConnectionId).All(p => p.DisplayedId == "??") &&
                    Pills(identities, second.ConnectionId).Any() &&
                    Pills(identities, second.ConnectionId).All(p => p.DisplayedId == "??"),
                    scene + " all network pills are masked");
                panelRoot = new GameObject("MASKED witness panels", typeof(RectTransform));
                ((RectTransform)panelRoot.transform).sizeDelta = new Vector2(500f, 900f);
                var load = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<LoadOutput>(
                    "Assets/Prefabs/Connections/LoadOutput.prefab"), panelRoot.transform);
                var work = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<WorkOutput>(
                    "Assets/Prefabs/Connections/WorkOutput.prefab"), panelRoot.transform);
                load.Bind(firstPlan.Target.NodeId, host);
                work.Bind(firstPlan.Target.NodeId, host);
                Check(load.GetComponentsInChildren<LoadRequestRow>(true)
                        .Count(row => row.DisplayedId == "??") >= 2 &&
                    work.GetComponentsInChildren<WorkRequestRow>(true)
                        .Count(row => row.DisplayedId == "??") >= 2,
                    scene + " LOAD and WORK rows are masked independently");

                NodeView a = firstPlan.Route[firstPlan.Route.Length - 2];
                NodeView b = firstPlan.Target;
                PhysicalLinkView edge = host.PhysicalLinks.Select(link => link.View).Single(link =>
                    link.NodeA == a && link.NodeB == b || link.NodeA == b && link.NodeB == a);
                Check(host.TryActivateProbe(edge.LinkId, "probe " + edge.LinkId, out _) &&
                    first.KnownIdentity == first.ConnectionId &&
                    second.KnownIdentity == second.ConnectionId,
                    scene + " PROBE reveals both canonical identities");
                Submit(terminal, "kill " + second.ConnectionId);
                Check(second.IsComplete && !first.IsComplete,
                    scene + " canonical kill works during PROBE independently");
                host.StepSimulation(host.ProbeActiveRemaining);
                Check(first.KnownIdentity == "??" && !first.Identity.IsRevealed,
                    scene + " expiry restores mask");
                Submit(terminal, "inspect " + first.ConnectionId);
                Check(terminal.GetComponentsInChildren<InspectOutput>(true).Length == inspections + 1,
                    scene + " canonical inspection works after expiry");
                Submit(terminal, "kill " + first.ConnectionId);
                Check(first.IsComplete, scene + " canonical kill works after expiry");
                Check(recorder.CurrentLog.events.Count(e => e.type == "identity_alias_changed" &&
                    e.advertisedIdentity == "??" &&
                    (e.connectionId == first.ConnectionId || e.connectionId == second.ConnectionId)) == 2 &&
                    recorder.CurrentLog.events.Count(e => e.type == "plan_queued" &&
                    e.definition.identityMode == "Masked") == 2,
                    scene + " recorder tracks both concrete modes and initial masks");
            }
            finally
            {
                if (panelRoot != null) UnityEngine.Object.DestroyImmediate(panelRoot);
                recorder.EndRun();
                recorder.RecordingEnabled = oldRecording;
                traffic.AutoGenerationEnabled = oldAuto;
                traffic.HostileGenerationEnabled = oldHostile;
            }
        }

        private static IdentityPillView[] Pills(IdentityPresenter presenter, string id)
        {
            RectTransform layer = (RectTransform)typeof(IdentityPresenter)
                .GetField("pillLayer", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(presenter);
            return layer.GetComponentsInChildren<IdentityPillView>(true)
                .Where(p => p.name.EndsWith(" identity " + id, StringComparison.Ordinal)).ToArray();
        }

        private static void Submit(Terminal terminal, string command) =>
            typeof(Terminal).GetMethod("HandleSubmit",
                BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(terminal, new object[] { command });

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("MaskedIdentityWitness: " + message);
        }
    }
}
