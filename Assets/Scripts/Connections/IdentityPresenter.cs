using System;
using System.Collections.Generic;
using UnityEngine;
using Uptime.Connections.Display;

namespace Uptime.Connections
{
    // The edge solver settles line spacing once; cycling then changes only the separate pill overlay.
    public sealed class IdentityPresenter : MonoBehaviour
    {
        public struct LiveLine
        {
            public string Id;
            public string DisplayId;
            public Vector2 TargetStart;
            public Vector2 TargetEnd;
            public Vector2 VisualStart;
            public Vector2 VisualEnd;
            public Color Accent;
            public float VisibleFraction;
            public float Width;
            public bool HasPill;
            public bool ServiceDanger;
            public ConnectionDisplayState DisplayState;
            public Vector2[] TargetPoints;
            public Vector2[] VisualPoints;
            public bool Reverse;
            public bool Probed;
            public Color ProbeColor;
            public double DisplayBeats;

            public LiveLine(string id, Vector2 targetStart, Vector2 targetEnd,
                Vector2 visualStart, Vector2 visualEnd, Color accent, float visibleFraction,
                float width, bool hasPill = true, string displayId = null, bool serviceDanger = false,
                ConnectionDisplayState displayState = default, Vector2[] targetPoints = null,
                Vector2[] visualPoints = null, bool reverse = false,
                bool probed = false, Color probeColor = default, double displayBeats = 0)
            {
                Id = id;
                DisplayId = displayId ?? id;
                ServiceDanger = serviceDanger;
                DisplayState = displayState;
                TargetStart = targetStart;
                TargetEnd = targetEnd;
                VisualStart = visualStart;
                VisualEnd = visualEnd;
                Accent = accent;
                VisibleFraction = visibleFraction;
                Width = width;
                HasPill = hasPill;
                TargetPoints = targetPoints ?? new[] { targetStart, targetEnd };
                VisualPoints = visualPoints ?? new[] { visualStart, visualEnd };
                Reverse = reverse;
                Probed = probed;
                ProbeColor = probeColor;
                DisplayBeats = displayBeats;
            }
        }

        [SerializeField] private RectTransform networkArea;
        [SerializeField] private RectTransform pillLayer;
        [SerializeField] private IdentityPillView pillPrefab;
        [SerializeField] private SummaryIdentityPanel summaryPanelPrefab;
        [SerializeField, Min(0f)] private float summaryRecoverySeconds = 1.5f;
        [SerializeField, Min(0f)] private float summaryRailGap = 2f;
        [Header("Pill packing (UI pixels)")]
        [SerializeField, Min(0f)] private float minimumPillGap = 6f;
        [SerializeField, Min(4f)] private float staggerStep = 20f;
        [SerializeField, Min(0f)] private float endInset = 12f;
        [SerializeField, Min(0f)] private float pillToLineClearance = 1f;
        [Header("Identity rotation")]
        [SerializeField] private bool automaticCycling = true;
        [SerializeField, Min(0.5f)] private float automaticCycleSeconds = 2.6f;
        [SerializeField, Min(0.5f)] private float minimumDwellSeconds = 1.2f;

        private sealed class EdgeState
        {
            public PhysicalLinkView Link;
            public readonly List<LiveLine> Lines = new List<LiveLine>();
            public readonly List<IdentityPillView> Pills = new List<IdentityPillView>();
            public readonly List<string> PillIds = new List<string>();
            public IdentityPacking.Layout Layout;
            public IdentityPacking.PillBounds[] Obstacles;
            public Vector2 Start;
            public Vector2 End;
            public Vector2 PillSize;
            public float Gap;
            public float Step;
            public float Inset;
            public float Clearance;
            public float Budget;
            public float MaximumWidth;
            public float MinimumReadableWidth;
            public float MinimumGap;
            public float SourceBias;
            public float DestinationBias;
            public int Count;
            public int PillCount;
            public bool[] PillEligible;
            public int Cycle;
            public float NextCycleAt;
            public bool Seen;
            public bool WarnedNoRoom;
            public Vector2[] PathPoints;
            public float FidelityWidth;
            public readonly SummaryTransition Summary = new SummaryTransition();
            public SummaryIdentityPanel Panel;
            public SummaryPanelLayout.Plan PanelPlan;
            public int SummaryPage;
            public int SummaryVisible;
            public int SummaryTotal;
        }

        internal void PerformanceCounts(out int pills, out int summaries)
        {
            pills = summaries = 0;
            foreach (var edge in edges.Values)
            {
                pills += edge.Pills.Count;
                if (edge.Summary.Active) summaries++;
            }
        }

        private readonly Dictionary<PhysicalLinkView, EdgeState> edges =
            new Dictionary<PhysicalLinkView, EdgeState>();

        public RectTransform NetworkArea => networkArea;
        public Vector2 PillSize => pillPrefab != null ? pillPrefab.Size : Vector2.zero;
        public float MinimumPillGap => Mathf.Max(0f, minimumPillGap);
        public float StaggerStep => Mathf.Max(4f, staggerStep);
        public float EndInset => Mathf.Max(0f, endInset);
        [SerializeField, Min(2.5f), Tooltip("Minimum reference-pixel rail width retaining boundaries, body and activity at 720p.")]
        private float fullFidelityLineWidth = 8f;
        public float FullFidelityLineWidth => Mathf.Max(2.5f, fullFidelityLineWidth);
        public bool AutomaticCycling => automaticCycling;
        public string StageDiagnostic
        {
            get
            {
                var lines = new List<string>();
                foreach (EdgeState state in edges.Values)
                    if (state.Layout != null)
                        lines.Add($"{state.Link.LinkId}: {StageLetter(state.Layout.Stage)} " +
                            $"{state.Layout.Stage} " +
                            $"({state.Count} lines, {VisibleCount(state)} pills, " +
                            $"summary: {state.Layout.SummaryRequired}, active: {state.Layout.SummaryActive})");
                lines.Sort(StringComparer.Ordinal);
                return lines.Count == 0 ? "No active edge" : string.Join(" | ", lines);
            }
        }

        private static string StageLetter(IdentityPacking.ReadabilityStage stage)
        {
            switch (stage)
            {
                case IdentityPacking.ReadabilityStage.Centered: return "A";
                case IdentityPacking.ReadabilityStage.Staggered: return "B";
                case IdentityPacking.ReadabilityStage.Overlaid: return "C";
                case IdentityPacking.ReadabilityStage.Rotating: return "D";
                default: return "—";
            }
        }

        public void BeginFrame()
        {
            foreach (EdgeState state in edges.Values)
                state.Seen = false;
        }

        public IdentityPacking.Layout ResolveLayout(PhysicalLinkView link,
            int count, float maximumLineWidth, float minimumReadableLineWidth,
            float minimumLineGap)
            => ResolveLayout(link, count, maximumLineWidth, minimumReadableLineWidth,
                minimumLineGap, default(NodePortPacking.Port));

        public IdentityPacking.Layout ResolveLayout(PhysicalLinkView link,
            int count, float maximumLineWidth, float minimumReadableLineWidth,
            float minimumLineGap, NodePortPacking.Port port,
            IReadOnlyList<bool> pillEligible = null)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.IdentityLayout);
            if (link == null || networkArea == null || pillPrefab == null)
                return null;
            if (!edges.TryGetValue(link, out EdgeState state))
            {
                state = new EdgeState { Link = link };
                edges.Add(link, state);
            }
            PhysicalEdgePath edge = link.Geometry(networkArea);
            Vector2[] centerline = edge.Lane(0f, 0f, 0f, false);
            int identitySegment = edge.IsBent ? edge.LongestSegment() : 0;
            Vector2 start = centerline[identitySegment];
            Vector2 end = centerline[identitySegment + 1];
            float budget = port.Budget > 0f ? port.Budget : link.BundleWidth(networkArea);
            float sourceBias = port.Budget > 0f ? port.AtA : 0f;
            float destinationBias = port.Budget > 0f ? port.AtB : 0f;
            IdentityPacking.PillBounds[] obstacles = Obstacles(link);
            if (NeedsPlan(state, start, end, budget, count, maximumLineWidth,
                minimumReadableLineWidth, minimumLineGap, obstacles,
                sourceBias, destinationBias, pillEligible, centerline))
            {
                state.Start = start;
                state.End = end;
                state.Budget = budget;
                state.Count = count;
                state.PillEligible = new bool[count];
                state.PillCount = 0;
                for (int i = 0; i < count; i++)
                {
                    state.PillEligible[i] = pillEligible == null ||
                        i >= pillEligible.Count || pillEligible[i];
                    if (state.PillEligible[i]) state.PillCount++;
                }
                state.MaximumWidth = maximumLineWidth;
                state.MinimumReadableWidth = minimumReadableLineWidth;
                state.MinimumGap = minimumLineGap;
                state.SourceBias = sourceBias;
                state.DestinationBias = destinationBias;
                state.Obstacles = obstacles;
                state.PathPoints = (Vector2[])centerline.Clone();
                state.FidelityWidth = FullFidelityLineWidth;
                state.PillSize = PillSize;
                state.Gap = MinimumPillGap;
                state.Step = StaggerStep;
                state.Inset = EndInset;
                state.Clearance = Mathf.Max(0f, pillToLineClearance);
                Func<float, float, IdentityPacking.Lane[][]> segmentFactory = null;
                if (edge.IsBent)
                    segmentFactory = (width, gap) =>
                    {
                        var sections = new IdentityPacking.Lane[edge.SegmentCount][];
                        for (int section = 0; section < sections.Length; section++)
                            sections[section] = new IdentityPacking.Lane[count];
                        for (int lane = 0; lane < count; lane++)
                        {
                            float offset = EdgeGeometry.Offset(lane, count, width, gap);
                            Vector2[] points = edge.Lane(offset + sourceBias,
                                offset + destinationBias, 0f, false);
                            for (int section = 0; section < sections.Length; section++)
                                sections[section][lane] = new IdentityPacking.Lane("c" + (lane + 1),
                                    points[section], points[section + 1], width);
                        }
                        return sections;
                    };
                state.Layout = IdentityPacking.Solve(start, end, budget, count,
                    maximumLineWidth, minimumReadableLineWidth, minimumLineGap,
                    PillSize, MinimumPillGap,
                    StaggerStep, EndInset, state.Clearance, obstacles,
                    edge.IsBent ? (Rect?)null : EdgeGeometry.CardRect(link.NodeA, networkArea),
                    edge.IsBent ? (Rect?)null : EdgeGeometry.CardRect(link.NodeB, networkArea),
                    sourceBias, destinationBias, state.PillEligible,
                    segmentFactory, FullFidelityLineWidth);
                if (link.ResourceLabel != null)
                {
                    Vector2[] spine = link.GetTargetPoints();
                    Vector2 spineStart = spine[identitySegment];
                    Vector2 spineEnd = spine[identitySegment + 1];
                    Vector2 spineDirection = (spineEnd - spineStart).normalized;
                    Vector2 normal = new Vector2(-spineDirection.y, spineDirection.x);
                    if (normal.y < 0f) normal = -normal;
                    Vector2 midpoint = (spineStart + spineEnd) * 0.5f;
                    float occupiedEdge = 0f;
                    foreach (IdentityPacking.Lane lane in state.Layout.Lanes)
                    {
                        Vector2 span = lane.End - lane.Start;
                        float along = Vector2.Dot(span, spineDirection);
                        float t = Mathf.Abs(along) > 0.01f ?
                            Mathf.Clamp01(Vector2.Dot(midpoint - lane.Start, spineDirection) / along) : 0.5f;
                        Vector2 center = Vector2.Lerp(lane.Start, lane.End, t);
                        occupiedEdge = Mathf.Max(occupiedEdge,
                            Vector2.Dot(center - midpoint, normal));
                    }
                    float occupiedHalfWidth = occupiedEdge +
                        Mathf.Max(state.Layout.LineWidth, PillSize.y) * 0.5f;
                    float labelDistance = occupiedHalfWidth +
                        link.ResourceLabel.rect.height * 0.5f + MinimumPillGap;
                    // Biased paths may put a staggered pill near the fixed link
                    // midpoint even when its lane center clears the label.
                    for (int attempt = 0; attempt < 80; attempt++)
                    {
                        link.GetTargetLabelPose(labelDistance, out Vector2 labelCenter,
                            out Vector2 labelDirection);
                        var labelBounds = new IdentityPacking.PillBounds(labelCenter,
                            labelDirection, link.ResourceLabel.rect.size);
                        bool blocked = false;
                        foreach (List<IdentityPacking.Placement> cycle in state.Layout.Schedule)
                            foreach (IdentityPacking.Placement placement in cycle)
                                blocked |= IdentityPacking.Intersects(labelBounds,
                                    placement.Bounds, MinimumPillGap);
                        if (!blocked) break;
                        labelDistance += 4f;
                    }
                    link.SetOccupiedLabelOffset(labelDistance);
                }
                state.Cycle = 0;
                state.NextCycleAt = Clock() + Dwell(state);
                if (state.Layout.Stage == IdentityPacking.ReadabilityStage.Unavailable &&
                    !state.WarnedNoRoom)
                {
                    Debug.LogWarning($"No full-size identity pill fits on {link.LinkId}.", link);
                    state.WarnedNoRoom = true;
                }
                else if (state.Layout.Stage != IdentityPacking.ReadabilityStage.Unavailable)
                    state.WarnedNoRoom = false;
            }
            bool active = state.Summary.Update(state.Layout.SummaryRequired ==
                IdentityPacking.SummaryCause.None, Clock(), summaryRecoverySeconds);
            state.Layout.SummaryActive = active;
            state.Layout.RenderGap = active ? Mathf.Max(0f, summaryRailGap) : state.Layout.LineGap;
            state.Layout.RenderLineWidth = active ? Mathf.Max(.5f,
                Mathf.Min(maximumLineWidth, (budget - (count - 1) * state.Layout.RenderGap) /
                    Mathf.Max(1, count))) : state.Layout.LineWidth;
            return state.Layout;
        }

        public void PresentEdge(PhysicalLinkView link, List<LiveLine> liveLines)
        {
            if (link == null || liveLines == null || liveLines.Count == 0 ||
                networkArea == null || pillLayer == null || pillPrefab == null)
                return;
            if (!edges.TryGetValue(link, out EdgeState state) || state.Layout == null)
                return;
            state.Seen = true;
            state.Lines.Clear();
            state.Lines.AddRange(liveLines);
            bool idsChanged = state.PillIds.Count != state.Lines.Count;
            if (!idsChanged)
                for (int i = 0; i < state.Lines.Count; i++)
                    if (state.PillIds[i] != state.Lines[i].Id ||
                        (state.Pills[i] != null) != state.Lines[i].HasPill)
                    {
                        idsChanged = true;
                        break;
                    }
            if (idsChanged)
            {
                var old = new Dictionary<string, IdentityPillView>();
                for (int i = 0; i < state.PillIds.Count; i++)
                    if (state.Pills[i] != null)
                        old.Add(state.PillIds[i], state.Pills[i]);
                state.Pills.Clear();
                state.PillIds.Clear();
                foreach (LiveLine line in state.Lines)
                {
                    IdentityPillView pill = null;
                    if (line.HasPill && !old.TryGetValue(line.Id, out pill))
                    {
                        pill = Instantiate(pillPrefab, pillLayer, false);
                        if (!Application.isPlaying)
                            pill.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
                    }
                    else if (line.HasPill)
                        old.Remove(line.Id);
                    if (pill != null)
                    {
                        pill.name = $"{link.LinkId} identity {line.Id}";
                        pill.Bind(line.DisplayId, line.Accent);
                    }
                    state.Pills.Add(pill);
                    state.PillIds.Add(line.Id);
                }
                foreach (IdentityPillView pill in old.Values)
                    DestroyView(pill.gameObject);
            }
            for (int i = 0; i < state.Pills.Count; i++)
            {
                state.Pills[i]?.SetDisplayedId(state.Lines[i].DisplayId);
                state.Pills[i]?.SetServiceDanger(state.Lines[i].ServiceDanger);
                if (state.Layout.SummaryActive)
                    state.Pills[i]?.SetSummaryDisplay(state.Lines[i].DisplayState,
                        state.Lines[i].DisplayBeats, state.Lines[i].Probed,
                        state.Lines[i].ProbeColor);
                else
                    state.Pills[i]?.SetDisplayState(state.Lines[i].DisplayState);
            }
            if (!state.Layout.SummaryActive)
            {
                if (state.Panel != null) state.Panel.gameObject.SetActive(false);
                foreach (IdentityPillView pill in state.Pills)
                    if (pill != null && pill.transform.parent != pillLayer)
                        pill.transform.SetParent(pillLayer, false);
                Apply(state);
            }
        }

        public void EndFrame()
        {
            var placedPanels = new List<Rect>();
            var summaryEdges = new List<EdgeState>();
            foreach (EdgeState state in edges.Values)
                if (state.Seen && state.Layout != null && state.Layout.SummaryActive)
                    summaryEdges.Add(state);
            summaryEdges.Sort((a, b) => string.CompareOrdinal(a.Link.LinkId, b.Link.LinkId));
            foreach (EdgeState state in summaryEdges)
                ApplySummary(state, placedPanels);
            var removed = new List<PhysicalLinkView>();
            foreach (KeyValuePair<PhysicalLinkView, EdgeState> pair in edges)
                if (!pair.Value.Seen)
                    removed.Add(pair.Key);
            foreach (PhysicalLinkView link in removed)
            {
                foreach (IdentityPillView pill in edges[link].Pills)
                    if (pill != null)
                        DestroyView(pill.gameObject);
                if (edges[link].Panel != null)
                    DestroyView(edges[link].Panel.gameObject);
                link.ClearOccupiedLabelOffset();
                edges.Remove(link);
            }
        }

        private void Update()
        {
            if (Application.isPlaying)
                Tick();
        }

        public void Tick()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.IdentityTick);
            if (!automaticCycling)
                return;
            float now = Clock();
            foreach (EdgeState state in edges.Values)
            {
                if (state.Layout == null || now < state.NextCycleAt)
                    continue;
                if (state.Layout.SummaryActive && state.SummaryVisible < state.SummaryTotal)
                {
                    state.SummaryPage++;
                    state.NextCycleAt = now + Dwell(state);
                    ApplySummary(state, null);
                }
                else if (state.Layout.Schedule.Count > 1)
                    Advance(state, now);
            }
        }

        public void CycleCongestedEdges()
        {
            float now = Clock();
            foreach (EdgeState state in edges.Values)
                if (state.Layout != null)
                {
                    if (state.Layout.SummaryActive && state.SummaryVisible < state.SummaryTotal)
                    {
                        state.SummaryPage++;
                        state.NextCycleAt = now + Dwell(state);
                        ApplySummary(state, null);
                    }
                    else if (state.Layout.Schedule.Count > 1) Advance(state, now);
                }
        }

        private void Advance(EdgeState state, float now)
        {
            state.Cycle = (state.Cycle + 1) % state.Layout.Schedule.Count;
            state.NextCycleAt = now + Dwell(state);
            Apply(state);
        }

        private float Dwell(EdgeState state)
        {
            int visible = Mathf.Max(1, VisibleCount(state));
            float density = Mathf.Max(1f, (float)state.PillCount / visible);
            return Mathf.Max(minimumDwellSeconds, automaticCycleSeconds / Mathf.Sqrt(density));
        }

        private static int VisibleCount(EdgeState state) =>
            state.Layout != null && state.Layout.Schedule.Count > 0 ?
                state.Layout.Schedule[state.Cycle].Count : 0;

        private void ApplySummary(EdgeState state, List<Rect> placedPanels)
        {
            if (summaryPanelPrefab == null)
            {
                Apply(state);
                return;
            }
            if (state.Panel == null)
            {
                state.Panel = Instantiate(summaryPanelPrefab, pillLayer, false);
                state.Panel.name = state.Link.LinkId + " summary identities";
                if (!Application.isPlaying)
                    state.Panel.gameObject.hideFlags = HideFlags.DontSaveInEditor |
                        HideFlags.DontSaveInBuild;
                Canvas canvas = state.Panel.GetComponentInParent<Canvas>();
                if (canvas != null)
                    canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord2;
            }
            state.Panel.gameObject.SetActive(true);
            var eligible = new List<int>();
            for (int i = 0; i < state.Lines.Count; i++)
                if (state.Pills[i] != null && state.Lines[i].VisibleFraction > 0f)
                    eligible.Add(i);
            state.SummaryTotal = eligible.Count;
            if (eligible.Count == 0)
            {
                state.SummaryVisible = 0;
                state.Panel.gameObject.SetActive(false);
                foreach (IdentityPillView pill in state.Pills)
                    if (pill != null) pill.gameObject.SetActive(false);
                return;
            }
            Vector2[] path = state.Link.GetTargetPoints();
            bool bent = path.Length > 2;
            Vector2 anchor = bent ? path[1] : (path[0] + path[1]) * .5f;
            Vector2 along = (path[1] - path[0]).normalized;
            var nodes = new List<Rect>();
            foreach (NodeView node in networkArea.GetComponentsInChildren<NodeView>(true))
                if (node.gameObject.activeInHierarchy)
                    nodes.Add(RectFor(node.transform));
            var corridors = new List<Rect>();
            foreach (EdgeState other in edges.Values)
            {
                if (other == state || !other.Seen || other.PathPoints == null) continue;
                for (int i = 0; i + 1 < other.PathPoints.Length; i++)
                {
                    Vector2 a = other.PathPoints[i], b = other.PathPoints[i + 1];
                    corridors.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 9f,
                        Mathf.Min(a.y, b.y) - 9f, Mathf.Max(a.x, b.x) + 9f,
                        Mathf.Max(a.y, b.y) + 9f));
                }
            }
            Rect? label = state.Link.ResourceLabel != null ?
                RectFor(state.Link.ResourceLabel.transform) : (Rect?)null;
            SummaryPanelLayout.Plan plan = SummaryPanelLayout.Choose(anchor, along, bent,
                Mathf.Max(1, eligible.Count), state.PillSize, networkArea.rect,
                nodes, placedPanels, corridors, label, state.PanelPlan.Columns);
            state.PanelPlan = plan;
            state.SummaryVisible = Mathf.Min(eligible.Count, plan.Capacity);
            state.Panel.SetLayout(plan.Center, plan.Size);
            bool probed = false;
            foreach (int index in eligible) probed |= state.Lines[index].Probed;
            state.Panel.Bind(state.Link.LinkId, probed, state.SummaryVisible, eligible.Count);
            if (placedPanels != null) placedPanels.Add(plan.Bounds);
            int offset = eligible.Count > 0 ?
                (state.SummaryPage * Mathf.Max(1, plan.Capacity)) % eligible.Count : 0;
            for (int i = 0; i < state.Pills.Count; i++)
            {
                IdentityPillView pill = state.Pills[i];
                if (pill == null) continue;
                int rank = eligible.IndexOf(i);
                int slot = rank < 0 || eligible.Count == 0 ? -1 :
                    (rank - offset + eligible.Count) % eligible.Count;
                bool visible = slot >= 0 && slot < plan.Capacity;
                if (pill.transform.parent != state.Panel.Content)
                    pill.transform.SetParent(state.Panel.Content, false);
                pill.gameObject.SetActive(visible);
                if (visible)
                {
                    pill.SetPose(SummaryPanelLayout.Slot(slot, plan, state.PillSize),
                        Vector2.right);
                    pill.SetAccentColor(state.Lines[i].Accent);
                }
            }
        }

        private Rect RectFor(Transform target)
        {
            var corners = new Vector3[4];
            ((RectTransform)target).GetWorldCorners(corners);
            Vector2 a = networkArea.InverseTransformPoint(corners[0]);
            float left = a.x, right = a.x, bottom = a.y, top = a.y;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 point = networkArea.InverseTransformPoint(corners[i]);
                left = Mathf.Min(left, point.x);
                right = Mathf.Max(right, point.x);
                bottom = Mathf.Min(bottom, point.y);
                top = Mathf.Max(top, point.y);
            }
            return Rect.MinMaxRect(left, bottom, right, top);
        }

        private void Apply(EdgeState state)
        {
            if (state.Layout == null || state.Layout.Schedule.Count == 0)
            {
                foreach (IdentityPillView pill in state.Pills)
                    if (pill != null)
                        pill.gameObject.SetActive(false);
                return;
            }
            List<IdentityPacking.Placement> visible = state.Layout.Schedule[state.Cycle];
            var displayed = new List<IdentityPacking.Placement>();
            int sectionCount = state.Layout.Segments.Length;
            var visualPoints = new Vector2[state.Lines.Count][];
            for (int lane = 0; lane < state.Lines.Count; lane++)
            {
                LiveLine line = state.Lines[lane];
                if (line.VisualPoints != null && line.VisualPoints.Length == sectionCount + 1)
                    visualPoints[lane] = line.VisualPoints;
                else
                {
                    var reconstructed = new Vector2[sectionCount + 1];
                    reconstructed[0] = state.Layout.Segments[0][lane].Start;
                    for (int section = 0; section < sectionCount; section++)
                        reconstructed[section + 1] = state.Layout.Segments[section][lane].End;
                    if (line.Reverse) Array.Reverse(reconstructed);
                    visualPoints[lane] = reconstructed;
                }
            }
            var visualSections = new IdentityPacking.Lane[sectionCount][];
            for (int section = 0; section < sectionCount; section++)
            {
                visualSections[section] = new IdentityPacking.Lane[state.Lines.Count];
                for (int lane = 0; lane < state.Lines.Count; lane++)
                {
                    LiveLine line = state.Lines[lane];
                    int index = line.Reverse ? sectionCount - 1 - section : section;
                    Vector2[] points = visualPoints[lane];
                    visualSections[section][lane] = new IdentityPacking.Lane(line.Id,
                        points[index], points[index + 1], line.Width);
                }
            }
            bool avoidLines = state.Layout.Stage == IdentityPacking.ReadabilityStage.Centered ||
                state.Layout.Stage == IdentityPacking.ReadabilityStage.Staggered;
            for (int i = 0; i < state.Pills.Count; i++)
            {
                if (state.Pills[i] == null) continue;
                bool selected = false;
                float fraction = 0f;
                int section = 0;
                foreach (IdentityPacking.Placement placement in visible)
                    if (placement.LaneIndex == i)
                    {
                        selected = true;
                        fraction = placement.Fraction;
                        section = placement.SegmentIndex;
                        break;
                    }
                LiveLine line = state.Lines[i];
                int routeSection = line.Reverse ? sectionCount - 1 - section : section;
                float routeFraction = line.Reverse ? 1f - fraction : fraction;
                Vector2[] visual = visualPoints[i];
                float length = Vector2.Distance(visual[routeSection], visual[routeSection + 1]);
                float before = 0f;
                for (int prior = 0; prior < routeSection; prior++)
                    before += Vector2.Distance(visual[prior], visual[prior + 1]);
                bool show = selected && length > .01f &&
                    PhysicalEdgePath.Length(visual) * line.VisibleFraction + .001f >=
                    before + routeFraction * length + state.PillSize.x * .5f;
                IdentityPillView pill = state.Pills[i];
                IdentityPacking.PillBounds bounds =
                    IdentityPacking.Bounds(visualSections[section][i], routeFraction,
                        state.PillSize);
                if (show)
                    show = IdentityPacking.CanShowSegmented(bounds, i, section,
                        visualSections, displayed, state.Obstacles, state.Gap,
                        avoidLines, state.Clearance);
                if (pill.gameObject.activeSelf != show)
                    pill.gameObject.SetActive(show);
                if (show)
                {
                    displayed.Add(new IdentityPacking.Placement(i, fraction, bounds, section));
                    pill.SetPose(bounds.Center, bounds.Along);
                    pill.SetAccentColor(line.Accent);
                }
            }
        }

        private bool NeedsPlan(EdgeState state, Vector2 start, Vector2 end, float budget,
            int count, float maximumLineWidth, float minimumReadableLineWidth,
            float minimumLineGap, IdentityPacking.PillBounds[] obstacles,
            float sourceBias, float destinationBias,
            IReadOnlyList<bool> pillEligible, Vector2[] centerline)
        {
            if (state.Layout == null || state.Count != count || state.PillSize != PillSize ||
                (state.Start - start).sqrMagnitude > 0.25f ||
                (state.End - end).sqrMagnitude > 0.25f ||
                !Mathf.Approximately(state.Budget, budget) ||
                !Mathf.Approximately(state.MaximumWidth, maximumLineWidth) ||
                !Mathf.Approximately(state.MinimumReadableWidth, minimumReadableLineWidth) ||
                !Mathf.Approximately(state.FidelityWidth, FullFidelityLineWidth) ||
                !Mathf.Approximately(state.MinimumGap, minimumLineGap) ||
                !Mathf.Approximately(state.SourceBias, sourceBias) ||
                !Mathf.Approximately(state.DestinationBias, destinationBias) ||
                !Mathf.Approximately(state.Gap, MinimumPillGap) ||
                !Mathf.Approximately(state.Step, StaggerStep) || !Mathf.Approximately(state.Inset, EndInset) ||
                !Mathf.Approximately(state.Clearance, Mathf.Max(0f, pillToLineClearance)) ||
                state.Obstacles == null || state.Obstacles.Length != obstacles.Length ||
                state.PathPoints == null || state.PathPoints.Length != centerline.Length)
                return true;
            for (int i = 0; i < centerline.Length; i++)
                if ((state.PathPoints[i] - centerline[i]).sqrMagnitude > .25f)
                    return true;
            if (state.PillEligible == null || state.PillEligible.Length != count)
                return true;
            for (int i = 0; i < count; i++)
                if (state.PillEligible[i] != (pillEligible == null ||
                    i >= pillEligible.Count || pillEligible[i])) return true;
            for (int i = 0; i < obstacles.Length; i++)
                if ((state.Obstacles[i].Center - obstacles[i].Center).sqrMagnitude > 0.25f ||
                    (state.Obstacles[i].HalfSize - obstacles[i].HalfSize).sqrMagnitude > 0.25f ||
                    (state.Obstacles[i].Along - obstacles[i].Along).sqrMagnitude > 0.0001f)
                    return true;
            return false;
        }

        private IdentityPacking.PillBounds[] Obstacles(PhysicalLinkView link)
        {
            // The midpoint label moves outside the occupied bundle after pill packing.
            return new[] { Bounds(link.NodeA.transform), Bounds(link.NodeB.transform) };
        }

        private IdentityPacking.PillBounds Bounds(Transform target)
        {
            var corners = new Vector3[4];
            ((RectTransform)target).GetWorldCorners(corners);
            Vector2 bottomLeft = networkArea.InverseTransformPoint(corners[0]);
            Vector2 topLeft = networkArea.InverseTransformPoint(corners[1]);
            Vector2 topRight = networkArea.InverseTransformPoint(corners[2]);
            Vector2 bottomRight = networkArea.InverseTransformPoint(corners[3]);
            return new IdentityPacking.PillBounds(
                (bottomLeft + topRight) * 0.5f, bottomRight - bottomLeft,
                new Vector2(Vector2.Distance(bottomLeft, bottomRight),
                    Vector2.Distance(bottomLeft, topLeft)));
        }

        private static float Clock() => Time.realtimeSinceStartup;

        private static void DestroyView(GameObject view)
        {
            view.SetActive(false);
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(view);
            else
                UnityEngine.Object.DestroyImmediate(view);
        }

        private void OnDisable()
        {
            foreach (EdgeState state in edges.Values)
            {
                if (state.Link != null)
                    state.Link.ClearOccupiedLabelOffset();
                foreach (IdentityPillView pill in state.Pills)
                    if (pill != null)
                        DestroyView(pill.gameObject);
                if (state.Panel != null) DestroyView(state.Panel.gameObject);
            }
            edges.Clear();
        }
    }
}
