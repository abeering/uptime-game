# Main priorities

Current context: the accepted Connections gameplay stack is consolidated. [Small is the primary human-playtest baseline](Docs/Connections/connections-small-readable-baseline-v0.md); mechanics acceptance is not final balance. [Issue #140](https://github.com/abeering/uptime-game/issues/140) remains the open roadmap. Notes below preserve future ideas, not authorization to implement them together.

- **Duel V0 merged (PR #110):** preserve the current playable race; initial opponent speed feels punishing after one or two errors, to be tuned from physical-keyboard playtesting rather than blocking later work.
- **Surprise V0 implemented:** preserve the small seeded Duel consequence pool and separation of attack surface from consequence. Further combinations remain exploration; do not rebuild the completed slice or assume a universal event framework. See [Attack pathways & surprise](Docs/Connections/connections-attack-pathways-and-surprise.md).
- **Progression, deferred:** Company Operations/procedural single-shift events and WORK/reliability endings now exist. Shift-to-shift progression, escalation and richer narrative remain future work on existing topologies; no full campaign or procedural topology prerequisite.
- trace/block (separate later investigation work)
- **LOGS implemented:** purpose-specific operation evidence and live tailing are available. Further investigative clarity is future work; see [the current contract](Docs/Connections/connections-purpose-logs-phase3-implementation.md).

## TODO — Irregular ambient hostile clustering

Explore occasional seeded mixed-activity clusters and genuine lulls, with expected threat volume tunable independently of burstiness. Compare overlap, quiet stretches and attention demands before choosing distributions, offsets or caps; preserve truthful recorder provenance. The existing exponential clock already permits close arrivals, and existing events can already fan out. This remains ambient texture, separate from coordinated Level Director incidents and Company Operations.

The full idea and open questions live in [Ambient Hostile Activity V2](Docs/Connections/connections-ambient-hostile-activity-v2.md#future-experiment-clustered-hostile-opportunities). **Exploration only; no scheduling change selected for the accepted Small baseline.**

# TODO — WAVING / Natural LOAD Noise

WAVING V0 works well, but the one-decimal LOAD readout can feel metronomic because its changes occur at predictable intervals.

WAVING is now generated, including the Small overt-threat baseline. Evaluate the readout alongside existing natural LOAD noise (authored 3–6s periods), legitimate 2.5× workload and the [recorded density/contrast limitation](Docs/Connections/connections-small-readable-baseline-v0.md#contrast-limitation--retained-for-human-review) before changing anything. The original integration reminder is complete; the perceptual question remains open.

If necessary, experiment with faster, irregular noise cadence (~1 second) and a small absolute jitter floor (~±0.1 LOAD), preserving the recognizable underlying waveform.

Goal: make individual LOAD changes feel organic without sacrificing the larger behavioral pattern.

# bug - worms size on longer edges 

Maybe make it move faster at the same size rather than become elongated 


## TODO — Canonical Connection & Threat Generation Grammar

We need to revisit and formalize the **vocabulary, composition rules, and generation architecture** for Connections, both benign and hostile.

Specifically:

1. **Keywords / behaviors:** How are modifiers like SPIKING, OVERLOAD, WAVING, etc. selected and attached to connections or individual operations? Distinguish the proposed [SIGNALING](Docs/Connections/THREATS.md#keyword-idea-signaling-one-shot-completion-tell) one-shot completion tell from repeating SPIKING.
2. **Infection selection:** How do INFECTORs choose what infection they deliver, with what parameters and under whose control (ambient generation, villain, level, difficulty)?
3. **Spawner repertoires:** How do infections determine what they generate—LOADERs, INFECTORs, Payloads, status-applying connections, additional Spawners, etc.?

**The important goal is composability.** Preserve future examples such as a *SPIKING INFECTOR that installs a Payload Spawner*, or a Spawner that produces different kinds of hostile connections, without treating every combination as already legal or approved. Typed payloads, scoped modifiers and compound consequences already exist; these examples ask where repertoire restrictions or additional composition support would create useful gameplay.

Audit what the current architecture already supports versus what is hardcoded or restricted. Then establish a coherent generation grammar that future level directors, villains, difficulty settings, and authored encounters can all leverage.

**Not an immediate refactor.** Preserve this as important design/architecture debt to address deliberately before generation complexity grows much further.
