using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Uptime.Connections
{
    // A path export is data, not a topology generator. Parsing and validation finish before scene binding.
    public sealed class TopologySnapshotData
    {
        public sealed class Node
        {
            public string Id, Type;
            public int Slot;
            public Vector2 Center => Slot >= 9 ? new Vector2(39, 140 + (Slot - 9) * 366) :
                new Vector2(340 + Slot % 3 * 380, 140 + Slot / 3 * 366);
            public Vector2 Size => Type == "EXT" ? new Vector2(40, 192) : new Vector2(192, 192);
        }
        public sealed class Edge
        {
            public string Key, A, B, FaceA, FaceB;
            public bool SharedA, SharedB;
            public Vector2[] Path;
            public Rect Panel;
            public string CommandId;
        }
        public string Seed { get; private set; }
        public string StateId { get; private set; }
        public string ParentId { get; private set; }
        public string StateType { get; private set; }
        public int Depth { get; private set; }
        public readonly List<Node> Nodes = new List<Node>();
        public readonly List<Edge> Edges = new List<Edge>();
        public static Vector2 ToLocal(Vector2 lab) => new Vector2(lab.x - 604f, 506f - lab.y);

        public static TopologySnapshotData Read(string json, string stateId)
            => Read(Obj(MiniJson.Read(json), "export"), stateId);

        internal static TopologySnapshotData Read(Dictionary<string, object> root, string stateId)
        {
            if (string.IsNullOrWhiteSpace(stateId)) throw new FormatException("Snapshot state ID is empty.");
            if (Str(root, "version", "export") != "1.1")
                throw new FormatException("Snapshot requires export.version = 1.1.");
            object seed = Get(root, "seed", "export");
            var data = new TopologySnapshotData { Seed = Convert.ToString(seed, CultureInfo.InvariantCulture), StateId = stateId };
            var states = Arr(Get(root, "states", "export"), "export.states");
            Dictionary<string, object> chosen = null;
            foreach (object item in states)
            {
                var candidate = Obj(item, "export.states[]");
                if (Str(candidate, "id", "export.states[]") != stateId) continue;
                if (chosen != null) throw Bad(data, "states", "duplicate state ID " + stateId);
                chosen = candidate;
            }
            if (chosen == null) throw Bad(data, "states", "missing state ID " + stateId);
            object parent = Get(chosen, "parent", stateId);
            if (parent != null && !(parent is string)) throw Bad(data, "parent", "expected state ID or null");
            data.ParentId = parent as string;
            data.StateType = Str(chosen, "type", stateId);
            data.Depth = Int(chosen, "depth", stateId);
            foreach (object item in Arr(Get(chosen, "nodes", stateId), stateId + ".nodes"))
            {
                var obj = Obj(item, stateId + ".nodes[]");
                data.Nodes.Add(new Node { Id = Str(obj, "id", stateId + ".node"),
                    Type = Str(obj, "type", stateId + ".node"), Slot = Int(obj, "slot", stateId + ".node") });
            }
            foreach (object item in Arr(Get(chosen, "edges", stateId), stateId + ".edges"))
            {
                var obj = Obj(item, stateId + ".edges[]");
                var edge = new Edge { Key = Str(obj, "id", stateId + ".edge"),
                    A = Str(obj, "a", stateId + ".edge"), B = Str(obj, "b", stateId + ".edge"),
                    FaceA = Str(obj, "faceA", stateId + ".edge"), FaceB = Str(obj, "faceB", stateId + ".edge"),
                    SharedA = Bool(obj, "sharedA", stateId + ".edge"),
                    SharedB = Bool(obj, "sharedB", stateId + ".edge") };
                var path = Arr(Get(obj, "path", edge.Key), edge.Key + ".path");
                edge.Path = new Vector2[path.Count];
                for (int i = 0; i < path.Count; i++)
                {
                    var point = Arr(path[i], edge.Key + ".path[" + i + "]");
                    if (point.Count != 2) throw Bad(data, edge.Key + ".path[" + i + "]", "expected [x,y]");
                    edge.Path[i] = new Vector2(Number(point[0], edge.Key + ".path.x"),
                        Number(point[1], edge.Key + ".path.y"));
                }
                var panel = Arr(Get(obj, "panel", edge.Key), edge.Key + ".panel");
                if (panel.Count != 4) throw Bad(data, edge.Key + ".panel", "expected four bounds");
                float x0 = Number(panel[0], edge.Key + ".panel[0]"), y0 = Number(panel[1], edge.Key + ".panel[1]");
                float x1 = Number(panel[2], edge.Key + ".panel[2]"), y1 = Number(panel[3], edge.Key + ".panel[3]");
                edge.Panel = Rect.MinMaxRect(x0, y0, x1, y1);
                data.Edges.Add(edge);
            }
            data.Validate();
            data.Edges.Sort((a, b) => StringComparer.Ordinal.Compare(a.Key, b.Key));
            for (int i = 0; i < data.Edges.Count; i++) data.Edges[i].CommandId = "E" + (i + 1);
            return data;
        }

        private void Validate()
        {
            if (Depth < 3 || Depth > 9 || Nodes.Count < Depth + 1 || Nodes.Count > Depth + 3 ||
                Nodes.Count - Depth < 1 || Edges.Count < Nodes.Count - 1)
                throw Bad(this, "nodes/edges", "invalid counts for depth " + Depth);
            var types = new HashSet<string> { "API", "AUTH", "DB", "CACHE", "WEB", "JOBS", "QUEUE", "FILES", "RPT", "EXT" };
            var byId = new Dictionary<string, Node>(StringComparer.Ordinal);
            var slots = new HashSet<int>();
            foreach (Node node in Nodes)
            {
                if (string.IsNullOrWhiteSpace(node.Id) || !types.Contains(node.Type) ||
                    node.Slot < 0 || node.Slot > 11 || (node.Slot >= 9) != (node.Type == "EXT") ||
                    !byId.TryAdd(node.Id, node) || !slots.Add(node.Slot))
                    throw Bad(this, "node " + node.Id, "invalid ID, type or duplicate/invalid slot " + node.Slot);
            }
            if (Nodes.Count(n => n.Type != "EXT") != Depth ||
                Nodes.Count(n => n.Type == "EXT") != Nodes.Count - Depth)
                throw Bad(this, "nodes/depth", "internal node count does not match depth " + Depth);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var degrees = new Dictionary<string, int>();
            foreach (Node node in Nodes) degrees[node.Id] = 0;
            var occupancy = new Dictionary<string, int>();
            var bands = new Dictionary<Edge, List<Rect>>();
            foreach (Edge edge in Edges)
            {
                if (!byId.TryGetValue(edge.A, out Node a) || !byId.TryGetValue(edge.B, out Node b) ||
                    edge.A == edge.B || edge.Key != Key(edge.A, edge.B) || !keys.Add(edge.Key))
                    throw Bad(this, "edge " + edge.Key, "invalid identity or endpoint");
                degrees[a.Id]++; degrees[b.Id]++;
                if (edge.Path.Length < 2 || edge.Path.Length > 4)
                    throw Bad(this, edge.Key + ".path", "expected 2 to 4 points");
                for (int i = 0; i < edge.Path.Length; i++)
                {
                    Vector2 p = edge.Path[i];
                    if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || p.x < 3 || p.x > 1237 || p.y < 3 || p.y > 1009)
                        throw Bad(this, edge.Key + ".path[" + i + "]", "point outside lab board or nonfinite");
                    if (i == 0) continue;
                    Vector2 d = p - edge.Path[i - 1];
                    if ((Mathf.Abs(d.x) < .001f) == (Mathf.Abs(d.y) < .001f))
                        throw Bad(this, edge.Key + ".path[" + i + "]", "zero or diagonal segment");
                    if (i > 1)
                    {
                        Vector2 prev = edge.Path[i - 1] - edge.Path[i - 2];
                        if ((Mathf.Abs(prev.x) < .001f) == (Mathf.Abs(d.x) < .001f))
                            throw Bad(this, edge.Key + ".path[" + i + "]", "collinear turn");
                    }
                }
                string fa = Face(edge.Path[0], edge.Path[1]), fb = Face(edge.Path[edge.Path.Length - 1], edge.Path[edge.Path.Length - 2]);
                if (fa != edge.FaceA || fb != edge.FaceB || !OnFace(a, edge.Path[0], fa) ||
                    !OnFace(b, edge.Path[edge.Path.Length - 1], fb))
                    throw Bad(this, edge.Key + ".face/path", "endpoint does not contact the recorded card face");
                Count(occupancy, a.Id + ":" + fa); Count(occupancy, b.Id + ":" + fb);
                if (edge.Panel.width <= 0 || edge.Panel.height <= 0 ||
                    Mathf.Abs(edge.Panel.width - 130) > .01f || Mathf.Abs(edge.Panel.height - 134) > .01f ||
                    edge.Panel.xMin < 3 || edge.Panel.yMin < 3 || edge.Panel.xMax > 1237 || edge.Panel.yMax > 1009)
                    throw Bad(this, edge.Key + ".panel", "invalid reservation bounds");
                bands.Add(edge, Sweep(edge.Path));
            }
            foreach (Node node in Nodes)
                if (degrees[node.Id] == 0 || ((node.Type == "EXT" || node.Type == "DB" || node.Type == "CACHE") && degrees[node.Id] != 1))
                    throw Bad(this, "node " + node.Id, "EXT, DB and CACHE must be leaves");
            foreach (Edge edge in Edges)
            {
                int ca = occupancy[edge.A + ":" + edge.FaceA], cb = occupancy[edge.B + ":" + edge.FaceB];
                if (ca > 2 || cb > 2 || edge.Path.Length > 2 && ca > 1 && cb > 1 ||
                    edge.SharedA != (ca > 1) || edge.SharedB != (cb > 1))
                    throw Bad(this, edge.Key + ".shared", "third attachment or invalid shared face");
                if (!bands[edge].Exists(r => Touches(r, edge.Panel, 0)))
                    throw Bad(this, edge.Key + ".panel", "reservation misses its path");
                foreach (Node node in Nodes)
                {
                    Rect card = Card(node);
                    if (Touches(edge.Panel, card, 3))
                        throw Bad(this, edge.Key + ".panel", "reservation hits node " + node.Id);
                    if (node == byId[edge.A] || node == byId[edge.B]) continue;
                    if (bands[edge].Exists(r => Touches(r, card, 3)))
                        throw Bad(this, edge.Key + ".path", "band hits node " + node.Id);
                }
            }
            for (int i = 0; i < Edges.Count; i++) for (int j = 0; j < i; j++)
            {
                Edge a = Edges[i], b = Edges[j];
                if (Touches(a.Panel, b.Panel, 6) || bands[a].Exists(r => Touches(r, b.Panel, 6)) ||
                    bands[b].Exists(r => Touches(r, a.Panel, 6)) ||
                    bands[a].Exists(r => bands[b].Exists(s => Touches(r, s, 6))))
                    throw Bad(this, a.Key + "/" + b.Key, "conflicting band or summary reservations");
            }
            var reached = new HashSet<string> { Nodes[0].Id };
            var queue = new Queue<string>(); queue.Enqueue(Nodes[0].Id);
            while (queue.Count > 0)
            {
                string id = queue.Dequeue();
                foreach (Edge edge in Edges)
                {
                    string next = edge.A == id ? edge.B : edge.B == id ? edge.A : null;
                    if (next != null && reached.Add(next)) queue.Enqueue(next);
                }
            }
            if (reached.Count != Nodes.Count) throw Bad(this, "edges", "disconnected network");
        }
        private static List<Rect> Sweep(Vector2[] path)
        {
            var result = new List<Rect>();
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 a = path[i - 1], b = path[i]; float before = i > 1 ? 45 : 0, after = i < path.Length - 1 ? 45 : 0;
                result.Add(Mathf.Abs(a.y - b.y) < .001f ?
                    Rect.MinMaxRect(Mathf.Min(a.x, b.x) - (a.x < b.x ? before : after), a.y - 45,
                        Mathf.Max(a.x, b.x) + (a.x < b.x ? after : before), a.y + 45) :
                    Rect.MinMaxRect(a.x - 45, Mathf.Min(a.y, b.y) - (a.y < b.y ? before : after),
                        a.x + 45, Mathf.Max(a.y, b.y) + (a.y < b.y ? after : before)));
            }
            return result;
        }
        private static bool Touches(Rect a, Rect b, float gap) => a.xMin < b.xMax + gap && a.xMax > b.xMin - gap && a.yMin < b.yMax + gap && a.yMax > b.yMin - gap;
        private static Rect Card(Node n) => new Rect(n.Center - n.Size * .5f, n.Size);
        private static bool OnFace(Node n, Vector2 p, string f)
        {
            Vector2 d = p - n.Center; Vector2 size = n.Size * .5f;
            if (n.Type == "EXT" && f != "R") return false;
            return f == "L" ? Mathf.Abs(d.x + size.x) < .01f && Mathf.Abs(d.y) <= 48.01f :
                f == "R" ? Mathf.Abs(d.x - size.x) < .01f && Mathf.Abs(d.y) <= 48.01f :
                f == "U" ? Mathf.Abs(d.y + size.y) < .01f && Mathf.Abs(d.x) <= 48.01f :
                f == "D" && Mathf.Abs(d.y - size.y) < .01f && Mathf.Abs(d.x) <= 48.01f;
        }
        private static string Face(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) < .001f ? (a.y < b.y ? "D" : "U") : (a.x < b.x ? "R" : "L");
        public static string Key(string a, string b) => StringComparer.Ordinal.Compare(a, b) < 0 ? a + "~" + b : b + "~" + a;
        private static void Count(Dictionary<string, int> counts, string key) => counts[key] = counts.TryGetValue(key, out int value) ? value + 1 : 1;
        private static FormatException Bad(TopologySnapshotData data, string field, string why) =>
            new FormatException("Snapshot seed " + data.Seed + " state " + data.StateId + " " + field + ": " + why);
        private static object Get(Dictionary<string, object> obj, string key, string at) => obj.TryGetValue(key, out object value) ? value : throw new FormatException(at + "." + key + " is missing");
        private static Dictionary<string, object> Obj(object value, string at) => value as Dictionary<string, object> ?? throw new FormatException(at + " must be an object");
        private static List<object> Arr(object value, string at) => value as List<object> ?? throw new FormatException(at + " must be an array");
        private static string Str(Dictionary<string, object> obj, string key, string at) => Get(obj, key, at) as string ?? throw new FormatException(at + "." + key + " must be text");
        private static int Int(Dictionary<string, object> obj, string key, string at) { float v = Number(Get(obj, key, at), at + "." + key); if (v != Mathf.Round(v)) throw new FormatException(at + "." + key + " must be an integer"); return (int)v; }
        private static bool Bool(Dictionary<string, object> obj, string key, string at) => Get(obj, key, at) is bool v ? v : throw new FormatException(at + "." + key + " must be Boolean");
        private static float Number(object value, string at)
        {
            if (!(value is double d) || !double.IsFinite(d) || d < float.MinValue || d > float.MaxValue)
                throw new FormatException(at + " must be a finite number");
            return (float)d;
        }
    }

    // The pinned lab tree is a set of finished states and offers, never a runtime generator.
    public sealed class TopologySnapshotTree
    {
        public sealed class Offer
        {
            public string Id, Label, ParentId;
            public int Depth;
            public string[] AddedNodes, AddedEdges, RemovedEdges, RedrawnEdges;
            public Move[] Moved;
        }
        public sealed class Move { public string Id; public int From, To; }

        private readonly Dictionary<string, object> root;
        private readonly Dictionary<string, Dictionary<string, object>> states = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Offer> offers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string[]> children = new(StringComparer.Ordinal);
        public string Seed { get; }
        public int StateCount => states.Count;

        private TopologySnapshotTree(Dictionary<string, object> parsed)
        {
            root = parsed;
            if (Value(root, "version", "tree") as string != "1.1")
                throw new FormatException("Topology tree requires version 1.1.");
            Seed = Convert.ToString(Value(root, "seed", "tree"), CultureInfo.InvariantCulture);
            foreach (object item in Array(Value(root, "states", "tree"), "tree.states"))
            {
                var state = Object(item, "tree.states[]");
                string id = Text(state, "id", "tree.states[]");
                if (!states.TryAdd(id, state)) throw new FormatException("Duplicate topology tree state " + id);
            }
            if (!states.ContainsKey("r")) throw new FormatException("Topology tree has no root state.");
            foreach (var pair in states)
            {
                string id = pair.Key;
                var state = pair.Value;
                int depth = Integer(state, "depth", id);
                string parent = Value(state, "parent", id) as string;
                if (id == "r" ? parent != null || depth != 3 :
                    parent == null || !states.ContainsKey(parent) || depth != Integer(states[parent], "depth", parent) + 1)
                    throw new FormatException("Invalid topology tree parent/depth at " + id);
                children.Add(id, Array(Value(state, "children", id), id + ".children")
                    .Select(x => x as string ?? throw new FormatException(id + " child must be a state ID")).ToArray());
                if (id == "r") continue;
                var change = Object(Value(state, "changes", id), id + ".changes");
                offers.Add(id, new Offer { Id = id, ParentId = parent, Depth = depth,
                    Label = Text(state, "label", id),
                    AddedNodes = Strings(change, "addedNodes", id),
                    AddedEdges = Strings(change, "addedEdges", id),
                    RemovedEdges = Strings(change, "removedEdges", id),
                    RedrawnEdges = Strings(change, "redrawn", id),
                    Moved = Array(Value(change, "moved", id), id + ".moved").Select(x =>
                    { var m = Object(x, id + ".moved[]"); return new Move {
                        Id = Text(m, "id", id), From = Integer(m, "from", id), To = Integer(m, "to", id) }; }).ToArray() });
            }
            var listed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pair in children)
            {
                int depth = Integer(states[pair.Key], "depth", pair.Key);
                if (pair.Value.Length > 3 || depth == 9 && pair.Value.Length != 0)
                    throw new FormatException("Invalid topology tree offer count at " + pair.Key);
                var unique = new HashSet<string>(StringComparer.Ordinal);
                foreach (string child in pair.Value)
                    if (!unique.Add(child) || !listed.Add(child) ||
                        !offers.TryGetValue(child, out Offer offer) || offer.ParentId != pair.Key)
                        throw new FormatException("Invalid topology offer " + child + " at " + pair.Key);
            }
            if (listed.Count != states.Count - 1)
                throw new FormatException("Topology tree contains unreachable states.");
        }

        public static TopologySnapshotTree Read(string json)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.TopologyParse);
            return new TopologySnapshotTree(Object(MiniJson.Read(json), "tree"));
        }
        public TopologySnapshotData Snapshot(string stateId)
        {
            if (!states.ContainsKey(stateId)) throw new FormatException("Unknown topology tree state " + stateId);
            return TopologySnapshotData.Read(root, stateId);
        }
        public Offer[] Offers(string stateId)
        {
            if (!children.TryGetValue(stateId, out string[] ids))
                throw new FormatException("Unknown topology tree state " + stateId);
            return ids.Select(id => offers[id]).ToArray();
        }
        public bool IsOffer(string parentId, string childId)
            => children.TryGetValue(parentId, out string[] ids) && System.Array.IndexOf(ids, childId) >= 0;

        private static object Value(Dictionary<string, object> obj, string key, string at)
            => obj.TryGetValue(key, out object value) ? value : throw new FormatException(at + "." + key + " is missing");
        private static Dictionary<string, object> Object(object value, string at)
            => value as Dictionary<string, object> ?? throw new FormatException(at + " must be an object");
        private static List<object> Array(object value, string at)
            => value as List<object> ?? throw new FormatException(at + " must be an array");
        private static string Text(Dictionary<string, object> obj, string key, string at)
            => Value(obj, key, at) as string ?? throw new FormatException(at + "." + key + " must be text");
        private static int Integer(Dictionary<string, object> obj, string key, string at)
        {
            if (!(Value(obj, key, at) is double number) || !double.IsFinite(number) ||
                number < int.MinValue || number > int.MaxValue || number != Math.Truncate(number))
                throw new FormatException(at + "." + key + " must be an integer");
            return (int)number;
        }
        private static string[] Strings(Dictionary<string, object> obj, string key, string at)
            => Array(Value(obj, key, at), at + "." + key)
                .Select(x => x as string ?? throw new FormatException(at + "." + key + " must contain text")).ToArray();
    }

    // Small, strict JSON reader for lab exports. Unity JsonUtility cannot represent nested [x,y] arrays.
    internal sealed class MiniJson
    {
        private readonly string text;
        private int at;
        private MiniJson(string value) { text = value ?? throw new FormatException("Empty JSON export"); }
        public static object Read(string value)
        {
            var reader = new MiniJson(value); object result = reader.Value(); reader.Space();
            if (reader.at != reader.text.Length) throw new FormatException("Unexpected JSON after export at " + reader.at);
            return result;
        }
        private void Space() { while (at < text.Length && char.IsWhiteSpace(text[at])) at++; }
        private char Peek() { Space(); return at < text.Length ? text[at] : '\0'; }
        private char Take() { if (at >= text.Length) throw new FormatException("Unexpected end of JSON"); return text[at++]; }
        private void Expect(char c) { Space(); if (Take() != c) throw new FormatException("Expected '" + c + "' at " + (at - 1)); }
        private object Value()
        {
            char c = Peek();
            if (c == '{') return Object(); if (c == '[') return Array(); if (c == '"') return String();
            if (c == '-' || c >= '0' && c <= '9') return Number();
            foreach (var pair in new[] { ("true", (object)true), ("false", (object)false), ("null", (object)null) })
                if (text.Length - at >= pair.Item1.Length && string.CompareOrdinal(text, at, pair.Item1, 0, pair.Item1.Length) == 0)
                { at += pair.Item1.Length; return pair.Item2; }
            throw new FormatException("Invalid JSON value at " + at);
        }
        private Dictionary<string, object> Object()
        {
            Expect('{'); var result = new Dictionary<string, object>(StringComparer.Ordinal);
            if (Peek() == '}') { at++; return result; }
            while (true)
            {
                if (Peek() != '"') throw new FormatException("Expected JSON field at " + at);
                string key = String(); Expect(':'); if (!result.TryAdd(key, Value())) throw new FormatException("Duplicate JSON field " + key);
                char end = Peek(); if (end == '}') { at++; return result; } Expect(',');
            }
        }
        private List<object> Array()
        {
            Expect('['); var result = new List<object>(); if (Peek() == ']') { at++; return result; }
            while (true) { result.Add(Value()); if (Peek() == ']') { at++; return result; } Expect(','); }
        }
        private string String()
        {
            Expect('"'); var result = new System.Text.StringBuilder();
            while (true)
            {
                char c = Take(); if (c == '"') return result.ToString();
                if (c < 32) throw new FormatException("Control character in JSON string at " + at);
                if (c != '\\') { result.Append(c); continue; }
                c = Take();
                switch (c)
                {
                    case '"': case '\\': case '/': result.Append(c); break;
                    case 'b': result.Append('\b'); break; case 'f': result.Append('\f'); break;
                    case 'n': result.Append('\n'); break; case 'r': result.Append('\r'); break; case 't': result.Append('\t'); break;
                    case 'u':
                        if (at + 4 > text.Length || !ushort.TryParse(text.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                            throw new FormatException("Bad JSON Unicode escape at " + at);
                        result.Append((char)code); at += 4; break;
                    default: throw new FormatException("Bad JSON escape at " + at);
                }
            }
        }
        private double Number()
        {
            int start = at; if (text[at] == '-') at++;
            if (at >= text.Length) throw new FormatException("Bad JSON number at " + start);
            if (text[at] == '0') at++; else { if (text[at] < '1' || text[at] > '9') throw new FormatException("Bad JSON number at " + start); while (at < text.Length && char.IsDigit(text[at])) at++; }
            if (at < text.Length && text[at] == '.') { at++; int fraction = at; while (at < text.Length && char.IsDigit(text[at])) at++; if (at == fraction) throw new FormatException("Bad JSON fraction at " + start); }
            if (at < text.Length && (text[at] == 'e' || text[at] == 'E')) { at++; if (at < text.Length && (text[at] == '+' || text[at] == '-')) at++; int exponent = at; while (at < text.Length && char.IsDigit(text[at])) at++; if (at == exponent) throw new FormatException("Bad JSON exponent at " + start); }
            if (!double.TryParse(text.Substring(start, at - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) throw new FormatException("Bad JSON number at " + start);
            return value;
        }
    }
}
