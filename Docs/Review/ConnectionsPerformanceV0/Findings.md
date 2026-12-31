# Measured findings — Connections Performance V0

## Scope and environment

Investigation from merged PR #181, `19e9060`, using actual Connections components
and rendering at normal simulation speed. This pass adds instrumentation and
repeatable witnesses; it applies no presentation optimization or gameplay tuning.
[Reproduction and measurement semantics](README.md) describe the controlled
workload and diagnostic switches. Raw evidence and summaries accompany this report.

Measured machine: **MacBookPro16,2**, Intel i5-1038NG7 at 2 GHz, 16 GiB RAM,
Intel Iris Plus (1,536 MiB reported graphics memory), macOS 12.7.6. Unity
**6000.3.11f1**, Metal, UniversalRP, Ultra, 4× MSAA, VSync off, 60 FPS target,
`Time.timeScale = 1`, approximately 0.02s fixed steps. The development player
renders **1920×1080**. Per-case environment JSON records actual configuration.
The user's original Editor remained open; other desktop/background activity
was not controlled. These are local comparisons, not hardware-independent budgets
or evidence about the user's second machine.

## Ranked findings

1. **Confirmed: changing shared presentation membership can cause large CPU
   stalls.** In the three-node player, the first heavy-network Payload event
   reached **169.54 ms**, including **141.98 ms Layout**, **97.15 ms LaneOrder**
   and **41.52 ms IdentityLayout**. Disabling only Payload rendering retained
   a **151.66 ms** event, with **139.80 ms Layout**. Skipping shared layout
   reduced that event window to **19.97 ms**, with the Payload simulation and
   its visual-object creation still running. Requested/allocated LOAD,
   completed WORK, Payload movement/effects and connection outcomes match.
   Layout includes its child scopes; these times must not be added together.

2. **Confirmed: repeated whole-network work during batch creation/departure is
   a severe stress bottleneck.** With the deliberately simultaneous 21-job
   addition to three existing jobs, maximum player frame intervals were
   **8,385.10 / 8,919.27 / 29,871.31 ms** for 3 / 5 / 9 internal nodes.
   Creation calls `LogicalPathPresenter.Add → UpdateLayouts` for each new job;
   visual retirement can likewise trigger repeated complete layout updates.
   Both route ordering and identity packing contribute. This synthetic burst
   establishes a scaling problem; it does not establish that ordinary traffic
   arrives in these batches or that the player's reported stutter lasted this long.

3. **Confirmed: the expensive relayouts produce substantial allocation/GC
   activity.** The three-node first Payload event reported about **12.0 MB**
   of native `GC Allocated In Frame`, versus about **0.28 MB** with shared
   layout suppressed; suppressing Payload rendering retained about **12.0 MB**.
   The three-node simultaneous arrival frame reported about **651 MB**.
   Allocation churn and GC accompany the CPU work. The available evidence
   attributes the combined relayout/allocation cost, rather than proving GC
   alone causes each entire stall. Mono per-thread byte queries failed their
   explicit allocation probe, so per-scope byte columns are unavailable.

4. **Confirmed separate loading cost: cold topology-tree parsing stalls the main
   thread.** The selected seed-1701 tree took **1,713.84 ms** to parse; the
   cold-load frame interval reached **1,922.18 ms**. Managed-used memory grew
   from approximately **36.2 MiB** before loading to **178.9 MiB** during the
   load, about **142.7 MiB** additional managed-used memory. Preparation and
   offer-preview reloads recorded **zero reparse calls**, confirming cache
   reuse. Their maximum frame intervals were **202.03 / 205.66 ms**; confirmation
   reached **112.41 ms**. These are separate transition costs, not evidence that
   tree parsing occurs when Payloads spawn. Only one of the six pinned trees
   was measured.

5. **Payload instantiation, mesh/Canvas rebuilds and recording are secondary in
   the measured heavy Payload events.** Three-node Payload creation itself
   was **1.73 ms** on first use and **0.46 ms** on the second event. Native
   Canvas batching, actual shared rail/pill meshes, CPU/render timing and
   recording scopes are captured separately. Their costs can still consume
   a meaningful part of a frame budget; removing recording or Payload visuals
   did not remove the shared-layout spike. This does not establish that these
   systems are cheap on every machine or in every untested gameplay sequence.

The initial “lane ordering recalculates every frame” hypothesis needs correction:
`RouteLaneOrder.Update` already caches unchanged inputs, and `lane_solves`
remains stable between membership changes. `IdentityPresenter.ResolveLayout`
also caches its actual packing plan. The presenter still builds fresh route,
geometry and temporary collections around those caches each frame; changing
membership invalidates the expensive solves. Cache misses and repeated solve
requests are the measured issue, rather than an unconditional full sort every frame.

## Standalone frame distribution

All values below include post-warmup lifecycle spikes. First second excluded;
all raw frames retained. Percentiles use nearest rank.

| Internal nodes | Median ms | p95 ms | p99 ms | Maximum ms | Peak summary panels |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 3 | 16.84 | 27.01 | 41.27 | 8,385.10 | 1 |
| 5 | 16.83 | 29.95 | 42.32 | 8,919.27 | 2 |
| 9 | 16.85 | 31.46 | 37.91 | 29,871.31 | 2 |

Rare stalls can be far worse than p99. The maximum and individual event
windows are essential here. Full workloads are 24 long jobs followed by three
short jobs; node count and simultaneous connection count are different variables.
Slow frames also occur with layout disabled and without matching large measured
subsystem costs. Background scheduling and other uninstrumented work remain
possible contributors to those residuals; this report does not assign them a cause.

First heavy-network Payload event, maximum frame interval in the scheduled
event's ±2-frame window:

| Internal nodes | Full ms | Skip layout ms | Skip Payload visuals ms | Skip identity ms | Recording off ms | Custom scopes off ms |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 3 | 169.54 | 19.97 | 151.66 | 118.07 | 171.42 | 168.88 |
| 5 | 137.27 | 20.32 | 132.86 | 113.57 | 155.36 | 135.11 |
| 9 | 446.34 | 28.75 | 461.38 | 358.88 | 457.52 | 443.92 |

This preserves the expensive shared-layout event when its Payload visuals,
gameplay recorder or custom timing scopes are removed. Scope/native counters
and wall-clock sampling have different boundaries; the neighboring-frame
window avoids assigning a fixed-step cost to the wrong wall-clock row.

## Ordinary occupancy and observer cost

Supplemental player runs retained only **three long connections** across the
same 3 / 5 / 9 internal-node networks. Payload event windows were:

| Internal nodes | First Payload ms | Second Payload ms | First shared-layout scope ms |
| ---: | ---: | ---: | ---: |
| 3 | 27.82 | 17.58 | 4.62 |
| 5 | 17.50 | 17.84 | 1.78 |
| 9 | 32.81 | 24.81 | 13.09 |

These are much milder than the 24-connection events. The investigation confirms
a congestion-sensitive bottleneck; it does not establish that every Payload
spawn or every ordinary player's stutter has this cause. These scenarios each
registered six jobs, with three short jobs succeeding and
both Payloads resolving.

A separate same-workload three-node pair measured the recorder's observer cost:

| Mode | Median / p95 / p99 frame ms | Batch maximum ms | Sampler mean / p95 μs |
| --- | --- | ---: | --- |
| Full diagnostics | 16.86 / 24.38 / 37.36 | 8,317.20 | 25.09 / 37.70 |
| Wall/activity sampler only | 16.82 / 20.05 / 34.69 | 7,153.11 | 3.91 / 6.70 |

The direct sampler is small, but native profiling hooks and custom scopes add
material cost in allocation-heavy stress: the full observed batch maximum
was about **16% higher** in this pair. One pair cannot precisely separate
observer cost from run-order/background variability. Crucially, the large
stall survives without detailed profiling. Do not present full-diagnostic
timings as an exact uninstrumented budget. The optional setting is off by
default; its buffers retain at most 36,000 frames and export on stop, with no
per-frame logging/file I/O.

In the nine-node full player case, Frame Timing reported GPU p95 **4.58 ms**,
render-thread p95 **1.69 ms**, and main-thread maximum **29,863.07 ms**. Actual
rail/pill mesh p95 scopes were **0.72 / 0.12 ms**. These support CPU shared-layout
attribution on this machine; they do not prove universal GPU or UI headroom.
Managed scope bytes remain unavailable, while the native per-frame allocation
counter works. GC generation columns are runtime-reported collection deltas;
do not interpret Mono/Boehm columns as independent generational collections.

## Editor comparison and validation

Editor runs used a focused **1920×1080 Game view**, normal Play Mode, Metal,
60 FPS target and the same seed/workload. Nine Editor scenarios covered full,
layout-suppressed and Payload-visual-suppressed variants at all three node counts.
The same direction of effect appeared:

| Internal nodes | Editor full first Payload ms | Skip layout ms | Skip Payload visuals ms | Full median / p95 / p99 ms | Full maximum ms |
| ---: | ---: | ---: | ---: | --- | ---: |
| 3 | 178.47 | 25.59 | 161.30 | 16.81 / 23.62 / 34.87 | 8,899.51 |
| 5 | 134.79 | 19.87 | 132.39 | 17.41 / 23.96 / 37.33 | 9,698.31 |
| 9 | 470.26 | 26.67 | 508.47 | 18.55 / 23.72 / 35.31 | 32,870.22 |

**32 rendered scenarios** completed: 18 primary player, nine Editor, three
ordinary-occupancy player and two observer-cost player cases. All workload
counts passed; **22 diagnostic comparisons** matched their full workload's
fixed-step transcripts. Ordinary cases have no cross-variant comparison and
are reported as such. Both measured Employment transitions passed root →
Preparation → offer preview → confirmation of shift two. The Editor's passive
setting toggles produced distinct 120- and 114-frame captures, with journal
links and no overwritten rows. An intentionally corrupted comparison also
verified that the summarizer returns a failing exit code.

Unity compilation and macOS development builds succeeded. The existing
`RecorderWitness` passed with scopes enabled. Three older witnesses failed,
and **untouched main `19e9060` reproduces all three**: `ResourceWitness`'s
inspect-header appearance assertion, `GeometryWitness`'s old four-node/three-link
expectation, and `PayloadWitness`'s null status access at line 350. Their full
receipts are in [validation evidence](Evidence/validation.txt), with baseline
and instrumented stack traces. No gameplay/compiler exceptions appeared in the
rendered runs; the Editor emitted a licensing-token refresh warning at startup
but completed its licensed run. Project Core freshness, Python compilation and
diff whitespace checks passed.

Implementation files are the new `PerformanceProbe`, `PerformanceDiagnostics`,
`PerformanceInvestigationRunner`, Editor `PerformanceInvestigation` and Python
`investigate_connections_performance.py`; existing presenter, mesh, host,
traffic, recorder and topology files gain narrowly placed observation scopes
and two explicit diagnostic presentation gates. Review source hashes identify
the measured revisions. Current-state documentation and its generated Core
carry the navigation pointer. No tracked scene, prefab, ProjectSettings or
Packet file changed; the user's untracked crash report is preserved.

## Limits and human-review questions

This is one machine with uncontrolled background desktop work, short
controlled workloads, fixed test IDs/routes and a synthetic simultaneous burst.
Ambient plan construction and complete generated company shifts were not
isolated here: controlled admission disables ambient generation; Traffic
timings cover its tick/dispatch path. The transition is forced through the
existing witness seam, rather than earning an entire shift. Only seed-1701
tree loading was profiled. No release-build, second-machine, long-session
memory-leak, subjective readability or human keyboard-focus validation is claimed.

The remaining human question is whether the originally perceived stutters occur
at comparable occupancy/layout changes, or during a different activity on the
second machine. A passive ordinary-play capture can correlate that if needed;
no manual Profiler setup or marking is required. It is not required to reproduce
the confirmed bottlenecks above. For optional UI review, play a canonical scene
at 16:9, enable the one diagnostic setting, use `inspect`, and check prompt focus,
scrolling, label crowding, summary recovery and Payload overlap before stopping.

API interpretation follows Unity's [ProfilerRecorder options](https://docs.unity3d.com/cn/6000.0/ScriptReference/Unity.Profiling.ProfilerRecorderOptions.html)
and [Frame Timing Manager](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/frametimingmanager);
the measured claims above come from the committed local evidence.

## Recommended follow-ups

1. Coalesce same-frame connection admission and visual-retirement layout
   requests, preserving authoritative simulation timing and existing visible
   lifecycle/route semantics. Measure the final solve as well as the removed
   intermediate solves.
2. Bound and reduce route-order/identity-packing cache-miss work. Preserve the
   existing cached stability, geometry, identity information and summary rules;
   optimize measured search/score allocation and reuse unchanged geometry.
3. Reduce temporary presentation allocation with targeted reuse after the CPU
   hot paths are addressed. Native per-frame bytes and GC timing provide a
   usable acceptance metric on this Mono runtime.
4. Re-run these same rendered workloads and an ordinary passive recording
   after each focused optimization. Maintain deterministic workload/outcome
   equivalence; keep rendering and phase-level maxima in the acceptance checks.

These are recommendations for separate reviewable optimization work. This PR
does not implement them or reopen the accepted presentation/topology design.
