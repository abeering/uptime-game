# Connections — Productive LOAD V0

Implementation follow-up on Threat Tuning V1 draft #146, based on `fd47193e282ab911bd2366f232642d57227a2d8d`. This supersedes the generated LOADER pause described in Phase 3 and the old all-allocated-LOAD WORK formula; historical briefs and recordings retain their original meaning. [Before/after evidence and validation](../Review/ConnectionsProductiveLoadV0/README.md).

## Resource and behavior contract

There is one LOAD pool per node. `DesiredLoad` is total demand: productive requested LOAD plus nonproductive requested LOAD, both scaled by the current route's LOAD multiplier. The existing allocator, API weights and reservation order consume this total without distinguishing the portions. Both receive identical satisfaction:

```
satisfaction = totalAllocated / totalRequested   (zero when totalRequested is zero)
productiveAllocated = productiveRequested * satisfaction
actualWorkRate = productiveAllocated * effectiveWorkRateMultiplier
```

For productive request 2 and excess 8, total allocations 10 / 8 / 0 yield 2 / 1.6 / 0 WORK/s at neutral factor. Excess has no allocation priority. With no excess, productive allocation uses the previous allocated value directly, preserving the existing numerical path. Authored base requirements remain positive; live productive demand can reach zero through existing modifiers. Zero total demand and pure nonproductive demand produce zero WORK safely.

`TimedModifierBehaviorDefinition.nonproductiveLoad` opts that instance's LOAD contribution into nonproductive demand. Missing/false remains productive, including older serialized definitions, ordinary OVERLOAD/SPIKING, authored signed WAVING, benign outliers and natural variation. The later [Overt Threats V1](connections-overt-threats-v1.md) generator explicitly opts temporal INFECTOR and ambient-carrier behavior into nonproductive LOAD. Fixed adjustments and dynamic keywords use the existing attribution, operation/connection scope, clocks, removal and history. WORK deltas and explicit rate factors remain independent. Nonproductive contributions must be finite and nonnegative; the combined demand must remain finite. This adds no universal composer or second resource.

CACHE scales both LOAD components equally and retains its existing WORK multiplier. Rerouting preserves modifier identity/clocks, the original deadline/business value, completed operation history and emitted LOGS; no processing occurs in traversal. API still weights total demand, Overclock changes capacity, and baseline/infection/defense reservations retain priority. BACKDOOR changes the eligible INFECTOR's productive rate factor only. Whole-job credit, legitimate failure accounting and WORK-linked LOGS retain their owners.

## Generated LOADER composition and lifetime

Generated attack operations retain sampled normal productive LOAD. Immediate attacks add a fixed nonproductive `LOADER_LOAD`; OVERLOAD and SPIKING opt their additional LOAD into the same capability. Attack magnitude remains the target-capacity-derived total, less normal LOAD for the excess. Existing structure choices, target selection, onset sampling, spike intervals, duration draws and random draw order are retained. DELAYED keeps the complete normal preparation arc before the appended attack operation.

`LOADER_ACTIVE` is now a neutral, zero-delta activation marker, not an explicit 0× rate. The existing host callback records actual onset and schedules withdrawal; it no longer requires a zero rate to recognize the marker. Explicit authored zero-rate behaviors, including older concrete definitions, still pause WORK.

Immediate uses sampled normal WORK unchanged. Temporal attacks use sampled WORK unless it is below this bounded guard:

```
productiveCeiling = normalLoad * (1 + enabledNaturalNoiseAmplitude)
minimumWork = productiveCeiling * (onset + elevatedInterval + 1 second) + 0.01
```

The elevated interval is the configured SPIKING elevated duration (currently 2s), also used as OVERLOAD's initial meaningful window. The extra second accommodates the existing host's coarse LOADER segment boundary. Noise's positive bound prevents ordinary natural variation from consuming the guard early. This does not reserve the 30–60s withdrawal duration or protect against CACHE/other intervention. No random draws are added. The sampled and final WORK plus initial-window size are recorded in the attack intent.

Lifetime ends on the first ordinary completion, maximum-duration withdrawal, intervention or other existing termination. Natural completion is an ordinary `Completed` receipt with no later withdrawal. Withdrawal remains `Withdrawn` / `AttackerWithdrawal`, 30–60s after actual activation. Either releases demands and behavior scopes exactly once; disruption need not last the whole maximum duration.

## Service and presentation

Authored operation LOAD now represents productive demand for generated Immediate as well as temporal LOADERs. Existing nominal service calculations consequently use the normal productive requirement, with no hostile exception. The whole-connection deadline stays fixed; actual productive rate drives ETA and projected risk. Heartbeat reference is productive requested LOAD, while visual LOAD density and inspect totals remain combined demand. Fully satisfied attacks can process with a normal heartbeat and elevated density; contention, actual lateness and explicit pauses still produce their usual warnings. Nothing automatically labels the connection hostile.

## Additive recorder fields (schema 4)

Storage, journal/export compatibility and cadence are unchanged. Existing `desiredLoad` / `allocatedLoad` still mean combined request/allocation. Snapshots add `hasProductiveLoadBreakdown`, `productiveRequestedLoad`, `nonproductiveRequestedLoad`, and `productiveAllocatedLoad` beside the existing `effectiveWorkRateMultiplier` / `actualWorkRate`. Operation-start events also carry the breakdown; these are observations at their existing event boundary, not an extra telemetry stream.

Copied behavior definitions and modifier add/remove events add `nonproductiveLoad`. Concrete attack intents add `normalWork`, `attackWork`, `initialActiveWindowSeconds`; existing activation, withdrawal and resolution events distinguish natural versus timed exits. Queued/spawned definitions and generation traces preserve both the original sampled operation and final composed operation. Snapshots supply the allocated rate after allocation; operation-start/modifier events may precede that step's allocation.

For older snapshots with absent/false `hasProductiveLoadBreakdown`, interpret productive request as `desiredLoad`, nonproductive request as zero, and productive allocation as `allocatedLoad`. A new true flag distinguishes explicit zero productive demand. Older missing behavior flags mean productive. New attack-guard fields absent in historical logs are unknown, not measured zero. Earlier paused recordings must retain their recorded zero factor and outcome.

## Review

Run `ProductiveLoadWitness.Regressions` and `ProductiveLoadCapture.Capture` in the Unity Editor, or their `-executeMethod Uptime.Connections.EditorTools.…` equivalents. `ProductiveLoadPlayWitness.Run` enters actual Play Mode and exits after the controlled comparisons plus the Advanced seed review. Use a disposable project copy for batch validation; it exits the Editor. [Evidence](../Review/ConnectionsProductiveLoadV0/README.md) separates mechanical assertions, inherited failures and automated Play Mode from human readability acceptance.

For human comparison, open either canonical scene, enter Play Mode and select **Tools → Connections → Productive LOAD → Load Isolated SPIKING LOADER (Play Mode)**. The Console prints its ID; compare `inspect -v <id>` and `work <target>`, heartbeat, density and WORK in the first elevated/quiet interval. Repeat with **Load Contended SPIKING LOADER**: the 6-LOAD peer shares a 10-capacity target, slowing both during the burst. Isolated uses 20 capacity. These temporary fixtures reset the run, disable ambient/hostile generation, company operations, Integrity/shift and natural variation, use 1× historical fixture demand, and retain real service/completion/withdrawal. They are mechanical comparisons, not natural balance scenarios. Stop/reload to restore the authored scene; do not save fixture state.

Repeat both fixtures in Small and Advanced at 16:9, check multi-connection labels, inspect/WORK output, scrollable history and input focus. Then reload Advanced with ordinary 1.5× tuning, fixed seed **1745817519**, and the desired Company Operations mode (the recorded automated run uses Procedural Shift). Inspect natural overlap without expecting historical lifetimes/outcomes. Human review remains necessary for legibility and the intended investigation loop.
