# Connections — Ambient Hostile Activity V2

**Threat Tuning V1 follow-up:** [Current provisional tuning](connections-threat-tuning-v1.md) uses 1.5× legitimate workload, 45s/25s hostile means and the agreed activity/readability mix. The original phase values and evidence below remain provenance; unchanged mechanics still apply.

**Current reconciliation — December 1, 2026:** The V2 phase description below is historical. The current director retains one independent seeded exponential hostile clock and one weighted activity choice per opportunity; legitimate traffic now uses [independent business demand](connections-independent-business-demand-v0.md), not occupancy/coverage feedback. [Small](connections-small-readable-baseline-v0.md) is five nodes with a 54s hostile mean; Advanced is nine nodes with a 30s mean. Current selectors also include Payload Launcher and the direct/carrier Duel routes from [Surprise V0](connections-surprise-v0.md), according to scene weights. Existing events, spawners and compound consequences can already create several objects or follow-ups from one selection. That fan-out and incidental overlap are distinct from deliberately adding a new ambient cluster sampler. No clock, recipe, weight or tuning change is selected here.

**Later integration:** [Ambient Payload Threats V0](connections-ambient-payload-threats-v0.md) adds a fifth Advanced activity, Payload Launcher, while retaining this opportunity clock and the four earlier outcomes.

**Scope:** Connections ambient generation on the Advanced Scenario branch. This phase integrates the existing Payload and Worm entities; it does not change their movement, effects, interception, isolation, LOAD, WORK, or Health rules. Packet is unchanged.

## One hostile opportunity clock

At the original V2 baseline, `ConnectionTrafficDirector` retained its single exponential hostile opportunity schedule and independent benign coverage process. At each hostile opportunity, `HostileActivityDirector` makes one weighted choice among ordinary LOADER/INFECTOR generation, Reconnaissance, Payload, and Worm. A zero weight disables that ambient choice without disabling the developer command. The Advanced scene begins at a 30-second mean and 4:2:2:1 weights; its 50% Variable Payload and 70% SCAN JAMMED Worm chances are playtest hypotheses. The four-node scene keeps its prior mean and ordinary-only activity weights.

An opportunity result retains the selected type, selection roll, success or failure reason, and the produced connection, reconnaissance event, Payload, or Worm ID. Connection ID exhaustion can still prevent ordinary and Reconnaissance plans; it does not stop later Payload and Worm opportunities. An available Payload origin is drawn from the scene's weighted ingress configuration, then a reachable *internal* target is chosen. Internal means a node outside the configured ingress list. Payload routes and hop timings remain the Payload Director's seeded mechanics. Worms choose a currently non-isolated configured ingress and use their unchanged propagation settings. Isolation does not become a Payload countermeasure. Ambient selectors may fail cleanly if no reachable internal Payload target or available Worm ingress exists.

The activity selector, ordinary hostile recipes, benign purpose sampling, Payload route/timing, Worm propagation, and hostile arrival clock retain deterministic seeded state. The original V2 witness processed large steps in one-second pieces to match repeated one-second stepping. Current canonical runs use the authoritative fixed-step lifecycle with shift/Integrity/event boundaries; the old witness granularity is not a current timing contract.

**Next design direction (December 9–10, 2026):** The two [Run V0 human playtests](../Review/ConnectionsEmploymentRunV0/README.md#human-playtests-december-910-2026) motivate [Attack Events — first design pass](connections-attack-events-design.md): reusable intentional coordination of existing hostile activities, distinct from merely increasing their frequency or stochastic clustering. This is exploratory direction, not an implemented scheduler or finalized event contract.

## Future experiment: clustered hostile opportunities

**Design note from [PR #133](https://github.com/abeering/uptime-game/pull/133), November 25, reconciled December 1, 2026; not implemented.** The current exponential hostile clock is already irregular: it can put two opportunities close together or leave a long lull. However, a due opportunity selects **one** activity. The concern is that the overall play rhythm can still feel like isolated, carefully metered threats rather than occasional sudden concurrency. This is a play-feel hypothesis, not a claim that the clock has a fixed interval.

Explore an additional source of **stochastic clustering**: occasionally generate several hostile activities together or slightly staggered, possibly mixing ordinary hostile connections, Reconnaissance, Payloads, Worms and other eligible activity types, while still allowing genuine lulls. Separate *how many hostile activities occur on average* from *how tightly they bunch*, rather than incidentally increasing difficulty by only adding traffic. Preserve deterministic seeds and record whether activities were part of a cluster, their selected types, and their times for comparisons.

This would be ambient texture, not an intelligent attacker campaign. Intentionally coordinated assaults, authored set pieces, and responsive escalation remain potential Level Director responsibilities. The random director need not understand attacker strategy merely to produce intermittent clumps.

**Open questions:** cluster frequency and size distribution, same-time versus short-window offsets, limits on overlapping activity types or total concurrency, how to expose tuning across scenarios, and whether the change actually improves attention pressure in playtests. The selection mechanism, rates, and implementation scope are **not decided**.

Evaluate against the readable Small baseline before adding concurrency; Advanced is a stress scenario, not a requirement to fill every lull. This is separate from the proposed [SIGNALING completion tell](THREATS.md#keyword-idea-signaling-one-shot-completion-tell), Company Operations legitimate batches, and future coordinated hacker incidents. Preserve distinct business/adversary intent rather than adding runtime pressure compensation.

## Recorder

`hostile_activity_selected` stores all four configured weights, its selection roll and scheduled time, the produced identity, selected origin/target, Payload profile or Worm effect, and a failure reason when selection cannot produce an entity. `hostile_opportunity` carries the same resulting identity and outcome alongside its next interval. The run metadata records the weights and profile/effect probabilities. Existing entity and event receipts continue to record hidden routes, target effects, branch lineage, Reconnaissance follow-up, and service consequences. None of this hidden selection data appears in ordinary `inspect` output.

The later [Generated Identity Behaviors V0](connections-generated-identity-v0.md) adds a separate categorical identity choice only after the ordinary hostile connection recipe succeeds. It does not change this activity selector, its four weights, or its opportunity clock.

## Historical V2 manual review

These retained checks/captures describe the earlier four/eight-node phase, not validation of the unimplemented cluster idea. Current human review starts from [Small baseline](connections-small-readable-baseline-v0.md), with Advanced available for mixed-activity stress testing.

Reopen `Assets/Scenes/ConnectionsAdvanced.unity` from disk, enter Play Mode without issuing developer spawn commands, and leave ambient generation on. Observe both quiet and busy stretches at 16:9. Watch for a Payload while inspecting ordinary traffic, a Worm outbreak while another suspicious connection is active, and Reconnaissance or infection pressure alongside either entity. Try deliberate prioritization: ignore one pressure briefly while investigating or intercepting another. Check `inspect`, command entry focus, status placement, lane readability, and Health receipts during a mixed interval. `payload`, `worm`, `portscan`, `spawn`, and other developer commands should remain available when ambient hostile generation is disabled. Repeat in the four-node scene to confirm its ordinary hostile baseline remains familiar.

Scripted Play Mode captures and four seeded 600-second experiments are documented in the [review](../Review/ConnectionsAmbientHostileActivityV2/README.md). They show reproducible system behavior and are not a human playtest verdict about fairness or pacing.
