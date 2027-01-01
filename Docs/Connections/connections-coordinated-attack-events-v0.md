# Connections — Coordinated Attack Events V0

**DB attack events V1 continuation (implementation branch):** [Corruption Exploitation and Maintenance Sabotage](connections-corruptor-db-attack-events-v1-implementation.md) extend the same optional outcome and single active slot with actual DB-effect prerequisites. Existing recipe weights and the default-disabled selector are retained; the new recipe tunings and force commands are documented there.

**Scope:** Connections implementation. Packet is unchanged. The [PR #156 design exploration](https://github.com/abeering/uptime-game/pull/156) motivates this slice; PR #157's MASKED identity and destination mismatch remain independent.

## Runtime contract

`HostileActivityDirector` adds one optional weighted `coordinated_event` outcome to the existing hostile opportunity clock. A separately seeded admission roll decides whether that opportunity uses a recipe; when it does not, the earlier category draw remains unchanged. Its three recipe weights select Payload Formation, BACKDOOR Exploitation or Reconnaissance Refinement. A single active sequence slot covers follow-up dispatch, while emitted participants remain independent. If that slot is occupied or the chosen recipe is unavailable, the director attempts one ordinary hostile plan as a bounded fallback. It does not reroll events or start a second clock. Disabling coordinated selection removes its weight and preserves the earlier seeded category selection and ordinary reconnaissance behavior.

The recipes retain sampled node and participant IDs internally. Existing Payload, Worm, connection, condition, interception and infection directors remain authoritative. Event state resets with the simulation; a run ending retires an open event with `run_ended`.

### Payload Formation

The event chooses an authored ingress and real reachable internal targets. Converging shares one origin, route and travel-time vector across two simultaneous Payloads. Diverging requires two actual shortest routes with at least one shared physical link followed by **two distinct onward links**; neither route may end at the split or be a complete prefix of the other. Every shared-link traversal has identical sampled timing so the Payloads travel together until separation. Each separate final approach uses its own ordinary final-hop sample; an intermediate-hop duration is never copied into a final hop. The pattern where one Payload stops and the other continues remains a possible future dictionary variant. Staggered shares a route and travel-time vector, dispatches the second Payload after a sampled offset, and caps that offset to at most one second less than the interception window. Each Payload is an ordinary `xN` entity. Individual interception catches only its named target; one correctly timed node-wide window can catch both same-target strikes. Duplicate Phantom LOAD delivery remains rejected.

### BACKDOOR Exploitation

An ingress and reachable internal target are chosen before spawning an ordinary BACKDOOR Worm. Only real condition application from that outbreak at the intended target schedules a follow-up. At dispatch, the condition and target must still exist and the traffic generator must produce a legal carrier route. A contained or unsuccessful outbreak, expired prerequisite or unavailable carrier abandons the follow-up. The carrier uses a matching PURPOSE where available, the existing overt High LOAD INFECTOR signature, ordinary infection selection and normal BACKDOOR WORK acceleration. There is no target relocation, guaranteed propagation, LOAD reservation or infection override.

### Reconnaissance Refinement

The existing Port Scan and reconnaissance event own scan resolution. Coordinated reconnaissance retains the baseline 40% follow-up chance. A selected follow-up independently chooses overt High LOAD or credible standard PURPOSE cover. The credible case uses existing subtle INFECTOR generation and truthful inspection/LOGS. A completed scan schedules the follow-up after the existing eight-second delay. A killed scan proceeds or abandons by a separately seeded configurable choice; canceled and other unavailable resolutions abandon. Ordinary reconnaissance retains its prior proceed-after-resolution behavior when coordination is disabled.

## Provisional tuning and development controls

Both canonical scenes serialize these experimental `HostileActivityDirector` settings: enable **false**, selector weight **1**, recipe weights Formation/BACKDOOR/Recon **3/2/2**, formation weights **1/1/1**, credible follow-up chance **0.5**, proceed-after-kill chance **0.5**, stagger delay **2–4** simulation seconds and BACKDOOR follow-up delay **1–3** seconds. Enable coordinated events in the Inspector for natural ambient playtests. For a dedicated human playtest copy, use a provisional selector weight of **4** while keeping the recipe and formation weights unchanged; restore the scene to its default-disabled, weight-1 state after review. This is a review configuration, not a balance change. Ordinary opportunity timing, company demand, run growth, CREDIT and Integrity settings are unchanged. Count actual entities and successful Duel admissions before judging difficulty.

Editor/development commands bypass ambient selection but obey topology and slot checks:

```text
attack formation converging [target]
attack formation diverging [firstTarget]
attack formation staggered [target]
attack backdoor [target]
attack recon [target]
```

On Small, `attack formation converging DB`, `attack formation staggered DB`, `attack backdoor DB` and `attack recon DB` are useful examples. `attack formation diverging` chooses a legal pair. The existing `intercept [payloadId] @ <node>` and `isolate <node>` defenses are unchanged.

The seeded comparison reads each scene's serialized hostile mean as its ordinary/coordinated baseline: **45 seconds on Small** and **25 seconds on Advanced** at this revision. Its provisional feature-disabled volume controls use **42** and **23** seconds respectively. These are experiment-only settings, not gameplay changes. The means do not guarantee equal opportunities or hostile volume; the observed emissions and successful Duel admissions determine the comparison.

## Recorder and review

The schema-4 recorder adds event type, variant, ID, target(s), sampled offset, opportunity index, participant IDs, emitted count, scheduling, retirement and unavailability reasons. `hostile_activity_selected` adds the effective coordinated selector weight. Run metadata stores recipe tuning. Existing queued-plan, Payload, Worm, Condition, infection and descendant receipts remain the causal source for actual outcomes. Hidden event intent is not bound into ordinary UI.

Run `Tools/Connections/Run Attack Event Witness` and the relevant existing witnesses. In 16:9 Play Mode, enable events in each scene and observe natural selections over several seeds, then force each command. Check red approach timing, individual and node-wide interception, Worm containment, `inspect`, LOGS, input focus, dense labels, preparation, topology transfer and restart. Recorder comparisons measure volume and outcomes; unattended runs do not establish fun or fairness.

The [validation and comparison record](../Review/ConnectionsAttackEventsV0/README.md) lists the corrected batch checks, bounded seeded samples and remaining Play Mode steps.
