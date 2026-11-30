# Company Operations — human-playtest refinement

Continues draft #141 on `feature/connections-company-operations-v0`, stacked on unmerged #139 at `cc08fcd`. This deliberately supersedes #137's exclusively anticipatory CACHE contract and #141's initial fixed burst/event-wide importance tuning. [Current routing contract](../../../Connections/connections-operation-routing-cache-v0.md) · [Event settings and recording](../../../Connections/connections-company-operations-v0.md). Earlier evidence outside this folder remains historical.

## Reactive CACHE as an intervention

Selecting a PURPOSE now reevaluates already-processing READs: matching operations go to available/compatible CACHE; previously cached nonmatches return to their original intended destination. A changed actual destination resets **only current-operation processing WORK** to zero and releases its old allocation immediately. Requirements derive from the original operation plus current modifiers, scaled once by the current decision's CACHE factors. Same-destination decisions retain progress/factors. Proactive configuration avoids that loss and additional new-suffix traversal.

CONNECTING/REROUTING edits coalesce to the latest selection at **completion of the current traversal**, before processing. They never start overlapping transitions. Initial destination establishment still starts the original service budget, and a pending redirect reroutes before the first operation starts. An already-started operation instead resumes with its original start time, behavior runtime, modifiers/history and emitted LOGS; its timers keep advancing during reroute while WORK/allocation remain zero. Operation start/completion events each remain once per logical operation. Completed operations, original business value/deadline, identity, importance and effects persist. New geometry uses the accepted REROUTING renderer and shared view/socket; API remains allocation-only. Outages still interrupt; no automatic failover/retry is added.

Recorder additions are raw `cache_reconfiguration_deferred` and `cache_operation_reconfigured` events. The latter retains previous/new decision, destination-change flag, exact completed/discarded processing WORK, before/after effective requirements and composed requested LOAD. Existing policy, route and rerouting timestamps give causality; original operation requirements/modifier/evidence history remain available. A config change snapshots the resulting allocations once, without increasing regular sample frequency. No runtime counterfactual or effectiveness score is implemented.

## Event and importance authoring

Advanced retains the opt-in checkbox, ordinary mean20s, workload2.5×, capacities, hostile weights/cadence, objectives1500 WORK/ten failure units and failure costs. Small's scene/settings are untouched; shared reactive CACHE applies there too.

| Authored change | Current value |
| --- | --- |
| Opening Delay Seconds | 5 host simulation seconds; traffic/clock are not delayed |
| Promotion announcement / cap | 60s, ambient mean60s |
| Immediate group | +2s:2 Product Detail Lookups,50% IMPORTANT |
| Irregular lookup group | +18–55s:3 individual Product Detail Lookups,50% IMPORTANT |
| Irregular checkout group | +30–60s:2 individual Customer Checkouts,75% IMPORTANT |
| Cap release | +60s (host120) |
| Ordinary ambient importance | Advanced5%; Small unchanged15% |

Group Pattern choices are **Burst**, **Irregular**, **Sustained**. Burst uses Quantity/After. Irregular uses exact Quantity, After/Until and bounded stratified jitter. Sustained uses After/Until and an exponential Mean Interval, not Quantity. Each group has its own Important Chance. One separate seeded constructor RNG freezes the entire schedule before play (`seed XOR 0x43E7031`), independent of ambient/hostile clocks, event recipe/importance RNG and player performance. The recorder retains the seed/settings and actual frozen instructions. Full reset replays; live Inspector edits require restart.

Seed1701 produces lookup times **62,62,80.570,99.541,109.771** and checkout times **98.318,116.914**. Five of the seven requests are IMPORTANT in this particular sample; the probabilities are not quotas. These are the requested seven total requests, not a balance retuning or extra event circumstance. Existing owned-cap remaining-wait math and no-event behavior remain under equivalent tuning; Advanced's authored ambient importance intentionally changed.

## Mechanical validation

The focused reactive suite and event suite remain separately callable from **Tools → Connections → Run Reactive CACHE Witness** and **Run Company Operations Witness**. [Reactive checks](reactive-cache-checks.txt), [event/arrival/cap checks](event-checks.txt), [integrated groups](regression-checks.txt), [exact run summary](validation-summary.txt).

Checks cover current nonzero WORK reset, immediate DB-peer relief, cache/ordinary return and repeated switches, same-destination retention, initial traversal and rerouting coalescing, original deadline, completed-operation history, exact-once whole-job credit and hostile effects, live modifiers/timers and nonduplicated LOGS, unavailable CACHE and incompatible launch effects, timeout and BLACKOUT. Event checks cover five-second communication delay, deterministic irregular and sustained construction, frozen plans, per-group importance, named recipes/scaling/value, cap ownership/wait/reset, disabled-versus-absent parity, independent generation clocks and honest failures.

The revised one-seed controlled comparison retains the high-target DB-peer fixture solely as a mechanical check: by120.012s proactive Product Lookup CACHE completes **3 lookups versus0**, and the peer has **681.863 versus472.260 processing WORK (+44.4%)**. More requests remain in progress because demand is now spread later. See [sampled comparison](cache-comparison.csv). This is separate from the ordinary gameplay evidence below; no additional calibration matrix or production objective changes were performed.

## Actual keyboard and ordinary gameplay evidence

Unity6000.3.11f1, isolated project copy. **72 focused reactive assertions,61 event assertions and74 recorder disk checks pass** on final source. Existing REROUTING108 and Business Importance314 pass. The integrated matrix retains12 passing groups and the same three inherited failures: Resource inspect-header geometry/identity, Advanced Overclock compact row and Generated Identity stale tuning. The broad run intentionally exits1 for those failures; the final focused/graphical run exits0. The inherited nonfatal QuickSearch indexing exception remains.

**39 actual Play Mode checks pass**, using the enabled host FixedUpdate at8× scaled time and actual keyboard selection through the authored `ssh cache` menu. Capture-only pauses freeze stills and key sequences; a temporary dynamic input pump consumes key edges during frozen frames, and existing150ms Escape protection is respected. Target frame rate60/vsync0 bounds graphical capture pacing; all temporary input/timing settings restore on exit. No direct StepSimulation call, hand-authored progress/performance or changed production input/UI is used by this capture. [Exact checks](play-checks.txt).

The controlled Small/Advanced captures use temporary target100000/allowance1000, ambient/hostiles/Integrity disabled, and two ordinary DB READs. Changing CACHE after nonzero WORK resets r0, relieves p0 from5 to8 allocated LOAD, keeps the same renderer/socket, resumes reduced50 WORK/4 LOAD, and clearing returns to200 WORK/8 LOAD with another current-progress reset. These settings are never saved to scenes.

Then Advanced is reloaded from disk, restoring **ordinary target1500, allowance10, Integrity, ambient and hostile generation**, normal recipes/noise,20s base mean and2.5× workload. Only seed1701 and the event opt-in are selected. This run reaches **125.111s**, with **7 event requests generated/admitted,3 ordinary ambient requests and3 hostile opportunities**. Both IMs deliver (opening5.020s, launch60.001s); cap release120s restores mean20. Keyboard CACHE intervention at about64.96s redirects four current READs, including a developing event request with about3.1 WORK already performed, preserving deadlines. Later event READs continue benefiting from the chosen policy. At the final boundary the ordinary shift is still active: **367.059 credited business WORK,7 completed jobs,0 failure units**. This is a bounded ordinary mixed-traffic example, not a shift-completion or balance verdict; no hostile suppression or production goal adjustment was used.

| Mechanical moment | Small | Advanced |
| --- | --- | --- |
| Nonzero ordinary WORK / contention | [Before](Captures/Connections-before.png) | [Before](Captures/ConnectionsAdvanced-before.png) |
| Same view/socket, REROUTING, zero WORK | [Transition](Captures/Connections-rerouting.png) | [Transition](Captures/ConnectionsAdvanced-rerouting.png) |
| Reduced requirements / peer relief | [Cached](Captures/Connections-cached.png) | [Cached](Captures/ConnectionsAdvanced-cached.png) |
| Clear → ordinary route and progress reset | [Return](Captures/Connections-return.png) | [Return](Captures/ConnectionsAdvanced-return.png) |

Ordinary Advanced: [opening05s](Captures/Advanced-ordinary-opening.png), [launch60s](Captures/Advanced-ordinary-launch.png), [already-processing event request](Captures/Advanced-ordinary-before.png), [reactive reset](Captures/Advanced-ordinary-reactive.png), [resumed at CACHE](Captures/Advanced-ordinary-resumed.png), [later125s](Captures/Advanced-ordinary-later.png). Early message stills can catch the existing fade-in; later intervention stills show settled messages. Dispatch never occurs before the configured due time, avoiding a floating-point boundary rendering the opening timestamp as00:04.

Compact raw recorder projections retain actual metadata, selected lifecycle/route/policy/company/business events and sampled snapshots: [Small mechanical](Connections-mechanical.json), [Advanced mechanical](ConnectionsAdvanced-mechanical.json), [ordinary Advanced gameplay](Advanced-ordinary-gameplay.json). Empty/default event fields are omitted; nested decisions retain original numeric values, and snapshots are selected from actual recorder output. The source recorder retains its complete event stream and unchanged1s sample cadence. No numerical sandbox is presented as Unity evidence.

## Human Play Mode review

1. Open **ConnectionsAdvanced**, select **SimulationHost → Company Operations Director**, enable **Promotional Email Enabled**, then Play (or `restart` after changing the checkbox). Keep ambient/hostile generation, Integrity and ordinary shift goals enabled. The opening arrives around00:05, launch around01:00. The later requests should visibly develop across the following minute rather than arrive as one dump.
2. Let the first Product Detail Lookup process some nonzero WORK at DB. `inspect -v <id>` shows its progress/deadline. `ssh cache` → select Product Detail Lookups with arrows → Enter → Escape. Existing matching READs should enter REROUTING, reset current progress and resume with reduced requirements at CACHE; the DB should release their allocation. Their IDs/importance/service budget/evidence persist.
3. While a cached READ is unfinished, clear CACHE or choose another PURPOSE. It should reset current progress and return to ordinary processing. Repeated edits during traversal settle only after that traversal, using the latest selection. A late change can cost more than it saves; no deadline extension or cooldown compensates it. API remains an independent allocation preference.
4. Repeat Small to inspect the same shared CACHE mechanism; Small's ambient importance remains15%. At1280×720 and1920×1080, review node boundaries, crowded shared prefixes, inspect output and prompt focus. Automated new stills use720p; no new full1080p layout acceptance is claimed.
5. Tune **Promotional Email → Opening Delay Seconds** and **Bursts → Pattern / After / Until / Quantity / Mean Interval / Important Chance**, then restart to freeze a fresh plan. **Connection Traffic Director → Business importance → Important Connection Chance** sets ordinary ambient importance (Advanced0.05); failure costs/allowance are unchanged. Event membership itself has no badge, scoring rule or completion gate.

Remaining human question: whether the developing pattern, importance consequences and reactive efficiency tradeoff make satisfying configuration decisions under ordinary threats. Deterministic accounting and screenshots establish mechanics, not that gameplay verdict. Full company circumstances, progression, scoring changes and villain integration remain deferred.
