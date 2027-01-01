# Validation — Infrastructure monitoring, SSH & DB V1

The combined slice compiles and builds in Unity 6000.3.11f1. Deterministic
mechanics, rendered keyboard ownership, seven consecutive topology sizes, and
normal Game View capture checks pass. Tests ran in a disposable local project,
not the user's open working Editor. The runtime source hashes in
[source-sha256.json](source-sha256.json) match the measured copy.

**Post-playtest follow-up:** functional implementation was accepted by the user.
[Updated targeted validation](Followup/README.md) supersedes the original SSH
frame checks and ordinary-route-only API catalog restriction. The original
milestone measurements and receipts remain historical evidence.

## Mechanics and regression receipts

- [135 mechanical assertions](mechanical-checks.txt): READ/WRITE wear, positive
  efficiency, exact zero/released LOAD, timeout, neutral/weighted/capped shared
  maintenance, baseline and independent targets, operation transition, completion,
  cancellation, atomic recovery, wear during maintenance, offline pause, CACHE
  bypass/return, retained value/deadline, each hostile behavior, generated
  composition, actual-access recordings, bounded history and masked identities.
- [262 rendered Small assertions](game-view-checks.txt): actual runtime keyboard
  and text events for contextual Tab, five-row search/scroll/no-match/clear,
  API/CACHE policy, DB start/cancel/recovery after SSH close, passive IM/call,
  CLEAN/INTRUSION interruption, restored owners, input draft, live clock, unchanged
  node geometry, actual Game View dimensions and text fit at both resolutions.
- [453 progression assertions](progression-checks.txt): actual root-to-nine-node
  bindings through `r → r.1 → r.1.1 → r.1.1.3 → r.1.1.3.1 → r.1.1.3.1.1 →
  r.1.1.3.1.1.1`, offer/confirm commands, fresh healthy DBs/no carried maintenance,
  duplicate independence, CREDIT growth, frozen/unrecorded Preparation, linked
  observations, monitoring/SSH ownership, viewport/header/frame clearance,
  instrument non-overlap and text fit. Shift wins are forced to test transitions;
  this does not test earning seven ordinary shift wins or their balance.
- [#183's 12 rendered lifecycle checks](performance-lifecycle-checks.txt) pass,
  including coalescing, first-frame geometry, summary recovery, Payload/Worm
  attachment, operation route continuity, original deadline/value and footprints.
- [Historical regressions](regressions.txt.gz): twelve suites pass: OrthogonalEdge,
  OrthogonalEdgeFollowup, FixedBoardIdentityStability, API configuration,
  OperationRoutingCache, Recorder, RunDirectorDiagnostics, the **189 exact #183
  layout fingerprints**, RouteTransition, SummaryPresentation, PayloadLauncher
  and ConnectionPresentation. Historical exact-rate fixtures isolate DB wear at
  zero; the new mechanical corpus exercises real wear separately.

Two legacy failures remain. ResourceWitness stops on its inspect-header art
assertion; WormWitness throws on its legacy status access at line 85. Both were
reproduced on untouched current main `f3174c1` and are documented in
[baseline-failures.txt](baseline-failures.txt). No unrelated repair is included.

[26 native Game View PNGs](Captures) cover Small's views/panels and representative
3/5/6/9-node snapshots, including duplicate DBs, at **1920×1080 and 1280×720**.
The canvas stays in its authored Screen Space Overlay mode. These are rendered
frames, not an offscreen approximation. They establish geometry/text fit and
observable state; they do not assert human readability, attention, physical
keyboard/IME behavior or balance. The [manual guide](README.md#review-in-unity)
focuses that remaining review.

## Rendered performance and equivalent controls

The retained #182/#183 harness used the same MacBookPro16,2 / i5-1038NG7 / 16 GiB /
Iris Plus / macOS 12.7.6 machine, Metal/UniversalRP/Ultra/4× MSAA, 1920×1080,
60 FPS target, VSync off, time scale 1, fixed step about 0.02s and seed 1701.
Recorded environment fields match the fresh preserved #183 player. No measured
players ran concurrently. The working Editor remained open; thermal/background
conditions were not fully controlled. Native instrumentation adds observer cost.

Initial full heavy runs (24 long plus three short connections; ±2-frame event
windows, milliseconds):

| Internal nodes | Median / p95 / p99 / max | Payload one / two | Arrival | Departure | Actual lane solves after arrival |
| ---: | --- | ---: | ---: | ---: | ---: |
| 3 | 17.25 / 34.57 / 38.94 / 81.77 | 43.78 / 31.10 | 80.86 | 81.77 | 2 |
| 5 | 17.29 / 34.67 / 37.13 / 86.06 | 34.41 / 34.48 | 86.06 | 78.43 | 2 |
| 9 | 17.41 / 35.30 / 39.56 / 260.83 | 42.16 / 42.97 | 260.83 | 72.50 | 2 |

All six initial player cases pass the workload contract. Three full versus
layout-suppressed controls have exact fixed-step transcripts. Employment root,
offer/confirm transition and passive recorder disable/re-enable exports pass.
The lane/packing algorithms remain byte-for-byte unchanged, with the original
search budgets and rendering fidelity. No multi-second membership stall returns.
The dense arrival remains noticeable; the slice does not claim universal budgets.

For context, fresh #183 heavy full p95 values were **34.16 / 30.91 / 21.32 ms**;
maxima **79.96 / 781.00 / 300.84 ms**. The initial new heavy p95 is higher in some
cases, while membership event maxima remain near the optimized baseline. Do not
infer a uniformly faster frame distribution or discard the reference outliers.
Total native-reported allocated bytes before → after were about **246→250 MB,
277→260 MB, 404→321 MB** for those cases. Different frame counts and run variance
limit attribution; per-thread scope byte queries still return zero on this Mono
setup and do not establish allocation-free code.

Ordinary occupancy (three long connections) was repeated because the first
new run's p95 was **21.59 / 21.38 / 22.14 ms**, compared with the archived #183
18 ms region. A fresh #183 ordinary reference measured **17.96 / 17.98 / 17.95 ms**;
the repeated new run measured **18.25 / 18.23 / 18.21 ms**, with medians about
16.8 ms in both. Both new ordinary runs have identical fixed-step transcripts.
All ordinary workloads complete their three short jobs and both Payloads. The
variation is retained, including occasional reference and new outliers; these
short runs do not establish exactly zero per-frame overhead.

Heavy events were also repeated at all three sizes after the fresh reference:

| Internal nodes | Repeated median / p95 / p99 / max | Repeated Payload one / two | Repeated arrival / departure |
| ---: | --- | ---: | ---: |
| 3 | 16.82 / 19.09 / 31.40 / 76.75 | 27.48 / 32.55 | 76.75 / 51.76 |
| 5 | 16.83 / 30.14 / 60.46 / 157.48 | 53.96 / 17.88 | 122.08 / 43.15 |
| 9 | 16.81 / 20.10 / 33.30 / 309.95 | 32.10 / 68.72 | 309.95 / 50.07 |

Repeated heavy transcripts match the initial new heavy runs exactly. Across all
12 new Payload windows, ten are below 50 ms; the **54 and 69 ms** outliers remain
in the evidence. The latter frame includes 35.5 ms inclusive layout, 4.6 ms
reported GC and 15.8 ms WaitForTargetFPS; the five-node 54 ms frame has 15.2 ms
layout and 12.5 ms reported wait. These overlapping counters do not fully
attribute wall time. The fresh #183 five-node reference also has a 142 ms Payload
window, mostly reported wait. The evidence supports retaining the membership
optimization, not a strict all-event 50 ms guarantee on this machine.

There were **21 rendered standalone performance cases**: 12 new full cases,
three new suppression controls and six fresh #183 references. The initial run
also exercises Employment transitions and passive toggles. No new harness or
reduced rendering/search quality is used to obtain the numbers.

[Performance checks](performance-checks.txt), [analysis](performance-analysis.json)
and [compressed raw evidence](Performance) retain environment settings, capture
metadata, all frame rows, events, actual workload counts, transcripts, native
allocation/GC counters, distributions and current-machine references. The old
and new WORK transcripts are deliberately not asserted identical: table wear is
a new mechanic. Rendering-suppressed controls and repeated same-model workloads
are the exact equivalence checks. Tree parsing/loading is unchanged.

## Other checks and limits

Project Core was regenerated and its freshness check passes. Runtime bytes match
the measured disposable copy. No Packet scene/code, ProjectSettings, topology
exports, Run Director/company/hacker scheduling code, or #183 lane/packing/
coalescing implementation changes are included. Unity incidentally serializes
existing physical-link defaults while adding authored UI references; their
physical approaches remain disabled with zero attachment offsets. Unity's native
empty prefab-metadata spacing is preserved; non-metadata whitespace checks pass.

The four scenes and reusable prefabs require ordinary Unity review, not running
an authoring generator again. Read the actual [mapping, tunings and precision
choice](../../Connections/connections-infrastructure-ssh-db-v1.md) before judging
maintenance balance. Long runs, release-build timing, other machines, exhaustive
player action sequences, and subjective human play are not claimed.
