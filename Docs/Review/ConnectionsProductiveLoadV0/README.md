# Connections Productive LOAD V0 — review evidence

Follow-up to `fd47193e282ab911bd2366f232642d57227a2d8d` on `codex/connections-threat-tuning-v1`, draft #146. The original tuning commit remains intact. [Current mechanics, guard, additive recorder schema and human review steps](../../Connections/connections-productive-load-v0.md).

Unity 6000.3.11f1 ran in isolated `/private/tmp/uptime-productive-before` (committed baseline plus backward-compatible capture helper) and `/private/tmp/uptime-productive-v0` (new sources). Both used **committed** canonical scenes from `fd47193`; the user's large local Small scene edit and TMP edit were excluded from these copies and remain byte-for-byte preserved. Neither was saved, reverted or included in this commit. Packet, THREATS.md and draft #145/protected experimental PRs were not modified. [Scope checks](scope-checks.txt) verify the working files and Traffic Director outside `ComposeLoader`.

## Paired controlled capture

[Before](before-loaders.csv) / [after](after-loaders.csv) use seed1701 and each Single attack pattern in both scenes. The actual generator samples against the original node capacity, then the fixture gives the chosen target100 capacity, ensuring full satisfaction without changing the generated attack magnitude. Ambient/hostile scheduling, company operations, shift/Integrity and natural noise are disabled; travel is minimal; service projection remains live. These are mechanics fixtures, not ordinary balance runs.

| Scene / first attack | Total requested/allocated, before = after | WORK/s before → after | Heartbeat before → after | Projected risk before → after |
|---|---:|---:|---:|---|
| Small, all three patterns | 8.236216 | 0 → 1.397276 | 0 → 1 | true → false |
| Advanced, all three patterns | 8.201879 | 0 → 1.299669 | 0 → 1 | true → false |

The new productive/excess requests are Small1.397276/6.83894 and Advanced1.299669/6.90221. First quiet intervals retain normal productive demand and now advance WORK at the same normal rate; previously they retained the 0× pause. Immediate service budget changes Small9.286437→54.73874s and Advanced7.388302→46.62569s because authored LOAD is now productive demand. Temporal budgets remain54.73874/46.62569s. No warning exception was added. [Comparison checks](comparison-checks.txt) verify unchanged totals and the rate/heartbeat/risk observations.

At the end of this bounded capture, Small Immediate withdraws at31.52s; Small OVERLOAD/SPIKING complete at about36.54/36.58s. All three Advanced attacks complete at about31.1s. Before, all six withdrew with frozen WORK. Exact step-boundary times are in the CSVs. Before's component columns use the old model's semantics: all requested LOAD was productive before its zero-rate factor; the helper falls back to old total properties when new properties are absent. Ended snapshots have released allocation and cleaned modifiers, so their requests need not equal the preceding attack demand.

## Automated validation

[Regression ledger](regressions.txt): Productive LOAD, Behavior, Traffic, LOADER, INFECTOR, committed CACHE routing, Reactive CACHE, BACKDOOR, Fragility, display, Recorder and Policy Recorder pass. The broad invocation exits1 for the **inherited Resource inspect-header geometry/identity assertion**, already recorded in [Threat Tuning V1](../ConnectionsThreatTuningV1/README.md#compilation-and-regression-results). It was not weakened or repaired here. The earlier phase's separate Overclock/Generated Identity failures were not rerun by this focused suite and are not claimed fixed.

All **226** [final focused checks](checks.txt) pass. They include numerical2+8 demand under full/80%/zero allocation, zero total/pure excess, shared and independent targets, capacity conservation, baseline/infection/defense reservations, API weights, Overclock, CACHE component scaling, BACKDOOR, explicit pause, truthful service risk/heartbeat, operation/connection cleanup, completion/block/kill/withdrawal release, original business credit, WORK-linked LOGS, older serialization, recorder fields, noisy productive variation, same-operation rerouting clocks, all12 scene/structure/pattern combinations and actual natural completions across bounded seeds. A synthetic in-memory short-WORK catalog forces the temporal guard branch; canonical generated cases retain their original recipes. The broad suite first passed220 checks; the final focused run adds independent-target and completion/LOGS coverage.

The recorder's existing six Python recovery/export tests pass (`python -m unittest discover -s scripts -p test_uptime_recording.py`). Core regeneration/check and `git diff --check` pass. Unity compilation succeeded for the runtime and Editor helpers. [Export checks](export-checks.txt) prove journal/JSON equality and rate equations across2,659 connection snapshots, including active excess samples; the attached natural gzip equals its journal/export exactly. No player-build compilation or human input/visual acceptance is claimed.

## Actual Play Mode

The controlled fixture runner uses real `FixedUpdate` at **8× simulation time**, not direct `StepSimulation`. It compares isolated and contended SPIKING in both canonical scenes, then reloads ordinary Advanced with fixed seed **1745817519** and Procedural Shift. It selects API/CACHE Product Lookup after6s and concedes intrusion overlays through the existing Escape handoff. It does not identify/kill hidden hostiles, suppress consequences or force an ending. This is accelerated scripted evidence, not a normal-speed performance measurement or human balance verdict.

All **25** [Play checks](play-checks.txt) pass. [Samples](play-samples.csv) and a [complete contended SPIKING recording](contended-spiking.json.gz) retain the measurements. Isolated elevated heartbeat is1 with no initial risk; contended elevated heartbeat is approximately0.70 and the competing6-LOAD peer also slows. Both continue positive WORK through the elevated interval and return to ordinary quiet-phase processing. Genuine danger remains available as accumulated performance warrants it.

[Advanced natural summary](natural-summary.txt) and [complete recording](ConnectionsAdvanced-1745817519.json.gz) retain the actual ending and coverage: **CoreBreached at334.9357s**,1,183.414803 credited WORK,4 failure units and one conceded intrusion. This seed produced zero active excess snapshots; it is preserved without replacing its activity/objective selections. The first runner incorrectly required excess in this particular natural seed; [initial receipt](play-initial.txt) preserves that coverage-assumption failure after all four controlled fixtures and the normal ending passed. The corrected runner verifies the new resource fields for whatever the seed actually produces. No gameplay/tuning change or alternate seed was used to manufacture coverage. Controlled LOADER cases establish the mechanics independently. Nonfatal Unity QuickSearch startup indexing exceptions also appeared, as in the preceding phase.

For human review, follow the two **Tools → Connections → Productive LOAD** fixture menu commands [documented here](../../Connections/connections-productive-load-v0.md#review) in **both** scenes, then reload Advanced seed1745817519 with ordinary settings. Review16:9 labels/density/heartbeat, `inspect -v <id>`, `work <target>`, command focus and scrolling. Stop/reload after fixtures; do not save their temporary settings. Human acceptance of the investigation loop remains outstanding.

## Reproduction

Use a disposable project copy containing Assets, Packages, ProjectSettings and Docs. Substitute the Unity executable/project/log paths. The Play runner exits its Editor; the mechanical commands use `-quit`.

```
Unity -batchmode -nographics -projectPath COPY -executeMethod Uptime.Connections.EditorTools.ProductiveLoadWitness.Regressions -quit -logFile regressions.log
Unity -batchmode -nographics -projectPath COPY -executeMethod Uptime.Connections.EditorTools.ProductiveLoadCapture.Capture -productiveLabel after -quit -logFile capture.log
Unity -batchmode -nographics -projectPath COPY -executeMethod Uptime.Connections.EditorTools.ProductiveLoadPlayWitness.Run -logFile play.log
```

The paired before command used the unchanged baseline and the same capture helper with `-productiveLabel before`. A final `ProductiveLoadWitness.Run` invocation runs the expanded focused checks without the known broad Resource presentation failure.
