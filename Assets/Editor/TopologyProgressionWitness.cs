using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class TopologyProgressionWitness
    {
        private static void Check(bool okay, string message)
        {
            if (!okay) throw new InvalidOperationException("Topology progression witness: " + message);
        }

        public static void Run()
        {
            string json = File.ReadAllText("Assets/TopologySnapshots/uptime-1701-v1.1-tree.json");
            TopologySnapshotTree tree = TopologySnapshotTree.Read(json);
            Check(tree.Seed == "1701" && tree.StateCount == 1093, "complete pinned tree");
            var root = tree.Snapshot("r");
            Check(root.Nodes.Select(n => n.Id).OrderBy(x => x).SequenceEqual(
                new[] { "API1", "AUTH1", "DB1", "EXT1" }), "root identities");
            var seen = new HashSet<string>(StringComparer.Ordinal) { "r" };
            var queue = new Queue<TopologySnapshotData>(); queue.Enqueue(root);
            int terminal = 0, ingress = 0, duplicateServices = 0;
            while (queue.Count > 0)
            {
                TopologySnapshotData parent = queue.Dequeue();
                TopologySnapshotTree.Offer[] offers = tree.Offers(parent.StateId);
                Check(offers.Length == (parent.Depth == 9 ? 0 : 3), parent.StateId + " offers");
                if (parent.Depth == 9) { terminal++; continue; }
                foreach (var offer in offers)
                {
                    Check(tree.IsOffer(parent.StateId, offer.Id) && seen.Add(offer.Id),
                        offer.Id + " unique deterministic offer");
                    TopologySnapshotData child = tree.Snapshot(offer.Id);
                    Check(child.ParentId == parent.StateId && child.Depth == parent.Depth + 1,
                        offer.Id + " parent/depth");
                    string[] added = child.Nodes.Select(n => n.Id)
                        .Except(parent.Nodes.Select(n => n.Id)).OrderBy(x => x).ToArray();
                    Check(added.SequenceEqual(offer.AddedNodes.OrderBy(x => x)) &&
                        added.Count(id => !id.StartsWith("EXT", StringComparison.Ordinal)) == 1 &&
                        parent.Nodes.All(n => child.Nodes.Any(c => c.Id == n.Id && c.Type == n.Type)),
                        offer.Id + " preserved identities and one acquisition");
                    if (child.Nodes.Count(n => n.Type == "EXT") > 1) ingress++;
                    if (child.Nodes.GroupBy(n => n.Type).Any(g => g.Key != "EXT" && g.Count() > 1)) duplicateServices++;
                    queue.Enqueue(child);
                }
            }
            Check(seen.Count == 1093 && terminal == 729 && ingress > 0 && duplicateServices > 0,
                "all states, terminal branches, extra ingress and duplicate services");
            Check(tree.Offers("r").Select(o => o.Id).SequenceEqual(new[] { "r.1", "r.2", "r.3" }) &&
                tree.Offers("r.3.2").Select(o => o.Id).SequenceEqual(
                    new[] { "r.3.2.1", "r.3.2.2", "r.3.2.3" }) &&
                tree.Offers("r.3.2")[2].AddedNodes.SequenceEqual(new[] { "FILES1", "EXT2" }),
                "lab offer identities and ingress");
            foreach (string path in new[] { "r.1.1.1.2.3.1", "r.1.1.2.1.1.2", "r.1.1.3.1.1.1" })
            {
                var standalone = TopologySnapshotData.Read(File.ReadAllText(
                    "Assets/TopologySnapshots/1701-" + path + ".json"), path);
                var fromTree = tree.Snapshot(path);
                Check(fromTree.Nodes.Select(n => (n.Id, n.Type, n.Slot)).SequenceEqual(
                    standalone.Nodes.Select(n => (n.Id, n.Type, n.Slot))) &&
                    fromTree.Edges.Select(e => e.Key + ":" + string.Join("|", e.Path.Select(p => p.ToString()))).SequenceEqual(
                        standalone.Edges.Select(e => e.Key + ":" + string.Join("|", e.Path.Select(p => p.ToString())))),
                    path + " matches standalone lab path");
            }
            var config = new RunConfiguration { randomizeRunSeed = false };
            var shift1 = RunDirector.Resolve(config, 1701, 1);
            var shift4 = RunDirector.Resolve(config, 1701, 4);
            Check(Mathf.Approximately(shift1.creditTarget, 800f) &&
                Mathf.Approximately(shift4.creditTarget, 800f * Mathf.Pow(1.25f, 3)) &&
                Mathf.Approximately(shift4.legitimateMultiplier, Mathf.Pow(1.10f, 3)) &&
                Mathf.Approximately(shift4.hostileMultiplier, Mathf.Pow(1.25f, 3)) &&
                Mathf.Approximately(shift4.eventMultiplier, 1f), "authored progression settings");
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
            var run = harness.GetComponent<RunDirector>();
            Check(new SerializedObject(harness).FindProperty("treeExport").objectReferenceValue != null &&
                !run.TopologyProgressionEnabled && !run.RunEnabled,
                "opt-in scene and pinned TextAsset reference");
            Debug.Log("TopologyProgressionWitness PASS: 1093 exact states, 729 nine-node paths, offers, identities, ingress, duplicates, standalone paths, shift settings and scene opt-in.");
        }
    }
}
