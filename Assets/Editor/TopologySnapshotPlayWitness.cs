using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class TopologySnapshotPlayWitness
    {
        private const string Active = "Uptime.SnapshotPlay.Active";
        private const string Index = "Uptime.SnapshotPlay.Index";
        private const string Phase = "Uptime.SnapshotPlay.Phase";
        private const string Normal = "Uptime.SnapshotPlay.Normal";
        private const string PerformanceMode = "Uptime.SnapshotPlay.Performance";
        private const string BindingOnly = "Uptime.SnapshotPlay.BindingOnly";
        private const string Output = "Docs/Review/ConnectionsTopologySnapshotV0/play-batch.txt";
        private const string Bindings = "Docs/Review/ConnectionsTopologySnapshotV0/binding-checks.txt";
        private const string Performance = "Docs/Review/ConnectionsTopologySnapshotV0/performance.csv";
        private static readonly (string file, string id, int ext2Weight, bool full)[] Cases =
        {
            ("1701-r.3.2.3", "r", 1, true),
            ("1701-r.3.2.3", "r.3.2", 1, true),
            ("1701-r.3.2.1", "r.3.2.1", 1, false),
            ("1701-r.3.2.2", "r.3.2.2", 1, false),
            ("1701-r.3.2.3", "r.3.2.3", 1, false),
            ("1701-r.2.1.2.1", "r.2.1.2.1", 1, false),
            ("1701-r.1.1.1.2.3.1", "r.1.1.1.2.3.1", 1, true),
            ("1701-r.1.1.2.1.1.2", "r.1.1.2.1.1.2", 1, false),
            ("1701-r.1.1.3.1.1.1", "r.1.1.3.1.1.1", 1, false),
            ("1701-r.3.2.3", "r.3.2.3", 0, false),
            ("1701-r.3.2.3", "r.3.2.3", 1, false),
            ("1701-r.3.2.3", "r.3.2.3", 1, false),
            ("1701-r.3.2.3", "r.3.2.3", 1, false),
        };
        private static double deadline;
        private static double performanceStarted;
        private static int nextProgressSecond;
        private static bool probeStarted;
        private static readonly HashSet<string> classified = new HashSet<string>();
        private static readonly HashSet<string> classifiedLegitimate = new HashSet<string>();
        private static readonly HashSet<string> classifiedHostile = new HashSet<string>();
        private static readonly HashSet<string> revealedDisguised = new HashSet<string>();
        static TopologySnapshotPlayWitness() => EditorApplication.update += Tick;
        public static void Run()
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Snapshot Play witness requires one batch Editor.");
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            File.WriteAllText(Output, "Unity 6000.3.11f1 batch Play Mode; real scene and traffic; no human commands.\n");
            SessionState.SetBool(Normal, false); SessionState.SetBool(PerformanceMode, false);
            SessionState.SetBool(BindingOnly, false);
            SessionState.SetBool(Active, true); SessionState.SetInt(Index, 0); SessionState.SetInt(Phase, 0);
        }
        public static void RunFromNine()
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Snapshot Play witness requires one batch Editor.");
            SessionState.SetBool(Active, true); SessionState.SetInt(Index, 6); SessionState.SetInt(Phase, 0);
            SessionState.SetBool(Normal, false); SessionState.SetBool(PerformanceMode, false);
            SessionState.SetBool(BindingOnly, false);
            nextProgressSecond = 50;
        }
        public static void RunNineNormal() => StartPerformance(true);
        public static void RunNineAccelerated() => StartPerformance(false);
        public static void RunBindingsOnly()
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Snapshot binding checks require one batch Editor.");
            Directory.CreateDirectory(Path.GetDirectoryName(Bindings));
            File.WriteAllText(Bindings, "Nine snapshot bindings: visible IDs and authored straight-edge attachment budgets.\n");
            SessionState.SetBool(Normal, false); SessionState.SetBool(PerformanceMode, false);
            SessionState.SetBool(BindingOnly, true); SessionState.SetBool(Active, true);
            SessionState.SetInt(Index, 0); SessionState.SetInt(Phase, 0);
        }
        private static void StartPerformance(bool normal)
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Snapshot performance witness requires one batch Editor.");
            Directory.CreateDirectory(Path.GetDirectoryName(Performance));
            if (!File.Exists(Performance))
                File.WriteAllText(Performance, "mode,sim_seconds,real_seconds,credited,active,completed_events,path_views,departing_views,pills,summary_panels,managed_bytes,unity_allocated_bytes,ending\n");
            SessionState.SetBool(Normal, normal);
            SessionState.SetBool(PerformanceMode, true);
            SessionState.SetBool(BindingOnly, false);
            SessionState.SetBool(Active, true); SessionState.SetInt(Index, 6); SessionState.SetInt(Phase, 0);
            performanceStarted = EditorApplication.timeSinceStartup;
        }
        public static void RunIngress()
        {
            if (!Application.isBatchMode || SessionState.GetBool(Active, false))
                throw new InvalidOperationException("Snapshot Play witness requires one batch Editor.");
            SessionState.SetBool(Active, true); SessionState.SetInt(Index, 9); SessionState.SetInt(Phase, 0);
            SessionState.SetBool(Normal, false); SessionState.SetBool(PerformanceMode, false);
            SessionState.SetBool(BindingOnly, false);
        }
        private static void Tick()
        {
            if (!SessionState.GetBool(Active, false)) return;
            try
            {
                int index = SessionState.GetInt(Index, 0), phase = SessionState.GetInt(Phase, 0);
                if (index >= Cases.Length || SessionState.GetBool(PerformanceMode, false) && index > 6 ||
                    SessionState.GetBool(BindingOnly, false) && index > 8)
                { SessionState.SetBool(Active, false); Debug.Log("TopologySnapshotPlayWitness PASS"); EditorApplication.Exit(0); return; }
                var test = Cases[index];
                if (phase == 0 && !EditorApplication.isPlaying)
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
                    var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                    Require(harness != null, "scene harness");
                    var serialized = new SerializedObject(harness);
                    serialized.FindProperty("pathExport").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(
                        "Assets/TopologySnapshots/" + test.file + ".json");
                    serialized.FindProperty("stateId").stringValue = test.id;
                    serialized.FindProperty("trafficSeed").intValue = 1701;
                    var weights = serialized.FindProperty("ingressWeights");
                    weights.GetArrayElementAtIndex(0).FindPropertyRelative("weight").floatValue = 1;
                    weights.GetArrayElementAtIndex(1).FindPropertyRelative("weight").floatValue = test.ext2Weight;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    SessionState.SetInt(Phase, 1);
                    nextProgressSecond = 50;
                    probeStarted = false; classified.Clear(); classifiedLegitimate.Clear();
                    classifiedHostile.Clear(); revealedDisguised.Clear();
                    deadline = EditorApplication.timeSinceStartup + 60;
                    EditorApplication.isPlaying = true;
                }
                else if (phase == 1 && EditorApplication.isPlaying)
                {
                    var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                    var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                    if (harness == null || host == null || harness.Snapshot == null || host.RuntimeConnections == null)
                    {
                        if (EditorApplication.timeSinceStartup > deadline)
                            throw new InvalidOperationException(test.id + " did not initialize in Play Mode");
                        return;
                    }
                    CheckBinding(harness, host);
                    if (SessionState.GetBool(BindingOnly, false))
                    {
                        File.AppendAllText(Bindings, test.id + " visible IDs and binding PASS\n");
                        SessionState.SetInt(Phase, 3);
                        EditorApplication.isPlaying = false;
                        return;
                    }
                    if (index == 12)
                    {
                        CheckCacheRoute(host);
                        SessionState.SetInt(Phase, 3);
                        EditorApplication.isPlaying = false;
                        return;
                    }
                    if (!SessionState.GetBool(Normal, false)) host.enabled = false;
                    SessionState.SetInt(Phase, 2);
                }
                else if (phase == 2 && EditorApplication.isPlaying)
                {
                    var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                    // The full one-entrance board has been observed separately through
                    // t=345; bound the matrix run before sustained renderer crowding.
                    bool performance = index == 6 && SessionState.GetBool(PerformanceMode, false);
                    float limit = performance ? 1800f : index >= 6 && index <= 8 ? 80f : test.full ? 1800f : 320f;
                    if (index >= 9 && !probeStarted && host.SimulationTimeSeconds >= 100f)
                    {
                        string edge = index == 11 ? "E6" : "E5";
                        Require(host.TryActivateProbe(edge, "probe " + edge, out string receipt),
                            "probe activation " + edge + " " + receipt);
                        probeStarted = true;
                    }
                    bool sampling = index >= 9 && index <= 11 && probeStarted && host.SimulationTimeSeconds < 110f;
                    for (int step = 0; step < (sampling ? 50 : 10) && !SessionState.GetBool(Normal, false) &&
                        host.SimulationTimeSeconds < limit && !host.RunEnded; step++)
                    {
                        host.StepSimulation(sampling ? .02f : 1f);
                        if (sampling && host.SimulationTimeSeconds <= 110.001f)
                        {
                            var selected = host.PhysicalLinks.First(l => l.View.LinkId == (index == 11 ? "E6" : "E5"));
                            foreach (var state in host.RuntimeConnections)
                            {
                                if (!state.IsLive) continue;
                                for (int linkIndex = 0; linkIndex < state.CurrentRouteLinks.Count; linkIndex++)
                                {
                                    if (state.CurrentRouteLinks[linkIndex] != selected ||
                                        !(state.IsActive || linkIndex < state.ReachedRouteNodeIndex ||
                                          linkIndex == state.ReachedRouteNodeIndex && state.LinkTravelElapsedSeconds > 0f))
                                        continue;
                                    classified.Add(state.ConnectionId);
                                    (state.IsHostile ? classifiedHostile : classifiedLegitimate).Add(state.ConnectionId);
                                    if (state.Identity.IsRevealed) revealedDisguised.Add(state.ConnectionId);
                                    break;
                                }
                            }
                        }
                    }
                    if (host.SimulationTimeSeconds >= nextProgressSecond)
                    {
                        Debug.Log("SNAPSHOT PROGRESS " + test.id + " t=" + host.SimulationTimeSeconds.ToString("0.0"));
                        if (performance) RecordPerformance(host);
                        nextProgressSecond = (int)(host.SimulationTimeSeconds / 50f + 1) * 50;
                    }
                    if (host.SimulationTimeSeconds < limit && !host.RunEnded &&
                        (!performance || EditorApplication.timeSinceStartup - performanceStarted < 600)) return;
                    if (performance) RecordPerformance(host);
                    Record(test, host, index);
                    SessionState.SetInt(Phase, 3);
                    EditorApplication.isPlaying = false;
                }
                else if (phase == 3 && !EditorApplication.isPlaying)
                { SessionState.SetInt(Index, index + 1); SessionState.SetInt(Phase, 0); }
            }
            catch (Exception ex)
            {
                SessionState.SetBool(Active, false); Debug.LogException(ex); EditorApplication.Exit(1);
            }
        }
        private static void CheckBinding(TopologySnapshotHarness harness, SimulationHost host)
        {
            var data = harness.Snapshot;
            Require(host.Nodes.Length == data.Nodes.Count && host.PhysicalLinks.Length == data.Edges.Count,
                data.StateId + " exact roster/edge count");
            var nodeMap = host.Nodes.ToDictionary(n => n.View.NodeId, n => n.View);
            var linkMap = host.PhysicalLinks.ToDictionary(l => l.View.LinkId, l => l.View);
            var area = UnityEngine.Object.FindFirstObjectByType<LogicalPathPresenter>().NetworkArea;
            foreach (var node in data.Nodes)
            {
                Require(nodeMap.ContainsKey(node.Id), data.StateId + " node " + node.Id);
                var card = (RectTransform)nodeMap[node.Id].transform;
                Require(Vector2.Distance(card.rect.size, node.Size) < .1f, node.Id + " fixed footprint");
                Require(Vector2.Distance(area.InverseTransformPoint(card.position),
                    TopologySnapshotData.ToLocal(node.Center)) < .1f, node.Id + " slot position");
                var instrument = nodeMap[node.Id].GetComponentInChildren<NodeInstrumentView>(true);
                Require(instrument != null && instrument.DisplayedId == node.Id &&
                    instrument.External == (node.Type == "EXT") &&
                    (instrument.DisplayedRole ?? "") == instrument.Role,
                    node.Id + " visible instrument ID, subtitle and EXT role");
            }
            if (nodeMap.ContainsKey("DB2"))
                Require(nodeMap["DB1"].GetComponentInChildren<NodeInstrumentView>(true).DisplayedId !=
                    nodeMap["DB2"].GetComponentInChildren<NodeInstrumentView>(true).DisplayedId,
                    data.StateId + " duplicate DB labels distinguish instances");
            foreach (var edge in data.Edges)
            {
                Require(linkMap.TryGetValue(edge.CommandId, out PhysicalLinkView link), edge.Key + " command ID");
                Require(link.NodeA == nodeMap[edge.A] && link.NodeB == nodeMap[edge.B], edge.Key + " endpoints");
                var actual = link.Geometry(area).Lane(0, 0, 0, false);
                Require(actual.Length == edge.Path.Length, edge.Key + " waypoint count");
                for (int i = 0; i < actual.Length; i++)
                    Require(Vector2.Distance(actual[i], TopologySnapshotData.ToLocal(edge.Path[i])) < .2f,
                        edge.Key + " authored point " + i + " expected " +
                        TopologySnapshotData.ToLocal(edge.Path[i]) + " got " + actual[i]);
                var reverse = link.Geometry(area).LaneFrom(link.NodeB, 0, 0, 0, false);
                for (int i = 0; i < actual.Length; i++)
                    Require(Vector2.Distance(actual[i], reverse[reverse.Length - 1 - i]) < .1f,
                        edge.Key + " reverse path " + i);
                if (edge.Path.Length == 2 &&
                    (Mathf.Abs(link.AttachmentAtA) > .01f || Mathf.Abs(link.AttachmentAtB) > .01f))
                {
                    var one = new Dictionary<PhysicalLinkView, int> { { link, 1 } };
                    NodePortPacking.Port port = NodePortPacking.Plan(one, area)[link];
                    Require(port.Budget >= 11.99f, edge.Key + " single-line attachment budget " + port.Budget);
                    Vector2[] occupied = link.Geometry(area).Lane(port.AtA, port.AtB, 0f, false);
                    Require(Vector2.Distance(occupied[0], actual[0]) < .2f &&
                        Vector2.Distance(occupied[occupied.Length - 1], actual[actual.Length - 1]) < .2f,
                        edge.Key + " straight authored offset applied once");
                    Vector2[] occupiedReverse = link.Geometry(area).LaneFrom(link.NodeB,
                        port.AtA, port.AtB, 0f, false);
                    Require(Vector2.Distance(occupiedReverse[0], actual[actual.Length - 1]) < .2f &&
                        Vector2.Distance(occupiedReverse[occupiedReverse.Length - 1], actual[0]) < .2f,
                        edge.Key + " reverse authored offset applied once");
                    if (SessionState.GetBool(BindingOnly, false))
                        File.AppendAllText(Bindings, data.StateId + " " + edge.CommandId + " " + edge.Key +
                            " budget=" + port.Budget.ToString("0.0") + " occupied/idle/reverse alignment PASS\n");
                }
            }
            var traffic = host.GetComponent<ConnectionTrafficDirector>();
            var origins = traffic.EffectiveAmbientOrigins;
            Require(origins.Count == data.Nodes.Count(n => n.Type == "EXT"), data.StateId + " ingress list");
            foreach (var profile in traffic.Profiles)
                if (profile != null && profile.eligibleTargetIds != null)
                    foreach (string target in profile.eligibleTargetIds)
                        Require(nodeMap.ContainsKey(target), profile.id + " target " + target);
            nodeMap.TryGetValue("CACHE1", out NodeView cache);
            Require(host.ApiConfigurationNode == nodeMap["API1"] &&
                host.CacheConfigurationNode == cache,
                data.StateId + " policy bindings");
            if (data.StateId == "r")
                Require(!host.TrySetCachePurpose("product-lookup", out string unavailable) &&
                    unavailable.Contains("UNAVAILABLE"), "starter CACHE unavailable");
            else if (cache != null)
            {
                Require(host.TrySetCachePurpose("product-lookup", out _), "CACHE policy selectable");
                Require(host.TrySetCachePurpose(null, out _), "CACHE policy cleared after binding check");
            }
            Require(host.TrySetApiPurpose("product-lookup", out _), "API policy selectable");
            Require(host.TrySetApiPurpose(null, out _), "API policy cleared after binding check");
            Require(host.CachePurposeId == "" && host.ApiFavoredPurposeId == "",
                data.StateId + " ingress experiment uses empty API/CACHE policy");
        }
        private static void Record((string file, string id, int ext2Weight, bool full) test, SimulationHost host, int index)
        {
            var recorder = host.GetComponent<ConnectionsRunRecorder>();
            var events = recorder.CurrentLog.events;
            var arrivals = events.Where(e => e.type == "plan_queued" && e.definition != null && e.source != "spawner").ToArray();
            var links = host.PhysicalLinks.ToDictionary(l =>
                TopologySnapshotData.Key(l.View.NodeA.NodeId, l.View.NodeB.NodeId), l => l.View.LinkId);
            var uses = links.Values.ToDictionary(id => id, _ => 0);
            int api = 0;
            foreach (var arrival in arrivals)
            {
                string[] route = arrival.definition.route;
                if (route.Contains("API1")) api++;
                for (int i = 0; i + 1 < route.Length; i++)
                    uses[links[TopologySnapshotData.Key(route[i], route[i + 1])]]++;
            }
            var routeEvents = events.Where(e => e.operationRouting?.route != null &&
                (e.type == "operation_route_committed" || e.type == "connection_rerouting_started" ||
                 e.type == "cache_operation_reconfigured") && e.connectionId != null).ToArray();
            var committed = routeEvents.GroupBy(e => e.connectionId + ":" + e.operationIndex)
                .Select(g => g.OrderBy(e => e.sequence).Last()).ToArray();
            var actualUses = links.Values.ToDictionary(id => id, _ => 0);
            int actualApi = 0;
            foreach (var routeEvent in committed)
            {
                string[] route = routeEvent.operationRouting.route;
                if (route.Contains("API1")) actualApi++;
                for (int i = 0; i + 1 < route.Length; i++)
                    actualUses[links[TopologySnapshotData.Key(route[i], route[i + 1])]]++;
            }
            string header = test.id + " path=" + test.file + " EXT2=" + test.ext2Weight +
                " time=" + host.SimulationTimeSeconds.ToString("0.0") + " ending=" + host.Ending +
                " credit=" + host.CreditedWork.ToString("0.0") + "/" + host.ShiftWorkTarget;
            var snapshots = recorder.CurrentLog.snapshots;
            float peakPressure = snapshots.SelectMany(s => s.nodes ?? Array.Empty<NodeSnapshot>())
                .Where(n => n.id == "DB1" || n.id == "DB2" || n.id == "AUTH1" || n.id == "FILES1")
                .Select(n => n.loadCapacity > 0 ? n.requestedLoad / n.loadCapacity : 0f)
                .DefaultIfEmpty(0f).Max();
            int timedOut = events.Count(e => e.type == "connection_resolved" && e.resolutionReason == "TimedOut");
            File.AppendAllText(Output, header + "\narrivals=" + arrivals.Length +
                " planned_api1_routes=" + api + "/" + arrivals.Length +
                " committed_api1_routes=" + actualApi + "/" + committed.Length +
                " committed_operations=" + committed.Length + " route_changes=" +
                routeEvents.Count(e => e.type == "connection_rerouting_started" ||
                    e.type == "cache_operation_reconfigured" && e.cacheReconfiguration?.destinationChanged == true) +
                " api_policy=" + (host.ApiFavoredPurposeId == "" ? "none" : host.ApiFavoredPurposeId) +
                " cache_policy=" + (host.CachePurposeId == "" ? "none" : host.CachePurposeId) +
                " legitimate_failures=" + host.LegitimateFailureCount +
                " timed_out=" + timedOut + " peak_target_pressure=" + peakPressure.ToString("0.00") +
                " mean_route_hops=" + arrivals.Average(e => e.definition.route.Length - 1).ToString("0.00") +
                (index >= 9 ? " probe=" + (index == 11 ? "E6" : "E5") +
                    " probe_eligible_100_to_110=" + classified.Count +
                    " legitimate=" + classifiedLegitimate.Count + " hostile=" + classifiedHostile.Count +
                    " disguised_revealed=" + revealedDisguised.Count : "") +
                " planned_links=" + string.Join(",", uses.OrderBy(p => int.Parse(p.Key.Substring(1))).Select(p => p.Key + ":" + p.Value)) +
                " committed_links=" + string.Join(",", actualUses.OrderBy(p => int.Parse(p.Key.Substring(1))).Select(p => p.Key + ":" + p.Value)) +
                "\n" + string.Join("\n", arrivals.Select(e => e.timeSeconds.ToString("0.0") + " " +
                    e.definition.profileId + " " + e.definition.origin + " > " + e.definition.target +
                    " " + string.Join("~", e.definition.route))) + "\n\n");
            Require(arrivals.Length > 0, test.id + " generated traffic");
            Debug.Log("SNAPSHOT PLAY " + header + " arrivals=" + arrivals.Length);
        }
        private static void CheckCacheRoute(SimulationHost host)
        {
            host.GetComponent<ConnectionTrafficDirector>().AutoGenerationEnabled = false;
            Require(host.TrySetCachePurpose("product-lookup", out _), "CACHE READ policy selected");
            NodeView origin = host.FindNodeResources("EXT1").View;
            NodeView api = host.FindNodeResources("API1").View;
            NodeView db = host.FindNodeResources("DB1").View;
            var state = host.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(
                host.SimulationTimeSeconds, "cache-route-review", new[] { origin, api, db },
                "product-lookup", "Cache route review", new[] { new OperationStage(OperationKind.Read, 100, 5, "Read") })));
            Require(state.IsCached && state.Routing.IntendedDestination == db &&
                state.TargetNode == host.CacheConfigurationNode &&
                state.Route.Select(n => n.Node.NodeId).SequenceEqual(new[] { "EXT1", "API1", "CACHE1" }),
                "snapshot READ commits actual EXT1~API1~CACHE1 route instead of DB1");
            var record = host.GetComponent<ConnectionsRunRecorder>().CurrentLog.events.Last(e =>
                e.type == "operation_route_committed" && e.connectionId == "cache-route-review");
            Require(record.operationRouting.actualDestination == "CACHE1" &&
                record.operationRouting.intendedDestination == "DB1" &&
                record.operationRouting.route.SequenceEqual(new[] { "EXT1", "API1", "CACHE1" }),
                "snapshot CACHE actual destination and physical route recorded");
            File.AppendAllText(Output, "CACHE READ policy=product-lookup, API policy=none; " +
                "intended=DB1, actual=CACHE1, committed_route=" +
                string.Join("~", record.operationRouting.route) + " PASS\n");
        }
        private static void RecordPerformance(SimulationHost host)
        {
            var views = UnityEngine.Object.FindObjectsByType<LogicalPathView>(FindObjectsSortMode.None);
            var pills = UnityEngine.Object.FindObjectsByType<IdentityPillView>(FindObjectsSortMode.None);
            var panels = UnityEngine.Object.FindObjectsByType<SummaryIdentityPanel>(FindObjectsSortMode.None);
            int completed = host.GetComponent<ConnectionsRunRecorder>().CurrentLog.events.Count(e => e.type == "connection_resolved");
            string mode = SessionState.GetBool(Normal, false) ? "normal" : "accelerated";
            File.AppendAllText(Performance, string.Join(",", mode,
                host.SimulationTimeSeconds.ToString("0.00"),
                (EditorApplication.timeSinceStartup - performanceStarted).ToString("0.00"),
                host.CreditedWork.ToString("0.0"), host.RuntimeConnections.Count(c => c.IsLive), completed,
                views.Length, views.Count(v => v.IsDepartingVisual),
                pills.Count(p => p.gameObject.activeInHierarchy),
                panels.Count(p => p.gameObject.activeInHierarchy),
                GC.GetTotalMemory(false), UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(), host.Ending) + "\n");
        }
        private static void Require(bool okay, string message)
        { if (!okay) throw new InvalidOperationException("Snapshot Play witness: " + message); }
    }
}
