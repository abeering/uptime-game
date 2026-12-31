# Connections — Attack Events: first design pass

**Status:** Working direction after the Run V0 human playtests, December 9–10, 2026. Not an implementation specification. No new runtime mechanics, event weights, timing constants or hacker profiles are approved by this note.

## Why this is next

[Run V0 playtest findings](../Review/ConnectionsEmploymentRunV0/README.md#human-playtests-december-910-2026) exposed two different difficulty failures: the first run was overwhelmed by company traffic; the second eventually became a race to eliminate numerous recognizable threats. We deliberately made threats more overt because observable problems are more interesting than inexplicable lost Integrity. Preserve that success. The goal now is richer decisions, not a return to universally subtle enemies or a permanently crowded network.

An experienced operator who knows every keyword, PURPOSE, company event and command should still encounter unfamiliar situations. Breadth matters, but variability and interactions among familiar mechanics should do more work. Knowledge should confer an advantage without solving the encounter. Keep the opening approachable for new operators; do not balance every early encounter around the designer's exceptional familiarity.

## Architecture direction

Separate the future **hacker profile** (what the adversary favors) from a reusable **attack event** (a pattern of related activities), and from the **existing mechanics** that execute each individual hostile connection, payload, worm, intrusion and consequence.

An event can select legal participants and targets against the actual topology, sample timing and other parameters, then coordinate activities simultaneously, with offsets, or in response to authoritative outcomes. It may conclude, branch or abandon a follow-up if its prerequisites fail. The existing lifecycle systems remain authoritative. Event logic must not invent infection success or bypass real routes, tool windows or simulation rules. Avoid a second implementation of any existing attack surface.

Future profiles might weight the same event library differently, vary cover quality or frequency, and choose their own communication style; some may eventually have signature events. A low-volume deceptive hacker could make LOGS much more valuable than a conspicuously aggressive one. Do not build that profile system now. The reusable unit is the pattern, rather than a bespoke scenario for each hacker or hardcoded company/node IDs.

Use the existing hostile scheduling and generation seams as the starting point; `HostileActivityDirector` already owns reconnaissance sequences. Account for the constituent attacks and follow-ups in comparisons of total hostile activity instead of silently adding a second unlimited producer. The precise scheduling/budget model is open. Preserve deterministic selection and meaningful quiet periods. [Ambient clustering](connections-ambient-hostile-activity-v2.md#future-experiment-clustered-hostile-opportunities) is related but distinct: random clumps need not represent purposeful coordination.

## Initial encounter families for the next design discussion

These are candidate experiments, not finalized event recipes. First agree on explicit examples, their tells, response windows, possible outcomes, and what is reused.

| Family | Encounter and player decision |
| --- | --- |
| Payload formations | Two payloads share a route/destination so one well-timed interception can catch both; alternatively they diverge and require distinct intercept decisions. Vary their timing and topology relationship. The challenge should come from reading their trajectories and deciding what to save, not just multiplying payloads. |
| BACKDOOR exploitation | Establish a timed BACKDOOR opportunity via a worm (or later exploit an existing foothold), then direct compatible INFECTORs toward affected nodes while it matters. Stopping propagation or removing a persistent infection may alter follow-up effectiveness. Respect the actual distinction between timed conditions and removable infections. |
| SCAN JAMMED exploitation | Coordinate a worm's disruption of node infection scans with follow-up threats against affected infrastructure. Explore whether the player can infer, prevent or contain the attack without relying on a scan that is temporarily unavailable. Do not assume SCAN JAMMED disables PROBE or every defensive tool. |
| Reconnaissance-led attack | Use PORT SCANNED as meaningful context for suspicion. Subsequent plausible-looking connections against the scanned node may merit scrutiny despite ordinary LOAD. A scan need not guarantee an attack. Vary the outcome of interrupted reconnaissance rather than assuming every scan leads to the same sequence. |

Other promising compositions: an overt LOADER distracts from a more credible INFECTOR elsewhere; multiple individually plausible connections exhibit suspicious correlated behavior; a payload or infection threatens a compromised critical path while another activity competes for attention. Start with a few small, readable encounters, then test variations against Small/Advanced topology. Existing reconnaissance is a precedent, not a requirement to generalize every activity immediately.

## Signals, investigation and communication

The network should usually supply a reason for suspicion; PROBE, INSPECT and LOGS can investigate or confirm that suspicion. LOGS remains principally a **confirmation tool**, not a mandatory primary detector requiring an audit of every connection. A specifically subtle hacker may deliberately challenge that convention.

Current LOAD signatures are valuable. Expand the vocabulary of observable signals rather than discarding them. A PURPOSE targeting the wrong type of destination is a particularly appealing recognizable-but-not-conspicuous tell. The current BREACH directive can retarget sampled hostile plans; SPREAD does not deliberately select a destination mismatch anomaly. Targeted reconnaissance follow-ups can also use a fallback PURPOSE. Treat intentional PURPOSE/destination mismatch as a selectable anomaly, against effective valid PURPOSE destinations and legitimate routing, not just a side effect of retargeting.

The small MASKED identity (display `??`, discover canonical identity using existing PROBE rules) and destination mismatch implementation pass is separate from Attack Events. The user supplied a detailed MASKED prompt and agreed to append the mismatch scope. Verify their PR/implementation state at the next session; this note does not assert that either has shipped. Neither requires a new attack surface or event framework.

Hacker communication can give an otherwise quiet network context: a grounded taunt such as "try and find me" could prompt proactive investigation; a warning might foreshadow an imminent escalation; a response might acknowledge that the operator thwarted part of a plan. Sparse, relevant, missable communication is preferable to chatter or an indispensable instruction channel. Start with messages grounded in actual state/outcomes before experimenting with deception. No full storytelling/communications framework is required. See [communications design](connections-windowed-workspace-comms-v0.md#6-communications-meaning-not-filler).

## Playtest criteria and open questions

Evaluate whether coordinated encounters produce meaningful recognition, timing, prioritization and recovery decisions for an operator who already understands the mechanics. Compare with similarly sized independent activity samples, counting emitted threats and their descendants as well as event selections. Inspect command usage and recorded outcomes; ask whether the operator can identify the cause of damage, recognize a thwarted sequence, and choose a different strategy next time. Success is not simply a higher infection count or a shorter run.

Keep the immediate design discussion concrete. Which encounter should come first? What does its opening teach? What timing and dependencies are necessary? How can its two or three variants differ using the same ingredients? Which prerequisites and outcomes matter to player agency? How much of the event's intent should be telegraphed? Exact recipes and implementation order remain open.

Crowded-edge readability is an independent prerequisite for much greater density or additional spatial surfaces. [Issue #155](https://github.com/abeering/uptime-game/issues/155) tracks topology/spatial exploration; PROBE colors, identities and slowdown should remain distinguishable. Explore this before substantially expanding the visual grammar. A new attack surface may still be worthwhile sooner if the existing signal repertoire proves insufficient; none is selected here.

Future living-network infrastructure abilities should enable proactive, broadly useful strategies, as CACHE does. API allocation preference remains experimental: the designer found its value too situational and difficult to reason about under pressure. Do not remove or redesign it in this event pass. TRACE/source blocking/FIREWALL are already preserved in [Threat Signals, Investigation, and Response](connections-threat-investigation-ideas.md#3-kill-trace-and-source-block); no new specification here.

## Relevant existing contracts

- [THREATS](THREATS.md) and [Overt Threats V1](connections-overt-threats-v1.md)
- [Entities, Conditions and Events](connections-entities-conditions-events-ideas.md): PORT SCANNED is awareness, not damage or a guaranteed attack. Existing Reconnaissance V0 selects a follow-up and schedules it after resolution, including a kill (current tuning 40% and eight seconds); this can advance a later attack when the carrier is killed early. Review that behavior deliberately rather than silently changing it.
- [BACKDOOR V0](connections-backdoor-v0.md): explicit deferred coordinated exploitation. Existing effect doubles eligible INFECTOR WORK rate without changing allocated LOAD; timed condition and persistent infection do not stack.
- [Hacker Directives V0](connections-hacker-directives-v0.md): SPREAD/BREACH targeting is not an event scheduler or full profile system.
- [Attack surface and anomaly brainstorm](connections-attack-surface-and-anomaly-brainstorm.md): existing breadth ideas, not an implementation queue.
- [Employment Run V0](connections-employment-run-v0.md): shift progression and reset boundaries; no attack-event state should leak across shifts unintentionally.

**Next thread:** discuss the first few concrete attack events and agree on a narrow Codex pass. Read the current branch and these contracts first. Do not implement from this exploration note alone.
