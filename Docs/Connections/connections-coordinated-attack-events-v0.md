# Connections — Coordinated Attack Events V0

**Scope:** Connections implementation. Packet is unchanged. The [PR #156 design exploration](https://github.com/abeering/uptime-game/pull/156) motivates this slice; PR #157's MASKED identity and destination mismatch remain independent.

## Runtime contract

`HostileActivityDirector` adds one optional weighted `coordinated_event` outcome to the existing hostile opportunity clock. A separately seeded admission roll decides whether that opportunity uses a recipe; when it does not, the earlier category draw remains unchanged. Its three recipe weights select Payload Formation, BACKDOOR Exploitation or Reconnaissance Refinement. A single active sequence slot covers follow-up dispatch, while emitted participants remain independent. If that slot is occupied or the chosen recipe is unavailable, the director attempts one ordinary hostile plan as a bounded fallback. It does not reroll events or start a second clock. Disabling coordinated selection removes its weight and preserves the earlier seeded category selection and ordinary reconnaissance behavior.

The recipes retain sampled node and participant IDs internally. Existing Payload, Worm, connection, condition, interception and infection directors remain authoritative. Event state resets with the simulation; a run ending retires an open event with `run_ended`.

### Payload Formation

The event chooses an authored ingress and real reachable internal targets. Converging shares one origin, route and travel-time vector across two simultaneous Payloads. Diverging requires distinct targets whose actual shortest routes share the first physical link; the first-hop duration is shared. Staggered shares a route and travel-time vector, dispatches the second Payload after a sampled offset, and caps that offset to at most one second less than the interception window. Each Payload is an ordinary `xN` entity. Individual interception catches only its named target; one correctly timed node-wide window can catch both same-target strikes. Duplicate Phantom LOAD delivery remains rejected.

### BACKDOOR Exploitation

An ingress and reachable internal target are chosen before spawning an ordinary BACKDOOR Worm. Only real condition application from that outbreak at the intended target schedules a follow-up. At dispatch, the condition and target must still exist and the traffic generator must produce a legal carrier route. A contained or unsuccessful outbreak, expired prerequisite or unavailable carrier abandons the follow-up. The carrier uses a matching PURPOSE where available, the existing overt High LOAD INFECTOR signature, ordinary infection selection and normal BACKDOOR WORK acceleration. There is no target relocation, guaranteed propagation, LOAD reservation or infection override.

### Reconnaissance Refinement

The existing Port Scan and reconnaissance event own scan resolution. Coordinated reconnaissance retains the baseline 40% follow-up chance. A selected follow-up independently chooses overt High LOAD or credible standard PURPOSE cover. The credible case uses existing subtle INFECTOR generation and truthful inspection/LOGS. A completed scan schedules the follow-up after the existing eight-second delay. A killed scan proceeds or abandons by a separately seeded configurable choice; canceled and other unavailable resolutions abandon. Ordinary reconnaissance retains its prior proceed-after-resolution behavior when coordination is disabled.

## Provisional tuning and development controls

Both canonical scenes serialize these experimental `HostileActivityDirector` settings: enable **false**, selector weight **1**, recipe weights Formation/BACKDOOR/Recon **3/2/2**, formation weights **1/1/1**, credible follow-up chance **0.5**, proceed-after-kill chance **0.5**, stagger delay **2–4** simulation seconds and BACKDOOR follow-up delay **1–3** seconds. Enable coordinated events in the Inspector for natural ambient playtests. The default off setting keeps prior ambient runs comparable. Ordinary opportunity timing, company demand, run growth, CREDIT and Integrity settings are unchanged. Count actual entities before judging difficulty.

Editor/development commands bypass ambient selection but obey topology and slot checks:

```text
attack formation converging [target]
attack formation diverging [firstTarget]
attack formation staggered [target]
attack backdoor [target]
attack recon [target]
```

On Small, `attack formation converging DB`, `attack formation staggered DB`, `attack backdoor DB` and `attack recon DB` are useful examples. `attack formation diverging` chooses a legal pair. The existing `intercept [payloadId] @ <node>` and `isolate <node>` defenses are unchanged.

For a comparable-volume measurement, keep the feature disabled and set Small's hostile mean to **48 seconds** versus its unchanged 54-second default with coordination enabled. This is an experiment-only setting, not a gameplay change. The means do not guarantee equal entity counts for a seed; compare the actual counts.

## Recorder and review

The schema-4 recorder adds event type, variant, ID, target(s), sampled offset, opportunity index, participant IDs, emitted count, scheduling, retirement and unavailability reasons. `hostile_activity_selected` adds the effective coordinated selector weight. Run metadata stores recipe tuning. Existing queued-plan, Payload, Worm, Condition, infection and descendant receipts remain the causal source for actual outcomes. Hidden event intent is not bound into ordinary UI.

Run `Tools/Connections/Run Attack Event Witness` and the relevant existing witnesses. In 16:9 Play Mode, enable events in each scene and observe natural selections over several seeds, then force each command. Check red approach timing, individual and node-wide interception, Worm containment, `inspect`, LOGS, input focus, dense labels, preparation, topology transfer and restart. Recorder comparisons measure volume and outcomes; unattended runs do not establish fun or fairness.

The [validation and comparison record](../Review/ConnectionsAttackEventsV0/README.md) lists the batch checks actually run, stale older-scene witness failures, two seeded samples and the remaining Play Mode steps.
