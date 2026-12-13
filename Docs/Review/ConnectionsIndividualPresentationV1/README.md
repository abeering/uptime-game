# Connection Presentation V1.0 — review

Connections only, based on merged `main` `4b260c9` (PRs #163–#165). The two canonical scenes, fixed node footprints, authored topology, 32% terminal, 56×29 network pills, and gameplay settings are unchanged. Production changes are confined to shared lane ordering, identity packing/presentation, the path presenter, and focused Editor witnesses. The [implementation contract](../../Connections/connection-presentation-v1.md) records the V1.0 boundary and future summary direction.

## Measured capacity

[Full CSV](capacity.csv): Unity 6000.3.11f1 production `IdentityPresenter.ResolveLayout`, every authored physical edge in Small and Advanced at counts 1–12, 16, 20 and 30 (180 edge/count layouts). The witness checks scheduled pill/pill and pill/node conflicts, every other rail section, the explicit summary reason, and full-fidelity success criteria. All 180 measured cases passed those checks. The separate [continuity result](continuity.txt) covers issue #138's E1/E3 `b4` route. High counts are diagnostics, not ordinary-presentation targets.

| Advanced edge | Count | Before width / gap / visible | V1.0 width / gap / visible | V1.0 result |
|---|---:|---|---|---|
| E2 horizontal, also E3 vertical | 4 | 12 / 23 / 4 | 12 / 10 / 4 | Full individual |
| E2/E3 | 6 | 12 / 5 / 4, rotating | 12 / 10 / 6 | Full individual |
| E2/E3 | 8 | 12 / 10 / 8 | 12 / 10 / 8 | Full individual |
| E2/E3 | 9 | 8 / 12 / 9 | 8 / 12 / 9 | Full individual |
| E2/E3 | 12 | 9.42 / 5 / 8, rotating | 9.42 / 5 / 8, rotating | Summary needed: identity obstruction |
| E2/E3 | 20 | 3.65 / 5 / 7, rotating | 3.65 / 5 / 7, rotating | Summary needed: both conditions |
| E6 bent | 8 | 12 / 10 / 8 | 12 / 10 / 8 across both sections | Full individual |
| E6 bent | 12 | 9.42 / 5 / 10, rotating | 9.42 / 5 / 12, overlaid | Summary needed: identity obstruction |

Before values are from [Fixed Board refinement](../ConnectionsFixedBoardV0/Refinement/README.md#measured-capacity) and [Orthogonal Edge V0](../ConnectionsOrthogonalEdgeV0/README.md). An overlaid pill can obscure a rail: E6 at 12 has 23 pill/other-rail intersections in the diagnostic, despite showing 12 IDs. It is explicitly **not** a successful individual layout. E2 at 12 has 28 intersections in its rotating fallback. Both still avoid pill/pill and pill/node conflicts. Small's short diagonal E4 requires summary presentation by eight connections (7 visible, 8.13-pixel rail); this local geometry remains intentionally constrained.

The issue #138 `b4` EXT1→WEB→AUTH fixture temporarily aligns E1 and E3 vertically in memory to reproduce the older screenshot geometry on the current fixed board. It places two additional connections on each edge. The witness compares actual per-edge widths, gaps, node-port biases and `b4` offsets at WEB. The route remains ordered after a departure, and unchanged routes cause no new lane solve. Edges still size independently: a quiet edge returns to 12 pixels even when its upstream neighbor is compressed. The witness also checks that all eight reverse-traversing E6 pills land at their scheduled positions.

## Full-fidelity width

The [12 px](Captures/width-12-1280x720.png), [10 px](Captures/width-10-1280x720.png), [8 px](Captures/width-8-1280x720.png), and [6 px](Captures/width-6-1280x720.png) 720p plates use the authored Display Lab and production `ConnectionDisplayGraphic` for normal, slowed, stalled and danger states. The matching 1080p plates are [12](Captures/width-12-1920x1080.png), [10](Captures/width-10-1920x1080.png), [8](Captures/width-8-1920x1080.png), and [6](Captures/width-6-1920x1080.png). These are fixed-time Editor renders, not gameplay screenshots.

With the authored 1.7-pixel boundaries on each side, the 8-pixel rail retains about 4.6 reference pixels of interior body (roughly 3.1 screen pixels at 720p), enough to distinguish body, boundaries, activity and color treatment in the plates. At 6 pixels, the interior falls to about 2.6 reference pixels (roughly 1.7 at 720p), and the body/activity distinction becomes fragile. **8 reference pixels is the configurable full-fidelity floor.** The original 2.5-pixel diagnostic only established technical visibility.

## Board captures

These eight Editor renderer plates use the authored Advanced scene, production shared path and identity prefabs, fixed-time synthetic connection display states, and both 16:9 sizes. They are presentation evidence, not live traffic or command-focus evidence. The [previous E2 8-capacity plate](../ConnectionsFixedBoardV0/Refinement/Captures/Capacity/E2-8.png) and [previous E6 8/12 plates](../ConnectionsOrthogonalEdgeV0/README.md) provide before references.

| State | 1920×1080 | 1280×720 |
|---|---|---|
| E2, 6 connections | [capture](Captures/E2-6-1920x1080.png) | [capture](Captures/E2-6-1280x720.png) |
| E2, 8 connections | [capture](Captures/E2-8-1920x1080.png) | [capture](Captures/E2-8-1280x720.png) |
| E6, 8 connections | [capture](Captures/E6-8-1920x1080.png) | [capture](Captures/E6-8-1280x720.png) |
| E6, 12 connection fallback | [capture](Captures/E6-12-1920x1080.png) | [capture](Captures/E6-12-1280x720.png) |

E2/6 visibly retains all six pills. E6/8 places pills on both straight sections, without wrapping a pill around its corner. The E6/12 overlay illustrates the summary transition boundary. The capture fixture asserts all pills are active in each full-individual case.

## Validation and limits

- Isolated Unity 6000.3.11f1 compiled the modified runtime and Editor code. `ConnectionPresentationWitness.RunReview` passed 180 CSV edge/count layouts, the separate `b4` continuity and reverse-E6 checks, and eight board captures. `ConnectionFidelityCapture.Run` passed eight width plates.
- [Regression results](regressions.txt) record existing Geometry's obsolete four-node/three-link assertion separately from the focused passing FixedBoard, OrthogonalEdge, orthogonal follow-up, identity stability, generated identity and Traffic checks. Payload and Worm fail on inherited status-view assertions: both still dereference `NodeStatusPresenter.ViewFor`, while PR #165's fixed-board integrated instruments do not create those legacy floating views. A separate Payload-only run reached the same assertion at `PayloadWitness.cs:350`; none of this branch's changes touch those source files.
- The capture fixtures use fixed-time synthetic display states on production presentation components. They do not prove interactive Play Mode animation, arrival/departure timing, terminal focus, or live path/identity stability under sustained traffic.

## Manual Play Mode review

Open `Assets/Scenes/Connections.unity` and `Assets/Scenes/ConnectionsAdvanced.unity` at 1920×1080 and 1280×720. Keep the normal 32% terminal split. Use `spawn product-lookup` to build one through twelve active connections, then try 16/20 as diagnostics. On E2/E3, compare four, six, eight and nine: read every ID and the rail boundaries, interior, heartbeat, READ/WRITE direction, slowdown, stall and danger treatment. At higher counts, confirm rotation/overlay is recognizably a temporary fallback rather than a readable full-individual result. On E6, inspect sparse and crowded paths in both directions; every pill should sit on one straight section, remain attached to its own rail, and avoid the corner. Follow the EXT1→WEB→AUTH `b4` route through the collinear junction and compare positions while other routes arrive and depart. Check a crowded upstream edge feeding a quiet downstream edge: the latter should recover normal width. Exercise payloads, worms, PROBE, aliases, `inspect -v`, sockets, relayout, and command input focus. Watch for jitter and overlaps at shared junctions. No interactive Play Mode review was run in this handoff.
