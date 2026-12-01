# Incremental Recorder V1 — implementation and validation

Connections-only engineering work on `codex/incremental-run-recorder-v1`, based on verified local/origin `main` `4a6275a1a8ccfe3ede1d5b5c8a2c7678d105a144`. Unity 6000.3.11f1 ran in disposable project copies under `/private/tmp/uptime-recorder-{baseline,incremental,final}`. The working Editor was not used as validation. No scenes, prefabs, gameplay host/allocator/traffic code or protected experimental PRs were changed. The unrelated TMP edit remains outside this change.

The [V1 contract](../../Connections/connections-run-recorder-v1.md) explains ownership, queue limits, journal/export schemas, lifecycle and sharing. Each observation is finalized and serialized on the main thread; the background thread receives only immutable strings. Ordinary play appends a bounded journal and requests flushes. Complete schema-4 JSON is streamed by the worker at finalization; Python can recover interrupted journals. `CurrentLog` survives only as an Editor diagnostic disk read, without a retained history cache. Editor consumers needing a written JSON receipt use the diagnostic barrier. Tests now treat absent JSON strings/objects semantically and refresh a Duel checkpoint after subsequent actions.

## Controlled long-run comparison

Generated Advanced, seed 1701, explicit 0.1-second steps, 18,000 steps, six 300-simulation-second windows. This is **accelerated simulation throughput and scoped recorder cost, not normal-speed frame-time evidence**. Both fixtures disable shift/Integrity endings, hostile generation and Company Operations **only in memory** to keep a 30-simulation-minute legitimate stream running. Each uses the same legitimate demand and authored workload; snapshots retain one-second cadence. Synthetic real-time save calls every 300 steps exercise the old whole-history autosave and new flush path. No fixture changes were saved into scenes. The temporary probe counts outermost calls to avoid double counting. `save_ms` counts only direct Save calls, not Save nested in SaveIfDue/Mark; use `recorder_ms` for autosave cost. A zero `save_ms` does not mean autosave was free.

| Observed simulation end | Legacy recorder time in window | Incremental recorder time in window |
|---:|---:|---:|
| 300.009s | 909.721ms | 125.935ms |
| 600.001s | 2,252.041ms | 95.284ms |
| 899.927s | 4,077.683ms | 173.753ms |
| 1,199.854s | 6,819.983ms | 149.679ms |
| 1,499.781s | 8,778.532ms | 106.617ms |
| 1,799.708s | 10,434.183ms | 71.287ms |

Total scoped main-thread recorder time: **33,272.143ms → 722.555ms (97.8% reduction in this fixture)**. Window costs vary with newly generated events and snapshots; incremental cost does not grow with retained recording history. The last window is cheaper than the first. Do not translate these totals into a normal-speed FPS claim. Overall accelerated fixture wall time (979.3s versus 898.6s) includes simulation, presentation and host scheduling and is not the recorder's isolated throughput.

The complete exports contain **2,434 events and 1,800 snapshots**. [analyze.py](analyze.py) compares every event, every snapshot and all nonvolatile metadata: **exact equality** after excluding only run ID and UTC start/save/end values. The compressed full [legacy export](legacy-stress.json.gz), [incremental export](incremental-stress.json.gz), and [incremental journal](incremental-stress.ndjson.gz) are preserved. Python recovery of the full journal also exactly equals Unity's export. The stress captures precede the final additive mid-run-enable metadata/observation support and disabled no-op error suppression; those lifecycle refinements were separately compiled and tested. They do not change the ordinary per-record writer/serialization path measured here.

Additional observations:

- Old recorder ownership at the end: 2,434 event DTOs plus 1,800 snapshot DTOs, retained alongside operation-duration history. New recorder: **no event/snapshot history**, only metadata, live operation-duration keys and the bounded writer queue. Peak observed queue budget **73,589 bytes / four items**, below the configured 4MiB / 1,024-item bounds. The budget includes conservative string/encoding/item allowances; worker buffers and runtime bookkeeping add fixed overhead.
- Cumulative incremental main-thread serialization: **509.028ms** for **37,109,240 serialized characters**. Worker per-item write/explicit-flush time: **78.140ms**; timed idle/final flush and opening are not separately captured by that counter. Worker export: **563.026ms**. See [raw writer counters](incremental-writer.txt); ticks use frequency 10,000,000.
- Measured `EndRun`: **1,090.525ms legacy / 563.534ms incremental** on this dataset. The new main thread joins while the worker drains/exports, bounded to five seconds; finalization is still a lifecycle pause, not a constant-time operation. Export remains O(file size), on the worker, and is not periodically repeated during gameplay.
- Legacy JSON **70,652,415 bytes**; incremental JSON **37,117,823 bytes**, journal **37,308,598 bytes**. JSON whitespace changed; diagnostic fields/observations did not. The final journal and export coexist, so total disk usage includes both.
- End-of-window process Mono-used readings were 1,749,835,776 bytes legacy and 753,192,960 incremental. These include the entire Editor/game/fixture and collection timing; they are **not measurements of recorder-only retained heap**. Recorder-owned history/queue counts establish the ownership change directly.

[legacy-stress.csv](legacy-stress.csv), [incremental-stress.csv](incremental-stress.csv), [finalization.csv](finalization.csv), [performance-summary.json](performance-summary.json), and [recording hashes](recording-hashes.txt) retain raw/derived evidence.

## Normal-speed frames and allocation limitations

`RecorderPerformanceWitness` uses actual Play Mode, host `FixedUpdate`, `Time.timeScale=1`, target 60 fps/no VSync, generated Small and Advanced, seed 1701. Each capture requests 100 real seconds. Intervention thresholds are API at 20s, CACHE at 40s, marker at 65s, explicit save at 70s, using simulation time. The comparison includes legacy disabled/enabled and incremental disabled/enabled. Frame CSVs are preserved as `.csv.gz`; [performance-summary.json](performance-summary.json) records sample counts, observed durations, recorder costs, frame quantiles/maxima and queue values without filtering out stalls.

The final paired incremental captures each observed 99.995 simulation seconds in approximately 100 real seconds:

| Scene | Recorder | Frame p99 | Frame max | Largest scoped recorder call/frame total |
|---|---|---:|---:|---:|
| Small | Disabled | 17.374ms | 87.286ms | 1.631ms |
| Small | Enabled | 17.527ms | 160.706ms | 3.951ms |
| Advanced | Disabled | 17.126ms | 49.700ms | 0.265ms |
| Advanced | Enabled | 17.379ms | 34.782ms | 3.265ms |

No frame exceeded one second in these four captures. Enabled/disabled p99 differs by 0.153ms in Small and 0.254ms in Advanced. This supports approaching disabled frame stability **in these short windows**; it does not establish longer normal-speed behavior or explain every frame maximum. The occasional Small frame maximum exceeds the largest recorder total substantially. Recorder totals over 100 seconds were 82.795ms Small and 83.225ms Advanced (disabled instrumentation/control totals 10.865ms/9.444ms). Default gameplay behavior and the time-based interventions remained active. These performance passes precede only the final suppression of a disabled automatic no-op's spurious error message, separately compiled in the final Play Mode check.

The baseline captures contain very large host gaps, including a 1,796,742ms frame in the Small disabled run. Those gaps cause unequal simulation coverage within the requested window (Small disabled 33.36s versus enabled 73.80s; Advanced disabled 67.32s versus enabled 69.40s). Those older captures cannot support a clean causal before/after FPS claim. The new paired windows above support the short-window frame-stability criterion; **longer normal-speed human/player profiling remains an acceptance step**. Do not infer it from the accelerated fixture or cherry-pick away long frames.

The attempted recorder-attributed `GC.GetAllocatedBytesForCurrentThread` readings were zero. An explicit `new byte[100000]` also returned delta 0: [availability probe](allocation-probe.txt). Accordingly, CSV zero allocation columns mean **unavailable**, not allocation-free recording. Main-thread DTO/string allocations remain, and a Unity Profiler allocation capture is still required to quantify them. We did not substitute process heap changes for allocated-byte evidence.

Remaining costs include per-record serialization/encoding, snapshot construction and existing authoritative snapshot getters (including game-owned shift/history accounting), current simulation/presentation work, background file I/O, and full export at finalization. None were optimized by reducing telemetry or changing game tuning. The motivating laptop crash remains unattributed.

## Correctness and regressions actually run

- Unity compilation and [40 incremental checks](correctness-checks.txt), plus the original Recorder Witness and all 74 Recorder Policy Evidence checks: pass. The incremental checks cover exact UTF-8/newline marker notes and snapshot indexes, truncated-tail recovery, contained writer/open failure, fixed-capacity and oversized-record failure, accepted-prefix drain, repeated saves without duplication, distinct consecutive runs, post-start company manifests, and finalization.
- Generated Small and Advanced, seed 1701: exact connection definitions, every-second WORK/LOAD/lifecycle/shift samples match with recording disabled/enabled through identical API/CACHE/kill interventions. This deterministic replay is separate from normal-speed profiling.
- [Actual Play Mode checks](play-checks.txt): automatic recording through `FixedUpdate`, terminal commands, immediate marker snapshot linkage, paused real-time flush, terminal restart, property/Inspector/component toggles, mid-run existing-connection capture, and actual Play Mode exit with pending writes/export. No manual `StepSimulation` substitutes for `FixedUpdate` in that lifecycle runner. Ordinary enter/exit domain reload ran; hot script recompilation remains a manual platform check.
- [Final targeted checks](final-targeted-checks.txt): Recorder, Policy, Incremental, Infection, Scan, Duel Concession in both canonical scenes, and Payload Spawner: pass. Diagnostic-consumer null/empty assertions were corrected and rerun.
- [Broad regression ledger](regression-checks.txt): CACHE, API, Shift, Fragility, Demand, Workload, Integrity, Behavior, Traffic, Recorder, Canonical and Duel Concession pass. The same three inherited failures remain: Resource inspect-header geometry/identity, Advanced Overclock compact row, Generated Identity stale hostile tuning. Broad invocation exits 1 because of these failures.
- An additional standalone historical Infector Witness stops at its old authored 0.33 delayed-chance expectation (current Small 0.1), before its recorder checks. **The identical assertion fails on untouched baseline 4a6275a**, confirmed by an independent Unity run; [baseline receipt](additional-baseline-failure.txt). It was not turned into a gameplay/tuning cleanup. Its downstream checks are not claimed as passed.
- Six Python recovery tests pass: torn UTF-8, compressed journals, metadata/checkpoint/end updates, complete-line corruption with previous export preserved, missing metadata/sequence/reference errors, historical JSON readback. Python and C# exports matched 15 additional actual Unity journals and the complete stress journal.
- [Interrupted recovery measurement](recovery-measurement.json): 31,084,734-byte torn journal; 2,069 events/1,338 snapshots; no fabricated end; Python `tracemalloc` peak 510,042 bytes. This measures Python allocations, not total OS buffers/native memory.
- Core regeneration/check and `git diff --check` passed. Packet gameplay, standalone shutdown, actual disk-full hardware and abrupt OS termination were not exercised. Existing nonfatal QuickSearch indexing exceptions appeared at graphical Editor startup, as in earlier review evidence.

## Reproduce and review

Use an isolated project copy with Assets, Packages, ProjectSettings, Docs and a compatible Library. Automated Play Mode witnesses exit their Editor process. Commands used (substitute the appropriate copy/log paths):

```sh
Unity -batchmode -nographics -projectPath <baseline-copy> -executeMethod Uptime.Connections.EditorTools.RecorderPerformanceWitness.Run -recorderVariant legacy -recorderStressOnly true -recorderEvidence <evidence-dir> -logFile <log>
Unity -batchmode -nographics -projectPath <final-copy> -executeMethod Uptime.Connections.EditorTools.IncrementalRecorderWitness.Regressions -quit -logFile <log>
Unity -batchmode -nographics -projectPath <final-copy> -executeMethod Uptime.Connections.EditorTools.IncrementalRecorderWitness.FinalChecks -quit -logFile <log>
Unity -batchmode -projectPath <final-copy> -executeMethod Uptime.Connections.EditorTools.IncrementalRecorderPlayWitness.Run -logFile <log>
```

Before the performance command, copy this PR's `RecorderPerformanceWitness.cs` into the baseline copy and run `python3 scripts/profile_run_recorder.py <copy>` once against its original recorder. Instrument a fresh final copy the same way for incremental measurements. Omit `-nographics` for frame capture, and use `-recorderFramesOnly true`; omit both selection flags to run frames then stress. Initial baseline stress setup incorrectly named the Integrity configuration field; corrected before the stress run reported here. Baseline normal-speed data from the earlier invocation were preserved.

From the repository root:

```sh
python3 Docs/Review/ConnectionsIncrementalRecorderV1/analyze.py
python3 -m unittest discover -s scripts -p test_uptime_recording.py -v
python3 scripts/export_uptime_recording.py Docs/Review/ConnectionsIncrementalRecorderV1/incremental-stress.ndjson.gz -o /tmp/recovered.json
python3 scripts/build_uptime_project_core.py --check
```

Human review still needed: Small/Advanced at 16:9, connection-label crowding and unchanged `inspect`/input focus; `mark`, queued `log save`, directory and Finder opening; normal-speed longer play with the Unity Profiler and matched seeds; repeated restart/stop and ordinary JSON sharing. Force a live script recompile/domain reload, standalone quit, and genuine unavailable/full-disk behavior on target platforms. The implementation handles these lifecycle paths, but those platform interactions are not all established by injected/batch checks. Keep the PR draft until the desired performance acceptance is reviewed.
