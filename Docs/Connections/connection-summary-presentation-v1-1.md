# Connection Presentation V1.1 — summary and congestion

**Endgame Network V0 topology decision (December 2026):** Ordinary physical
edges may have several orthogonal turns but cannot cross each other or
unrelated infrastructure. Multiple links can attach to one node face when
their regions fit. The older crossing follow-up mentioned below remains
historical presentation exploration; exceptional future tunnels or rogue
ingress would need separate rules.

This is a Connections presentation implementation layered on [V1.0 individual presentation](connection-presentation-v1.md). It does not change Packet, the physical graph, connection behavior, LOAD, WORK, node or terminal geometry, or PROBE mechanics. The two canonical fixed-board scenes bind the same summary panel prefab.

## Per-edge mode

`IdentityPacking.Layout.SummaryRequired` remains the authority for individual suitability. An edge enters summary immediately when a full-fidelity rail would be below 8 reference pixels or eligible ordinary pills cannot all be shown without unacceptable obstruction. It returns to ordinary presentation after 1.5 seconds of continuously suitable space. Mode is local to a physical edge, so a route can be detailed on one link and summarized on another.

Summary rails retain one lane per connection, the existing lane order and route geometry. They use an equal width calculated from the available attachment budget with a 2-pixel gap, capped by the configured maximum width. The summary section is a solid identity color; the detailed body, boundary and activity strips are absent there. Lifecycle reveal, opacity, route animation, sockets, and the existing physical-edge PROBE clip continue through the production path renderer. Unsummarized sections retain the V1.0 renderer.

## Identity instrument

The authored `SummaryIdentityPanel` prefab is instantiated once per summarized physical edge. Existing `IdentityPillView` instances move into its grid and return to the overlay on recovery; their labels, identity knowledge, IMPORTANT marker and WORK state continue to bind from the connection's live display state. The 56×29 pill retains its antialiased shader. The summary pill's border uses `ConnectionDisplayStyle.Rail`, including danger severity, pulse, resolution and configured performance treatment. Its interior WORK fill retains the identity color. PROBE recolors only the identity text of eligible connections on the probed edge and marks that panel frame; danger border and WORK fill continue independently.

The container starts near a straight edge's midpoint or a bent edge's authored corner. A bounded candidate search prefers perpendicular growth on straight edges and a balanced shape on bent edges. Node and already placed panel bounds are hard constraints; neighboring corridors and edge labels are placement costs. Canonical lane order determines grid order. When the viewport cannot hold all pills simultaneously within a 320-reference-pixel longest side, the panel shows `+N MORE` and uses the existing cycling command and automatic dwell to expose the remainder. This fallback does not change connection identity or command addressing.

Full-fidelity staggered arrangements now attempt a collision-checked group translation toward each straight section's midpoint. The original packing result remains when no safe translation fits.

## Review boundary

The [V1.1 review record](../Review/ConnectionsSummaryPresentationV1/README.md) contains measured edge capacity and 16:9 captures. Isolated Unity batch rendering establishes production-component geometry and prefab binding; interactive Play Mode keyboard, lifecycle and PROBE review remains a manual step. The candidate placement is deliberately bounded and does not solve arbitrary network-layout congestion. Multi-turn crossings, continuous PROBE corner wrapping and edge-label redesign remain separate work.
