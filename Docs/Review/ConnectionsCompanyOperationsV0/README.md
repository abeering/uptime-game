# Company Operations V0 review

**Current human-playtest refinement:** [Reactive CACHE, delayed communications, seeded arrival patterns, group importance and ordinary mixed-traffic evidence](PlaytestRefinement/README.md). The original evidence below retains the initial route-locking, burst and importance settings for historical comparison; the refinement contract supersedes them.

Connections implementation on `feature/connections-company-operations-v0`, explicitly stacked on the still-unmerged Business Importance #139 at `cc08fcdce2840dcd92d7f3a49931427aeb6aee5b`. The new draft targets `feature/connections-business-importance-v0`; it does not merge #139 or update main. [Mechanics, Inspector and recorder contract](../../Connections/connections-company-operations-v0.md).

## Result and scope

Advanced's existing **SimulationHost → Company Operations Director** has an off-by-default **Promotional Email Enabled** checkbox and nested settings. A static constructor creates a frozen relative-time plan. Host-clock dispatch reuses the existing PURPOSE builder, concrete queue, CompanyDefinition Operations speaker, communication machinery and business lifecycle. Owner-qualified rate caps compose and rescale the remaining exponential wait without new draws.

The requested provisional event is retained **without tuning changes**: opening IM; launch IM/cap at60; 3 lookups at62; 2 at75; 2 checkouts at90; release at120; 25% IMPORTANT. Small, ordinary Advanced objectives/demand/workload, hostiles, existing shared display assets, Packet and protected experimental PRs are unchanged. There is one extra authored component on an existing GameObject, with references to existing assets; no new visible UI or scene hierarchy.

## Matched CACHE comparison

One seed (1701), fixed 0.02s steps, 220s bounded horizon, same frozen promotion and importance assignments in both arms. Product READ CACHE is either empty or configured before commitment. The requested event itself is not retuned. To measure relief to other traffic, one **fixture-only Sales Export** is scheduled at50 targeting **DB instead of Advanced's ordinary RPT**. Its WORK/LOAD are sampled through the canonical recipe using fixture RNG seeds2026/2027; destination override is restored immediately. No production destination is changed. This peer is not eligible for Product Lookup CACHE.

The fixture temporarily uses target100000/failure allowance1000, disables ambient/hostile traffic and Integrity, and sets benign anomaly probability0 for a controlled normal-recipe comparison. Natural LOAD noise remains enabled. Normal gameplay retains those systems and all canonical authored tuning. This is a mechanical witness, not difficulty calibration or an event success score.

| At120.012s | CACHE empty | Product Lookup CACHE |
| --- | ---: | ---: |
| Completed product lookups | 0 / 5 | 5 / 5 |
| Peer processing WORK completed | 427.086 | 681.863 |

Thus CACHE both accelerates the target jobs and frees DB allocation for a different request: about **254.778 additional peer WORK (+59.7%)** by the same instant. Existing cached factors remain 0.25× WORK/0.5× LOAD. Original business value is unchanged and credited only on whole-job completion. [Sampled processing/allocation/credit CSV](cache-comparison.csv), [CACHE-off receipts](cache-0-receipts.json), [CACHE-on receipts](cache-1-receipts.json).

## Actual Play Mode evidence

Unity6000.3.11f1 in an isolated project copy, using the **actual enabled host FixedUpdate** at 8× scaled time; captures pause timeScale only to render1280×720 stills. The capture never calls StepSimulation. Both arms reach170 simulation seconds with the controlled fixture above. **24 Play Mode checks pass**: production reset initialization retains the schedule and records/delivers the opening once, actual supported Duel pause freezes host/event actions, both IMs deliver through the existing authored communication surface, seven requests generate/admit, and cap ownership releases. Canonical Duel defaults continue simulation; the pause check temporarily selects its existing pause option, then restores it. [Checks](graphical-checks.txt), [off receipts](play-cache-0.json), [on receipts](play-cache-1.json).

| Moment | CACHE empty | CACHE configured |
| --- | --- | --- |
| Opening IM | [0s](Captures/cache-0-t0.png) | [0s](Captures/cache-1-t0.png) |
| Launch IM | [60s](Captures/cache-0-t60.png) | [60s](Captures/cache-1-t60.png) |
| Five lookups + DB peer | [80s: DB overload](Captures/cache-0-t80.png) | [80s: READs at CACHE, peer at DB](Captures/cache-1-t80.png) |
| Cap released / work outcomes | [120s](Captures/cache-0-t120.png) | [120s](Captures/cache-1-t120.png) |
| Later outcome | [170s](Captures/cache-0-t170.png) | [170s](Captures/cache-1-t170.png) |

Stills are at the first rendered frame at/after the indicated target; exact observed times are in the checks. Retained JSON is a compact projection of actual recorder metadata/company/credit/failure events, preserving raw values rather than invented expected outcomes. Full runtime recorder events remain unchanged. The inherited nonfatal Unity QuickSearch startup indexing exception was observed. No human difficulty/fairness verdict or new keyboard/IME acceptance is claimed.

## Deterministic and regression validation

[Focused checks](checks.txt) cover disabled-versus-absent parity (exact demand, recipes, IDs and importance), disabled coarse-step parity, cap overlap/owner isolation/reset/remaining-wait math, no extra arrival RNG draws, independent event versus ordinary recipe/importance RNG, identical hostile clocks with event on/off at equivalent boundaries, authored timings and named recipe arcs, workload/value preservation, truthful message/generation/admission failure evidence, stable same-time order, duplicate-plan rejection, replay, no actions after shift termination, whole-job accounting and the paired CACHE comparison.

**57 focused assertions pass**, plus **314 Business Importance assertions**. The existing integrated matrix has **12 passing groups and three inherited failures**: Resource inspect-header geometry/identity, Advanced Overclock compact row, and stale Generated Identity hostile tuning. The combined process exits1 for these failures, matching the documented #139/#137 baseline; they were not suppressed or marked green.

The validation uses the available Unity Editor and real model/recorder, not a sandbox numerical simulation. Temporary validation settings are never saved into canonical scenes. Existing regression results and inherited failures are recorded in [validation summary](validation-summary.txt) and [group results](regression-checks.txt).

## Human review

1. Open **Assets/Scenes/ConnectionsAdvanced.unity**, select **SimulationHost**, and enable **Company Operations Director → Promotional Email Enabled**. Keep ordinary tuning. Enter Play; if changing the checkbox while playing, type `restart` to build a fresh plan. The checkbox is off in the committed scene.
2. Read the opening IM, then play normally. At uptime01:00 Operations says “Email's out. Site better work.” Ambient business arrivals become capped at a mean60s, while hostile cadence continues independently. Expect 3 Product Detail Lookups near01:02, 2 near01:15, and 2 Customer Checkouts near01:30. Natural ambient arrivals remain stochastic, not one-per-minute ticks. Some event IDs carry the existing IMPORTANT `!` marker.
3. Compare a fresh empty-CACHE run against `ssh cache` → Product Detail Lookups → Enter → Escape **before** those READs commit. Use existing `inspect -v <id>`, `load DB`, `load CACHE` and `work DB` as useful. Existing operations stay committed; changing policy does not reroute a READ already in progress. At02:00 only this event's cap releases; there is no forced refill or event completion result. Ordinary shift endings can stop the run earlier.
4. For a repeatable isolated comparison, enter Advanced Play Mode and choose **Tools → Connections → Load Promotion Review Fixture**. It resets to seed1701, disables ambient/hostile generation and Integrity, raises only temporary objectives/allowance and adds the DB peer above. Run once empty, then reload this fixture and configure Product Lookup CACHE before01:02. This menu leaves anomaly sampling at the authored setting; the automated matched capture additionally selected normal recipes with anomaly probability0. Stop/reload to discard temporary fixture tuning; do not save it into the scene.
5. Tune start, cap mean/duration, importance chance, and per-burst relative delay/PURPOSE/quantity under the same component, then restart. Tuning is provisional and intended for human play; no production balance matrix is included. Existing **Connection Traffic Director → Legitimate Mean Arrival Seconds** remains the uncapped base mean. Increasing either mean reduces arrival frequency.

Known limits: finite shared IDs/queue remain shared resources; adding requests changes later identities/noise seeds and competition despite separate RNG streams. Slow/unavailable IM delivery is recorded honestly without retry. Inspector settings are captured at reset rather than applied live to an existing plan. No progression, event scoring, context-sensitive constructor, company catalog or villain integration is implemented.
