# Fixed Network Layout V0: playtest refinements

This follows the first fixed-board commit `f4fc288` on PR #163. The scope remains Connections presentation in the two canonical scenes. Small and Advanced keep their node positions, dimensions, topology, PURPOSEs, traffic, capacities, run rules and terminal content. Packet is unchanged.

## Authored changes

| Element | Before | After |
|---|---:|---:|
| Terminal anchor split | 34% | 32% |
| Terminal panel width at 1920×1080, including authored inset | 640.8 px | 602.4 px |
| PhysicalTopology reference width | 1203.2 px | 1241.6 px |
| Network identity pill | 62×32 px, 20-point ID | 56×29 px, 18-point ID |
| Minimum line gap | 6 px | 5 px |
| Maximum line width | 12 px | 12 px |

Both scenes use the same new `NetworkIdentityPill.prefab`. The existing display-lab pill and terminal inspect/output assets keep their previous dimensions and typography. The network pill retains the same shared progress graphic, IMPORTANT mark, coloring and warning treatment. The smaller line-gap setting is a lower bound; the production solver chooses the actual spacing.

The heading and LOAD label RectTransforms overlapped by 16 reference pixels: the heading covered local y=40…82 while the LOAD label covered y=34…56. The authored heading now covers y=50…94 and the LOAD label y=21…43, leaving 7 px between their rectangles. The ID text rectangle is 44 px tall. All eleven internal headings pass a Unity bounds-clearance check. This corrects the visibly obscured API, AUTH and JOBS headings in the [earlier Advanced empty capture](../Captures/Advanced/empty-1920x1080.png). Internal cards remain 192×192, external ingress remains 40×192, and both board layouts retain their original center coordinates.

Compact in-card status scaling, placement and event-stamp footprints now require a serialized `fixedBoardPresentation` setting on `NodeStatusPresenter`; it is enabled only in Small and Advanced. Legacy rectangular-card scenes keep their original status-stack scale and placement. `NodeLoadBar` retains its existing opt-in vertical orientation and now requires a separate opt-in for the overload opacity pulse; both canonical boards enable it on their internal gauges. Its fill height still follows requested LOAD, and its color thresholds are unchanged. The two-point Integrity knowledge presentation is unchanged.

## Missing ordinary identities

The [first-pass ordinary capture](../Captures/Advanced/ordinary-1920x1080.png) was taken before the visual path had settled. `LogicalPathView.AdvanceVisual` establishes visual segments after the model has advanced; `IdentityPresenter.Apply` requires enough revealed visual length before showing a pill. In a focused **Editor simulation using the production path and pill presenters**, immediate capture showed zero pills. After four 0.1-second visual advances, the same established request showed two route pills in Small (E1/E2) and three in Advanced (E1/E2/E4). [Raw identity result](identity-stability.txt). This establishes a capture-timing cause in the scripted immediate sample. A settled actual Play Mode capture remains the final full-workstation check; this Editor simulation is not a human playtest.

## Measured capacity

The Unity 6000.3.11f1 [capacity table](capacity.csv) measures the production `IdentityPresenter.ResolveLayout` with the authored 56×29 pill, 5 px minimum line gap, node RectTransforms and 1920×1080 canvas. It covers all ten canonical cardinal edges at every connection count **1 through 12** (120 rows). Corridor lengths and 168 px cardinal attachment budget are unchanged. The following Advanced E2 horizontal values also represent the same packing results measured on the other canonical cardinal edges; E3 supplies the vertical sample.

| Connections | Actual line width | Actual gap | Simultaneous IDs | Stage | Neighboring-lane strip intersections |
|---:|---:|---:|---:|---|---:|
| 1–5 | 12 | 23 | 1–5 | Centered | 0 |
| 6 | 12 | 5 | 4, two phases | Rotating | 12 |
| 7 | 12 | 10 | 7 | Staggered | 0 |
| 8 | 12 | 10 | 8 | Staggered | 0 |
| 9 | 8 | 12 | 9 | Staggered | 0 |
| 10 | 12 | 5 | 7, two phases | Rotating | 24 |
| 11 | 10.73 | 5 | 7, two phases | Rotating | 26 |
| 12 | 9.42 | 5 | 8, two phases | Rotating | 28 |

At eight, the first pass used 10.11 px lines and 12.44 px gaps; the refinement keeps the preferred 12 px lines with a still ample 10 px gap. The six-connection non-monotonic fallback remains four visible IDs with rotating phases. Twelve improves from 8.5 px to 9.42 px lines, but its rotating pills still intersect neighboring lane strips. All 120 measured cases have zero pill-to-pill and node-bound conflicts. The four updated [scripted Editor renderer plates](Captures/Capacity/E2-8.png) use the actual production shared rails and network pill prefab; [renderer results](renderer-samples.txt) show eight visible IDs at eight connections and eight first-phase IDs at twelve, in both orientations. These plates are Editor renders, not Play Mode.

## Validation and remaining review

- [FixedBoardWitness geometry and capacity checks](geometry-checks.txt): 174 passed, including all eleven heading/LOAD clearance checks and network pill dimensions.
- Production renderer samples: four passed. The [identity stability witness](identity-stability.txt) passed for both scenes after visual settling.
- CanonicalScene, Traffic, Integrity, OperationRoutingCache and RunDirector witnesses passed in the broad Editor run. Geometry, NodeStatus and AdvancedScene retain their baseline-obsolete assertions (old Small/Advanced node counts and old traffic mix). ResourceWitness independently passes the LOAD gauge checks and then reaches the inherited inspect-header geometry/color assertion. [Raw regression results](regressions.txt). No suite containing those inherited assertions is claimed as passing.
- The isolated temporary Unity worktree compiled and ran Editor witnesses. Its graphical Play Mode capture runner stalled before its first frame after an inherited `UnityEditor.Search.SearchDatabase` startup exception; the existing canonical capture runner stalled at the same point in that copy. A separate `-nographics` attempt could not initialize a view. Actual new Play Mode captures and interactive terminal focus/wrapping review remain outstanding until the main Editor session is available. The earlier first-pass [Play Mode captures](../README.md#play-mode-captures) remain the before evidence; no after Play Mode images are claimed here.

## Manual Play Mode review

Open `Connections.unity` and `ConnectionsAdvanced.unity` at 1920×1080 and 1280×720. Confirm both boards stay centered and the terminal remains usable at the 32% split. Inspect every node heading, especially API/AUTH/JOBS, and check LOAD never covers the ID. After `spawn product-lookup`, let the route establish and relayout settle before checking that every ordinary connection has at least one individually addressable pill. Use repeated `spawn product-lookup` for crowded corridors, then `inspect -v <id>`, `work db` and `load db` to review text wrapping, inspect-card layout, scrolling and command-input focus. Use `demandtest`, `scan db` and existing developer infection/condition commands to check overload pulse, concurrent statuses, knowledge-sensitive Integrity and event stamps. Watch six, eight and twelve connections on horizontal and vertical corridors for rotation, obstruction, sockets and issue #138 route continuity. The proposed [authored orthogonal and multi-turn edges](../../../Connections/connections-visual-integration-v0.md#fixed-board-follow-up-authored-edge-paths-future-direction) remain a separate future milestone.
