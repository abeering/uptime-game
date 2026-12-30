using System;
using System.Collections.Generic;
using System.Globalization;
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
        private static readonly (int seed, int states, int leaves, int partial)[] Catalog =
        {
            (1701, 1093, 729, 0), (42, 1093, 729, 0), (9001, 1093, 729, 0),
            (314159, 1093, 729, 0), (2026, 1092, 728, 1), (77, 1093, 729, 0)
        };
        private static void Check(bool okay, string message)
        {
            if (!okay) throw new InvalidOperationException("Topology foundation witness: " + message);
        }

        public static void Run()
        {
            Check(TopologyTreeCatalog.Seeds.SequenceEqual(Catalog.Select(c => c.seed)),
                "catalog order and seeds");
            foreach (var fixture in Catalog)
            {
                string path = "Assets/Resources/" + TopologyTreeCatalog.ResourcePath(fixture.seed) + ".json";
                Check(AssetDatabase.LoadAssetAtPath<TextAsset>(path) != null,
                    fixture.seed + " selectively loadable TextAsset");
                var tree = TopologySnapshotTree.Read(File.ReadAllText(path));
                Check(tree.Seed == fixture.seed.ToString(CultureInfo.InvariantCulture) &&
                    tree.StateCount == fixture.states, fixture.seed + " complete pinned export");
                var root = tree.Snapshot("r");
                Check(root.Nodes.Select(n => n.Id).OrderBy(x => x).SequenceEqual(
                    new[] { "API1", "AUTH1", "DB1", "EXT1" }), fixture.seed + " root identities");
                var seen = new HashSet<string>(StringComparer.Ordinal) { "r" };
                var queue = new Queue<TopologySnapshotData>(); queue.Enqueue(root);
                int leaves = 0, partial = 0, ingress = 0, duplicates = 0;
                while (queue.Count > 0)
                {
                    TopologySnapshotData parent = queue.Dequeue();
                    var offers = tree.Offers(parent.StateId);
                    Check(offers.Length <= 3 && (parent.Depth != 9 || offers.Length == 0),
                        fixture.seed + "/" + parent.StateId + " valid offer count");
                    if (parent.Depth == 9) leaves++;
                    else if (offers.Length < 3) partial++;
                    foreach (var offer in offers)
                    {
                        Check(tree.IsOffer(parent.StateId, offer.Id) && seen.Add(offer.Id),
                            fixture.seed + "/" + offer.Id + " unique ordered offer");
                        TopologySnapshotData child = tree.Snapshot(offer.Id);
                        Check(child.ParentId == parent.StateId && child.Depth == parent.Depth + 1,
                            fixture.seed + "/" + offer.Id + " parent/depth");
                        string[] added = child.Nodes.Select(n => n.Id)
                            .Except(parent.Nodes.Select(n => n.Id)).OrderBy(x => x).ToArray();
                        Check(added.SequenceEqual(offer.AddedNodes.OrderBy(x => x)) &&
                            added.Count(id => !id.StartsWith("EXT", StringComparison.Ordinal)) == 1 &&
                            parent.Nodes.All(n => child.Nodes.Any(c => c.Id == n.Id && c.Type == n.Type)),
                            fixture.seed + "/" + offer.Id + " preserved identities and one internal acquisition");
                        if (child.Nodes.Count(n => n.Type == "EXT") > 1) ingress++;
                        if (child.Nodes.GroupBy(n => n.Type).Any(g => g.Key != "EXT" && g.Count() > 1)) duplicates++;
                        queue.Enqueue(child);
                    }
                }
                Check(seen.Count == fixture.states && leaves == fixture.leaves &&
                    partial == fixture.partial && ingress > 0 && duplicates > 0,
                    fixture.seed + " all states, partial offers, ingress and duplicates");
                var representative = root;
                while (representative.Depth < 9 && tree.Offers(representative.StateId).Length > 0)
                    representative = tree.Snapshot(tree.Offers(representative.StateId)[0].Id);
                Check(representative.Depth == 9, fixture.seed + " representative path reaches nine");
                Debug.Log("Topology foundation tree " + fixture.seed + " PASS: " + fixture.states +
                    " states, " + fixture.leaves + " nine-node paths, " + partial +
                    " partial offer states; representative " + representative.StateId);
                GC.Collect();
            }
            Check(TopologyTreeCatalog.Select(1701, TopologyTreeChoice.FromRunSeed) ==
                TopologyTreeCatalog.Select(1701, TopologyTreeChoice.FromRunSeed) &&
                Enumerable.Range(1, 100).Select(s => TopologyTreeCatalog.Select(s, TopologyTreeChoice.FromRunSeed))
                    .Distinct().Count() == 6, "deterministic and varied run-seed selection");
            foreach (var fixture in Catalog)
            {
                Check(TopologyTreeCatalog.Select(1701, (TopologyTreeChoice)fixture.seed) == fixture.seed,
                    fixture.seed + " Inspector override");
                Check(TopologyTreeCatalog.Select(fixture.seed, TopologyTreeChoice.FromRunSeed) == fixture.seed,
                    fixture.seed + " matching fixed employment seed");
            }
            var settings = RunDirector.Resolve(new RunConfiguration { randomizeRunSeed = false }, 1701, 4);
            Check(Mathf.Approximately(settings.creditTarget, 800f * Mathf.Pow(1.25f, 3)) &&
                Mathf.Approximately(settings.legitimateMultiplier, Mathf.Pow(1.10f, 3)) &&
                Mathf.Approximately(settings.hostileMultiplier, Mathf.Pow(1.25f, 3)) &&
                Mathf.Approximately(settings.eventMultiplier, 1f), "authored growth settings retained");
            var original = TopologySnapshotData.Read(File.ReadAllText(
                "Assets/TopologySnapshots/1701-r.1.1.3.1.1.1.json"), "r.1.1.3.1.1.1");
            var pinned = TopologySnapshotTree.Read(File.ReadAllText(
                "Assets/Resources/TopologyTrees/uptime-1701-v1.1-tree.json")).Snapshot("r.1.1.3.1.1.1");
            Check(original.Nodes.Select(n => (n.Id, n.Type, n.Slot)).SequenceEqual(
                pinned.Nodes.Select(n => (n.Id, n.Type, n.Slot))) &&
                original.Edges.Select(e => e.Key).SequenceEqual(pinned.Edges.Select(e => e.Key)),
                "1701 standalone export remains identical");
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
            var run = harness.GetComponent<RunDirector>();
            Check(new SerializedObject(harness).FindProperty("pathExport").objectReferenceValue != null &&
                !run.TopologyProgressionEnabled && !run.RunEnabled &&
                run.TopologyTreeOverride == TopologyTreeChoice.FromRunSeed,
                "standalone scene defaults and Inspector override");
            Debug.Log("TopologyProgressionWitness PASS: all six pinned trees, state geometry, offers, identities, catalog selection, progression settings and scene defaults.");
        }
    }
}
