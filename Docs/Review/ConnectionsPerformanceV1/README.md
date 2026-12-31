# Connections Performance Optimization V1

Connections production presentation optimization based on merged PR #182,
`72c7f79`. [Results and limitations](Findings.md) accompany raw rendered
measurements and exact presentation fingerprints under `Evidence/`.
The [V0 investigation](../ConnectionsPerformanceV0/README.md) retains the
measurement contract, original hypotheses, observer-cost findings and history.

## What changed

- `LogicalPathPresenter` consolidates runtime admission/retirement callbacks into
  its existing LateUpdate, ordered before physical links, logical views, Payloads
  and Worms. Explicit `RefreshLayouts` and Edit Mode calls remain synchronous.
  A callback after the pass is picked up on the following frame; simulation never
  waits for presentation. Initial geometry is supplied before dependent rendering.
- `RouteLaneOrder` snapshots geometry, route membership, old/current ranks,
  branch relationships and continuity/transit terms once per changed-input search.
  Candidate swaps update integer arrays. Scoring retains the original addition
  sequence, penalties, tie thresholds, prior-order preference and 256-pass limit;
  it still evaluates the global objective rather than lowering search quality.
- `IdentityPacking` lazily memoizes statically clear candidates in the original
  search order, reusing them across greedy trials and overflow rotation pages.
  Only the placed-pill collision test depends on a trial. Its original four SAT
  projection limits are cached per lane/section orientation pair; center deltas
  remain live. This is not an approximate collision test. Indexed loops avoid
  repeated interface-enumerator allocations. Caches live for one synchronous
  solve; no cross-frame pool or broad caching architecture is introduced.

Node geometry, physical paths, identities, rail/pill styles, port packing,
summary requirements/recovery/overflow, Payload/Worm representation, routing,
traffic and resource simulation remain in their existing owners. No authored
scene, prefab or gameplay tuning changes are required. The optional V0 passive
recorder and all diagnostic presentation controls are retained. Tree parsing
and loading are outside this optimization.

## Reproduce rendered measurements

Use the existing V0 runner in a logged-in macOS desktop session:

```sh
python3 scripts/investigate_connections_performance.py --output /tmp/uptime-performance-v1-review --variants full,no-layout --repeats 2
python3 scripts/investigate_connections_performance.py --output /tmp/uptime-performance-v1-review --reuse-project --mode player --label ordinary --occupancy 3 --variants full --repeats 2 --no-transition --no-passive
```

It builds only the disposable copy, then measures a visible development player
and focused Editor Game view at 1920×1080, normal simulation speed, target 60 FPS,
VSync off, existing quality/pipeline settings and seed 1701. There is no headless
or accelerated substitute for frame evidence. The 3/5/9-node snapshots,
24-connection heavy case, three-connection ordinary case, two Payloads,
arrival/departure bursts, summary transitions and short-job completion are the
V0 workload. The Employment transition and passive toggles remain enabled in
normal full runs. Allow at least 30 simulation seconds per case plus loading,
observer overhead and any real stalls.

For an equivalent before build, use `72c7f79` in a separate disposable checkout
and the same runner/arguments. Compare finalized directories with:

```sh
python3 scripts/compare_connections_performance.py /tmp/before/player /tmp/after/player --output /tmp/comparison.json
```

This checks all fixed-step transcripts and recorded hardware/rendering/timing
settings before reporting frame distributions, event windows, departure maxima,
actual lane solve counts and native allocation/GC measurements. A mismatch exits
with failure. Cross-repeat comparison can use the same seed's repeat-zero
transcript when a corresponding baseline repeat is absent.

## Presentation and correctness checks

The added Editor witnesses run only in disposable copies for automated work:

```sh
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.PerformanceOptimizationWitness.Validate -quit -logFile /tmp/fidelity.log
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.PerformanceOptimizationWitness.Regressions -quit -logFile /tmp/regressions.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.PerformanceOptimizationPlayWitness.Run -logFile /tmp/play.log
```

`Validate` reads the committed baseline JSON and checks exact search outputs,
including layout stage, summary cause, rail widths/gaps, every lane/section and
pill placement/bounds/rotation page. Lane-order streams cover additions,
removals, unchanged reordered inputs, node motion/restoration and route changes
across Small, Advanced and Endgame. Baseline fingerprints were captured with
`Capture` on untouched merged #182 and must not be regenerated from optimized
code to make a failure pass. The Play witness checks coalescing, first-frame
geometry, summary enter/recovery, automatic Payload/Worm layouts, operation route
changes, departures and unchanged node placement. Existing presentation and
routing witnesses provide additional collision/continuity coverage.

The original V0 caveats remain: Mono per-thread allocated-byte queries return
zero on this machine, so scope bytes are unavailable, not allocation-free.
Use the native `GC Allocated In Frame` and GC timing counters. Native profiling
has observer cost, and wall intervals/native counters/fixed-step events have
slightly different boundaries; scheduled event windows include ±2 frames.

Optional human review: play at 16:9 with ordinary commands/`inspect`; check input
focus and scrolling, first appearance, lane/port continuity, summary recovery,
Payload/Worm overlap and legible IDs. No manual Profiler setup is required to
reproduce the measured results.
