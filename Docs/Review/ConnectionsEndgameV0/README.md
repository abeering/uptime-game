# Connections Endgame Network V0 — review

## What is authored

`Assets/Scenes/ConnectionsEndgame.unity` is a standalone Connections shift
copied from Advanced. It is in Editor Build Settings for direct opening and
testing. `RunDirector` remains disabled in this scene, and the Employment Run
topology schedule still contains only Small and Advanced. Packet and those two
scenes are unchanged.

The three internal rows are AUTH/CACHE/RPT, WEB/API/DB, and
JOBS/QUEUE/FILES at x = −264/116/496 and y = 366/0/−366. EXT3/EXT1/EXT2
occupy x = −565 at the corresponding row heights. Internal cards remain
192×192; ingress cards remain 40×192. The board and 32% terminal split are
inherited from Advanced. The thirteen authored links match the brief exactly,
making two independent graph cycles. E6 remains one API–JOBS physical link:
it leaves API's bottom face at x = 55, bends at `(55, −183)` and
`(−264, −183)`, then enters JOBS's top face. E9 leaves API's bottom face
separately for QUEUE. The face-relative endpoint is presentation geometry;
simulation still charges one physical-link traversal.

QUEUE (9 LOAD) and FILES (10 LOAD) use existing generic node resources and
operation behavior; EXT3 uses the inherited ingress resource setup. The new
Inspector-editable `queue-dispatch` and `file-archive` PURPOSE profiles reuse
the established inventory and export operation recipes. They add ambient
targets for QUEUE and FILES without new operation kinds. Existing sales-export
ambient weight rises from 0.25 to 0.85 to reach the moved RPT. The three
ingress weights are EXT1 0.42, EXT2 0.34, EXT3 0.24. Provisional Endgame
standalone values are 9-second ordinary mean, 29-second hostile mean,
1,800 CREDIT and 18 business-failure units. The inherited Advanced company
event catalog and optional attack systems remain available through their
existing configuration. These are scene-local playtest settings, not an
approved difficulty curve.

## Automated evidence

`EndgameSceneWitness.Run` opens the actual scene and checks component bindings,
all IDs and edge endpoints, graph reachability, two cycles, fixed footprints,
orthogonal and reversible geometry, no ordinary centerline crossing or
unrelated-card intersection, and E6/E9 shared-face packing. It then advances
the real generated simulation with fixed seed 1701, the scene defaults, and
no player commands. The latest output is in [generated-shift.txt](generated-shift.txt).
This is an Editor-driven simulation of production components, not interactive
Play Mode. A separate targeted check selects the existing CACHE READ policy
and confirms E8 routing, because CACHE starts with an empty purpose slot.

The deterministic sample completed the shift after about 320 simulation
seconds with 1,815 / 1,800 CREDIT, 38 queued arrivals and 14 peak live
connections. EXT1/EXT2/EXT3 all generated routes. All physical edges except
E8 occurred in the queued routes. E8's zero use reflects the empty CACHE
policy, not disconnection. E9/E11 were used only once, so cyclic alternatives
remain sparsely exercised by breadth-first shortest-route selection. The
sample did not require a summary panel; the dense cases below are explicitly
synthetic presentation diagnostics. Route counts include plans queued before
the shift ended, including hostile plans; they are not completed-job counts.

The [capture diagnostics](capture-diagnostics.txt) record per-edge readability
and summary decisions for fourteen synthetic production-component plates:
seven situations at 1920×1080 and 1280×720. The [captures](Captures/) include
empty, ordinary, congested, E6, E6/E9 shared-face, E6 PROBE and heavy pressure
states. These use the authored scene, production physical links, path graphics,
identity presenter and summary prefab with injected identities; they are **not
generated gameplay screenshots**. The pressure plate deliberately puts
5–12 identities on nearly every link. It establishes that E6 and E9 have
distinct visible rails and that multiple summary panels can coexist, while
also revealing the finite placement limit: at this artificial density a panel
can cover a neighboring corridor's pills. The summary panel retains readable
identities and bounded overflow; this extreme setup is outside the scene's
observed generated concurrency.

The `actual-play-t75-*` files in [Captures](Captures/) are scripted **Unity Play
Mode** captures with seed 1701 and production traffic. Simulation time is
advanced explicitly so the isolated Editor can capture a repeatable moment.
These images are gameplay evidence, but the batch runner does not exercise a
human keyboard or mouse. Later capture points stalled in the isolated Editor;
the manual review below includes terminal inspection and input focus.

## Manual Play Mode review

1. Open `Assets/Scenes/ConnectionsEndgame.unity` directly. Check the empty
   board at 1920×1080 and 1280×720, including the E6/E9 bottom-face spacing,
   top-row labels, all three ingress IDs, and the terminal's persistent prompt.
2. Press Play for the default generated standalone shift. Watch WEB/API/JOBS
   junctions and the new QUEUE/FILES routes. Inspect active IDs with
   `inspect <connectionId>` and cards with `inspect queue`, `inspect files`,
   `inspect rpt`, and `inspect ext3`; verify text, scroll and command focus.
3. Use `probe e6` and, after cooldown, `probe e2`. Check the three E6 sections,
   rail and pill classification, then confirm the region clears. In the CACHE
   console (`ssh cache`), select a READ purpose such as `product-lookup` and
   watch E8 route activation. Check `ssh api` priority still applies.
4. Use the existing development commands `payload api steady` and
   `worm jobs port-scanned` for transient traversal/pressure, and inspect
   status overflow on busy nodes. Repeat at both 16:9 sizes. These commands
   select routes through existing systems, so a specific launch may not take
   E6; the deterministic witness targets E6 directly.
5. Confirm the standalone shift can end and restart. Test Small, Advanced and
   Packet scenes independently before merging.

Interactive keyboard focus, prolonged human play balance, and the very dense
summary-panel overlap need human review. The authored Endgame scene is a
playtest example; no topology generation, infrastructure acquisition or
Employment Run transition is implemented here.
