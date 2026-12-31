using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // Transient geometry only; all timing, route choices, and outcomes live in PayloadDirector.
    public sealed class PayloadPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private RectTransform networkArea;
        [SerializeField] private RectTransform pathLayer;
        [SerializeField] private RectTransform markerLayer;
        [SerializeField] private TerminalMarkerStyle socketPrefab;
        [SerializeField] private PayloadBodyView bodyPrefab;
        [SerializeField] private PathGraphic lineStyle;
        [SerializeField, Min(1f)] private float lineWidth = 3f;

        private struct LaneLayout
        {
            public float StartOffset;
            public float EndOffset;
            public float Width;
        }

        private sealed class Visual
        {
            public PathGraphic Line;
            public TerminalMarkerStyle Socket;
            public PayloadBodyView Traveler;
            public int Hop;
            public bool HasPose;
            public Vector2 Start;
            public Vector2 End;
            public Vector2[] Points;
            public Vector2 SocketPoint;
        }
        private readonly Dictionary<PayloadState, Visual> visuals = new();
        private readonly Dictionary<PayloadState, LaneLayout> layouts = new();

        public void SetLayout(PayloadState state, float startOffset, float endOffset,
            float width)
        {
            layouts[state] = new LaneLayout { StartOffset = startOffset,
                EndOffset = endOffset, Width = width };
        }

        public bool TryGetVisualSegment(PayloadState state, out Vector2 start,
            out Vector2 end)
        {
            if (visuals.TryGetValue(state, out Visual visual) && visual.HasPose)
            {
                start = visual.Start;
                end = visual.End;
                return true;
            }
            start = end = Vector2.zero;
            return false;
        }

        private void LateUpdate() { if (Application.isPlaying) RenderNow(); }

        public void RenderNow()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.PayloadRender);
            if (PerformanceProbe.SuppressPayload || host?.Payloads == null || networkArea == null || pathLayer == null ||
                markerLayer == null || socketPrefab == null || bodyPrefab == null ||
                lineStyle == null) return;
            var active = new HashSet<PayloadState>();
            foreach (PayloadState state in host.Payloads.Payloads)
            {
                if (state.Phase == PayloadPhase.Resolved) continue;
                active.Add(state);
                if (!visuals.TryGetValue(state, out Visual visual))
                {
                    visual = CreateVisual(state);
                    visuals.Add(state, visual);
                }
                if (!layouts.TryGetValue(state, out LaneLayout layout)) continue;
                PhysicalLinkView link = FindLink(state.CurrentNode, state.NextNode);
                if (link == null) continue;
                PhysicalEdgePath geometry = link.Geometry(networkArea);
                float thinWidth = Mathf.Min(Mathf.Max(1f, lineWidth), layout.Width);
                Vector2[] points = geometry.LaneFrom(state.CurrentNode,
                    layout.StartOffset, layout.EndOffset, thinWidth);
                Vector2[] borderPoints = geometry.LaneFrom(state.CurrentNode,
                    layout.StartOffset, layout.EndOffset, thinWidth, false);
                Vector2 border = borderPoints[borderPoints.Length - 1];
                Vector2 towardSource = (borderPoints[borderPoints.Length - 2] -
                    border).normalized;
                Vector2 socket = border + towardSource * visual.Socket.BorderOutset;
                if (!visual.HasPose || visual.Hop != state.Hop ||
                    visual.Points == null || visual.Points.Length != points.Length)
                {
                    visual.Points = points;
                    visual.SocketPoint = socket;
                    visual.Hop = state.Hop;
                    visual.HasPose = true;
                }
                else
                {
                    float blend = 1f - Mathf.Exp(-Mathf.Max(0f, Time.unscaledDeltaTime) / .22f);
                    for (int i = 0; i < points.Length; i++)
                        visual.Points[i] = Vector2.Lerp(visual.Points[i], points[i], blend);
                    visual.SocketPoint = Vector2.Lerp(visual.SocketPoint, socket, blend);
                }
                visual.Start = visual.Points[0];
                visual.End = visual.Points[visual.Points.Length - 1];
                float reveal = state.Phase == PayloadPhase.Establishing ? state.Progress : 1f;
                Color accent = host.Payloads.PresentationColor(state);
                visual.Line.color = accent;
                visual.Socket.SetAccent(accent);
                visual.Traveler.SetAccent(accent);
                var starts = new Vector2[visual.Points.Length - 1];
                var ends = new Vector2[starts.Length];
                var widths = new float[starts.Length];
                for (int i = 0; i < starts.Length; i++)
                { starts[i] = visual.Points[i]; ends[i] = visual.Points[i + 1]; widths[i] = thinWidth; }
                visual.Line.SetPath(starts, ends, widths, reveal);
                visual.Socket.gameObject.SetActive(true);
                visual.Socket.rectTransform.anchoredPosition = visual.SocketPoint;
                bool traversing = state.Phase == PayloadPhase.Traversing;
                visual.Traveler.gameObject.SetActive(traversing);
                Vector2 position = PhysicalEdgePath.PointAt(visual.Points,
                    traversing ? state.Progress : reveal, out _);
                visual.Traveler.rectTransform.anchoredPosition = position;
            }
            var removed = new List<PayloadState>();
            foreach (var pair in visuals)
                if (!active.Contains(pair.Key))
                {
                    DestroyVisual(pair.Value);
                    removed.Add(pair.Key);
                }
            foreach (PayloadState state in removed)
            {
                visuals.Remove(state);
                layouts.Remove(state);
            }
        }

        private PhysicalLinkView FindLink(NodeView a, NodeView b)
        {
            foreach (PhysicalLinkReference reference in host.PhysicalLinks)
                if (reference?.View != null &&
                    ((reference.View.NodeA == a && reference.View.NodeB == b) ||
                     (reference.View.NodeA == b && reference.View.NodeB == a)))
                    return reference.View;
            return null;
        }

        private Visual CreateVisual(PayloadState state)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.PayloadCreate);
            var lineObject = new GameObject("Payload " + state.Id + " hop", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(PathGraphic));
            var lineRect = (RectTransform)lineObject.transform;
            lineRect.SetParent(pathLayer, false);
            lineRect.anchorMin = Vector2.zero;
            lineRect.anchorMax = Vector2.one;
            lineRect.offsetMin = lineRect.offsetMax = Vector2.zero;
            PathGraphic line = lineObject.GetComponent<PathGraphic>();
            line.material = lineStyle.material;
            line.raycastTarget = false;
            line.SetActivity(0f, 0f, 0f);
            Color accent = host.Payloads.PresentationColor(state);
            TerminalMarkerStyle socket = Instantiate(socketPrefab, markerLayer, false);
            socket.name = "Payload " + state.Id + " next-hop socket";
            socket.SetMaximumDiameter(17f, .01f);
            socket.SetAccent(accent);
            PayloadBodyView traveler = Instantiate(bodyPrefab, markerLayer, false);
            traveler.name = "Payload " + state.Id + " traveler";
            traveler.Bind(state.Id, accent);
            return new Visual { Line = line, Socket = socket, Traveler = traveler };
        }

        private static void DestroyVisual(Visual visual)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.PayloadDestroy);
            Remove(visual.Line);
            Remove(visual.Socket);
            Remove(visual.Traveler);
        }

        private static void Remove(Component component)
        {
            if (component == null) return;
            if (Application.isPlaying) Destroy(component.gameObject);
            else DestroyImmediate(component.gameObject);
        }

        private void OnDisable()
        {
            foreach (Visual visual in visuals.Values) DestroyVisual(visual);
            visuals.Clear();
            layouts.Clear();
        }
    }
}
