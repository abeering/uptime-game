# Incremental Run Recorder & Performance V1

**Complete Command Recording V0 continuation (Connections implementation based on PR #149):** While a recording is active, every nonblank `Terminal.HandleSubmit` emits one `command_submitted` event before dispatch. It records the exact raw string received from the input field, the normal contiguous event sequence and simulation time, and `commandVerb` as the lowercase first token with `i → inspect` and `k → kill`. This includes unknown, malformed, repeated, developer, `mark`, `log save`, and `restart` submissions. Whitespace-only input, drafts, keystrokes, and history navigation create no event. A submission describes intent; existing `player_action` and mechanical receipts still describe outcomes, including multiple actions from one multi-target command. Finished or disabled recorders remain closed.

Successful `inspect` and `logs` panel bindings emit a linked `investigation_bound` event with `investigation.submissionSequence` pointing to the preceding submission event. The nested record preserves the requested ID tokens (including case or attempted visible spelling) and resolved canonical connection IDs. Inspect records `Compact` or `Verbose`; LOGS records requested tail count and the first/last per-connection emitted log sequence actually visible at initial binding. An empty LOGS result has `logsEmpty: true` and both sequence endpoints `-1`. Later panel refreshes are not recorded. Failed identities retain their existing `player_action` and reactive-alias action-sequence references; no successful investigation binding is claimed for them.

`mark`, `log save`, and `restart` submissions enter the active journal before their snapshot/marker, flush, or prior-run finalization. This telemetry uses the existing main-thread DTO serialization and bounded asynchronous journal append; it adds no per-command disk flush or full-network snapshot. The marker's existing one authoritative snapshot and kill's existing mechanical snapshots retain their behavior. Schema 4 and journal version 1 remain unchanged; historical exports simply lack these additive event fields. See [focused checks and manual review](../Review/ConnectionsCompleteCommandRecordingV0/README.md). The V1 storage and lifecycle contract below remains authoritative.

**Productive LOAD V0 follow-up:** [Additive schema-4 fields and older-log fallback](connections-productive-load-v0.md#additive-recorder-fields-schema-4) distinguish productive/excess request and productive allocation, retain combined LOAD totals, and record behavior attribution/LOADER guard facts. Incremental storage, export and sampling cadence are unchanged.

Connections engineering change based on consolidated `main` `4a6275a1a8ccfe3ede1d5b5c8a2c7678d105a144`. No gameplay, traffic, rendering, scoring, snapshot cadence or RNG changes. The [V0 contract](connections-run-recorder-v0.md) retains the complete gameplay field/event history. Schema **4** remains the ordinary JSON export schema; journal version **1** is a separate storage format.

## Locate and share

Recording begins automatically when enabled. Each simulation restart gets a distinct UTC/seed/run-ID stem:

- Editor: `<project-root>/Logs/UptimeRuns/` (Git ignored).
- Standalone: `Application.persistentDataPath/UptimeRuns/`.
- During play: `uptime_YYYYMMDD_HHMMSS_seed-XXXXX_RUNID.ndjson`.
- After normal run finalization or Play Mode exit: the adjacent `.json`, with `schemaVersion`, `run`, `events`, `snapshots`. Attach this JSON to ChatGPT as before. Arrays retain every original field and observation; compact formatting reduces whitespace, not diagnostic detail.

`log dir` prints the folder; Editor `log folder` reveals it. `mark <note>` commits the exact note plus an immediate authoritative snapshot and requests a flush. `log save` requests a flush. Feedback says **QUEUED**, not saved; a later disk failure is reported in the Unity Console and exposed through `LastError`. A finalized file reports **LOG READY**. Neither command re-exports the growing JSON during ordinary gameplay. After an interruption, or to inspect an in-progress checkpoint, copy the journal to a stable location and run:

```sh
python3 scripts/export_uptime_recording.py /path/to/run.ndjson
# Optional separate output; the input is never modified:
python3 scripts/export_uptime_recording.py /path/to/run.ndjson -o /path/to/share.json
```

The converter prints record counts and whether a normal end was recorded. An incomplete final line, including torn UTF-8, is ignored. Invalid complete lines, sequence gaps and missing marker snapshots fail explicitly. A missing end is left empty; recovery never invents a successful/completed shift or end timestamp. Existing JSON and `.json.gz` recordings remain readable through `scripts/uptime_recording.py:load_recording`; this helper also accepts journals. Historical review scripts consume ordinary exports unchanged.

## Ownership and bounded work

`ConnectionsRunRecorder` builds event/snapshot DTOs on the Unity main thread. Every `CreateEvent` caller has an explicit `CommitEvent` after its last field assignment, including Duel's early return and player-action sequence return. Commit serializes that record once with `JsonUtility.ToJson`; only the resulting immutable string enters `ConnectionsRunJournal`. Serialization never runs against Unity objects on the worker. Metadata records follow company manifest assignment and final shift assignment, which occur after `BeginRun`. Earlier serialized observations cannot change when callers later mutate their source DTOs.

One background thread per active recorder owns the file, UTF-8 encoding, 64K-character writer buffer, writes, checkpoints and export. Its queue is bounded to **1,024 items and 4 MiB**, including the in-flight item. The byte budget includes UTF-16 string storage, UTF-8 size and a fixed per-item allowance; queue/runtime bookkeeping and the fixed stream buffer are additional bounded overhead. A single oversized record also fails recording. Producers never wait for queue capacity and never silently discard telemetry while claiming recording continues. Saturation stops acceptance, reports failure, drains the accepted prefix and produces an interrupted export where possible. Disk/serialization failures stop recording and release pending storage; simulation continues independently.

The recorder retains only run metadata, counters, and currently started operation timestamps. Duration keys are removed on completion/resolution and cleared at finalization. It retains no event/snapshot history. Editor-only `CurrentLog` is a compatibility diagnostic read: it explicitly flushes/exports, reads a **caller-owned** schema object, and caches nothing. It is unsuitable for per-frame gameplay/profiling. Existing Editor witnesses that require a disk receipt use `FlushAndExportForDiagnostics`; this API and `CurrentLog` are absent from player builds.

`PendingBytes`, `PendingRecords`, peak queue values, counts, serialized characters/ticks, worker write/export ticks and written bytes support inspection. Timing counters observe work; they do not influence simulation.

## Journal version 1

UTF-8 without BOM, one compact JSON object followed by LF per committed record:

```json
{"journalVersion":1,"kind":"run","data":{"runId":"...","endedUtc":"","lastSavedUtc":"..."}}
{"journalVersion":1,"kind":"event","data":{"sequence":1,"type":"...","timeSeconds":0}}
{"journalVersion":1,"kind":"snapshot","data":{"timeSeconds":1}}
{"journalVersion":1,"kind":"saved","data":"2026-12-01T00:00:00.0000000Z"}
{"journalVersion":1,"kind":"end","data":"2026-12-01T00:00:01.0000000Z"}
```

Illustrations omit ordinary DTO fields; actual payloads retain all fields. `run` is the complete metadata replacement; the last one wins. `event` payloads use original contiguous sequence numbers. Snapshot indexes are their zero-based ordinal among `snapshot` records, independent of interleaved events/metadata/checkpoints. Marker snapshots precede their marker events. `saved` records are worker-created UTC checkpoints, overlaid onto exported `run.lastSavedUtc`. `end` supplies exported `run.endedUtc` only when an orderly lifecycle end was requested. `finalShift` comes only from the actual `shift_ended` transaction; manually stopping an unfinished playtest does not synthesize it.

The worker flushes at least every **two real seconds while dirty**, including when simulation is paused and without depending on resumed coroutines or simulation clocks. Explicit requests add flush barriers. `StreamWriter.Flush` delivers data to the OS; it does not promise power-loss durability (`fsync`). A process crash can lose unflushed data. A newline is the recovery boundary, not an independent disk-transaction guarantee. Serialized scene `autosaveIntervalSeconds: 30` values are legacy unused data; the new writer interval is fixed at two seconds without scene reserialization.

Finalization completes the queue, closes the journal and streams a schema-4 export on the worker. The C# exporter makes three sequential passes, holding only the largest line and latest metadata. Python conversion uses temporary disk spools for the two arrays and atomic destination replacement. Neither reconstructs the entire run in gameplay memory. Export is O(file size) at finalization, not repeated during play. The previous JSON remains available until replacement (Windows retains the existing copy fallback).

## Lifecycle and failures

Play stop, application quit, component disable, recording disable and Editor assembly reload call the same idempotent finalization. Restart joins the prior writer before beginning another. Finalization waits at most **five seconds**; on timeout it reports that the export may still be pending. A still-running prior writer prevents a new writer from accumulating on that recorder. Recover the journal if export cannot finish. A failed writer never receives a fabricated normal `end` from later cleanup. Each subsequent successful run has independent state and paths.

Both property changes and Inspector recording toggles are observed; re-enabling during play starts a distinct recording. Mid-simulation recordings identify `run.recordingStartedAtSeconds`, copy any existing company manifest, and emit `connection_observed` definitions plus an immediate snapshot for live/pending connections. They do not fabricate earlier spawn events or durations for operations that began before recording. Ordinary run-start observations remain unchanged. Editor pause may stop component Update, but the background writer still flushes dirty records on its own real-time clock. Domain reload invokes the Editor assembly-reload callback and OnDisable; it does not rely solely on application quit. An OS-killed process cannot run these callbacks; use journal recovery.

## Validation and review

See [implementation evidence and performance limitations](../Review/ConnectionsIncrementalRecorderV1/README.md). The crash that motivated this change remains unattributed.

Run `Tools → Connections → Run Incremental Recorder Witness` for existing Recorder/Policy checks plus truncation, writer failure, capacity and lifecycle checks. `IncrementalRecorderPlayWitness.Run` runs actual Play Mode transitions and exits the validation Editor. Use a disposable project copy for automated Play Mode runs. `scripts/profile_run_recorder.py <copy>` instruments only that copy for `RecorderPerformanceWitness.Run`; never instrument a human working project. The controlled stress is accelerated simulation throughput, separate from normal-speed frame evidence.

Manual review in Small and Advanced: enter Play at 16:9, run `inspect`, `mark`, `log save`, `log dir`, `log folder`; verify command focus and unchanged layout. Pause simulation for over two real seconds and inspect journal modification time. Restart repeatedly and stop Play with pending records; open the adjacent JSON and check the marker, company manifest, final outcome if present, and distinct run IDs. Use the offline converter on a copied/truncated journal. A real disk-full device, abrupt OS kill, live script-recompile/domain reload and standalone shutdown remain distinct manual platform checks unless the review evidence explicitly records them.
