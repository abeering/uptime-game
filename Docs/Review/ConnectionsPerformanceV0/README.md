# Automated Performance Investigation V0

Connections implementation/instrumentation based on merged PR #181 (`19e9060`).
Packet, gameplay rules, authored scenes/prefabs, traffic tuning and topology exports are unchanged.
See [measured findings](Findings.md) for results, limitations and ranked follow-ups.

## Reproduce without operating the Profiler

On this macOS/Unity installation, from the repository root:

```sh
python3 scripts/investigate_connections_performance.py --output /tmp/uptime-performance-review
```

This copies the project (excluding caches, `.git` and recordings), prepares four
temporary scenes from the actual snapshot scene, builds a **development** macOS
player, runs it with rendering, and then runs a visible Editor Game view. It
does not use `-nographics`, accelerated simulation, Deep Profiling or an attached
Profiler. Build preparation uses batch mode; measured execution does not.
Only the disposable project's scenes, build settings and Frame Timing setting
change. The original project can remain open; record competing activity when
interpreting timings. For the cleanest repeat, leave other heavy applications
idle. Rendering a visible application requires a logged-in desktop session.

Default execution is 18 thirty-second scenarios per environment, plus a
topology transition; allow at least nine minutes per environment, plus stalls and the build.
Options include `--unity /path/to/Unity`, `--sizes 9`, `--variants full,no-layout`,
`--repeats 2`, `--no-transition`, and `--mode build|player|editor|all`.
An existing output project requires explicit `--reuse-project`; it is reused
as-is, so choose a fresh output directory for a new source revision.

Additional controls, reusing that prepared output without replacing its primary evidence:

```sh
python3 scripts/investigate_connections_performance.py --output /tmp/uptime-performance-review --reuse-project --mode player --label ordinary --occupancy 3 --variants full --no-transition --no-passive
python3 scripts/investigate_connections_performance.py --output /tmp/uptime-performance-review --reuse-project --mode player --label overhead --sizes 3 --variants full,wall-only --no-transition --no-passive
```

Raw files go to `<output>/player/` and `<output>/editor/`. Each case includes:

- Frame CSV and environment JSON, counter availability/units, capture bounds.
- Fixed-step workload/outcome transcript and workload counts.
- Scheduled gameplay event frames and simulation times.
- Generated summary JSON and slowest-frame CSV (rerun with
  `python3 scripts/investigate_connections_performance.py --summarize <folder>`).

Compressed review CSVs are ordinary gzip files; Python's standard library can
read them directly. The summarizer accepts both `.csv` and `.csv.gz`.

## Scenario and comparison contract

Seed **1701**, normal `Time.timeScale = 1`, ordinary FixedUpdate, 60 FPS target,
VSync off. Exact authored lab snapshots supply **3, 5 and 9 internal nodes**;
each retains the production instrument, physical/link/path, pill and summary
prefabs and layout. Scripted traffic is independent of rendering:

| Simulation time | Action |
| --- | --- |
| 0–3s | Quiet network (first second is reported raw but excluded from aggregate warm statistics). |
| 3s | Three long READ jobs, spread across internal targets. |
| 7s | Twenty-one more long READ jobs; 24 total, shared ingress with distributed targets. |
| 10s, 18s | One adjacent API-origin Payload each; actual 1.2s establishment, deterministic 5s traversal, normal resolution/infection. |
| 20s | Kill remaining long jobs; observe departure and summary recovery. |
| 24s | Three short READ jobs; observe establishment and natural completion. |
| 30s | Stop capture, finalize recording and write buffered evidence. |

Witness-only shift endings and Integrity pressure are disabled identically in
these controlled scenarios so overload and deliberate kills cannot stop the
measurement. Ambient/company traffic is disabled; there is no production
retuning. This is controlled production-component playback, not a claim that
24 simultaneous ordinary arrivals reproduce the player's workload frequency.
The separate Employment Run uses its normal coordinator: cold-load selected
seed-1701 tree, finish root shift through the existing witness seam, enter
Preparation, preview offer 1 and confirm the next shift. Finishing is forced;
this measures transition cost without requiring an entire successful shift.

Comparison variants keep the same simulation workload:

| Variant | Diagnostic intervention |
| --- | --- |
| `full` | Production presentation and gameplay recording. |
| `no-layout` | Skip shared layout updates; logical view animation/simulation still run. |
| `no-payload` | Skip Payload rendering, retaining Payload simulation and shared lane participation. |
| `no-identity` | Disconnect identity packing from the layout presenter and stop identity ticking. |
| `no-recording` | Disable only gameplay recording. |
| `no-scopes` | Disable custom timing/allocation scopes; retain frame recorder/native counters. |
| `wall-only` | Minimal frame/activity sampler, with custom scopes and native profiling counters off; use for observer-cost comparisons. |

`--occupancy 3` keeps three long jobs throughout instead of adding the 21-job
stress batch. The same two Payloads, departure and three short-job completions
run, giving six jobs total rather than 27. Supplemental ordinary evidence uses
this option across all three network sizes. The reused phase/event names still
include `heavy`; read actual active counts and workload metadata.

These are removals for attribution, not proposed visual changes. In particular,
`no-layout` is an aggregate intervention, and `no-identity` also changes the
layout solve's presentation constraints. Differences are not additive exclusive
costs. The summarizer checks every variant's fixed-step connection lifecycle,
completed WORK, Payload phase/timing/effects, infection counts and node
requested/allocated LOAD against `full`. A mismatch invalidates attribution.

## Read the measurements correctly

`frame_ms` is wall-clock time between sampler Updates, including actual stalls
and pacing waits. Custom `*_ms`, `*_bytes`, `*_calls` are **inclusive**, aggregated
by Unity frame number and read for the previous frame; do not add nested areas
such as Layout + LaneOrder + IdentityLayout, or Simulation + RecorderSubmit.
Managed scope bytes come from `GC.GetAllocatedBytesForCurrentThread`; the
environment records an explicit 100,000-byte allocation probe. If that probe
returns zero, scope allocation data is unavailable, not allocation-free.

Native ProfilerRecorder counters retain their native units (listed in
`available-counters.csv`). Unavailable counters are absent; unavailable samples
are `-1`. `Main Thread`/`Render Thread` include waiting and are not exclusively
CPU computation. Frame Timing samples can be delayed by the graphics pipeline;
zero/unavailable GPU timings cannot establish a GPU bottleneck. Gameplay state
and GC collection deltas are sampled at Update boundaries, so correlate native
and gameplay columns with neighboring event frames rather than assuming all
sources share an exact timestamp.

`managed_bytes` is Unity's managed-used estimate; `native_bytes` is Unity's
total allocated memory counter, not operating-system RSS or all process memory.
`lane_solves` is the cached solver's cumulative actual solve count. Summary/pill
counts establish that the production summary lifecycle was exercised.
`sampler_us` observes sampling work itself, excluding startup and final export;
`no-scopes` estimates custom scope overhead on the same workload. `wall-only`
also removes native profiler hooks and memory queries; unavailable values are
`-1`, while disabled custom scopes have zero calls. Detailed profiling adds
material observer cost under extreme allocation load; see the measured paired
comparison in the findings instead of assuming the sampler time is its total cost.

## Passive ordinary-play diagnostics

Select the existing **Connections Run Recorder** on SimulationHost and enable
**Performance Diagnostics**. Play normally and stop Play. Share the adjacent
`*.performance.csv`, its environment/capture JSON, and the gameplay recording
named in the environment metadata. Simulation times and activity counters link
slow frames to ordinary recorder events; no manual marking is required.
Toggling off writes the current capture; toggling on starts a distinct file.

The recorder retains at most **36,000 frames** (about ten minutes at 60 FPS),
overwriting oldest rows. Capture JSON reports overwritten counts. It buffers
structs/counters and performs no per-frame file I/O or formatting; startup
allocates the bounded buffers and writes environment/counter metadata. CSV
formatting and disk I/O occur on disable/Play stop. Abrupt process termination
loses this diagnostic buffer; the existing incremental gameplay journal keeps
its independent recovery behavior. Turning on diagnostics is not free: consult
the measured overhead and avoid treating its startup/export as gameplay stalls.

The automated Editor run also toggles this setting off/on, verifies both exports
and distinct filenames, and retains the resulting short passive captures.

## Evidence revisions

The primary 18-case standalone matrix was measured before fixing an unmeasured
diagnostic teardown delay: re-enabling layout before unloading the `no-layout`
control caused its intentionally retained visual backlog to solve during scene
cleanup. Final code suppresses layout during comparison-scene teardown, before
the next measurement starts. The separately measured Employment transition
retains normal teardown. Ordinary-occupancy, wall-only and passive-toggle controls
were then added; default in-scenario workload and profiling sites are retained.
`Evidence/primary-runtime-source-sha256.json` and
`Evidence/final-runtime-source-sha256.json` identify the runtime sources used.

## Review and remaining Unity steps

The automation checks rendered execution and deterministic workload identity.
It does not validate subjective readability or keyboard focus. Optional review:
open a canonical Connections scene at 16:9, enable diagnostics, type `inspect`
and ordinary commands, and check scrolling/focus, multiple connection labels,
summary enter/exit and Payload overlap. No manual Profiler interaction is needed.
The original performance complaint can be compared to a passive recording if
these controlled measurements leave a concrete unresolved question.
