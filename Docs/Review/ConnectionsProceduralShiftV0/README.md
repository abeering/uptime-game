# Procedural Shift Composition V0 review

Connections implementation on `feature/connections-procedural-shift-v0`, stacked on accepted-but-unmerged #141 at `8b6d2f1a95541f69c9ffd3ab04387eb4e789ba7c`. #139/#141/main and protected experimental refs are preserved. [Current implementation contract and complete content table](../../Connections/connections-procedural-shift-v0.md).

## What to play

Open **ConnectionsAdvanced → SimulationHost → Company Operations Director**. **Mode** explicitly selects **Disabled**, **Standalone Promotion**, or **Procedural Shift**; Disabled remains the committed default. Select Procedural Shift before Play, or change it and `restart`. Under **Procedural Shift**, set **Force Circumstance** to Random, Product Launch, Financial Audit or Accidental Virality. **Event Count** defaults2 and permits1–3 distinct types. Default first-event placement45–60s, gap45–70s and briefing delay5s are Inspector configurable. The existing promotion settings retain the standalone experiment; procedural promotion reuses its traffic/cap/launch content, while shift composition owns the briefing and event start.

Watch the one opening context message, then event announcements and developing traffic. Use `work API`, `work WEB`, `work JOBS`, `work RPT`, `inspect -v <id>` and the existing `ssh cache`/`ssh api` interfaces as helpful. CACHE remains reactive: a new selection can reset current READ WORK and reroute, so changing from one event's needs to another can discard progress. API remains an independent allocation preference. No new event badge, score, UI, objective extension, adaptive pressure or completion gate is added.

Circumstances each offer three types, with default selection without replacement. Launch combines promotion/advertising/conversion demand; audit has fewer high-importance export/inventory requests; virality emphasizes low-importance browsing volume and some purchases. Exact counts, rhythms, probabilities and cap values are source-authored per type, using canonical PURPOSEs and Advanced destinations. No custom WORK/LOAD scaling or new PURPOSE is introduced. Small's scene and accepted shared visuals are unchanged.

## Checks actually run

Unity6000.3.11f1 in an isolated project copy, with actual Editor compilation. **117 focused composition assertions** pass, including repeated seeded plans/placement/arrivals, all three forced pools, all nine event quantities and recipe/destination/importance/value integrity, frozen settings, repeated same-type instances with distinct provenance, overlapping owned caps, reset, and early success/failure with both undispatched and unfinished work. **61 accepted standalone/disabled/cap/RNG assertions** also pass on final source. [Composition checks](composition-checks.txt).

Relevant integrated checks pass: reactive CACHE72, recorder-policy74, REROUTING108, Business Importance314, CACHE221, API131, plus Shift, Fragility126, Demand47, Workload456, Integrity327, Behavior, Traffic, Recorder, Canonical971 and DuelConcession. The existing broad matrix remains **12 pass /3 inherited fail**: Resource inspect-header geometry/identity assertion, Advanced Overclock compact row, Generated Identity stale tuning. Its process exits1 for these unchanged failures. The final focused+graphical process exits0. The inherited nonfatal Unity QuickSearch indexing exception remains. Core regenerated/check and whitespace checks pass. [Group results](regression-checks.txt), [exact validation summary](validation-summary.txt).

## Ordinary Advanced Play Mode — all three circumstances

**48 actual Play Mode checks pass** across three forced-circumstance examples at seed1701, using default two-event composition/placement. Each reload retains ordinary **1500 WORK target, ten failure units, Integrity, ambient and hostile generation,20s base interval,2.5× legitimate workload and5% ambient importance**. No target/allowance or threat adjustments were used to keep these examples alive. These are bounded examples, not a calibration matrix or final balance verdict. [Exact graphical checks](play-checks.txt), [ordinary outcomes CSV](ordinary-outcomes.csv), [selected plans/traffic bounds/seeds](selected-plans.csv).

| Circumstance / selected types | Observed boundary | Business WORK | Failure units / failed jobs | Event / ambient / hostile opportunities |
| --- | --- | ---: | --- | --- |
| Product Launch: Conversion Push, Advertising Campaign | **FIRED at173.326s** |368.476 |12 /4 |11 /4 /4 |
| Financial Audit: Revenue Reconciliation, Inventory Verification | Active at240.174s sample |920.946 |1 /1 |6 /8 /7 |
| Accidental Virality: Impulse Purchases, Product Curiosity | Active at240.094s sample |454.322 |5 /5 |11 /8 /7 |

All selected event requests were generated and admitted in these samples. The dismissal crossing12 is the retained `>=10` rule with weighted IMPORTANT failures, not a changed allowance. Product Launch ends with unfinished generated work. Audit's two revenue requests are terminal, while three inventory requests remain outstanding; virality's curiosity requests are terminal while an impulse-purchase request remains outstanding. No event outcome overrides those ordinary shift facts.

At this forced seed all circumstances place events at48.543s and94.053s. The per-event rhythms and loads differ; these are not fixed global times. The scripted player configures eligible CACHE PURPOSEs through the actual keyboard SSH interface around each event's developing activity when Duel does not own input. This demonstrates existing configuration across different demands, not an optimal policy. Operator API configuration is left at its authored empty default. Physical resources, recipe/noise sampling, hostile behavior and ordinary accounting remain active.

Capture uses the enabled host **FixedUpdate at8× scaled time**, with time frozen for stills/key sequences. Temporary dynamic input/capture pacing (60fps/vsync0) respects existing Escape handoff protection and restores on exit. No explicit StepSimulation or fake progress/performance state is used in graphical evidence. Each scenario is reloaded from disk. Eighteen1280×720 stills are included; no new1080p layout acceptance or human gameplay verdict is claimed.

| Moment | Product Launch | Financial Audit | Accidental Virality |
| --- | --- | --- | --- |
| Single contextual briefing | [Briefing](Captures/product-launch-briefing.png) | [Briefing](Captures/financial-audit-briefing.png) | [Briefing](Captures/accidental-virality-briefing.png) |
| First event activity | [First](Captures/product-launch-first-event.png) | [First](Captures/financial-audit-first-event.png) | [First](Captures/accidental-virality-first-event.png) |
| First configuration | [CACHE](Captures/product-launch-configured.png) | [CACHE](Captures/financial-audit-configured.png) | [CACHE](Captures/accidental-virality-configured.png) |
| Second event activity | [Second](Captures/product-launch-second-event.png) | [Second](Captures/financial-audit-second-event.png) | [Second](Captures/accidental-virality-second-event.png) |
| Changed configuration | [Change](Captures/product-launch-reconfigured.png) | [Change](Captures/financial-audit-reconfigured.png) | [Change](Captures/accidental-virality-reconfigured.png) |
| Actual ending/sample | [Dismissal](Captures/product-launch-outcome.png) | [Active sample](Captures/financial-audit-outcome.png) | [Active sample](Captures/accidental-virality-outcome.png) |

Raw projections: [Product Launch](product-launch-gameplay.json), [Financial Audit](financial-audit-gameplay.json), [Accidental Virality](accidental-virality-gameplay.json). They retain actual run metadata, selected lifecycle/company/policy/accounting events and representative recorder snapshots. Empty/default outer event fields are omitted; nested raw decisions/snapshots retain numeric values. The full recorder stream remains available in the isolated validation copy. Regular recording cadence is unchanged.

## Early endings and offline reconstruction

[Event-status CSV](event-statuses.csv) is an **offline review derivation**, not a runtime event evaluator or score. Join the selected instance/type manifest to frozen instructions, dispatched instructions, per-request generated/queued/admitted IDs, resolution and business receipts, and the final sampled/ended state. It reports planned requests, attempted/admitted/terminal/unresolved counts, actual failure units and credit, and separate instruction-versus-traffic dispatch counts. Planned future requests have no fake ID, completion or failure receipt. Cap release can remain pending after all traffic dispatch; this does not imply outstanding processing has finished.

| Witness | Demonstrated evidence |
| --- | --- |
| [Early success](early-success.json), [early failure](early-failure.json) |Both selected events never started. Success at1.837s and failure at0 preserve their full frozen plans; all future requests contribute0 failures. |
| [Partial success](partial-success.json) |Success at54.399s retains one generated, unfinished revenue request, its remaining future request, and an entirely unstarted inventory event. No completion gate prevents the ordinary success. |
| [Partial failure](partial-failure.json) |Dismissal at52.561s preserves the same partial/unstarted distinction and an unresolved generated request; the deliberate control-job failure is the one real failure. |
| [Fully dispatched](fully-dispatched.json) |At138.633s all six event requests were attempted/admitted, all still outstanding. A cap release remains future. |
| [Terminal requests](terminal-requests.json) |By400.019s all six generated requests have terminal outcomes (including one genuine IMPORTANT timeout); ordinary credit/failure accounting remains. |

These deterministic lifecycle fixtures temporarily use controlled high/low targets and no ambient/hostiles/Integrity solely to expose boundaries; they are separate from the ordinary examples above. They never change committed scene tuning. Use `shift_ended`/a populated `run.finalShift.ending` for a game outcome; an active recording uses the latest snapshot's shift state. `endedUtc` can describe recorder/session closure and does not itself imply the game reached an ending. The existing serializer may represent an unset nested finalShift as an empty/default object.

The four requested evidence categories are present: never started, partially traffic-dispatched, all traffic dispatched with outstanding connections, and generated requests all terminal. Generation/admission failures remain separate raw outcomes; future undispatched requests never become reliability failures. No runtime aggregates, event score, event completion gate, WORK-target planning or automatic rescheduling are added.

## Remaining human review

Try Random and then force each circumstance with ordinary traffic/threats retained. Change event count and placement ranges, restart for a fresh frozen plan, and compare the consequences of holding versus changing CACHE/API policies. Some event pairs concentrate on different nodes or operations; an early choice need not remain useful. An ordinary shift can fail, succeed or remain active before planned events resolve. Judge whether pacing and the developing mixed demands create worthwhile decisions; these examples establish implementation and truthful outcomes, not final difficulty, investigative fairness or a complete company content system.
