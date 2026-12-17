# Connections topology snapshot V0 — implementation review

This branch adds `Assets/Scenes/ConnectionsTopologySnapshot.unity`, a standalone
Connections shift that loads one exact V1.1 offline-lab path state before the
simulation starts. It copies Endgame's authored instrument and physical-link
objects and reuses its terminal, simulation, path/identity renderer, integrity
presentation and traffic director. It resolves reference-shift demand and
CREDIT through the Run Director formula. The existing scene layouts and
Employment Run topology schedule are unchanged; canonical growth defaults
were corrected in the stabilization pass below.

**Human playtest closeout (December 17, 2026):** The player completed an
ordinary run on the default five-internal-node `r.3.2` snapshot and reported
that the gameplay felt totally fine. This is sufficient to continue exploring
topology progression. Interactive performance was acceptable in that session,
but no comprehensive frame-time, CPU/UI, GC or memory profile was taken.
Larger-network balance, existing presentation concerns, additional node
benefits, acquisition timing and actual topology progression remain open.
This report preserves earlier batch and offscreen evidence as provenance.

## Use

Open the snapshot scene directly. On `SimulationHost`, edit the
`TopologySnapshotHarness` component:

- **Path Export:** one of the `Assets/TopologySnapshots/1701-*.json` TextAssets.
- **State ID:** the exact `states[].id`; previews later in the path are ignored.
  The default is `r.3.2` in `1701-r.3.2.3.json`.
- **Traffic Seed:** fixed by default at `1701` for repeatable arrivals.
- **Reference Shift Number:** `3` by default. The disabled Run Director's
  configuration resolves legitimate and hostile mean arrivals, company event
  gaps and CREDIT using the normal progression formula. The traffic seed stays
  independent of the Run Director shift seed.
- **Ingress Weights:** `EXT1`, `EXT2`, `EXT3`. Only present interfaces are bound.
  Keep `EXT2` in the list at weight `0` for the controlled comparison.

Stop and enter Play Mode again after a selection change. No runtime topology
swap or scene reference wiring is needed. The Unity Console prints seed/state,
traffic seed, every deterministic `E# = endpoint~endpoint` mapping and service
compatibility fallback or exclusion. The board's command IDs use sorted
endpoint keys, not the lab's comparison-local E-numbers. An invalid export
stops the host and logs the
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

The scene uses the selected reference shift's total legitimate demand, hostile
opportunity interval, company event cadence and CREDIT target. It retains the
authored PURPOSE relative weights, workloads and failure limit. Each present
EXT becomes a weighted ambient origin, including a
zero-weight entry so classification and random-draw order remain stable.
Every eligible PURPOSE uses all instances of the first available compatible
target type. Selection weights are normalized over that eligible pool, so
duplicate instances split destinations without increasing total arrival rate.
The service rules are:

| PURPOSE | Destination order |
| --- | --- |
| `inventory-sync` | JOBS, DB |
| `sales-export` | RPT, DB |
| `storefront-page` | WEB only |
| `queue-dispatch` | QUEUE only |
| `file-archive` | FILES only |

The original `product-lookup`/DB, `customer-login`/AUTH,
`cart-pricing`/API and `order-submit`/API rules remain. Missing services remove
their PURPOSEs from ambient traffic and API/CACHE choices. Hostile wrong
destination anomalies still use their existing generation path. Company
Operations uses Small content on the starter and five-node reference, and
filters Advanced events against the available PURPOSEs on larger snapshots.
Its recorded shift manifest includes explicit event exclusions and opening
substitutions. The authored
`payload-launcher`'s DB destination resolves to DB1. API1 and CACHE1 are the
only configurable policy instances; absent CACHE returns the existing
unavailable receipt. Existing WORK, target-node LOAD, routing, deadlines,
probe, infection, payload, worm, integrity and ending code executes without
new node or link resource costs. Waypoints are presentation geometry only.

The Run Director defaults and serialized settings in the four Connections
scenes are legitimate growth `0.10`, hostile growth `0.25`, event growth `0`,
and CREDIT growth `0.25`. The snapshot uses reference shift 3 with its own
seed `1701`; the earlier Endgame-fixed observations below are historical and
must not be read as measurements of this stabilization pass.

## Automated evidence

### Stabilization pass (current branch)

`SnapshotStabilizationWitness` ran in Unity 6000.3.11f1 batch Play Mode on a
disposable copy of this project. Its [per-destination record](stabilization-diagnostics.txt)
covers 180 simulation seconds each on r.3.2 with hostile generation off and on,
the starter, and the nine-internal-node one-entrance path. It checks every
queued legitimate operation's intended destination against its PURPOSE service
role, validates all 20 scheduled company events, verifies the reference shift
demand/CREDIT, and records planned arrivals and peak requested, allocated and
shortfall LOAD by node with legitimate and hostile contributions separated.
The fixed seed selected accidental virality. The reference has five internal
nodes plus EXT1, so it uses the existing Small event catalog with 60 planned
requests in its full manifest; no substitution is needed there. Larger
snapshots use Advanced content and record exclusions and opening substitutions
when an authored event needs an absent service. A separate composer check passed
Product Launch and Accidental Virality with WEB absent: it kept 20 compatible
events in each circumstance and recorded both opening substitutions. A configured `product-lookup` READ
on r.3.2 committed to CACHE and applied the authored LOAD and WORK multipliers
to the authoritative connection state. The witness opened API and CACHE SSH,
applied a selection through each authored button and checked terminal input
restoration after closing. It also checked that Endgame's nine PURPOSEs plus
NONE fit the ten authored rows. Keyboard arrow/Enter navigation and visual
layout still require a human Game View check.

At r.3.2, legitimate-only API1 peaked at **8.4 requested / 8.4 allocated
LOAD**, with **no shortfall**. Hostile-enabled API1 peaked at 8.7 legitimate
and 15.0 hostile requested; its total node shortfall peaked at 6.9. DB1
reached 14.2 legitimate requested with 4.2 shortfall in the legitimate-only
run. Planned legitimate destinations were API1 3, DB1 6, DB2 3 and AUTH1 2,
so the missing WEB/QUEUE/FILES services no longer route to API. The five-node
CREDIT result was 628.5/1250 at t=180 in both diagnostic runs, with no player
intervention. The player's previously reported 18 legitimate API LOAD is not
reproduced under the corrected Small event content and reference shift 3
settings. DB1 pressure remains a batch observation; the player's subsequent
ordinary five-node playtest felt totally fine. Configured CACHE READ remains a
management option.

The starter's legitimate API peak was 8.7, while DB1 reached 19.8 requested.
The nine-node case planned 21 legitimate arrivals across API, DB, RPT and WEB;
its API legitimate peak was 4.4. These are deterministic diagnostics, not a
measure of interactive frame time or a balance sample across seeds.
`RunDirectorWitness` passed its progression and authored Small/Advanced scene
checks. `RunDirectorPlayWitness` passed an actual Play Mode Small-to-Advanced
shift transfer, preparation, failed shift, and fresh employment restart in the
disposable project copy. Its wait now observes the Advanced scene load before
asserting transfer state. No detailed interactive frame-time, CPU/UI, GC or
memory profile was captured. For performance investigation, compare the Small,
Advanced and snapshot scenes at similar activity and capture Unity Profiler
Timeline, CPU Usage and UI details plus GC allocation spikes when stutter occurs.
Inspect SSH arrow/Enter selection, Escape closing and terminal prompt focus,
and `inspect` readability while multiple labels are active.

### Original V0 capture and traffic evidence (historical)

Unity 6000.3.11f1 compiled the branch. `TopologySnapshotWitness.Run` passed
all nine state selections and malformed-input checks. The Play Mode
[batch record](play-batch.txt) verifies each bound card and actual visible
`NodeInstrumentView` ID, including DB1/DB2 and multi-EXT cases. It checks
forward/reverse physical waypoints and occupied straight edges with authored
offsets, plus target and policy bindings. API1 and CACHE1 are the configurable
instances; the starter without CACHE reports it unavailable. Terminal help
uses the available instance IDs. A separate nine-state
[binding record](binding-checks.txt) confirms that all eight applicable
fixtures keep their occupied straight edge on the authored idle path in both
directions, with a 96-pixel single-line attachment budget in these cases.

### Capture method and observed presentation

The old capture disabled `SimulationHost`. That also made
`ConnectionGameplayDisplay.Frozen` true, giving every shared `LogicalPathView`
a zero `FrameDelta`. `AdvanceVisual`, relayout, heartbeat and summary recovery
could not settle before the offscreen render. This explains the stale one-edge
and E1 plates. The corrected plate pass leaves the host enabled, disables
ambient generation, adds long-lived synthetic review connections, and waits
for the expected number of established visual paths, completed relayout and
three ready frames. It allows at least 1.8 real seconds after each change and
3.2 seconds for summary recovery; a 12-second timeout reports counts and the
identity diagnostic. Identity layout, TMP and canvas updates run in ordinary
frames. It then renders comparison plates with the existing temporary
Screen Space Camera and RenderTexture at 1920x1080 and 1280x720.

The graphics-enabled batch Editor did not write a file when
`ScreenCapture.CaptureScreenshot` was requested. Thus these plates remain
**offscreen comparison images**, not verified normal Game View captures. To
capture the authored canvas during ordinary Play Mode, use
**Tools > Connections > Snapshot > Capture Current Game View** after allowing
traffic and labels to settle. That action requests `ScreenCapture` on the next
rendered frame without changing the canvas. Compare an ordinary Game View
image at the same resolution and traffic against the plates before using
offscreen color, shader, text size or subjective readability as visual truth.

Against the previous plates at the same requested resolutions, the new
`01-one-each` image has both logical paths, pills and refreshed `1 / 10`
instrument LOAD where the old image had none and showed `0 / 10`.
`04-six-each` now shows six identities per shared edge before the probe stage;
previously the six identities only appeared in the next plate at the same
simulation time. The occupied strips now meet the authored physical centers
and destination sockets, rather than a second attachment offset. The
terminal frame and typography retain the same offscreen scaling and retro
palette; instance IDs are now explicit. These comparisons show the effects
of settlement, port and label corrections. They cannot isolate Game View
shader, color or text rendering differences because batch `ScreenCapture`
produced no image.

In the regenerated [plates](Captures), one connection on each shared edge is
visible, six per edge show six visual paths, and 12 on E1 alongside six each on
E3/E4 show all 24 paths and three summary panels at both resolutions. The old
missing E1 panel was a capture artifact. After the extra connections depart,
E3 returns to one individual identity and no panel. The
[measurements](Captures/measurements.txt) show a remaining placement difference:
E4's panel is `(242,60)` with size `128x131` in board-local coordinates, while
the lab reservation is `(241,299)` with size `130x134`; they do not intersect.
The lab reservation is a hypothesis, not a runtime constraint. Its effect on
readability and input still needs a normal Play Mode review.

### Planned traffic, committed routes and PROBE

The controlled `r.3.2.3` runs leave **API policy=none, CACHE policy=none**.
Both generated the same 26 arrival times, profiles and targets. With ingress
weights `(EXT1,EXT2)=(1,0)`, all 26 planned arrivals use EXT1; with `(1,1)`,
11 use EXT1 and 15 use EXT2. Planned API1 coverage is 26/26 versus 22/26;
planned E5/E6 link use is 26/0 versus 11/15. Mean planned route length is
1.58 versus 1.85 physical links.

The recorder has 32 committed operation routes in each run, including later
operations on the 26 connections. The witness uses the last recorded route
per connection and operation, including reroute/reconfiguration records when
present. No route changes occurred in these runs. Committed API1 coverage is
32/32 versus 28/32; committed E5/E6 use is 32/0 versus 15/17. These operation
counts have a different denominator from arrival counts. Peak target requested
LOAD/capacity was 2.24 in both. Both reached CREDIT 448.6/1800, five timeouts,
five legitimate failures and `CoreBreached` near 194 simulation seconds.

At t=100, `probe E5` was activated in each run; `probe E6` was activated in a
third `(1,1)` run. The witness sampled every 0.02 simulation seconds through
t=110 and applied the runtime's live-route and traversal eligibility rule.
Each window yielded **zero unique eligible connections**, legitimate or
hostile, and zero disguised revelations. The prior count of one was based on
`Identity.IsRevealed`, which only covers disguised identities and came from a
run with unintended policies enabled. Route coverage alone does not establish
PROBE benefit; choose additional windows in interactive play.

A separate snapshot route check selects **CACHE policy=product-lookup,
API policy=none**. A matching READ planned for DB1 commits `EXT1~API1~CACHE1`
with actual destination CACHE1; the recorder agrees. This is isolated from
the ingress comparison. It checks route commitment and destination, while
interactive SSH selection and in-flight redirection remain manual checks.

### Nine-node performance and regressions

The [performance samples](performance.csv) compare normal and accelerated
one-ingress nine-node runs with simulation/real time, active and resolved
connections, logical/departing views, pills, panels and memory. Both reached
the same natural `ShiftComplete` at t=347.35 with CREDIT 1836.5/1800 and 43
arrivals. Normal speed took about 350 real seconds after initialization
(366 seconds including Editor startup). It kept path views near the live
connection count: at t=200 it had 9 live/9 views/0 departing; at t=300,
10/10/0; at ending, 8/9/1. The accelerated witness disabled the host and
advanced ten simulation seconds per Editor update. The disabled host froze
`ConnectionGameplayDisplay.FrameDelta`, so completed path views could not
finish their real-time departure. At t=200 it had 9 live/27 views/18
departing; at t=310, 10/38/28; at ending, 8/43/35. Its t=200-to-250 interval
took 42 real seconds and t=310-to-ending took 338, for 562 real seconds total.
The old near-ending slowdown is therefore reproducible as a **witness
artifact** from stale presentation objects and rising layout work. The
normal-speed simulation reached the ending without that backlog. Managed
bytes fluctuated in both runs; Unity allocated memory stayed roughly
239–258 MB in these samples, with no sustained growth matching the slowdown.
This is batch timing, not an interactive frame-rate measurement. A full
manual nine-node session remains useful for assessing responsiveness.

The fixed-board, orthogonal-edge, identity and traffic regression suites
passed; the 28-case summary presentation, Lifecycle, Endgame scene, 221-check
operation routing/CACHE, PROBE and Payload Launcher witnesses also passed.
The broad presentation regression runner still reports Geometry's former
four-node `Connections.unity` expectation. Its Payload and Worm witnesses
also throw when they access `NodeStatusPresenter.ViewFor` in the fixed-board
Advanced scene; that status view is absent in the current authored
presentation, before either witness reaches its later checks. These are
unresolved legacy-witness failures, not evidence of a snapshot route or
socket failure. The previously identified Resource inspect-header expectation
was outside this pass and was not rerun. The later human five-node session
reported comfortable gameplay; these legacy witness failures remain recorded.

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
The batch record separates queued plans from committed operation routes and
their link uses; route passing alone does not establish a probe classification.

For shared-face presentation, compare `06-neighbor-summaries` with
`07-return-to-detail` in the capture folder, then capture the same states
through the ordinary Game View. In Play Mode, test forward and reverse travel,
payload paths, live probe clipping, identity ownership, sockets and terminal
focus.
The default five-internal-node ordinary shift has now received a successful
human playtest. Human-operated starter and nine-node full shifts, in-flight
CACHE READ redirection, presentation at dense occupancy and detailed frame-time
profiling remain open review steps. Additional node benefits, acquisition
timing and progression should be tested separately rather than inferred from
this one successful shift.
