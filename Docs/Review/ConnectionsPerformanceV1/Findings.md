# Connections Performance Optimization V1 — measured findings

Production presentation optimization from merged #182, `72c7f79`. The existing
[V0 harness and measurement contract](../ConnectionsPerformanceV0/README.md)
were reused at normal simulation speed with actual rendering. No gameplay,
traffic, topology, authored scene/prefab, terminal or Packet changes are included.
The optional passive diagnostic recorder remains available and off by default.

## Implementation and fidelity

Three production files change:

1. **LogicalPathPresenter:** runtime membership callbacks no longer perform a
   full layout solve immediately. Its LateUpdate runs before physical links,
   logical views, Payloads and Worms, consolidating the frame's admissions and
   retirements. Explicit RefreshLayouts and Edit Mode remain synchronous. In
   the measured burst, lane solves by the end of arrival fall from **24 to 2**
   (ordinary admission plus the heavy burst), and maximum Layout calls in an
   arrival frame fall from **22 to 1**. Simulation registration and all clocks
   retain their existing timing. A visual-destruction callback after the pass is
   incorporated on the next frame.
2. **RouteLaneOrder:** a search-local snapshot resolves Unity geometry, branch
   relationships, previous ranks and route/edge lookups before candidate swaps.
   Integer orders/ranks change during the search. The global arithmetic score,
   contribution order, constants, tie thresholds and 256-pass budget are retained.
   No new heuristic or reduced search budget is substituted.
3. **IdentityPacking:** static candidate clearance is generated lazily and
   reused across greedy orders and overflow rotation pages. Only conflicts with
   already placed pills depend on the current trial. The original SAT collision
   axes and projection limits are cached for immutable lane/section orientation
   pairs, leaving the center-delta tests live. Indexed read-only-list access
   removes repeated boxed enumerators. Caches are local to a synchronous solve;
   unchanged-input caching and the 8,000-attempt complete-placement search remain.

**189 exact baseline fingerprints** cover packing stages, summary causes,
width/gap, all lane/section geometry, placements/bounds, rotation schedules and
lane-order/cache behavior across Small, Advanced and Endgame. They include
pill-less participants, congestion through 24 lanes, additions/removals, reversed
input ordering, node movement/restoration and changed routes. Each optimization
phase passed these fingerprints. They were captured from untouched merged #182,
not regenerated from optimized output.

Coalescing intentionally skips intermediate layouts that were never rendered.
Consequently a burst has one prior visible history rather than a succession of
unseen intermediate histories; its final ordering need not be pixel-identical to
incremental admission. The same full objective and prior-order preference govern
it. The fingerprints compare identical solver input/history sequences, while
production presentation witnesses check continuity, collisions and information.

## Major phases, measured independently

One nine-internal-node / 24-connection rendered development-player workload was
used after each major step. Values are maximum wall intervals in the scheduled
±2-frame event window, in ms; inclusive scope times are not additive.

| Phase | Arrival window | First Payload window | Payload LaneOrder scope | Payload IdentityLayout scope |
| --- | ---: | ---: | ---: | ---: |
| Fresh #182 baseline, repeat 0 | 31,325.54 | 461.35 | 339.28 | 83.38 |
| Coalescing alone | 61,161.97 | 438.13 | 321.06 | 87.61 |
| Plus cached lane scorer | 577.09 | 116.69 | 1.36 | 85.45 |
| Plus lazy packing candidates | 429.12 | 78.43 | 1.36 | 46.92 |
| Plus reuse across rotation passes | 415.13 | 75.53 | 2.32 | 44.13 |
| Plus cached SAT projection limits, final repeat 0 | 316.84 | 44.81 | 1.73 | 12.88 |

Coalescing alone was insufficient: its fewer, larger unchanged searches were
more expensive. That phase was measured and rejected as a standalone result.
The cached scorer removes that excessive work; final gains are not obtained by
moving a long search into a later frame. The same scoped/renderer configuration
was retained, and the intermediate files remain in the evidence.

## Repeated rendered player measurements

Two full heavy runs per node count, same machine/settings, pooled post-warmup frame distributions. Values are ms.

| Internal nodes | Before median / p95 / p99 / max | After median / p95 / p99 / max | Before Payload windows | After Payload windows | Arrival max before → after | Departure max before → after | Total allocated bytes reduction |
| ---: | --- | --- | --- | --- | --- | --- | ---: |
| 3 | 16.83 / 20.60 / 35.98 / 8927.36 | 16.83 / 22.12 / 35.14 / 91.52 | 169.66–196.78 | 34.60–46.36 | 8,927.36 → 61.20 | 5,117.58 → 91.52 | 78.4% |
| 5 | 16.82 / 23.77 / 39.30 / 9819.82 | 16.86 / 29.79 / 35.57 / 94.15 | 135.98–152.21 | 29.23–37.37 | 9,819.82 → 94.15 | 5,337.38 → 50.74 | 78.8% |
| 9 | 16.81 / 28.18 / 37.56 / 32586.12 | 16.85 / 29.53 / 35.40 / 316.84 | 461.35–494.07 | 30.78–44.81 | 32,586.12 → 316.84 | 4,603.41 → 78.07 | 88.4% |

All 12 before/after heavy comparisons and six full-versus-layout-suppressed comparisons have identical fixed-step transcripts. Across all final heavy runs, Payload event-window maxima remain below 50 ms. Large synthetic arrivals are sub-second; smaller unrelated wall-time outliers remain visible in maxima.

Ordinary occupancy: three long connections, three short completions, both Payloads. Six optimized runs match the three baseline reference transcripts. Player p95 ranges are about 17.5–18.3 ms before and 18.0–18.3 ms after; the three-node p95 rose roughly 0.6 ms, while five/nine nodes were essentially unchanged. This small difference is not a controlled claim of zero overhead; background/run variability remains. Ordinary Payload event windows stayed about 17–31 ms after optimization.

## Rendered Editor cross-check

Six optimized Editor cases (full and layout-suppressed, three node counts) all
completed with matching simulation transcripts. The historical #182 Editor
baseline has equivalent recorded rendering/hardware/timing settings; it is an
archived comparison rather than a fresh repeated Editor baseline. The player
before/after table above uses fresh repeated runs.

| Internal nodes | Optimized Editor Payload windows ms | Arrival window ms | Full-run p95 ms |
| ---: | --- | ---: | ---: |
| 3 | 26.53–43.28 | 72.89 | 22.65 |
| 5 | 23.75–29.48 | 96.95 | 23.19 |
| 9 | 39.34–39.52 | 250.82 | 23.83 |

All six Editor before/after transcripts match the baseline. Both final player
and Editor Employment transitions completed, and passive disable/re-enable
created distinct buffered exports. There were 31 rendered standalone scenarios
(including intermediate phases) and six final Editor performance cases, plus
the separate rendered lifecycle witness. Intermediate smoke cases are not
presented as repeated acceptance runs.

## Automated correctness and lifecycle validation

The final exact corpus passes all 189 fingerprints. Seven current presentation
suites pass: OrthogonalEdge, OrthogonalEdgeFollowup, FixedBoardIdentityStability,
PayloadLauncher, RouteTransition, SummaryPresentation and ConnectionPresentation.
They retain authored collision, collinear continuity, orthogonal path, identity,
summary capacity/overflow and operation-route contracts.

The rendered Play witness passes 12 checks: 24 admissions produce one solve;
all paths have finite geometry on their first rendered frame; congested links
enter summary; Payload and Worm hops receive layout before automatic rendering;
a READ→WRITE route change retains identity/view/deadline/value; burst departure
retires all views with unchanged killed outcomes; summary recovers; node positions
remain fixed. The same normal Employment transition and passive recorder toggles
also passed in the optimized performance workload.

The existing WormWitness fails at its legacy status access (line 85). The same
null reference was reproduced on a clean `72c7f79` archive; it is not changed in
this pass. The new rendered Play witness independently verifies automatic Worm
hop layout on the current presentation. Other unrelated V0 legacy failures are
outside this phase.

## Measurement conditions and limitations

Same machine as V0: MacBookPro16,2, Intel i5-1038NG7, 16 GiB, Iris Plus, macOS
12.7.6, Unity 6000.3.11f1, Metal/UniversalRP/Ultra/4× MSAA, 1920×1080, 60 FPS
target, VSync off, time scale 1, approximately 0.02s fixed steps and seed 1701.
The original working Editor remained open, so background scheduling and thermal
variation were not completely controlled. Per-case environment JSON and the
comparison script check equivalent hardware, rendering and timing settings.

The V0 allocation-API caveat persists: per-thread byte queries return zero here.
Use native per-frame allocated bytes and GC timings; do not interpret scope-byte
zeros as allocation-free. GC collection deltas are Mono runtime reports, not
separate generational collections. Native profiling adds observer cost; V0's
wall-only control remains the relevant caution against treating these figures
as universal uninstrumented budgets.

These are short controlled workloads with fixed IDs/routes and an intentionally
simultaneous heavy burst. They do not assert that ordinary generated traffic
has that arrival pattern, or exhaust every possible player action, topology tree
or second-machine workload. No automated screenshots or witnesses substitute
for subjective human readability or keyboard-focus judgment.

Tree parsing/loading is deliberately unchanged. The V0 cold-tree stall is a
separate non-goal; transition measurements are retained to detect regressions.

## Remaining costs and review

The final dense arrival still has a noticeable sub-second search and visual
creation cost. The global objective is still evaluated for candidate swaps;
future exact incremental evaluation could reduce it further, but this pass does
not trade search quality or fidelity for that improvement. Existing per-frame
presentation collection/geometry allocation is also not completely eliminated.

Review code in the three production files, then the exact-fidelity and rendered
Play witnesses. [Reproduction commands](README.md) need no manual Profiler work.
Optional human review at 16:9 should inspect ordinary keyboard entry, scrolling,
first path appearance, route/port continuity, summary recovery/overflow and
Payload/Worm overlap. The measured results do not require repeated player shifts.
