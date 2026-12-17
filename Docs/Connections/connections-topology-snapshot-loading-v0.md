# Connections — Play one topology snapshot in Unity

**Original V0 proposal · December 14, 2026 · [#174](https://github.com/abeering/uptime-game/issues/174)**

Take one exact layout from the [V1.1 offline lab](../research/topology-evolution-v1/README.md) and play an ordinary Connections shift on it. The two questions are whether the real board can present the layout under pressure and whether a different arrangement changes how the operator plays. This document preserves the original experiment brief. The [standalone implementation and review](../Review/ConnectionsTopologySnapshotV0/README.md) are on PR #178; the player completed an ordinary five-internal-node shift and reported that gameplay felt totally fine. Small, Advanced and Endgame remain authored boards. Topology progression is still future work.

## Smallest useful slice

Create an isolated, opt-in test scene with the current board, terminal, instruments and simulation. Select a local path export and state ID in the Inspector before Play. Start fresh on that state. To compare expansions, stop, select a sibling and replay with the same scenario settings. Keep Small, Advanced, Endgame, Packet and Employment Run unchanged.

Start with `1701 / r.3.2`. It exercises a shared face, a two-turn link, duplicate DBs, CACHE and a single ingress with only five internal cards. First prove the idle geometry, then send existing connections down both links, then enable a playable shift. This one case should expose a mismatch between the lab and Unity before investing in a larger pipeline.

Leave the generator in HTML. Defer runtime offer generation, live swapping, choice UI, persistent upgrades, new SSH mechanics, economy and run integration. Treat the [V1 design](connections-topology-generation-v1.md) as the source of placement intent.

## Snapshot input

1. In V1.1 choose **Full tree**, set **Nodes** to the desired count, search the branch and click **Inspect**. Use **Export path JSON**. Include the unmodified export and explicit branch ID with a test case. Preserve the seed as text.
2. Support the path export with `version` equal to `"1.1"`. Resolve exactly one match in `states[]` by `id`. The path can include previews. Neither its last element nor the current comparison identifies the requested state reliably. A sibling only present in `offers` must first be inspected and exported on its own path. Full tree imports are outside V0.
3. Parse into plain data and validate before binding a scene. Keep fractional coordinates and nested point arrays intact. Report the seed, state, field and offending ID on failure. A bad import should leave the test scene stopped with one actionable diagnosis. Never silently substitute an authored board, skip a link or reroute an invalid path.

| Field | Meaning for the loader |
| --- | --- |
| `seed`, `settings`, `geometryModel`, `states[].id` and `parent` | Record provenance. The file contains the actual layout. A seed alone cannot reconstruct it in Unity. |
| `depth` | Count of internal nodes, 3 through 9. |
| `nodes[].id`, `type`, `slot` | Preserve instance identity and type. Slot determines the card center and footprint. The state's own `type` describes the acquisition. |
| `edges[].id`, `a`, `b` | A single undirected physical link. Stable key built from the sorted endpoint IDs joined by `~`. |
| `path`, `faceA`, `faceB`, `sharedA`, `sharedB` | Ordered card-border points from `a` to `b`, endpoint faces and occupancy. Preserve approach and offset as well as interior turns. |
| `panel` | Lab reservation `[xMin, yMin, xMax, yMax]`. Compare it with the actual summary bounds in diagnostics. Unity retains its normal summary behavior. |
| `stats`, `changes`, `reason`, `diagnostics`, `validation` and selection metadata | Review evidence only. Unity computes actual routes, demand, timing and outcomes. |

Check counts, unique IDs and slots, recognized types, valid endpoints and keys, connectivity and the EXT/DB/CACHE leaf rules. Require finite in-bounds points with nonzero orthogonal segments, valid face contacts, at most two links per face, a free end for each bent link and clear space for the recorded bands and panels. Reject malformed inputs even if the export's `validation` list is empty. Keep a valid snapshot that produces a rendering defect as a reproducible test case.

### Coordinates and identity

The HTML board is 1240 × 1012 with y increasing downwards. Slots 0–8 are row-major with x = 340, 720, 1100 and y = 140, 506, 872. EXT slots 9–11 use x = 39 and the same three rows. In the authored Endgame layout's local coordinate frame use `(x - 604, 506 - y)`. Verify the transform against the actual network container. Apply it to every path point and reorder the transformed rectangle bounds. Preserve the existing 32% terminal split and fixed footprints at both review resolutions.

For `1701 / r.3.2`, API1 is at slot 4, mapping to `(116, 0)`. Its right border is x = 212. The DB1 link leaves at `(212, -48)`. The DB2 link leaves at `(212, 48)`, turns at `(306, 48)` and `(306, 366)`, and reaches DB2 at `(400, 366)`. Use this as a numeric fixture for offsets, the y flip and reverse traversal. Counting those two turns as extra hops would change gameplay.

Give physical edges deterministic command IDs within the snapshot, for example by numbering sorted endpoint keys. Show the key-to-ID mapping in diagnostics and use the same IDs on the board and in `probe`. The HTML comparison's E-numbers can change with its neighboring state.

## Bind existing gameplay

- **Before the first simulation step.** Reuse the authored instrument and link prefabs and the ordinary presentation path. [TopologyStressHarness](../../Assets/Scripts/Connections/TopologyStressHarness.cs) demonstrates early binding through [SimulationHost](../../Assets/Scripts/Connections/SimulationHost.cs). That harness disables automatic traffic. A playable snapshot must also configure the traffic director and all scene references before the host starts.
- **Traffic.** Bind the actual EXT instances as weighted origins. Supply explicit target instance lists per enabled PURPOSE using the existing profile and [director](../../Assets/Scripts/Connections/ConnectionTrafficDirector.cs) mechanisms. Include a documented fallback for an absent service or omit the incompatible profile with a visible reason. Validate reachable targets for all enabled legitimate and hostile activity, including any scenario-specific node references. Avoid changing demand silently between comparisons.
- **Operations.** Retain the host's real route selection, rerouting, target LOAD allocation, WORK, deadlines, probes, threats and existing outcomes. No additional processing cost for a transit node or bend. Log actual origin, operation, destination and edge keys so a difference from the lab can be traced to routing, policy or geometry.
- **Policy bindings.** For this test, designate API1 and CACHE1 when present. Keep the existing unavailable response when CACHE is absent. Additional instances can be destinations or transit nodes according to role. Do not imply independent SSH slots on duplicates or install the lab's suggested CACHE policies automatically.
- **Presentation.** Feed offsets and waypoints to [PhysicalLinkView](../../Assets/Scripts/Connections/PhysicalLinkView.cs) and the current [path](../../Assets/Scripts/Connections/PhysicalEdgePath.cs), [port packing](../../Assets/Scripts/Connections/NodePortPacking.cs) and [summary](connection-summary-presentation-v1-1.md) code. Capture the differences between exported reservations and real results. A reservation is a hypothesis about available space.

## Repeatable cases

All IDs below use seed `1701` with V1.1 defaults. The last two columns count permanent entrances and shared faces.

| Branch | Internal | Test | EXT | Shared |
| --- | ---: | --- | ---: | ---: |
| `r` | 3 | Smallest start, no CACHE, ordinary routes and unavailable policy | 1 | 0 |
| `r.3.2` | 5 | Numeric geometry fixture and two DB targets | 1 | 1 |
| `r.3.2.1` | 6 | API2 takes the entrance and AUTH1. Check which routes still use API1. | 1 | 1 |
| `r.3.2.2` | 6 | JOBS1 leaf and two shared faces | 1 | 2 |
| `r.3.2.3` | 6 | FILES1 and EXT2 at AUTH1. Use for the controlled ingress comparison. | 2 | 1 |
| `r.2.1.2.1` | 7 | WEB, CACHE and two entrances on an intermediate board | 2 | 1 |
| `r.1.1.1.2.3.1` | 9 | One entrance and a loop. Check route choice and probe coverage. | 1 | 2 |
| `r.1.1.2.1.1.2` | 9 | Two entrances on a full board | 2 | 1 |
| `r.1.1.3.1.1.1` | 9 | Three entrances, three shared faces and three bends | 3 | 3 |

### Is a second entrance worth accepting?

Use `r.3.2.3` twice. Keep both interfaces drawn. First direct all arrivals through EXT1. Next, distribute the same total arrivals evenly between EXT1 and EXT2. Keep service targets, timing, importance, hostile mix, operation requirements, policies and player instructions comparable. Record the arrival sequence to check that only origin assignment changed. This isolates traffic distribution from acquiring FILES1 or moving a card. A later comparison can measure the visual cost of an extra interface.

Compare per-link traffic, the best single probe position, actual distinct classifications in equal probe windows, API1 coverage, target pressure, missed deadlines and operator attention. Ask where the player would probe next and why. A route passing an edge does not guarantee a classification. Respect the [active window and cooldown](connections-probe-v0.md). Keep EXT2 optional pending evidence of a benefit or a deliberate difficulty goal.

## Review and exit criteria

1. **Automated checks.** Verify node, slot, link, face, waypoint and command-ID mappings on reload. Exercise invalid version, missing state, duplicate slot, dangling link, diagonal, third attachment and conflicting reservations. Verify no stale references to the old scene or a previous load.
2. **Presentation.** At 1920 × 1080 and 1280 × 720 capture idle, one per edge, uneven traffic, three and six on both links of a shared face, and simultaneous summaries on neighboring links. Check both travel directions, transitions back to detail, identity ownership, sockets, labels, bends, payloads and terminal focus. Record the first failure by state, edge keys, occupancy and resolution. Keep a failure visible in the report even if a different arrangement fits.
3. **Interactive Play Mode.** Operate the starter, shared-face case and full board with actual generated traffic. Probe a shared edge, inspect a connection, configure API, redirect a matching READ through CACHE and finish or fail a shift normally. Check restart. Open the existing Small, Advanced, Endgame and Packet scenes independently for regressions.
4. **Decision.** Report which layouts ran faithfully, where rendering first failed, and what changed for the operator. Separate bad input, binding errors, renderer limits and uninteresting choices. Use the evidence to revise a specific placement rule or test a node benefit before committing to a Unity generator.
