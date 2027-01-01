using System;
using System.Collections.Generic;
using UnityEngine;
using Uptime.Connections.Display;

namespace Uptime.Connections
{
    [DefaultExecutionOrder(-100)]
    public sealed class LogicalPathPresenter : MonoBehaviour
    {
        private const float ProbeSidePadding = 14f;
        [SerializeField] private RectTransform networkArea;
        [SerializeField] private RectTransform pathLayer;
        [SerializeField] private RectTransform markerLayer;
        [SerializeField] private LogicalPathView pathPrefab;
        [SerializeField] private ConnectionGameplayDisplay connectionDisplay;
        [SerializeField] private PathGraphic geometryPreviewPathPrefab;
        [SerializeField] private RectTransform probeRegionPrefab;
        [SerializeField] private Color probeHostileColor = new Color(1f, 0.11f, 0.16f, 1f);
        [SerializeField] private Color probeBenignColor = new Color(0.55f, 0.62f, 0.65f, 1f);
        [SerializeField] private IdentityPresenter identityPresenter;
        [SerializeField] private PayloadDirector payloadDirector;
        [SerializeField] private PayloadPresenter payloadPresenter;
        [SerializeField] private WormDirector wormDirector;
        [SerializeField] private WormPresenter wormPresenter;
        [SerializeField] private ConnectionIdentityPalette identityPalette = new ConnectionIdentityPalette();
        [Header("Logical line geometry (UI pixels)")]
        [SerializeField, Min(0.1f)] private float maxLineWidth = 12f;
        [SerializeField, Min(0f)] private float minLineGap = 3f;
        [SerializeField, Min(0.1f), Tooltip("Technical line minimum. IdentityPresenter owns the full-fidelity summary threshold.")]
        private float minLineWidth = 2.5f;
        [SerializeField] private bool adaptiveNodePorts;

        private LogicalConnectionState[] connections;
        private readonly Dictionary<LogicalConnectionState, LogicalPathView> views =
            new Dictionary<LogicalConnectionState, LogicalPathView>();
        private readonly HashSet<PhysicalLinkView> warnedLinks = new HashSet<PhysicalLinkView>();
        private readonly HashSet<PhysicalLinkView> positionedLinks = new HashSet<PhysicalLinkView>();
        private readonly RouteLaneOrder laneOrder = new RouteLaneOrder();
        private bool previewMode;
        private PhysicalLinkView probedLink;
        private RectTransform probeRegion;
        private readonly List<RectTransform> extraProbeRegions = new List<RectTransform>();
        private float probeHalfWidth;

        public RectTransform NetworkArea => networkArea;
        internal int PerformanceSolveCount => laneOrder.SolveCount;
        public RectTransform PathLayer => pathLayer;
        public RectTransform MarkerLayer => markerLayer;
        // Legacy template for geometry-only preview/study tools, not the gameplay renderer.
        public PathGraphic PathGraphicPrefab => geometryPreviewPathPrefab != null ? geometryPreviewPathPrefab : pathPrefab != null ? pathPrefab.GetComponent<PathGraphic>() : null;
        public float MaxLineWidth => Mathf.Max(0.1f, maxLineWidth);
        public float MinLineGap => Mathf.Max(0f, minLineGap);
        public float MinLineWidth => Mathf.Max(0.1f, minLineWidth);
        public ConnectionIdentityPalette IdentityPalette
        {
            get { identityPalette.UseStyle(connectionDisplay != null ? connectionDisplay.style : null); return identityPalette; }
        }
        public void RefreshLayouts() => UpdateLayouts();

        public void SetProbe(PhysicalLinkView link, bool fadeOut = false)
        {
            bool changed = probedLink != link;
            if (changed) probeHalfWidth = 0f;
            probedLink = link;
            if (link != null && probeRegion == null && probeRegionPrefab != null && networkArea != null)
            {
                probeRegion = Instantiate(probeRegionPrefab, networkArea, false);
                probeRegion.name = "Probe X-ray " + link.LinkId;
            }
            if (probeRegion != null)
            {
                ProbeRegionGraphic graphic = probeRegion.GetComponent<ProbeRegionGraphic>();
                if (link != null)
                {
                    probeRegion.gameObject.SetActive(!previewMode);
                    if (changed) graphic?.BeginActivation();
                }
                else if (fadeOut && !previewMode && graphic != null)
                    graphic.BeginShutdown();
                else if (graphic != null)
                    graphic.HideImmediately();
                else probeRegion.gameObject.SetActive(false);
            }
            foreach (RectTransform region in extraProbeRegions)
            {
                if (region == null) continue;
                ProbeRegionGraphic graphic = region.GetComponent<ProbeRegionGraphic>();
                if (link != null)
                { region.gameObject.SetActive(!previewMode); if (changed) graphic?.BeginActivation(); }
                else if (fadeOut && !previewMode && graphic != null) graphic.BeginShutdown();
                else if (graphic != null) graphic.HideImmediately();
                else region.gameObject.SetActive(false);
            }
            if (link == null)
                foreach (LogicalPathView view in views.Values)
                    if (view != null) view.SetProbe(-1, Vector2.zero, Vector2.right,
                        Vector2.zero, Color.clear);
        }

        public void SetPreviewMode(bool enabled)
        {
            if (previewMode == enabled)
                return;
            previewMode = enabled;
            if (probeRegion != null)
            {
                ProbeRegionGraphic graphic = probeRegion.GetComponent<ProbeRegionGraphic>();
                if (enabled && graphic?.IsShuttingDown == true)
                    graphic.HideImmediately();
                else probeRegion.gameObject.SetActive(!enabled && (probedLink != null ||
                    graphic?.IsShuttingDown == true));
            }
            foreach (RectTransform region in extraProbeRegions)
            {
                if (region == null) continue;
                ProbeRegionGraphic graphic = region.GetComponent<ProbeRegionGraphic>();
                if (enabled && graphic?.IsShuttingDown == true) graphic.HideImmediately();
                else region.gameObject.SetActive(!enabled && (probedLink != null || graphic?.IsShuttingDown == true));
            }
            foreach (LogicalPathView view in views.Values)
                if (view != null)
                    view.SetPresentationActive(!enabled);
            if (enabled && identityPresenter != null)
            {
                identityPresenter.BeginFrame();
                identityPresenter.EndFrame();
            }
            if (enabled) ClearPhysicalPositions();
        }

        public void Bind(LogicalConnectionState[] states)
        {
            if (networkArea == null || pathLayer == null || pathPrefab == null)
                return;
            foreach (LogicalPathView oldView in views.Values)
                if (oldView != null)
                {
                    oldView.Destroyed -= OnPathDestroyed;
                    oldView.ReleaseTerminalMarker();
                    Destroy(oldView.gameObject);
                }
            views.Clear();
            ClearPhysicalPositions();
            warnedLinks.Clear();
            laneOrder.Clear();
            IdentityPalette.Reset();
            connections = states;
            foreach (LogicalConnectionState connection in connections)
            {
                LogicalPathView view = Instantiate(pathPrefab, pathLayer, false);
                view.name = "Logical path " + connection.ConnectionId;
                view.Bind(connection, networkArea, markerLayer, connectionDisplay);
                view.Destroyed += OnPathDestroyed;
                view.SetPresentationActive(!previewMode);
                views.Add(connection, view);
            }
            RequestLayouts();
        }

        public void Add(LogicalConnectionState state)
        {
            if (state == null || views.ContainsKey(state)) return;
            var next = new List<LogicalConnectionState>(connections ?? Array.Empty<LogicalConnectionState>()) { state };
            connections = next.ToArray();
            if (networkArea == null || pathLayer == null || pathPrefab == null) return;
            LogicalPathView view = Instantiate(pathPrefab, pathLayer, false);
            view.name = "Logical path " + state.ConnectionId;
            view.Bind(state, networkArea, markerLayer, connectionDisplay);
            view.Destroyed += OnPathDestroyed;
            view.SetPresentationActive(!previewMode);
            views.Add(state, view);
            RequestLayouts();
        }

        public void Suspend(LogicalConnectionState state)
        {
            var live = new List<LogicalConnectionState>(connections ?? Array.Empty<LogicalConnectionState>()); live.Remove(state); connections = live.ToArray();
            if (views.TryGetValue(state, out var view))
            {
                view.Destroyed -= OnPathDestroyed; view.ReleaseTerminalMarker(); views.Remove(state);
                Destroy(view.gameObject);
            }
            RequestLayouts();
        }

        public void Retire(LogicalConnectionState state)
        {
            if (connections == null) return;
            if (views.TryGetValue(state, out var retiring) && (retiring.UsesSharedDisplay || !state.IsNormalDeparture))
                return; // Retired models stay complete; reserve visual lanes/IDs only until the departure ends.
            var next = new List<LogicalConnectionState>(connections);
            next.Remove(state);
            connections = next.ToArray();
            // The view keeps its state through its own departure animation.
            views.Remove(state);
            RequestLayouts();
        }

        private void OnPathDestroyed(LogicalConnectionState state)
        {
            identityPalette.Release(state);
            views.Remove(state);
            if (connections != null)
            {
                var next = new List<LogicalConnectionState>(connections);
                next.Remove(state);
                connections = next.ToArray();
                RequestLayouts();
            }
        }

        // Mutation callbacks can arrive in a burst (including destruction callbacks).
        // Runtime LateUpdate runs before link/path/Payload/Worm geometry and flushes
        // once for the current membership. Editor/explicit RefreshLayouts stays immediate.
        private void RequestLayouts()
        {
            if (!Application.isPlaying) UpdateLayouts();
        }

        private void LateUpdate()
        {
            if (connections != null && !previewMode)
                UpdateLayouts();
        }

        // Recompute from active presentation state. Pending and departing paths hold no lane.
        private void UpdateLayouts()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.Layout);
            if (PerformanceProbe.SuppressLayout || previewMode || connections == null)
                return;
            var routes = new List<RouteLaneOrder.Route>();
            foreach (LogicalConnectionState connection in connections)
            {
                if (!connection.IsLive &&
                    !(connection.IsComplete && (!connection.IsNormalDeparture || views[connection].UsesSharedDisplay)))
                    continue;
                views[connection].RefreshOperationRoute();
                Color accent = identityPalette.Assign(connection);
                views[connection].SetIdentityColor(accent);
                views[connection].SetIdentitySlot(identityPalette.AssignSlot(connection));
                var nodes = new NodeView[views[connection].PresentationRoute.Length];
                var links = new PhysicalLinkView[views[connection].PresentationLinks.Length];
                for (int i = 0; i < nodes.Length; i++)
                    nodes[i] = views[connection].PresentationRoute[i].Node;
                for (int i = 0; i < links.Length; i++)
                    links[i] = views[connection].PresentationLinks[i].View;
                routes.Add(new RouteLaneOrder.Route(connection.ConnectionId, nodes, links));
            }
            var payloadLinks = new Dictionary<PayloadState, PhysicalLinkView>();
            var pilllessIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (payloadDirector != null)
                foreach (PayloadState payload in payloadDirector.Payloads)
                {
                    if (payload.Phase == PayloadPhase.Resolved) continue;
                    PhysicalLinkView link = null;
                    foreach (PhysicalLinkReference reference in payloadDirector.Host.PhysicalLinks)
                        if (reference?.View != null &&
                            (reference.View.NodeA == payload.CurrentNode &&
                             reference.View.NodeB == payload.NextNode ||
                             reference.View.NodeB == payload.CurrentNode &&
                             reference.View.NodeA == payload.NextNode))
                        { link = reference.View; break; }
                    if (link == null) continue;
                    payloadLinks.Add(payload, link);
                    pilllessIds.Add(payload.Id);
                    routes.Add(new RouteLaneOrder.Route(payload.Id,
                        new[] { payload.CurrentNode, payload.NextNode }, new[] { link }));
                }
            var wormLinks = new Dictionary<WormBranch, PhysicalLinkView>();
            if (wormDirector != null)
                foreach (WormOutbreak outbreak in wormDirector.Outbreaks)
                    foreach (WormBranch branch in outbreak.Branches)
                    {
                        if (!branch.HasHop || branch.Link == null) continue;
                        wormLinks.Add(branch, branch.Link);
                        pilllessIds.Add(branch.Id);
                        routes.Add(new RouteLaneOrder.Route(branch.Id,
                            new[] { branch.CurrentNode, branch.NextNode },
                            new[] { branch.Link }));
                    }
            laneOrder.Update(routes, networkArea);

            var portCounts = new Dictionary<PhysicalLinkView, int>();
            foreach (KeyValuePair<PhysicalLinkView, List<string>> entry in laneOrder.Orders)
                portCounts[entry.Key] = entry.Value.Count;
            Dictionary<PhysicalLinkView, NodePortPacking.Port> ports = adaptiveNodePorts ?
                NodePortPacking.Plan(portCounts, networkArea, maxLineWidth, minLineGap) :
                new Dictionary<PhysicalLinkView, NodePortPacking.Port>();
            float relayoutSeconds = pathPrefab.RelayoutSeconds;
            var departedLinks = new List<PhysicalLinkView>();
            foreach (PhysicalLinkView link in positionedLinks)
                if (!portCounts.ContainsKey(link)) departedLinks.Add(link);
            foreach (PhysicalLinkView link in departedLinks)
            {
                if (link != null) link.ClearAttachmentOffsets(relayoutSeconds);
                positionedLinks.Remove(link);
            }
            foreach (PhysicalLinkView link in portCounts.Keys)
            {
                ports.TryGetValue(link, out NodePortPacking.Port port);
                link.SetAttachmentOffsets(port.AtA, port.AtB, relayoutSeconds);
                positionedLinks.Add(link);
            }

            var layouts = new Dictionary<PhysicalLinkView,
                IdentityPacking.Layout>();
            if (identityPresenter != null)
                foreach (KeyValuePair<PhysicalLinkView, List<string>> entry in laneOrder.Orders)
                {
                    ports.TryGetValue(entry.Key, out NodePortPacking.Port port);
                    var pillEligible = new bool[entry.Value.Count];
                    for (int i = 0; i < pillEligible.Length; i++)
                        pillEligible[i] = !pilllessIds.Contains(entry.Value[i]);
                    layouts.Add(entry.Key, identityPresenter.ResolveLayout(entry.Key,
                        entry.Value.Count, maxLineWidth, minLineWidth, minLineGap, port,
                        pillEligible));
                }

            var currentlyOverflowed = new HashSet<PhysicalLinkView>();
            var identitiesByLink = new Dictionary<PhysicalLinkView,
                List<IdentityPresenter.LiveLine>>();
            if (identityPresenter != null)
                identityPresenter.BeginFrame();
            foreach (LogicalConnectionState connection in connections)
            {
                if (!connection.IsLive &&
                    !(connection.IsComplete && (!connection.IsNormalDeparture || views[connection].UsesSharedDisplay)))
                    continue;
                Color accent = identityPalette.Assign(connection);
                float[] starts = new float[views[connection].PresentationLinks.Length];
                float[] ends = new float[starts.Length];
                float[] widths = new float[starts.Length];
                bool[] summaryLinks = new bool[starts.Length];
                float maximumSocketDiameter = float.PositiveInfinity;
                for (int edge = 0; edge < starts.Length; edge++)
                {
                    PhysicalLinkReference link = views[connection].PresentationLinks[edge];
                    PhysicalLinkView linkView = link.View;
                    List<string> users = laneOrder.Orders[linkView];
                    ports.TryGetValue(linkView, out NodePortPacking.Port port);
                    float budget = port.Budget > 0f ? port.Budget : linkView.BundleWidth(networkArea);
                    layouts.TryGetValue(linkView, out IdentityPacking.Layout layout);
                    float width = layout != null ? layout.RenderLineWidth :
                        EdgeGeometry.LineWidth(budget, users.Count, minLineGap, maxLineWidth);
                    float gap = layout != null ? layout.RenderGap : minLineGap;
                    summaryLinks[edge] = layout != null && layout.SummaryActive;
                    if (edge == starts.Length - 1 && users.Count > 1)
                        maximumSocketDiameter = Mathf.Max(12f, width + gap - 2f);
                    float offset = EdgeGeometry.Offset(users.IndexOf(connection.ConnectionId),
                        users.Count, width, gap);
                    // The lane is stable in the physical edge's A-to-B frame, including reverse routes.
                    bool forward = views[connection].PresentationRoute[edge].Node == linkView.NodeA;
                    float sign = forward ? 1f : -1f;
                    starts[edge] = sign * (offset + (forward ? port.AtA : port.AtB));
                    ends[edge] = sign * (offset + (forward ? port.AtB : port.AtA));
                    widths[edge] = width;
                    if (identityPresenter != null)
                    {
                        NodeView routeA = views[connection].PresentationRoute[edge].Node;
                        NodeView routeB = views[connection].PresentationRoute[edge + 1].Node;
                        PhysicalEdgePath geometry = linkView.Geometry(networkArea);
                        Vector2[] targetPoints = geometry.LaneFrom(routeA, starts[edge],
                            ends[edge], 0f, false);
                        int identitySegment = geometry.LongestSegment();
                        if (routeA == linkView.NodeB)
                            identitySegment = geometry.SegmentCount - 1 - identitySegment;
                        Vector2 targetStart = targetPoints[identitySegment];
                        Vector2 targetEnd = targetPoints[identitySegment + 1];
                        bool hasVisual = views[connection].TryGetVisualLane(edge,
                            out Vector2[] visualPoints, out float visibleFraction, out _);
                        Vector2 visualStart = targetStart, visualEnd = targetEnd;
                        if (hasVisual)
                        {
                            visualStart = visualPoints[identitySegment];
                            visualEnd = visualPoints[identitySegment + 1];
                        }
                        if (!hasVisual)
                        {
                            visualStart = targetStart;
                            visualEnd = targetEnd;
                            visualPoints = targetPoints;
                        }
                        if (!identitiesByLink.TryGetValue(linkView,
                            out List<IdentityPresenter.LiveLine> lines))
                        {
                            lines = new List<IdentityPresenter.LiveLine>();
                            identitiesByLink.Add(linkView, lines);
                        }
                        lines.Add(new IdentityPresenter.LiveLine(connection.ConnectionId,
                            targetStart, targetEnd, visualStart, visualEnd,
                            views[connection].DisplayAccent, visibleFraction,
                            width, displayId: (connection.SchedulerControlled ? "~" : "") + connection.KnownIdentity, serviceDanger: connection.AtRisk,
                            displayState: views[connection].UsesSharedDisplay ? views[connection].DisplayState : default,
                            targetPoints: targetPoints, visualPoints: visualPoints,
                            reverse: routeA == linkView.NodeB,
                            probed: probedLink == linkView && connection.IsLive && connection.Uses(link),
                            probeColor: connection.IsHostile ? probeHostileColor : probeBenignColor,
                            displayBeats: views[connection].DisplayBeats));
                    }
                    if (layout != null && layout.SummaryRequired != IdentityPacking.SummaryCause.None)
                    {
                        currentlyOverflowed.Add(linkView);
                        if (warnedLinks.Add(linkView))
                            Debug.LogWarning($"Individual presentation on {linkView.LinkId} " +
                                $"requires summary ({layout.SummaryRequired}): {users.Count} " +
                                $"lines in {budget:0.#} px, {width:0.##} px each. " +
                                "Summary presentation active.", linkView);
                    }
                }
                views[connection].SetLayout(starts, ends, widths, maximumSocketDiameter, summaryLinks);
            }
            UpdateProbeRegion(payloadLinks, wormLinks);
            foreach (KeyValuePair<PayloadState, PhysicalLinkView> entry in payloadLinks)
            {
                PayloadState payload = entry.Key;
                PhysicalLinkView link = entry.Value;
                List<string> users = laneOrder.Orders[link];
                ports.TryGetValue(link, out NodePortPacking.Port port);
                layouts.TryGetValue(link, out IdentityPacking.Layout layout);
                float budget = port.Budget > 0f ? port.Budget : link.BundleWidth(networkArea);
                float width = layout != null ? layout.RenderLineWidth :
                    EdgeGeometry.LineWidth(budget, users.Count, minLineGap, maxLineWidth);
                float gap = layout != null ? layout.RenderGap : minLineGap;
                float offset = EdgeGeometry.Offset(users.IndexOf(payload.Id), users.Count,
                    width, gap);
                bool forward = payload.CurrentNode == link.NodeA;
                float sign = forward ? 1f : -1f;
                float startOffset = sign * (offset + (forward ? port.AtA : port.AtB));
                float endOffset = sign * (offset + (forward ? port.AtB : port.AtA));
                payloadPresenter?.SetLayout(payload, startOffset, endOffset, width);
                if (identityPresenter != null)
                {
                    PhysicalEdgePath geometry = link.Geometry(networkArea);
                    Vector2[] points = geometry.LaneFrom(payload.CurrentNode,
                        startOffset, endOffset, 0f, false);
                    int segment = geometry.LongestSegment();
                    if (!forward) segment = geometry.SegmentCount - 1 - segment;
                    Vector2 targetStart = points[segment];
                    Vector2 targetEnd = points[segment + 1];
                    if (!identitiesByLink.TryGetValue(link, out List<IdentityPresenter.LiveLine> lines))
                    {
                        lines = new List<IdentityPresenter.LiveLine>();
                        identitiesByLink.Add(link, lines);
                    }
                    lines.Add(new IdentityPresenter.LiveLine(payload.Id,
                        targetStart, targetEnd, targetStart, targetEnd,
                        payloadDirector.PayloadColor,
                        payload.Phase == PayloadPhase.Establishing ? payload.Progress : 1f,
                        width, false));
                }
            }
            foreach (KeyValuePair<WormBranch, PhysicalLinkView> entry in wormLinks)
            {
                WormBranch branch = entry.Key;
                PhysicalLinkView link = entry.Value;
                List<string> users = laneOrder.Orders[link];
                ports.TryGetValue(link, out NodePortPacking.Port port);
                layouts.TryGetValue(link, out IdentityPacking.Layout layout);
                float budget = port.Budget > 0f ? port.Budget : link.BundleWidth(networkArea);
                float width = layout != null ? layout.RenderLineWidth :
                    EdgeGeometry.LineWidth(budget, users.Count, minLineGap, maxLineWidth);
                float gap = layout != null ? layout.RenderGap : minLineGap;
                float offset = EdgeGeometry.Offset(users.IndexOf(branch.Id), users.Count,
                    width, gap);
                bool forward = branch.CurrentNode == link.NodeA;
                float sign = forward ? 1f : -1f;
                float startOffset = sign * (offset + (forward ? port.AtA : port.AtB));
                float endOffset = sign * (offset + (forward ? port.AtB : port.AtA));
                wormPresenter?.SetLayout(branch, startOffset, endOffset, width, gap);
                if (identityPresenter != null)
                {
                    PhysicalEdgePath geometry = link.Geometry(networkArea);
                    Vector2[] points = geometry.LaneFrom(branch.CurrentNode,
                        startOffset, endOffset, 0f, false);
                    int segment = geometry.LongestSegment();
                    if (!forward) segment = geometry.SegmentCount - 1 - segment;
                    Vector2 targetStart = points[segment];
                    Vector2 targetEnd = points[segment + 1];
                    if (!identitiesByLink.TryGetValue(link, out List<IdentityPresenter.LiveLine> lines))
                    {
                        lines = new List<IdentityPresenter.LiveLine>();
                        identitiesByLink.Add(link, lines);
                    }
                    float visible = branch.Phase == WormPhase.Establishing ? branch.Progress : 1f;
                    lines.Add(new IdentityPresenter.LiveLine(branch.Id,
                        targetStart, targetEnd, targetStart, targetEnd,
                        wormDirector.WormColor, visible, width, false));
                }
            }
            warnedLinks.IntersectWith(currentlyOverflowed);
            if (identityPresenter != null)
            {
                foreach (KeyValuePair<PhysicalLinkView,
                    List<IdentityPresenter.LiveLine>> entry in identitiesByLink)
                {
                    List<string> order = laneOrder.Orders[entry.Key];
                    entry.Value.Sort((a, b) => order.IndexOf(a.Id).CompareTo(order.IndexOf(b.Id)));
                    identityPresenter.PresentEdge(entry.Key, entry.Value);
                }
                identityPresenter.EndFrame();
            }
        }

        private void ClearPhysicalPositions()
        {
            foreach (PhysicalLinkView link in positionedLinks)
                if (link != null) link.ClearAttachmentOffsets(0.01f);
            positionedLinks.Clear();
        }

        private void UpdateProbeRegion(
            Dictionary<PayloadState, PhysicalLinkView> payloadLinks,
            Dictionary<WormBranch, PhysicalLinkView> wormLinks)
        {
            if (probedLink == null || probeRegion == null) return;
            if (probedLink.IsBent)
            {
                UpdateBentProbeRegion();
                return;
            }
            foreach (RectTransform region in extraProbeRegions)
                if (region != null) region.gameObject.SetActive(false);
            probedLink.GetRenderedSpine(out Vector2 a, out Vector2 b);
            Vector2 along = (b - a).normalized;
            if (along.sqrMagnitude < 0.5f) return;
            Vector2 center = (a + b) * 0.5f;
            float halfLength = Vector2.Distance(a, b) * 0.4f;
            Vector2 across = new Vector2(-along.y, along.x);
            float halfWidth = 10f; // Empty edge still has a legible scanner.
            if (laneOrder.Orders.TryGetValue(probedLink, out List<string> users))
            {
                float laneWidth = EdgeGeometry.LineWidth(probedLink.BundleWidth(networkArea),
                    users.Count, minLineGap, maxLineWidth);
                foreach (LogicalConnectionState connection in connections)
                {
                    if (!connection.IsLive) continue;
                    if (!views.TryGetValue(connection, out LogicalPathView view) || view == null)
                        continue;
                    for (int i = 0; i < views[connection].PresentationLinks.Length; i++)
                    {
                        if (views[connection].PresentationLinks[i].View != probedLink || !connection.Uses(views[connection].PresentationLinks[i])) continue;
                        if (view.TryGetVisualSegment(i, out Vector2 start, out Vector2 end,
                            out float visibleFraction, out _, out float lineWidth) &&
                            visibleFraction > 0f)
                        {
                            end = Vector2.Lerp(start, end, visibleFraction);
                            Vector2 pathDirection = (end - start).normalized;
                            Vector2 pathNormal = new Vector2(-pathDirection.y, pathDirection.x);
                            float projectedHalfThickness = lineWidth * 0.5f *
                                Mathf.Abs(Vector2.Dot(pathNormal, across));
                            float extent = Mathf.Max(Mathf.Abs(Vector2.Dot(start - center, across)),
                                Mathf.Abs(Vector2.Dot(end - center, across)));
                            halfWidth = Mathf.Max(halfWidth,
                                extent + projectedHalfThickness + ProbeSidePadding);
                        }
                    }
                }
                foreach (KeyValuePair<PayloadState, PhysicalLinkView> entry in payloadLinks)
                    if (entry.Value == probedLink)
                        halfWidth = Mathf.Max(halfWidth,
                            Mathf.Abs(EdgeGeometry.Offset(users.IndexOf(entry.Key.Id),
                                users.Count, laneWidth, minLineGap)) + laneWidth * 0.5f + ProbeSidePadding);
                foreach (KeyValuePair<WormBranch, PhysicalLinkView> entry in wormLinks)
                    if (entry.Value == probedLink)
                        halfWidth = Mathf.Max(halfWidth,
                            Mathf.Abs(EdgeGeometry.Offset(users.IndexOf(entry.Key.Id),
                                users.Count, laneWidth, minLineGap)) + laneWidth * 0.5f + ProbeSidePadding);
            }
            probeHalfWidth = probeHalfWidth <= 0f || halfWidth > probeHalfWidth ? halfWidth :
                Mathf.MoveTowards(probeHalfWidth, halfWidth, Time.deltaTime * 40f);
            Vector2 halfSize = new Vector2(halfLength, probeHalfWidth);
            probeRegion.anchoredPosition = center;
            probeRegion.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            probeRegion.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, halfLength * 2f);
            probeRegion.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, probeHalfWidth * 2f);
            foreach (LogicalConnectionState connection in connections)
            {
                if (!views.TryGetValue(connection, out LogicalPathView view) || view == null)
                    continue;
                int segment = -1;
                if (connection.IsLive)
                    for (int i = 0; i < views[connection].PresentationLinks.Length; i++)
                        if (views[connection].PresentationLinks[i].View == probedLink && connection.Uses(views[connection].PresentationLinks[i])) { segment = i; break; }
                view.SetProbe(segment, center, along, halfSize,
                    connection.IsHostile ? probeHostileColor : probeBenignColor);
            }
        }

        private void UpdateBentProbeRegion()
        {
            Vector2[] physical = probedLink.GetRenderedPoints();
            int segmentCount = physical.Length - 1;
            while (extraProbeRegions.Count < segmentCount - 1)
            {
                RectTransform region = Instantiate(probeRegionPrefab, networkArea, false);
                region.name = "Probe X-ray " + probedLink.LinkId + " segment " + (extraProbeRegions.Count + 2);
                extraProbeRegions.Add(region);
                region.GetComponent<ProbeRegionGraphic>()?.BeginActivation();
            }
            float halfWidth = Mathf.Max(10f,
                probedLink.BundleWidth(networkArea) * .5f + ProbeSidePadding);
            probeHalfWidth = probeHalfWidth <= 0f || halfWidth > probeHalfWidth ? halfWidth :
                Mathf.MoveTowards(probeHalfWidth, halfWidth, Time.deltaTime * 40f);
            for (int i = 0; i < segmentCount; i++)
            {
                RectTransform region = i == 0 ? probeRegion : extraProbeRegions[i - 1];
                Vector2 a = physical[i], b = physical[i + 1];
                Vector2 along = (b - a).normalized;
                float length = Vector2.Distance(a, b);
                region.anchoredPosition = (a + b) * .5f;
                region.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                region.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, length * .8f);
                region.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, probeHalfWidth * 2f);
                if (!previewMode && !region.gameObject.activeSelf) region.gameObject.SetActive(true);
            }
            for (int i = segmentCount - 1; i < extraProbeRegions.Count; i++)
                extraProbeRegions[i].gameObject.SetActive(false);
            foreach (LogicalConnectionState connection in connections)
            {
                if (!views.TryGetValue(connection, out LogicalPathView view) || view == null)
                    continue;
                int linkIndex = -1;
                if (connection.IsLive)
                    for (int i = 0; i < view.PresentationLinks.Length; i++)
                        if (view.PresentationLinks[i].View == probedLink &&
                            connection.Uses(view.PresentationLinks[i]))
                        { linkIndex = i; break; }
                view.SetProbeClips(linkIndex, physical, probeHalfWidth,
                    connection.IsHostile ? probeHostileColor : probeBenignColor);
            }
        }

        private void OnEnable() => Canvas.preWillRenderCanvases += RefreshSocketSizes;

        // Paths keep their existing endpoint/relayout ownership. Measure after all
        // LateUpdates, before Canvas geometry, so only actual visible sockets compete.
        public void RefreshSocketSizes()
        {
            if (previewMode || networkArea == null) return;
            foreach (var view in views.Values)
            {
                var marker = view != null ? view.TerminalMarker : null;
                if (marker == null || !marker.FitsSocketNeighbors || !marker.gameObject.activeInHierarchy) continue;
                float maximum = marker.PreferredDiameter;
                Vector2 center = networkArea.InverseTransformPoint(marker.rectTransform.position);
                foreach (var otherView in views.Values)
                {
                    var other = otherView != null ? otherView.TerminalMarker : null;
                    if (other == null || other == marker || !other.gameObject.activeInHierarchy) continue;
                    Vector2 otherCenter = networkArea.InverseTransformPoint(other.rectTransform.position);
                    float clearance = Mathf.Max(marker.SocketClearance, other.SocketClearance);
                    maximum = Mathf.Min(maximum, Mathf.Max(0, Vector2.Distance(center, otherCenter) - clearance));
                }
                marker.SetMaximumDiameter(maximum, view.RelayoutSeconds);
            }
        }

        private void OnDisable()
        {
            Canvas.preWillRenderCanvases -= RefreshSocketSizes;
            SetProbe(null);
            ClearPhysicalPositions();
        }
    }
}
