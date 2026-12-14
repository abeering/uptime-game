# Connection Presentation V1.0 — individual Connections

V1.1 summary presentation is documented separately in [Connection Presentation V1.1](connection-summary-presentation-v1-1.md). The V1.0 text below retains its original implementation boundary.

This milestone changes the shared Connections renderer on the fixed board. It does not change Packet, the graph, node and terminal geometry, traffic, traversal, LOAD, WORK, or gameplay time. The canonical network pill remains 56×29 reference pixels with 18-point identity text. Eight connections at ordinary width is a comfortable benchmark, not a traffic cap.

## Individual layout

`IdentityPacking` first tries full-fidelity individual layouts. It searches rail widths from the available maximum down to the configured fidelity floor, and for each width tries the smallest feasible gap first. It tests centered pills and then staggered pills; when greedy placement blocks a small complete solution, a bounded complete-placement pass searches candidate positions. A centered pill does not justify thinner rails. Each edge computes its own width and gap, so a quiet downstream edge can return to its normal 12-pixel width even if an upstream edge is congested.

`PhysicalEdgePath` remains one physical edge regardless of waypoints. On bent edges, the packing solver evaluates the actual straight sections of each offset lane. One pill is selected per connection per physical edge, with a segment index and distance fraction. Collision tests include node cards, other pills, and every other rail section, including sections around a corner. The live presenter uses the selected section on the animated visual lane, reverses placement for reverse traversal, and waits until the pill's position is established. The existing pill objects and per-link cycling remain in use.

`RouteLaneOrder` adds a modest absolute-offset preference at collinear transit nodes after its existing relative-order and branch priorities. It does not require the same width on adjoining links or force a crossing to align a route. The [issue #138](https://github.com/abeering/uptime-game/issues/138) EXT1→WEB→AUTH `b4` fixture verifies matching E1/E3 offsets with other active lanes and retention after a departure.

## Full-fidelity boundary and V1.1 handoff

The `IdentityPresenter` has a configurable `fullFidelityLineWidth` of **8 reference pixels**. At the authored 1.7-pixel rail boundary thickness, an 8-pixel rail retains about 4.6 reference pixels of interior body, or about 3.1 pixels at 1280×720. A 6-pixel rail leaves about 2.6 reference pixels of interior body, or about 1.7 pixels at 720p; activity and performance treatment become difficult to distinguish. The [production display-lab width plates](../Review/ConnectionsIndividualPresentationV1/README.md#full-fidelity-width) compare 12, 10, 8 and 6 pixels with normal, slowed, stalled and danger states at both 16:9 resolutions. The floor is a presentation threshold, not a simulator constraint. The older 2.5-pixel warning was only a technical visibility diagnostic.

A layout requires summary presentation when its ordinary rail is below the fidelity floor, or when all eligible identities cannot be shown simultaneously without obstructing other rails, nodes or pills. `IdentityPacking.Layout.SummaryRequired` records `RailFidelity`, `IdentityObstruction`, `Both`, or `None`. The normal-width multi-phase and overlaid fallback can therefore be marked unsuitable even when its rails remain thick; a thin layout cannot qualify merely because every pill is present. The old rotation/overlay behavior remains a compatibility fallback until V1.1, and is never counted as successful individual presentation.

The agreed **future** summary design uses thin, equally sized solid-color individual rails with minimal gaps and a shared identity panel. That panel preserves each addressable connection's identity, progress, performance and danger using only player-visible facts, including IMPORTANT and identity-alias semantics; Payloads and Worms remain recognizable. Transitions should be stable, use hysteresis, and return to full individual presentation when room recovers. This paragraph records direction, not implemented V1.0 behavior. V1.2 multi-turn crossings remain outside this milestone.

See the [V1.0 review](../Review/ConnectionsIndividualPresentationV1/README.md) for per-edge capacity, captures, regression results, limits and manual Play Mode steps.
