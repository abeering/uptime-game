# Coordinated Attack Events V0 — correction review

This is a Connections implementation review. Packet and canonical scene tuning were not changed. Unity 6000.3.11f1 ran the checks below in batch Edit Mode; interactive Play Mode remains outstanding.

## Corrected formation and regression checks

`Tools/Connections/Run Attack Event Witness` passed after the route correction. Across seeds 1701, 1702, 3141 and 9001 on **both** canonical topologies, diverging Payloads used physical routes with at least one shared link, two distinct onward links, equal timing on every shared link and separate 5–6-second final-hop samples. The witness explicitly rejects every prefix-only route pair found in each topology. Its existing converging and staggered targeted/node-wide interception, BACKDOOR, reconnaissance, occupied-slot fallback, zero-weight selection, recorder linkage, seeded replay and reset checks also passed.

All four repaired witnesses ran through their mechanics and passed:

| Witness | Prerequisite correction and retained mechanics check |
| --- | --- |
| Payload | Updated canonical node counts to Small 5 / Advanced 9; accepted the recorder's empty-string representation of an absent broad-interception ID. Hop timing, interception, delivery, UI binding and JSON checks passed. |
| Worm | Updated canonical node counts to 5 / 9. Propagation, effects, containment, replay, cost, presentation and reset checks passed. |
| Condition | Updated node counts, hostile means to 45 / 25 seconds and Small recon weight to 2; isolated the ordinary/recon selection case by zeroing the current extra selector categories. A 1 ms simulation-clock tolerance preserves refresh/expiry timing assertions. Condition lifecycle, scan interruption/delivery, clean coexistence and seeded follow-up checks passed. |
| Ambient Hostile Activity | Updated Small's default hostile mean expectation to 45 seconds. Selection, routes, replay, zero weights, exhaustion, coarse stepping and four 600-second runs passed. Its separate historical Pressure fixture remains at its old tuning. |

The original attack-event branch also passed BACKDOOR, Traffic, Recorder, PROBE, Integrity, Run Director, INFECTOR, Overt Threat, Generated Hostile LOGS and Consequence witnesses. Those are prior evidence; the corrected runs above are specific to this pass. The **Duel and Recorder witnesses passed again** in this correction. Unity compilation succeeded. The first restricted Editor launch could not connect to Package Manager; elevated batch launches completed.

## Corrected seeded comparison

[`comparison.csv`](comparison.csv) is the output of `Tools/Connections/Run Attack Event Comparison`. Each row observed **180 simulation seconds** without player intervention. Four fixed seeds (1701, 1702, 3141, 9001) ran on Small and Advanced. Ordinary and coordinated rows read the scene's serialized hostile mean: **45 seconds** on Small and **25 seconds** on Advanced. The provisional feature-disabled volume controls use **42** and **23** seconds. Shift and Integrity endings were disabled only inside the Edit Mode experiment so each row could reach the observation window. The comparison subscribes the Duel director to completion effects because Edit Mode scene loading does not invoke that Play Mode subscription. All 24 rows completed; no Spawner cascade caused an exclusion. The older 54/48-second, 360-second CSV is superseded.

Counting convention:

- `emitted_entities` sums hostile `connection_spawned`, `payload_created` and `worm_outbreak_started` receipts. Descendant connection and Payload columns are **subsets** matched to spawned IDs; they are never added again. Worm branches are not new outbreaks.
- Successful Duel admissions are `duel_scheduled` receipts, split into direct ambient and connection-delivered sources. A carrier is one hostile connection; its later Duel is one separate encounter. Duel counts stay separate from `emitted_entities`, so there is no combined volume total that counts a carrier twice. Rejected Duel attempts are excluded.
- Event selections are ambient `hostile_activity_selected` receipts for `coordinated_event`; starts are `attack_event_selected`; fallbacks are selections whose reason contains `fallback_`. Event participants use the maximum dispatched count per event ID across lifecycle receipts, so repeated selected/scheduled/retired receipts do not multiply participants. A queued carrier or scan counts as dispatched event participation even if it has not spawned by the cutoff; actual spawned entities are counted separately.
- Opportunities and quiet gaps use scheduled hostile opportunity timestamps. Equal opportunity counts do **not** imply equal hostile volume. Peak concurrency counts live hostile connections, Payloads and Worm branches; it is not the emitted-entity total.

| Scene, four seeds | Ordinary entities | Coordinated entities | Control entities | Coordinated selections / starts / fallbacks / participants | Successful direct / connection Duels (ordinary → coordinated → control) |
| --- | ---: | ---: | ---: | --- | --- |
| Small | 14 | 15 | 17 | 1 / 1 / 0 / 2 | 0/0 → 0/1 → 0/0 |
| Advanced | 32 | 37 | 32 | 4 / 4 / 0 / 7 | 2/1 → 1/1 → 2/1 |

The control is a provisional nearby rate, not a matched-volume guarantee. For example, Small seed 1701 emitted 2 ordinary, 2 coordinated and 3 control entities; Advanced seed 9001 emitted 13, 15 and 13 respectively. Small seed 1702 included one spawned descendant connection in each configuration; descendant counts were not added to entity totals. The sample shows real volume and outcome differences, including successful Duel admissions, but four unattended seeds do not establish difficulty, fairness or enjoyment.

## Manual Play Mode review

Open `Assets/Scenes/Connections.unity`, select `SimulationHost` and enable **Coordinated Events Enabled** on `HostileActivityDirector`. For a dedicated natural playtest copy, temporarily set **Coordinated Event Weight = 4**; leave recipe weights **3/2/2** and formation weights **1/1/1**. Keep the production scene default disabled with weight 1 when saving. Repeat in `Assets/Scenes/ConnectionsAdvanced.unity` and try several seeds.

At 16:9, watch for natural selections, quiet gaps, genuinely shared-and-split diverging paths, ordinary red final approaches, two Payload IDs, status crowding and path/label readability. Use `inspect`, `logs` and command entry during those moments; hidden event membership should not appear in ordinary UI. Check input focus and scroll history.

For forced review, use `attack formation converging DB`, `attack formation diverging`, `attack formation staggered DB`, `attack backdoor DB` and `attack recon DB`. Try `intercept @ DB` near a shared final arrival, then `intercept xN @ DB` on a fresh formation. Try `isolate <worm origin or next node>` before the intended BACKDOOR target is reached. Verify that a BACKDOOR follow-up targets DB only after a real condition application, and inspect its live WORK rate and ordinary kill response. Observe no-follow-up and overt/credible recon outcomes across seeds or temporary Inspector tuning. Check preparation, Small-to-Advanced transition, restart, terminal focus, retained run recordings and lack of stale pending events. Save and inspect the schema-4 recording. Batch Edit Mode checks do not substitute for this interactive review.
