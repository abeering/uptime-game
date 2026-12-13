# Connections — Node Presentation V1 review

Branch: `feature/connections-node-presentation-v1`, based on merged `main` at `1acd74b`. Scope: the canonical Small and Advanced Connections scenes. Packet and historical Connections fixtures retain their scenes and runtime paths.

## Implementation

The canonical scenes bind one shared internal instrument prefab and one thin ingress instrument prefab. Internal nodes keep the 192×192 RectTransform and gain a beveled frame, brief role, ten vertically stacked LOAD segments, numeric requested LOAD, up to three known statuses, a `+N MORE` hint, an anchored hover expansion, two Integrity points, and an integrated CRITICAL label. Each segment is a sprite-free fill rectangle nested in its authored track. The fill height follows the current requested LOAD and overload changes its opacity without moving the numeric reading. Ingress stays 40×192 with rotated ID and descriptor; the old UNTRUSTED label and resource card are inactive.

The fixed-board `NodeStatusPresenter` uses `NodeKnownStatus` for stable urgency ordering and passes only player-visible status state to the instrument. Hover expansion chooses above or below using the node's fixed rectangle and available network space; it changes sibling draw order only while hovered. Legacy scenes continue to instantiate the previous status stack. `inspect <nodeId>` uses existing terminal history rows and reports known LOAD, Integrity, role and statuses for internal nodes; external IDs return their descriptor and ingress designation. The covert one-point Integrity rule and scan-acquired infection knowledge remain intact. Multi-connection `inspect` remains on its existing output path.

No node coordinates, footprints, physical graph, logical connection renderer, terminal split, traffic configuration, scoring or simulation rules changed. Unity reserialized empty `waypoints` and `authoredPath` fields while saving the scenes; these are default values on existing edges.

## Static visual review

The linked images are **Unity Editor renders of the authored scenes**, not interactive Play Mode captures. The empty, compromised and terminal cases use the scene host. Status cases feed explicit synthetic known-status states to the production instrument so one, three and five statuses can be inspected deterministically. The node-inspect plate calls the terminal node-inspection method directly; command dispatch is checked separately by the focused witness. No screenshot is presented as proof of ordinary traffic or live pointer/input focus behavior.

| Case | Small | Advanced |
|---|---|---|
| Empty board and external ingress | [1920×1080](Captures/Small-empty-1920x1080.png) / [1280×720](Captures/Small-empty-1280x720.png) | [1920×1080](Captures/Advanced-empty-1920x1080.png) / [1280×720](Captures/Advanced-empty-1280x720.png) |
| One status | [1920](Captures/Small-one-status-1920x1080.png) / [1280](Captures/Small-one-status-1280x720.png) | [1920](Captures/Advanced-one-status-1920x1080.png) / [1280](Captures/Advanced-one-status-1280x720.png) |
| Three statuses | [1920](Captures/Small-three-status-1920x1080.png) / [1280](Captures/Small-three-status-1280x720.png) | [1920](Captures/Advanced-three-status-1920x1080.png) / [1280](Captures/Advanced-three-status-1280x720.png) |
| Five statuses and overflow hint | [1920](Captures/Small-overflow-1920x1080.png) / [1280](Captures/Small-overflow-1280x720.png) | [1920](Captures/Advanced-overflow-1920x1080.png) / [1280](Captures/Advanced-overflow-1280x720.png) |
| Hover expansion | [1920](Captures/Small-overflow-hover-1920x1080.png) / [1280](Captures/Small-overflow-hover-1280x720.png) | [1920](Captures/Advanced-overflow-hover-1920x1080.png) / [1280](Captures/Advanced-overflow-hover-1280x720.png) |
| Internal and external node inspection | [1920](Captures/Small-node-inspect-1920x1080.png) / [1280](Captures/Small-node-inspect-1280x720.png) | [1920](Captures/Advanced-node-inspect-1920x1080.png) / [1280](Captures/Advanced-node-inspect-1280x720.png) |
| Compromised DB | [1920](Captures/Small-compromised-1920x1080.png) / [1280](Captures/Small-compromised-1280x720.png) | [1920](Captures/Advanced-compromised-1920x1080.png) / [1280](Captures/Advanced-compromised-1280x720.png) |

## Checks and limits

- Unity 6000.3.11f1 compiled the project in an isolated project copy. `NodePresentationWitness.Run` passed for both scenes: footprints and prefab bindings, rotated ingress, ten segments and fractional 4.3/10 fill, known-status priority, five-status hover and exit, no node movement, `inspect db` and `inspect ext1`, and covert one-point Integrity remaining visibly 2/2.
- `CanonicalSceneWitness.Run` passed 1,822 serialized and functional checks. `IntegrityWitness.Run` passed 327 deterministic assertions. [Raw regression results](regressions.txt) retain the exact stops for other suites.
- `NodeStatusWitness.Run` stops at its inherited four-node Small count; the current canonical Small scene has five. `InspectV2Witness.Run` stops at a resolved identity-pill muted-outline assertion in unchanged connection-inspect assets, so that failure appears inherited. `ResourceWitness.Run` stops at the previously documented inspect-header geometry/color assertion. These are not claimed as passing suites.
- A graphical Play Mode capture attempt in the isolated Unity copy stalled during Unity Search startup with `SearchDatabase.GetDefaultSearchDatabase` throwing `ArgumentOutOfRangeException`; no Play Mode capture or keyboard/mouse interaction validation is claimed. A headless render produced blank frames and was discarded. The Editor renderer produced the linked static plates.

## Manual Unity review

Open `Assets/Scenes/Connections.unity` and `Assets/Scenes/ConnectionsAdvanced.unity` in Unity 6000.3.11f1. At 1920×1080 and 1280×720, enter Play Mode and confirm the 32% terminal remains usable, the board stays fixed, ingress IDs and destination sockets read clearly, and connection pills remain individually addressable with one, four and eight routes. Use `spawn product-lookup` repeatedly to inspect ordinary and crowded traffic near the new equipment frames. Use `demandtest` for real overload, then check the ten-segment fill against numeric LOAD and pulse. Use `scan db`, `infect db backdoor`, `integrityhit db`, and existing condition commands to review one, three and more than three known statuses, hover direction/dismissal, hidden infection, known Integrity and compromise. Type `inspect db`, `inspect cache`, `inspect ext1`, and an ordinary `inspect <connectionId>`; verify scroll history, current prompt, keyboard focus and readable status ordering. Move the pointer off the overflow panel and confirm it disappears without moving nodes or paths. Human review is still needed for small text at 1280×720 and dense junctions.
