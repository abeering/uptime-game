using System;
using System.Collections.Generic;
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
    public static class NodePresentationWitness
    {
        public static void Regressions()
        {
            const string folder = "Docs/Review/ConnectionsNodePresentationV1";
            Directory.CreateDirectory(folder);
            var results = new List<string>();
            foreach (var item in new (string name, Action run)[]
            {
                ("CanonicalScene", CanonicalSceneWitness.Run),
                ("Integrity", IntegrityWitness.Run),
                ("NodeStatus", NodeStatusWitness.Run),
                ("InspectV2", InspectV2Witness.Run),
                ("Resource", ResourceWitness.Run)
            })
            {
                try { item.run(); results.Add("PASS " + item.name); }
                catch (Exception error)
                {
                    results.Add("FAIL " + item.name + ": " + error.Message);
                    Debug.LogException(error);
                }
            }
            File.WriteAllLines(folder + "/regressions.txt", results);
            Debug.Log("NodePresentation regressions recorded: " + results.Count);
        }

        public static void Run()
        {
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                EditorSceneManager.OpenScene(scene);
                var nodes = UnityEngine.Object.FindObjectsByType<NodeView>(FindObjectsSortMode.None);
                int expected = scene == CanonicalSceneAuthoring.Scenes[0] ? 5 : 9;
                Check(nodes.Length == expected, scene + " node count");
                var presenter = UnityEngine.Object.FindFirstObjectByType<NodeStatusPresenter>();
                Check(presenter != null, scene + " status presenter");
                foreach (NodeView node in nodes)
                {
                    bool external = node.NodeId.StartsWith("EXT", StringComparison.Ordinal);
                    Vector2 expectedSize = external ? new Vector2(40, 192) :
                        new Vector2(192, 192);
                    Check((((RectTransform)node.transform).rect.size - expectedSize).sqrMagnitude < .01f,
                        scene + "/" + node.NodeId + " fixed footprint");
                    NodeInstrumentView instrument = node.GetComponentInChildren<NodeInstrumentView>(true);
                    Check(instrument != null && instrument.External == external &&
                        PrefabUtility.IsPartOfPrefabInstance(instrument),
                        scene + "/" + node.NodeId + " authored instrument");
                    Check(!node.GetComponent<Image>().enabled &&
                        !node.transform.Find("NodeHeading").gameObject.activeSelf,
                        scene + "/" + node.NodeId + " old card hidden");
                    if (external)
                    {
                        Check(!string.IsNullOrWhiteSpace(instrument.Role) &&
                            instrument.GetComponentsInChildren<TMP_Text>(true)
                                .Any(t => t.name == "External ID" &&
                                    Mathf.Abs(t.rectTransform.localEulerAngles.z - 90f) < .1f),
                            scene + "/" + node.NodeId + " rotated identity and descriptor");
                    }
                    else Check(!string.IsNullOrWhiteSpace(instrument.Role) &&
                        instrument.GetComponentsInChildren<Image>(true)
                            .Count(i => i.name.StartsWith("Segment fill ", StringComparison.Ordinal)) == 10,
                        scene + "/" + node.NodeId + " role and ten segments");
                    if (!external)
                    {
                        var critical = (TMP_Text)new SerializedObject(instrument)
                            .FindProperty("criticalLabel").objectReferenceValue;
                        Check(critical.gameObject.activeSelf ==
                            (node.NodeId == "DB" || node.NodeId == "AUTH"),
                            scene + "/" + node.NodeId + " initial critical designation");
                    }
                }

                NodeView api = nodes.Single(n => n.NodeId == "API");
                NodeInstrumentView apiInstrument = api.GetComponentInChildren<NodeInstrumentView>(true);
                var testResources = new NodeResources(api, 10, 4.3f);
                var status = new NodeStatusState();
                apiInstrument.Render(testResources, null, status, 0f);
                Image partial = apiInstrument.GetComponentsInChildren<Image>(true)
                    .Single(i => i.name == "Segment fill 4");
                Check(Mathf.Abs(apiInstrument.LoadFraction - .43f) < .001f &&
                    Mathf.Abs(partial.rectTransform.anchorMax.y - .3f) < .001f,
                    scene + " fractional LOAD instrumentation");
                status.Overloaded = true;
                status.OverloadRemainingSeconds = 6.2f;
                status.ScanResult(NodeScanResult.Infected, 0f, 1f);
                status.SetScanJammed(new NodeCondition(testResources,
                    new ConditionPayload(ConditionKind.ScanJammed, 12f), 0f, "c1", 0), 0f);
                status.SetPortScanned(new NodeCondition(testResources,
                    new ConditionPayload(ConditionKind.PortScanned, 4f), 0f, "c1", 0), 0f);
                status.SetOverclock(testResources, testResources, 8f);
                apiInstrument.Render(testResources, null, status, 0f);
                var ordered = NodeKnownStatus.Collect(status, 0f);
                Check(ordered.Count == 5 && ordered[0].Display == "OVERLOADED  7s" &&
                    ordered[1].Label == "INFECTED" && ordered[2].Label == "SCAN JAMMED" &&
                    apiInstrument.StatusCount == 5,
                    scene + " stable known-status priority and overflow count");
                Vector2 position = ((RectTransform)api.transform).anchoredPosition;
                apiInstrument.OnPointerEnter(null);
                Check(apiInstrument.OverflowVisible &&
                    ((RectTransform)api.transform).anchoredPosition == position,
                    scene + " hover expansion without topology reflow");
                apiInstrument.OnPointerExit(null);
                Check(!apiInstrument.OverflowVisible, scene + " overflow dismissal");
                if (scene == CanonicalSceneAuthoring.Scenes[1])
                {
                    NodeInstrumentView lower = nodes.Single(n => n.NodeId == "RPT")
                        .GetComponentInChildren<NodeInstrumentView>(true);
                    var constrained = new GameObject("Hover viewport witness",
                        typeof(RectTransform)).GetComponent<RectTransform>();
                    constrained.SetParent(presenter.NetworkArea, false);
                    constrained.anchorMin = constrained.anchorMax =
                        constrained.pivot = new Vector2(.5f, .5f);
                    constrained.anchoredPosition = Vector2.zero;
                    constrained.sizeDelta = new Vector2(1066f, 940f);
                    lower.SetViewport(constrained);
                    lower.Render(new NodeResources(nodes.Single(n => n.NodeId == "RPT"), 10),
                        null, status, 0f);
                    lower.OnPointerEnter(null);
                    var panel = (RectTransform)new SerializedObject(lower)
                        .FindProperty("overflowPanel").objectReferenceValue;
                    Check(panel.pivot.y == 0f,
                        "bottom-row hover chooses upward expansion with limited space");
                    lower.OnPointerExit(null);
                    UnityEngine.Object.DestroyImmediate(constrained.gameObject);
                }
            }
            Check(Terminal.TryParseInspect(new[] { "inspect", "db" },
                out _, out string[] ids, out _) && ids.Length == 1 && ids[0] == "db",
                "node inspect parser");
            CheckInspection();
            Debug.Log("NodePresentationWitness PASS: both canonical scenes, fixed dimensions, " +
                "authoring, fractional LOAD, ordered known statuses, hover and node inspection.");
        }

        private static void CheckInspection()
        {
            EditorSceneManager.OpenScene(CanonicalSceneAuthoring.Scenes[0]);
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            host.ResetSimulation();
            NodeResources db = host.FindNodeResources("DB");
            Check(host.DamageIntegrity(db, "witness", "covert", overt: false) &&
                host.Integrity.For(db).Value == 1 && !host.Integrity.For(db).Revealed,
                "covert integrity fixture");
            Check(host.TryApplyConsequenceInfection("DB", InfectionKind.Backdoor,
                0f, "witness", out _, suppressIntegrityDamage: true),
                "covert infection fixture");
            var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
            var inspect = typeof(Terminal).GetMethod("Inspect",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var history = (RectTransform)new SerializedObject(terminal)
                .FindProperty("historyContent").objectReferenceValue;
            inspect.Invoke(terminal, new object[] { new[] { "inspect", "db" }, "inspect db", 0 });
            string output = string.Join("\n", history.GetComponentsInChildren<TMP_Text>(true)
                .Select(t => t.text));
            Check(output.Contains("NODE  DB") && output.Contains("LOAD") &&
                output.Contains("KNOWN INTEGRITY  2/2") &&
                !output.Contains("KNOWN INTEGRITY  1/2") && !output.Contains("INFECTED"),
                "internal inspect hides covert damage and infection knowledge");
            var presenter = UnityEngine.Object.FindFirstObjectByType<NodeStatusPresenter>();
            presenter.StateFor(db.View).ScanResult(NodeScanResult.Infected, 0f, 1f);
            inspect.Invoke(terminal, new object[] { new[] { "inspect", "db" }, "inspect db", 0 });
            output = string.Join("\n", history.GetComponentsInChildren<TMP_Text>(true)
                .Select(t => t.text));
            Check(output.Contains("INFECTED"), "inspect shows infection after acquired scan knowledge");
            inspect.Invoke(terminal, new object[] { new[] { "inspect", "ext1" },
                "inspect ext1", 0 });
            output = string.Join("\n", history.GetComponentsInChildren<TMP_Text>(true)
                .Select(t => t.text));
            Check(output.Contains("NODE  EXT1") && output.Contains("CUSTOMER") &&
                output.Contains("BORDER INGRESS"), "external inspect argument and output");
        }

        private static void Check(bool condition, string detail)
        {
            if (!condition) throw new InvalidOperationException("NodePresentationWitness FAIL: " + detail);
        }
    }
}
