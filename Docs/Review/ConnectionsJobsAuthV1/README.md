# JOBS, AUTH and DISRUPTED V1 review

Runtime implementation commit `8f32cfc`, based on merged main `b19cd55` (#187 + #188). See the
[implementation decisions and provisional tunings](../../Connections/connections-jobs-auth-v1-implementation.md).
The agreed source designs are preserved. This is a playable foundation; human
acceptance and final progression/acquisition balance are pending.

## Deterministic mechanics and regressions

`Assets/Editor/JobsAuthWitness.cs` supplies isolated tests with ambient/company
traffic, Integrity endings and ordinary DB wear disabled. Traversal is accelerated
except the explicit full reconnect checks. Tasks use actual operations, routes,
allocator, accounts and existing business ledgers; no display-only work model.

[100 mechanical checks](mechanical-checks.txt) exercise all three creation paths,
interrupted original/internal schedulers, causal hostile delivery and duplicate
source prevention, two-slot membership changes, preserved identity/WORK/deadline,
ordinary full reconnection with zero traversal WORK, CACHE progress reset,
waiting expiry, cancellation/kill, once-only CREDIT/failure including IMPORTANT,
shared target oversubscription and foreground resource release, relay handoff
accounting, user mixtures/anomalies, protected MASKED/reactive identity kills,
account refusal/re-enable, timed disruption/delivery prevention, duplicate JOBS
and AUTH, and no-JOBS/no-AUTH capability behavior.

[Focused regression receipts](regressions.txt) cover Infection, Operation Routing
& CACHE, Recorder, Infrastructure/DB, CORRUPTOR/coordinated recipes, Business
Importance, Run Director, #183 Performance Optimization, MASKED and Reactive
Identity. The legacy suites isolate ordinary DB wear and disable new random
substitution/disruption, retaining their exact original fixture assumptions.
The #183 witness retains the original lane/packing fingerprints and algorithms;
[189 exact packing/lane results](layout-fidelity-checks.txt) passed across the
three authored scenes.

Two older extra suites fail identically on this feature and unchanged merged
main: ResourceWitness expects an old inspect-pill size/color, and GeometryWitness
expects the old four-node/three-link topology. Neither assertion was weakened.
[Feature historical check](historical-fixture-failures.txt) and
[merged-main run](main-historical-fixture-checks.txt) retain the actual errors.
The latter runs the original broader PerformanceInvestigation.Validate unchanged;
its historical Payload/Recorder cases also fail without the DB-wear isolation
used by the focused suites above. These receipts are not claimed green.

[Representative recorder run](representative-run.json) contains real task,
account-revocation/refusal and business receipts, concrete definitions and
snapshots. IDs are simulation keys; visible aliases remain presentation data.

## Native rendered keyboard evidence

[344 Game View checks](game-view-checks.txt) passed at 1920×1080 and 1280×720.
All 18 PNGs are normal rendered ScreenCapture output from a focused Game View,
with the committed prefabs. Each resolution covers NETWORK task markers,
INFRASTRUCTURE summaries, INSPECT USER, JOBS CONTROL and five-row scrolled QUEUE,
AUTH linked sections, account disable, disruption and stored-policy restoration.
The script uses Input System keyboard events for navigation, reordering, X,
filtering/Backspace and Escape. CLEAN and INTRUSION suppress background Tab and
restore the previous SSH input owner. SSH text overflow and frame/viewport bounds
are asserted, rather than inferred from image dimensions.

- [JOBS queue at 1280×720](Captures/jobs-queue-scrolled-1280x720.png)
- [AUTH sections at 1280×720](Captures/auth-linked-sections-1280x720.png)
- [INSPECT USER at 1920×1080](Captures/inspect-user-1920x1080.png)
- [NETWORK task markers at 1920×1080](Captures/network-controlled-tasks-1920x1080.png)
- [Disrupted AUTH at 1920×1080](Captures/auth-disrupted-1920x1080.png)

The two authored prefab diffs include Unity-native TMP reserialization/reordering.
No committed scene geometry or serialized scene settings changed.

The fixture disables shift stopping, ambient/company generation, Integrity and
ordinary DB wear, and uses accelerated travel. Consequently the legacy HEALTH
header is visible; ordinary committed CREDIT/shift scene settings are unchanged.
Terminal history persists between the two resolution exercises and can show
previously resolved fixture cards. These images establish actual layout and
keyboard behavior, not human gameplay acceptance or balance.

[494 real progression checks](progression-checks.txt) passed across all seven
consecutive shifts from three through nine internal nodes, using tree1701 and
actual offer/preview/confirm transitions (`1,1,3,1,1,1`). The path includes JOBS
from depth5 and duplicate DBs. Each new shift enables fresh accounts, clears
queues, binds the new topology and retains the accepted CREDIT growth. Actual
internal execution establishes, pauses with preserved WORK/zero LOAD, and
reconnects under the retained ID. Eight native progression captures cover
3/5/6/9-node boards at both resolutions, with instrument text, frame bounds,
anchors and non-overlap checked. See the
[nine-node 1280×720 board](ProgressionCaptures/progression-9-1280x720.png).

## Legitimate-only pressure trial

[Raw paired results](legitimate-only.csv): fixed seeds 1701, 42, 9001; 600 simulated
seconds each with JOBS disabled/enabled on ConnectionsEndgame. Normal 0.6s/link
travel, natural LOAD variation, 1.5× ordinary service deadlines and ordinary DB
wear are enabled. Hostiles, company events, Integrity and shift stopping are
isolated so each full observation interval completes. No maintenance/intervention
or reactive generation occurs.

| Seed | Arrived/admitted in each trial | Total failures off/on | Tasks created/completed/failed | Peak queue |
| --- | --- | --- | --- | --- |
| 1701 | 66 / 66 | 0 / 0 | 9 / 4 / 0 | 5 |
| 42 | 81 / 81 | 9 / 9 | 10 / 4 / 0 | 6 |
| 9001 | 62 / 62 | 2 / 2 | 14 / 9 / 0 | 6 |

Every arrival was admitted in both configurations; clean JOBS generated no hostile
task. At the cutoff, 5/6/5 unfinished tasks remain, so lower earned CREDIT with
JOBS (3868.899 / 4245.071 / 3516.272 versus 4244.032 / 4564.004 / 3618.048)
reflects deferred obligations, not an extra business arrival stream. This finite
trial found no task failures or growth beyond six queued obligations. It does
not establish long-run stability or that ordinary legitimate failures disappear:
seeds 42 and 9001 already have foreground failures without JOBS. Task deadlines
and scheduling overhead remain provisional; do not silently retune CREDIT or the
accepted progression to disguise that open playtest question.

## Rendered performance

[Measurements, raw frames and reproduction](PERFORMANCE.md) cover28 native player
cases with14 exact outcome comparisons. The six ordinary main/feature comparisons
match settings and physics; task churn/revocation/combined cases match their
no-layout controls. Ordinary distributions remain close to main. Churn raises
tail latency, and mass revocation/added arrival bursts retain visible short
stalls; the measurements document those costs rather than promise60fps. All
measured full stress frames keep layout coalesced to at most one pass.

## Manual Play Mode guide

For normal gameplay, open ConnectionsEndgame or the opt-in progression scene and
Play with committed defaults. Mechanical correctness is covered above; human
review is for attention, readability and the scheduling/revocation tradeoffs.
The temporary isolation settings below are only for reproducing developer fixtures.

1. Open `Assets/Scenes/ConnectionsEndgame.unity`. For an isolated review disable
   Run Director **Run Enabled**, Simulation Host **Shift Enabled** and Integrity
   **Enabled**, Connection Traffic Director **Auto Generation Enabled**, and set
   Company Operations Director **Mode = Disabled**. Keep normal 0.6s/link travel.
   These are temporary Inspector choices; the committed scene defaults are unchanged.
2. Play; Tab switches NETWORK / INFRASTRUCTURE. `ssh JOBS` opens CONTROL.
   Enter pauses; Escape returns to the terminal. Issue `jobstest auto` seven times
   while paused. Reopen SSH and Tab to QUEUE: Up/Down selects/scrolls five rows,
   Left/Right reorders, X cancels. Tab back and Enter PLAY. Observe the `~` paths,
   destination LOAD and decreasing deadlines. Pause, reorder, resume: performed
   WORK and the connection ID persist; reconnection still takes normal travel.
3. `jobstest direct` creates a short incoming scheduler; `jobstest indirect`
   creates foreground WRITE → one internal scheduler → task. Killing the displayed
   source/relay ID before its completion prevents the next phase. `jobstest hostile`
   uses a real hostile scheduler whose execution delivers PHANTOM LOAD at DB.
   Clean JOBS does not create that hostile task without its successful scheduler.
   Ordinary `inspect`, `logs` and `kill` address the actual execution ID, omitting
   the separate `~` control marker. Queue X also cancels never-dispatched tasks.
4. `ssh AUTH`: USERS shows PUBLIC and four named accounts. Type part of a user
   name or a visible connection ID; Backspace clears. Up/Down selects; Right/Left
   changes linked section. Enter on a named user disables/enables it; X in
   CONNECTIONS uses ordinary known-ID kill protection. Account disable kills all
   live members, including innocent work and matching task executions. PUBLIC is
   not disableable. Tab belongs to this single panel; Escape restores the prompt.
5. With svc_inventory disabled, `disrupt AUTH 10` temporarily removes lookup and
   enforcement while the node stays online. `jobstest auto` can dispatch during
   fail-open. Stored policy returns at expiry and kills surviving disabled-account
   work. `authtest AUTH` instead starts a real EXECUTE carrier: kill it before
   completion to prevent delivery, or let it complete to observe the 25s default.
   CLEAN does not remove this timed condition. With duplicate AUTH instances,
   disrupt each actual ID to remove network-wide capability.
6. Inspect any connection with a usable AUTH: USER is shown. Toggle Simulation
   Host **Show User In Inspect** off to compare AUTH-only lookup. No usable AUTH
   hides this line without relabeling the connection PUBLIC. Close/reopen SSH,
   interrupt it with CLEAN/INTRUSION, and check restored input ownership.
7. Repeat at Game View **1920×1080** and **1280×720**, reviewing the SSH frame,
   all five visible rows, hints, INSPECT card and monitoring transformation.
   Ordinary progression review uses `ConnectionsTopologySnapshot.unity`, Run
   Enabled + Topology Progression Enabled, fixed run seed1701, and successive
   offers `1,1,3,1,1,1`; tasks and accounts reset each shift. No topology trees or
   CREDIT targets were changed.

Developer commands require the Editor or a development build. On snapshot
networks use actual instance IDs (`JOBS1`, `AUTH1`, etc.). These commands create
controlled fixtures; they are not production account-management commands.

## Reproduce automated validation

Use a disposable project copy under `/tmp`, preserving the original user's open
Editor and authored scenes. Unity version: 6000.3.11f1. In batch mode invoke
`Uptime.Connections.EditorTools.JobsAuthWitness.Validate` or `.LegitimateOnly`.
Native visible Editor invocations (without `-batchmode`/`-nographics`) use
`JobsAuthPlayWitness.Run` and `InfrastructureProgressionWitness.RunJobsAuth`.
They exit with nonzero status on failure and write into this review directory.
The progression witness changes only its disposable copy of the snapshot scene.
