using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class TopologySnapshotWitness
    {
        private static readonly (string file, string id, int internalNodes, int entrances)[] Cases =
        {
            ("1701-r.3.2.3", "r", 3, 1),
            ("1701-r.3.2.3", "r.3.2", 5, 1),
            ("1701-r.3.2.1", "r.3.2.1", 6, 1),
            ("1701-r.3.2.2", "r.3.2.2", 6, 1),
            ("1701-r.3.2.3", "r.3.2.3", 6, 2),
            ("1701-r.2.1.2.1", "r.2.1.2.1", 7, 2),
            ("1701-r.1.1.1.2.3.1", "r.1.1.1.2.3.1", 9, 1),
            ("1701-r.1.1.2.1.1.2", "r.1.1.2.1.1.2", 9, 2),
            ("1701-r.1.1.3.1.1.1", "r.1.1.3.1.1.1", 9, 3),
        };
        private static string Json(string file) => File.ReadAllText("Assets/TopologySnapshots/" + file + ".json");
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Snapshot witness: " + message);
        }
        private static void Reject(string json, string id, string field)
        {
            try { TopologySnapshotData.Read(json, id); }
            catch (FormatException error)
            {
                Check(error.Message.Contains(field), "diagnostic mentions " + field + ": " + error.Message);
                return;
            }
            throw new InvalidOperationException("Snapshot accepted malformed " + field);
        }
        private static string EdgeArray(string json, string edge, string field, string next, string replacement)
        {
            string pattern = "(\"id\": \"" + Regex.Escape(edge) + "\"[\\s\\S]*?\"" + field +
                "\": )\\[[\\s\\S]*?\\](?=,\\s*\"" + next + "\")";
            string changed = Regex.Replace(json, pattern, match => match.Groups[1].Value + replacement);
            Check(changed != json, "malformed fixture replaces " + edge + "." + field);
            return changed;
        }
        private static string EdgeText(string json, string edge, string field, string replacement)
        {
            string pattern = "(\"id\": \"" + Regex.Escape(edge) + "\"[\\s\\S]*?\"" + field +
                "\": )\"[^\"]*\"";
            string changed = Regex.Replace(json, pattern, match => match.Groups[1].Value + "\"" + replacement + "\"");
            Check(changed != json, "malformed fixture replaces " + edge + "." + field);
            return changed;
        }
        public static void Run()
        {
            foreach (var test in Cases)
            {
                TopologySnapshotData data = TopologySnapshotData.Read(Json(test.file), test.id);
                Check(data.Depth == test.internalNodes &&
                    data.Nodes.Count(n => n.Type == "EXT") == test.entrances,
                    test.id + " roster");
                Check(data.Edges.Select(e => e.CommandId).SequenceEqual(
                    Enumerable.Range(1, data.Edges.Count).Select(n => "E" + n)),
                    test.id + " deterministic short IDs");
                Check(data.Edges.Select(e => e.Key).SequenceEqual(
                    data.Edges.Select(e => e.Key).OrderBy(k => k, StringComparer.Ordinal)),
                    test.id + " stable endpoint keys");
            }
            var reference = TopologySnapshotData.Read(Json("1701-r.3.2.3"), "r.3.2");
            var api = reference.Nodes.Single(n => n.Id == "API1");
            Check(api.Slot == 4 && TopologySnapshotData.ToLocal(api.Center) == new Vector2(116, 0),
                "API1 numeric transform");
            var db1 = reference.Edges.Single(e => e.Key == "API1~DB1");
            var db2 = reference.Edges.Single(e => e.Key == "API1~DB2");
            Check(TopologySnapshotData.ToLocal(db1.Path[0]) == new Vector2(212, -48) &&
                TopologySnapshotData.ToLocal(db1.Path[1]) == new Vector2(400, -48),
                "shared-face straight numeric path");
            Vector2[] expected = { new Vector2(212, 48), new Vector2(306, 48),
                new Vector2(306, 366), new Vector2(400, 366) };
            Check(db2.Path.Select(TopologySnapshotData.ToLocal).SequenceEqual(expected),
                "shared-face two-turn numeric path");
            string starter = Json("1701-r.3.2.3");
            Reject(starter.Replace("\"version\": \"1.1\"", "\"version\": \"2\""), "r", "version");
            Reject(starter, "r.missing", "state ID");
            string duplicateSlot = Regex.Replace(starter,
                "(\"id\": \"DB1\",\\s*\"type\": \"DB\",\\s*\"slot\": )\\d+", "${1}4", RegexOptions.None);
            Reject(duplicateSlot, "r", "node DB1");
            string dangling = starter.Replace("\"a\": \"API1\"", "\"a\": \"MISSING\"");
            Reject(dangling, "r", "edge");
            string diagonal = Regex.Replace(starter,
                "(\"path\": \\[\\s*\\[\\s*[-\\d.]+,\\s*)([-\\d.]+)",
                m => m.Groups[1].Value + (float.Parse(m.Groups[2].Value,
                    System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(
                    System.Globalization.CultureInfo.InvariantCulture), RegexOptions.None);
            Reject(diagonal, "r", "path");
            string third = EdgeArray(starter, "API1~CACHE1", "path", "faceA",
                "[[816,506],[910,506],[910,140],[816,140]]");
            third = EdgeText(third, "API1~CACHE1", "faceA", "R");
            third = EdgeText(third, "API1~CACHE1", "faceB", "R");
            Reject(third, "r.3.2", "shared");
            string conflict = EdgeArray(starter, "API1~DB2", "panel", "path",
                "[845,420,975,554]");
            Reject(conflict, "r.3.2", "conflicting");
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
            var harness = UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
            Check(harness != null, "standalone scene harness");
            var serialized = new SerializedObject(harness);
            Check(serialized.FindProperty("pathExport").objectReferenceValue != null &&
                serialized.FindProperty("topologyArea").objectReferenceValue != null &&
                harness.StateId == "r.3.2" && harness.TrafficSeed == 1701,
                "playable scene defaults and references");
            Debug.Log("TopologySnapshotWitness PASS: nine states, shared-face coordinates, short IDs, seven malformed inputs and scene defaults.");
        }
        public static void RunRegressions()
        {
            var suites = new (string name, Action run)[] {
                ("resources", ResourceWitness.Run), ("traffic", TrafficWitness.Run),
                ("geometry", GeometryWitness.Run), ("Endgame", EndgameSceneWitness.Run) };
            var failures = new System.Collections.Generic.List<string>();
            foreach (var suite in suites)
                try { suite.run(); Debug.Log("Snapshot regression PASS " + suite.name); }
                catch (Exception ex)
                { failures.Add(suite.name + ": " + ex.Message); Debug.LogError("Snapshot regression FAIL " + suite.name + ": " + ex); }
            if (failures.Count > 0)
                throw new InvalidOperationException(string.Join("; ", failures));
            Debug.Log("TopologySnapshotWitness regressions PASS.");
        }
    }
}
