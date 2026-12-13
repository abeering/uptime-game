using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    // Focused Editor simulation of established route geometry, separate from Play Mode capture.
    public static class FixedBoardIdentityStabilityWitness
    {
        public static void Run()
        {
            const string output = "Docs/Review/ConnectionsFixedBoardV0/Refinement/identity-stability.txt";
            var rows = new List<string>();
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                EditorSceneManager.OpenScene(scene);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                traffic.RandomizeSeed = false;
                traffic.Seed = 1701;
                traffic.AutoGenerationEnabled = false;
                host.ResetSimulation();
                traffic.QueueProfile("product-lookup");
                host.StepSimulation(12);
                var paths = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>();
                var identity = UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>();
                if (host.RuntimeConnections.Count == 0)
                    throw new InvalidOperationException(scene + " did not create a connection");
                // Edit Mode simulation does not dispatch the Play Mode Add event.
                paths.Bind(host.RuntimeConnections.ToArray());
                paths.RefreshLayouts();
                int immediate = Visible();
                for (int frame = 0; frame < 4; frame++)
                {
                    foreach (var path in UnityEngine.Object.FindObjectsByType<LogicalPathView>(FindObjectsSortMode.None))
                        path.AdvanceVisual(.1f);
                    paths.RefreshLayouts();
                }
                int settled = Visible();
                var active = host.RuntimeConnections.Where(connection => connection.IsActive).ToArray();
                var pills = identity.NetworkArea.GetComponentsInChildren<IdentityPillView>(true)
                    .Where(pill => pill.gameObject.activeInHierarchy && pill.name.Contains(" identity "))
                    .Select(pill => pill.name).OrderBy(name => name).ToArray();
                rows.Add(scene + ": active=" + active.Length + ", immediatePills=" + immediate +
                    ", settledPills=" + settled + ", " + identity.StageDiagnostic +
                    ", labels=" + string.Join(" | ", pills));
                if (active.Length == 0 ||
                    active.Any(connection => !pills.Any(name => name.EndsWith(" identity " + connection.ConnectionId,
                        StringComparison.Ordinal))))
                    throw new InvalidOperationException(scene + " stable connection identity missing: " + rows.Last());
            }
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllLines(output, rows);
            Debug.Log("FixedBoardIdentityStabilityWitness PASS: " + rows.Count + " scenes");
        }

        private static int Visible() => UnityEngine.Object.FindFirstObjectByType<IdentityPresenter>()
            .NetworkArea.GetComponentsInChildren<IdentityPillView>(true)
            .Count(pill => pill.gameObject.activeInHierarchy && pill.name.Contains(" identity "));
    }
}
