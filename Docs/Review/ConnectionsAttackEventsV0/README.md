# Coordinated Attack Events V0 — validation and review

This is a Connections implementation review. Packet was not changed. The Unity Editor version was 6000.3.11f1. All checks below were batch Edit Mode runs against the working branch; no interactive Play Mode review was performed.

## Automated checks actually run

`Tools/Connections/Run Attack Event Witness` passed. It checks converging and staggered node-wide interception, targeted interception, legal diverging routes on Small and Advanced, intended-target BACKDOOR application and carrier dispatch, containment, expiry and ID-admission abandonment, ordinary BACKDOOR acceleration and carrier killing, no/overt/credible reconnaissance follow-ups, killed-scan branches, ambient event selection, occupied-slot fallback, disabled selection, seeded replay, reset and recorder linkage. The saved run recorder export is read by the witness.

Existing batch witnesses passed: BACKDOOR, Traffic, Recorder, PROBE, Integrity, Run Director V0, INFECTOR, Overt Threat, Generated Hostile LOGS and Consequence. The installed Editor compiled runtime and Editor assemblies. The following older witnesses were run and stopped at their initial scene expectations before exercising their mechanics:

| Witness | Initial failing assertion |
| --- | --- |
| Payload | `Connections.unity Payload services` expects the historical four-node Small scene. |
| Worm | `Connections.unity authored Worm bindings` expects four nodes. |
| Condition | `Connections.unity authored configuration` expects the historical scene settings. |
| Ambient Hostile Activity | `canonical Small enables every family at its lower-pressure interval` expects an older 54-second Small default. |

These failures do not validate or refute the new runtime behavior. The focused Attack Event Witness exercises the current five-node Small and authored Advanced scenes. The Integrity and Overt Threat witnesses regenerated older tracked evidence files; those unrelated test side effects were inspected and restored. An initial sandboxed Editor launch could not connect to Unity Package Manager; the subsequent Editor launches compiled and ran batch witnesses.

## Seeded comparison

[`comparison.csv`](comparison.csv) is the output of `Tools/Connections/Run Attack Event Comparison` on Small for 360 simulation seconds per row, seeds 1701 and 9001. The Editor used the scene's actual traffic/profile settings, disabled shift and Integrity endings to keep the observation window equal, and applied no player interventions. Ordinary and coordinated rows use the unchanged 54-second hostile mean; the experimental volume control disables coordination and uses 48 seconds. The comparison counts actual spawned hostile connections, created Payloads, started Worm outbreaks, their combined total, child connection plans/Payload Spawner launches, gaps of at least 30 seconds between opportunities, peak concurrent hostile connections/Payloads/Worm branches, infection applications, condition applications and final Network Health.

| Seed | Ordinary emitted | Coordinated emitted | 48s control emitted | Event selections | Coordinated consequences |
| --- | ---: | ---: | ---: | ---: | --- |
| 1701 | 7 | 9 | 7 | 1 | 4 infections, 2 conditions; Health 100 |
| 9001 | 13 | 14 | 13 | 1 | 4 infections, 0 conditions; Health 0 |

The control happened to retain the same entity count as ordinary in both seeds, so it is a nominal comparable-volume configuration rather than an exact match for seed 1701. Seed 9001 is closer (13 versus 14 emitted). Both seeds had zero counted Spawner descendants and the same number of hostile opportunities in ordinary and coordinated rows. These two unattended seeds are accounting examples, not balance or enjoyment evidence. A more aggressive 45-second control was attempted and stopped after the Editor reached roughly 2 GB of memory and did not complete promptly; no results from that aborted run are included.

## Manual Play Mode review

Open `Assets/Scenes/Connections.unity`, select `SimulationHost` and enable **Coordinated Events Enabled** on `HostileActivityDirector`. Keep the scene's provisional weights and fixed seed for a first natural run. Repeat in `Assets/Scenes/ConnectionsAdvanced.unity`, then try several seeds. At 16:9, watch for natural event selection and quiet gaps, red final approaches, two Payload IDs on shared and split links, status crowding and path/label readability. Use `inspect`, `logs` and command entry during those moments; hidden event membership should not appear in ordinary UI.

For deterministic forced review, use `attack formation converging DB`, `attack formation diverging`, `attack formation staggered DB`, `attack backdoor DB` and `attack recon DB`. Try `intercept @ DB` near the first final arrival, then `intercept xN @ DB` on a fresh formation. Try `isolate <worm origin or next node>` before the intended BACKDOOR target is reached. Verify that a BACKDOOR follow-up targets DB only after a real condition application, and inspect its live WORK rate and ordinary kill response. Observe a no-follow-up recon and both overt/credible carriers across repeated fixed seeds or Editor tuning. Check preparation, Small-to-Advanced transition, restart, terminal focus, retained run recordings and lack of stale pending events. Save and inspect the schema-4 recording; batch Edit Mode witnesses do not substitute for this interactive review.
