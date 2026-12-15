# Connections topology snapshot V0 — implementation review

This branch adds `Assets/Scenes/ConnectionsTopologySnapshot.unity`, a standalone
Connections shift that loads one exact V1.1 offline-lab path state before the
simulation starts. It copies Endgame's authored instrument and physical-link
objects and reuses its terminal, simulation, path/identity renderer, integrity
presentation, traffic director and shift settings. The existing scenes and
Employment Run schedule are unchanged.

## Use

Open the snapshot scene directly. On `SimulationHost`, edit the
`TopologySnapshotHarness` component:

- **Path Export:** one of the `Assets/TopologySnapshots/1701-*.json` TextAssets.
- **State ID:** the exact `states[].id`; previews later in the path are ignored.
  The default is `r.3.2` in `1701-r.3.2.3.json`.
- **Traffic Seed:** fixed by default at `1701` for repeatable arrivals.
- **Ingress Weights:** `EXT1`, `EXT2`, `EXT3`. Only present interfaces are bound.
  Keep `EXT2` in the list at weight `0` for the controlled comparison.

Stop and enter Play Mode again after a selection change. No runtime topology
swap or scene reference wiring is needed. The Unity Console prints seed/state,
traffic seed, every deterministic `E# = endpoint~endpoint` mapping and service
fallback. The board's command IDs use sorted endpoint keys, not the lab's
comparison-local E-numbers. An invalid export stops the host and logs the
seed/state/field diagnosis; the network header also shows the error. It never
falls back to Endgame.

The seven JSON fixtures are byte-for-byte copies of the supplied
`Uptime-1701-V1.1.zip` path exports. The file named for each branch also
contains its ancestors and automatically populated future preview states.

| Case | Select path file | State ID |
| --- | --- | --- |
| Starter, no CACHE | `1701-r.3.2.3.json` | `r` |
| Shared-face reference | `1701-r.3.2.3.json` | `r.3.2` |
| API2 sibling | `1701-r.3.2.1.json` | `r.3.2.1` |
| JOBS sibling | `1701-r.3.2.2.json` | `r.3.2.2` |
| FILES and EXT2 sibling | `1701-r.3.2.3.json` | `r.3.2.3` |
| Seven internal | `1701-r.2.1.2.1.json` | `r.2.1.2.1` |
| Nine internal, one entrance | `1701-r.1.1.1.2.3.1.json` | `r.1.1.1.2.3.1` |
| Nine internal, two entrances | `1701-r.1.1.2.1.1.2.json` | `r.1.1.2.1.1.2` |
| Nine internal, three entrances | `1701-r.1.1.3.1.1.1.json` | `r.1.1.3.1.1.1` |

## Gameplay binding

The scene keeps Endgame's fixed total legitimate demand, hostile opportunity
interval, PURPOSE weights, workloads, CREDIT target and failure limit for all
snapshots. Each present EXT becomes a weighted ambient origin, including a
zero-weight entry so classification and random-draw order remain stable.
Every configured PURPOSE uses all instances of the first available target
type. The explicit fallback order is:

| PURPOSE | Destination order |
| --- | --- |
| `inventory-sync` | JOBS, DB |
| `sales-export` | RPT, DB |
| `storefront-page` | WEB, API |
| `queue-dispatch` | QUEUE, JOBS, API |
| `file-archive` | FILES, RPT, DB |

All other authored PURPOSEs and development profiles retain their original
service type, resolved to the available instance IDs. The authored
`payload-launcher`'s DB destination resolves to DB1. API1 and CACHE1 are the
only configurable policy instances; absent CACHE returns the existing
unavailable receipt. Existing WORK, target-node LOAD, routing, deadlines,
probe, infection, payload, worm, integrity and ending code executes without
new node or link resource costs. Waypoints are presentation geometry only.

## Automated evidence

Unity 6000.3.11f1 compiled the branch. `TopologySnapshotWitness.Run` passed
for all nine exact state selections, sorted short IDs, the numeric `r.3.2`
shared-face path, scene defaults, and malformed version, missing state,
duplicate slot, dangling endpoint, diagonal path, third attachment and
conflicting summary reservation. The Play Mode [batch record](play-batch.txt)
checks the actual node roster, card footprint and position, every forward and
reverse path waypoint, target references, API/CACHE bindings and generated
arrivals. It contains all nine states; the starter and reference shifts ended
with `CoreBreached` under no player action. The three nine-node matrix cases
were observed through 81 simulation seconds. A longer one-entrance nine-node
run was observed through about 345 seconds: CREDIT plateaued at 1788.9/1800,
without an ending, and became very slow under sustained crowding. It was
stopped before a full-shift result. This is an automated performance
observation, not a measured interactive frame rate.

The [capture plates](Captures) show the default reference scene at 1920x1080
and 1280x720: idle, one per shared edge, uneven 3/1, three per edge, six per
edge, `probe e3`, concurrent neighboring traffic, and return to individual
detail. These use the real scene and renderer with synthetic long-lived hostile
connections to hold exact occupancies. The [panel measurements](Captures/measurements.txt)
compare actual summary bounds in board-local coordinates with the lab's
reserved rectangles. At six per edge, E3 and E4 enter summary mode. E4's
actual summary sits near API1 at `(242,-17.5)` with size `128x131` when
neighboring traffic is present; its lab reservation is `(241,299)` with size
`130x134`, and the two do not intersect. With 12 on neighboring E1 plus six
each on E3/E4, E1 reports summary active but has no visible summary panel in
either resolution (two panels for three summary edges). This is the first
observed renderer limit; the topology and route remain valid. After the
departures, E3 returns to one individual identity and no summary panel. The
captures do not establish keyboard focus or subjective readability in motion.

The same-seed `r.3.2.3` ingress comparison generated 26 arrivals with the
same arrival times, profiles and targets in both runs. A (EXT1=1, EXT2=0)
assigned all 26 to EXT1; B (1/1) assigned 11 to EXT1 and 15 to EXT2. Physical
link uses changed from E5=26/E6=0 to E5=11/E6=15; API1 route coverage fell
from 26/26 to 22/26, and mean route length rose from 1.58 to 1.85 links.
Both runs had peak target requested LOAD/capacity 2.24, five service timeouts,
five legitimate failures, CREDIT 448.6 and `CoreBreached` near 194 seconds.
In equal probe windows from t=100 to 110, one-second samples saw `probe E5`
classify one live connection in A and zero in B; `probe E6` classified one
in B. A route count
alone would not have established this result. Operator attention and travel
remain unmeasured without an interactive playtest.

The existing Lifecycle, Traffic and Endgame scene witnesses passed. Two older witnesses
failed on current canonical assets outside this scene: Geometry expects a
four-node, three-link `Connections.unity` although it now has five nodes and
four links; Resource expects an older inspect-header pill geometry/color.
Neither failure was treated as snapshot-scene evidence. Unity did not run a
human interactive session.

## Manual review

At both 1920×1080 and 1280×720, inspect the default `r.3.2` idle board.
Its API1 right-face links must leave at `(212,-48)` and `(212,48)`, with the
DB2 link turning at `(306,48)` and `(306,366)`. Use `probe e3` for API1~DB1
and `probe e4` for API1~DB2; check probe clips, labels, sockets, payload
paths, reverse travel and keyboard focus. In the terminal, inspect a live ID,
run `ssh api1` and select a PURPOSE, then `ssh cache1` and select a READ
PURPOSE; verify that its READ route actually redirects. On `r`, verify
`ssh cache1` reports unavailable.

For the ingress comparison, select `r.3.2.3` twice with identical traffic
seed and other scene settings. In A set EXT1=1 and EXT2=0; in B set both to
1. Leave both entries in the Inspector. Compare route and probe coverage on
the two entrances, target pressure, missed deadlines and operator travel.
The batch record lists actual queued arrivals and link uses; route passing
alone does not establish a probe classification.

For the visual limit, compare `06-neighbor-summaries` with `07-return-to-detail`
in the capture folder. In Play Mode, test forward and reverse travel, payload
paths, live probe clipping, identity ownership, sockets and terminal focus.
A human should operate a full starter, five-node and nine-node shift with
commands, then open Small, Advanced, Endgame and Packet scenes independently.
The nine-node full shift, CACHE READ redirection, and interactive input focus
remain open review steps.
