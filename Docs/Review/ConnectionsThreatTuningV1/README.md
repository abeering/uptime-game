# Connections Threat Tuning V1 — review evidence

Branch `codex/connections-threat-tuning-v1`, based on verified local/origin consolidated main `741a06e20dc03b0a0c52974e61284100fc7deb7d`. Unity 6000.3.11f1 compilation and witnesses ran in isolated `/private/tmp/uptime-threat-tuning-v1`; the user's working Editor was not used as validation. The unrelated TMP edit remains outside this change. Protected PRs #115/#124/#125/#126 were not modified, merged or closed.

The [implementation contract and exact before/after table](../../Connections/connections-threat-tuning-v1.md) defines all settings and boundaries. Actual gameplay changes are fifteen scalar scene values (four Small, eleven Advanced). Both scenes move from 2.5× to provisional 1.5× legitimate processing demand, with unscaled business value, unchanged nominal/service semantics and unchanged canonical recipes. No threat-generation architecture, mechanics, LOGS, rendering, company content or progression changes are included. Three additive recorder lines expose the two existing Duel selection weights in run metadata as well as existing selection events.

[scope-checks.txt](scope-checks.txt) verifies every byte outside the exact allowed scene tuning fields against the baseline, plus unchanged traffic/director implementation, Packet scenes and `THREATS.md`. Scene YAML was not regenerated or reordered.

## Bounded generated comparison

Eight fixed seeds: **1701, 1702, 3141, 9001, 42, 2026, 2046222214, 992129755**. For each scene, seed and before/after configuration, the actual director selects 64 hostile activities and the actual generator creates 128 INFECTORs. Separate fresh fixtures repeat the exact traces. Thus each table phase has 512 activity selections and 1,024 INFECTOR plans per scene, not an elapsed-time playtest. Before settings are explicitly restored in memory, never saved to scenes. The same canonical recipes/topology are used in both phases.

| Selected activity (512 opportunities per phase) | Small before | Small after | Advanced before | Advanced after |
|---|---:|---:|---:|---:|
| Ordinary connection | 178 | 221 | 181 | 225 |
| Reconnaissance | 86 | 76 | 91 | 74 |
| Payload | 89 | 92 | 90 | 90 |
| Worm | 46 | 39 | 41 | 42 |
| Payload launcher | 36 | 35 | 36 | 36 |
| Direct Duel | 45 | 8 | 41 | 6 |
| Connection-delivered Duel | 32 | 41 | 32 | 39 |

These are selected categories, **not successful attacks, elapsed-time rates or the theoretical rate change**. [Raw per-seed counts](sample-counts.csv) and [aggregate summary](sample-summary.json) separately retain produced entities and rejection reasons. In a generation-only fixture, a pending Duel slot can reject later direct selections. Producing a carrier means queueing its connection, not successfully delivering an intrusion. Payloads/Worms do not advance between selection samples; this is deliberately not a gameplay calibration matrix.

Nominal theoretical expectations, using the independent hostile means and relative weights: total opportunities **+20%**, ordinary selected opportunities per simulation minute **+46.94%**, direct selections per simulation minute **−70.61%**. The new activity sum 12.25 differs from the old 12. Fixed-count sample columns above therefore must not be reported as measured per-minute changes. Actual play exposure also depends on run endings, availability, slot rejections and existing fan-out.

| Advanced INFECTOR result (1,024 per phase) | Before | After |
|---|---:|---:|
| Subtle / primary NONE | 95 | 25 |
| Primary HIGH LOAD | 485 | 590 |
| Primary LOW LOAD | 91 | 55 |
| Primary operation deviation | 130 | 88 |
| Primary long WORK (`work-deviation`) | 76 | 57 |
| Primary WAVING | 147 | 209 |
| DELAYED structure (overlaps primary rows) | 305 | 356 |

Small's entire INFECTOR count vector is identical before/after: 631 HIGH LOAD, 393 WAVING, 111 DELAYED, no subtle cases among 1,024 plans. The configured Small/Advanced INFECTOR DELAYED probabilities remain 0.10/0.33 and LOADER probabilities 0.15/0.35. Subtle is selected before INFECTOR structure, so fewer subtle plans can change the unconditional DELAYED count without changing its probability setting. This finite sample does not estimate the settings exactly.

All sampled secondary signatures satisfy the existing compatibility function; DELAYED arcs preserve the baseline and append their delivery operation. [126 focused checks](checks.txt) cover exact authored parameters, business invariants, paired 1×/1.5× legitimate plans, complete activity weighted intervals, exact per-configuration replay, signature compatibility and metadata/event weight receipts. [Small metadata](Connections-metadata.json) and [Advanced metadata](ConnectionsAdvanced-metadata.json) are read back from actual exported recordings. Missing Duel-weight fields in older run metadata must not be interpreted as historical zero weights; selection events already contain those fields.

## Actual Play Mode examples

These are ordinary Generated shifts with procedural Company Operations, ambient legitimate and hostile activity, authored objectives, service rules and Integrity enabled. They advance through the host's actual `FixedUpdate` at **8× simulation time**, not manual simulation steps. They are accelerated scripted Play Mode evidence, not normal-speed performance measurements or human gameplay conclusions.

The same simple policy selects API/CACHE Product Lookup after 6s, then at 95s retains Lookup or selects Sales Export for Financial Audit. It concedes any intrusion through the existing Escape handoff, retaining the normal consequences. It does not classify/kill hidden hostiles, force outcomes, suppress threats, reject seeds, alter capacities or change targets/failure limits. Configuration APIs are called directly; human keyboard/focus review remains manual.

| Scene / seed | Actual ending | Simulation time | Credited business WORK | Failure units | Hostile opportunities | Company requests | Concessions |
|---|---|---:|---:|---:|---:|---:|---:|
| Small / 1701 | ShiftComplete |263.034s|1,014.213|0|4|6|0|
| Advanced / 2046222214 | ShiftComplete |233.553s|1,533.661|0|10|14|0|
| Advanced / 992129755 | Fired |274.824s|987.632|10|14|13|2|

[Play checks](play-checks.txt) contain 15 passing checks. [Raw summary](play-summary.csv) preserves ordinary/direct/carrier selection counts. Full recordings: [Small1701](Connections-1701.json.gz), [Advanced2046222214](ConnectionsAdvanced-2046222214.json.gz), [Advanced992129755](ConnectionsAdvanced-992129755.json.gz). The last run selected one direct and one carrier intrusion; both were conceded by the script. That failure is preserved, not tuned away. The two Advanced seeds were previously human successes at 1.5×; new weights change sequences and the concession script is not the human policy, so these are not exact historical replays.

Every run confirms actual 1.5× metadata, company manifests, current activity/Duel weights, real company/ambient receipts and the genuine final outcome. Recordings retain complete generated definitions and existing diagnostics. No claim that these settings are more enjoyable, fairer or conclusively balanced is made.

## Compilation and regression results

- Unity 6000.3.11f1 compiled the final code/scenes. Focused tuning 126, Small readable baseline 78, Company Shift Composition 117, Company Operations 61 and Recorder Policy 74 pass.
- [Regression ledger](regression-checks.txt): CACHE 221, API 131, Shift, Fragility 126, Demand 47, Workload 456, Integrity 327, Behavior, Traffic, Recorder, Canonical 971 and Duel Concession pass. The broad initial invocation found the old Canonical 54s/30s assertion; it was corrected to current authored 45s/25s and rerun separately. [Initial ledger](regression-initial.txt) is retained; the final ledger explicitly labels the targeted rerun.
- The three inherited broad failures remain: Resource inspect-header geometry/identity; Advanced Overclock compact row; Generated Identity's already-stale activity/interval assertion. They were not weakened or turned into this pass's cleanup. The broad invocation exits 1 because of its recorded failures.
- [Final focused mechanics](mechanics-checks.txt): normalized seeded exponential clock draws, Canonical settings, INFECTOR composition/replay, all six LOADER structure/pattern combinations, and Consequence direct/carrier paths pass. The clock comparison retains stochastic intervals and checks the same draws scaled by the configured means, respecting the existing 0.1s minimum.
- Historical fixtures explicitly preserve their intended environment. Company Operations retains its 2.5× congestion fixture; workload tests retain explicit 2.5× comparisons while checking authored 1.5× separately. INFECTOR restores its historical 1×/0.33 structure and earlier anomaly mix in memory, allowing strict signature/timing/interruption/JSON assertions to run. The strict two-target burst fixture explicitly supplies the pre-CACHE four-node graph in memory, retaining its original assertion. Canonical five/nine-node scenes remain byte-unchanged outside permitted tuning. [Initial mechanics receipt](mechanics-initial.txt) preserves the old topology mismatch before this repair.
- The Small HIGH LOAD contrast check now distinguishes two selections on separate operations from compounding on one operation. It verifies the existing 2.5–4× or 6.25–16× magnitude relative to its sampled unscaled baseline and divides by the actual authored workload. No magnitude formula changed.
- Core generation/check, scene scope checks and whitespace checks pass. Existing nonfatal QuickSearch startup indexing exceptions appeared in graphical Editor logs. Human 16:9/keyboard acceptance and Packet gameplay were not exercised; Packet files are unchanged.

## Reproduction and manual review

Use a disposable copy with Assets, Packages, ProjectSettings, Docs and a compatible Library. The automated Play runner exits its Editor. Commands actually used, substituting your Unity executable/copy/log paths:

```sh
Unity -batchmode -nographics -projectPath <copy> -executeMethod Uptime.Connections.EditorTools.ThreatTuningWitness.Run -quit -logFile <log>
Unity -batchmode -nographics -projectPath <copy> -executeMethod Uptime.Connections.EditorTools.ThreatTuningWitness.Regressions -quit -logFile <log>
Unity -batchmode -nographics -projectPath <copy> -executeMethod Uptime.Connections.EditorTools.ThreatTuningWitness.Mechanics -quit -logFile <log>
Unity -batchmode -projectPath <copy> -executeMethod Uptime.Connections.EditorTools.ThreatTuningPlayWitness.Run -logFile <log>
python3 Docs/Review/ConnectionsThreatTuningV1/analyze.py
python3 scripts/build_uptime_project_core.py --check
```

The earliest comparison run exposed a parser mismatch between recorded `work-deviation` and enum `WorkLong`; the parser was fixed and the full 126 checks rerun. A capture-only compression-enum ambiguity was likewise fixed before the successful compile/run. Neither involved runtime generation changes.

For manual review, open each canonical scene at 16:9; set **Randomize Seed off**, the requested seed, and **Company Operations Mode = Procedural Shift** with ordinary Random circumstance. Restart after Inspector changes. Use Advanced **2046222214**, **992129755**, and Small **1701**. Keep all other authored settings. Make ordinary CACHE/API and defensive decisions, investigate/kill based on visible evidence, and actually play intrusions rather than following the concession script. Check DELAYED surprises, HIGH LOAD contrast, WAVING over time, residual benign ambiguity, carrier prevention, company pressure/recovery, label crowding, `inspect` and command focus. Mark observations and share the final JSON from `Logs/UptimeRuns/`. Decide by human play whether this balance is worth retaining; do not promote sample counts or scripted outcomes into that verdict.
