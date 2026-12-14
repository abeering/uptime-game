# Connections summary presentation V1.1 review

This is a Connections implementation review on `feature/connections-summary-presentation-v1`, based on merged `main` at `ae04d66`. The [implementation note](../../Connections/connection-summary-presentation-v1-1.md) defines the behavior. The captures are isolated Unity Editor batch renders of the production scene, presenter, prefab, path graphic and pill components with synthetic connection display states. They are layout evidence, not interactive Play Mode evidence or gameplay simulation results.

## Capacity and visual evidence

The [full capacity table](capacity.csv) covers 6, 8, 9, 12, 16, 20 and 30 connections on the small board's constrained diagonal E4 and Advanced's bent E6 at 1920×1080 and 1280×720. It records summary cause, rendered rail width and gap, attachment footprint, visible/total identities, panel dimensions and node overlap count. The Canvas Scaler keeps reference-unit dimensions constant between resolutions; the 720p captures test actual reduced pixel readability.

| Edge | First summary in sample | 12 IDs | 20 IDs | 30 IDs |
| --- | --- | --- | --- | --- |
| Small E4 diagonal | 6, identity obstruction | 12/12 | 20/20 | 20/30; `+10 MORE` and cycling |
| Advanced E6 bend | 12, identity obstruction (9 ordinary) | 12/12 | 20/20 | 30/30 |

Summary rails keep one lane per connection and use a 2-reference-pixel gap. At 30 connections the E4 rail is 1.4 reference pixels in its 100-pixel attachment space; the E6 rail is 3.67 in 168 pixels. This retains traffic count and uses the attachment budget, but the narrowest rails still merit human 720p readability review. The panel search caps its longest side at 320 reference pixels to prevent a technically fitting column from covering neighboring corridors. E4's 30-count case therefore uses the visible overflow fallback; the backquote key and automatic dwell cycle the remaining IDs.

Representative captures: [E4 at 20](Captures/Connections-20-1920.png), [E4 overflow at 30](Captures/Connections-30-1280.png), [E6 ordinary at 8](Captures/ConnectionsAdvanced-8-1920.png), [E6 PROBE at 12](Captures/ConnectionsAdvanced-12-1280.png), [E6 at 30](Captures/ConnectionsAdvanced-30-1920.png), [mixed summarized E6 and quiet E4](Captures/ConnectionsAdvanced-mixed-1920.png), [small adjacent panels](Captures/Connections-adjacent-1920.png), [Advanced adjacent panels](Captures/ConnectionsAdvanced-adjacent-1920.png), and [recovered ordinary E6](Captures/ConnectionsAdvanced-recovery-1920.png). All 26 captures are in [Captures](Captures).

The adjacent-panel fixture confirms two active containers have no mutual bounds intersection. The production-component witness also checks node bounds, alias text rather than canonical ID, IMPORTANT, WORK fill value, PROBE text recoloring, and the same pill object through ordinary → summary → dwell → ordinary. The same transition state has an explicit hysteresis assertion. The PROBE capture uses a synthetic clip; the live mechanic's activation and cooldown were not changed.

## Checks actually run

- Unity 6000.3.11f1 in an isolated project: `SummaryPresentationWitness.Run` passed 28 edge/count/resolution cases, two adjacent-panel fixtures, two object-reuse/recovery fixtures and two mixed-route captures. The final witness log is `build/SummaryPresentationUnity/witness-final-ui.log` in the local ignored validation copy.
- `ConnectionPresentationWitness.Run` passed 180 existing production edge/count layouts after its reverse-route check was reset to a fresh ordinary state following the capacity sweep.
- `ConnectionPresentationWitness.RunRegressions`: FixedBoard, OrthogonalEdge, OrthogonalEdgeFollowup, FixedBoardIdentityStability, GeneratedIdentity and Traffic passed. [Raw results](regressions.txt) also show three inherited failures: Geometry's obsolete four-node/three-link assertion, and Payload/Worm's legacy `NodeStatusPresenter.ViewFor` dereferences after the integrated node UI. The same failures are recorded in the [V1.0 review](../ConnectionsIndividualPresentationV1/README.md); this branch does not change those source paths.
- `python scripts/build_uptime_project_core.py` and `python scripts/build_uptime_project_core.py --check` passed after the Current State update.

## Interactive review still needed

Open `Assets/Scenes/Connections.unity` and `Assets/Scenes/ConnectionsAdvanced.unity` in Unity at 1920×1080 and 1280×720, keeping the 32% terminal split. Enter Play Mode and use `spawn product-lookup` or the generated scenario to crowd E2/E4 and Advanced E6. Confirm ordinary-to-summary entry, stable 1.5-second recovery, all visible short IDs, `+N MORE`/backquote cycling and `inspect <id>` command addressing. Run `probe e4` or `probe e6` during summary and watch scanned portions, hostile/benign text, danger borders, WORK fill and clearing after expiry. Check aliases, IMPORTANT, operation progress resets, kill/completion/timeout/reroute, adjacent panels, payloads, worms, sockets, labels and command input focus. The batch witness does not establish those interactive lifecycle outcomes.

The bounded placer treats nodes, existing panels and the viewport as hard obstacles; neighboring corridors and the physical label are placement costs. The panel header repeats the edge ID when the panel covers part of its own label. In a more constrained future board it may need to cycle more IDs. The one-corner PROBE region and multi-turn crossing behavior remain outside this milestone.
