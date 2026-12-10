# Connections — THREATS

> **Current working design — December 8, 2026.** This opening section reconciles our threat construction discussion. It is the design authority for future ordinary hostile connection composition, not a claim that the runtime already implements this grammar or a request to refactor it wholesale. Inspect current runtime and serialized scenes for executable truth. The original design and implementation history is preserved below, including its existing section anchors.

## Threat construction — current direction

Uptime is a network-operations game with an adversary, not a game of inspecting every connection for hidden malign intent. The company's activity should occupy much of the operator's attention. Hostile activity should introduce readable, competing problems that can be recognized and handled. Reduce the cost of recognition when necessary and increase the number or variety of actionable encounters rather than manufacture difficulty through permanent congestion or ambiguous traffic.

**Canonical PURPOSEs supply learnable business behavior. An attacker selects an objective, a cover, an attack structure, and a composition of unusual behaviors.** The implementation distinctions between static anomalies, timed LOAD modifiers, operation changes, and identity behavior should not split the design vocabulary into unrelated enemy generators.

### Construction grammar

| Step | Question | Responsibility |
| --- | --- | --- |
| 1. Objective | What is the threat trying to accomplish? | Select the attack's goal and required mechanics, including any effect or consequence it is trying to deliver. |
| 2. Cover | What does it appear to be doing? | Choose a compatible canonical PURPOSE and sample its normal baseline, or intentionally choose an unfamiliar or overt claim. Resolve a legal origin, route and target. |
| 3. Attack structure | Which operation or operations constitute the attack? | Decide where the attack occurs within the arc, whether normal operations are retained, replaced or followed by extra operations, and where objective-specific actions or effects belong. |
| 4. Behavior composition | What makes this connection behave strangely? | Select zero or more compatible keywords and bind each to a valid connection or operation scope. |
| 5. Instance parameters and validation | How does this particular threat actually behave? | Resolve magnitudes, timings, operation targets and other parameters; construct and validate a concrete plan, including a fair opportunity to act before preventable harm. |
| Runtime outcome | What actually happened? | Resolve the objective and its effects truthfully through the existing host/lifecycle rules; interrupted work must not falsely claim successful delivery. |

This is a conceptual dependency order, not a prescribed series of C# methods. An objective can require an early payload or target compatibility decision; a behavior can require a structural or parameter adjustment. Such dependencies should be explicit rather than force every threat into the same generator branch.

Objective is broader than completion effect. A LOADER accomplishes interference during its active lifetime, while an INFECTOR delivers a persistent effect on successful completion. A connection may instead deliver a Payload or initiate an intrusion/duel. The threat's goal, observable behavior, delivery mechanism and consequence are related but not interchangeable. Keep objective-specific lifecycle responsibilities intact. Distinct non-connection attack surfaces (Payload, Worm, direct intrusion and future entities) need not be shoehorned into this connection grammar; see [attack pathways](connections-attack-pathways-and-surprise.md) and [ambient activity](connections-ambient-hostile-activity-v2.md).

Cover is not ground truth. A recognizable PURPOSE remains a stable legitimate reference, not a random skin. Benign traffic may have genuine anomalies; a hostile connection may have convincing cover and no overt anomaly. Deliberate overt/unfamiliar claims are useful for teaching and low-recognition-cost encounters but do not need artificial benign lookalikes. Cover quality, recognition cost, urgency, interaction cost, attack frequency and severity are independently meaningful design levers.

### Attack structure is independent of behavior

For an ordinary INFECTOR, STANDARD begins from the sampled normal PURPOSE arc and applies its selected changes. DELAYED retains the full normal arc and appends an attack/delivery operation. For a LOADER, SINGLE selects a sampled PURPOSE operation; DELAYED preserves the normal arc and appends an attack operation. A delayed checkout can have a third operation, not necessarily a second.

DELAYED is therefore a structural choice, not a timed LOAD keyword and not a separate objective. An appended operation can be immediately obvious or develop its own unusual temporal behavior. OVERLOAD/SPIKING onset is independent of that structural delay. A seemingly normal connection suddenly becoming dangerous is desirable surprise; it is not inherently an excessively subtle encounter. Future attack sequences involving multiple operations remain possible, not an implemented general grammar.

### Unified keyword vocabulary

**Treat static anomalies, temporal behaviors, operation mutations and identity behaviors as one composable design vocabulary.** Their runtime implementation need not be identical. A keyword may transform an authored plan, attach a scoped runtime behavior, or configure an existing identity mechanism. The distinction describes how it is executed, not a separate player-facing species of threat.

The names below describe the current mechanics in this unified vocabulary; they do not assert that every entry is already a named, uniformly selectable keyword in code or visible in the terminal.

| Behavior | Actual current mechanism / recorded vocabulary | Meaningful parameters and scope |
| --- | --- | --- |
| HIGH LOAD | Static `high-load` mutation; INFECTOR signature HighLoad | Operation demand multiplier (current anomalous INFECTOR 4–5×), with supporting WORK to preserve nominal delivery time. Benign static mutation does not necessarily adjust WORK. |
| LOW LOAD | Static `low-load` mutation; LowLoad | Operation demand multiplier (current 0.2–0.5×); conspicuously low demand may conceal or delay progress. |
| LONG WORK | Static `work-deviation` mutation; WorkLong | Operation required WORK multiplier (current INFECTOR 2–4×); LOAD can stay normal. Benign outliers can also shorten WORK. |
| Operation deviation (keyword name TBD) | Static `operation-deviation`; OperationDeviation | Alter operation kind, or append an altered operation where the structure permits. Amount/type of change and affected operation matter. |
| OVERLOAD | `Overload` runtime behavior; generated LOADER ID `LOADER_OVERLOAD` | Onset and sustained positive LOAD delta; generated LOADER, INFECTOR and ambient carrier excess is nonproductive. Operation or connection scope supported by executor. |
| SPIKING | `Spiking` runtime behavior; generated LOADER ID `LOADER_SPIKING` | First onset, quiet interval, elevated interval, LOAD delta; generated LOADER, INFECTOR and ambient carrier excess is nonproductive. Operation or connection scope. |
| WAVING | `Waving` runtime behavior; generated ID `WAVING` | Signed productive LOAD excursion bounds for authored/benign WAVING; positive-only nonproductive excess for generated INFECTORs and ambient carriers. Period, onset, operation or connection scope. |
| HOPPING | Continuous ID Hopping, selected identity mode | Connection-wide alias behavior, change interval and seed; current ambient generated interval 2s. |
| Reactive misdirection (keyword name TBD) | Reactive identity mode | Connection-wide alias response to player action; no periodic timer. |
| MASKED | Masked identity mode | Advertises `??` until PROBE temporarily reveals the canonical ID; no alias pool, clock, or failed-command reaction. |
| Destination mismatch | INFECTOR `destination-mismatch` signature | Retains the sampled PURPOSE and normal operation baseline while choosing a reachable internal destination outside every effective legitimate destination for that PURPOSE. |

Natural LOAD noise is normal background variation, not a selected anomaly keyword. Generated LOADERs preserve productive WORK and request extra nonproductive LOAD from the same pool; attack activation and maximum-duration withdrawal are objective mechanics, not separate observable anomaly keywords. Ordinary completion, withdrawal or intervention ends the attack. Explicit authored zero-rate behavior remains available. SIGNALING is a documented proposed one-shot completion-linked tell, **not implemented** (see its retained section below). SURGING is not a distinct implemented Connections LOAD keyword. RAMPING, ACCELERATING, MIGRATING, PASS-THROUGH, PHASING and LINKED are possible future behaviors, not accepted mechanics or priorities. See the [attack-surface and anomaly catalogue](connections-attack-surface-and-anomaly-brainstorm.md).

### Composition contract to work toward

A keyword definition should describe its mechanical meaning, eligible objectives/entities, valid scope, parameters and sampling constraints, when it affects plan construction or runtime, compatible combinations, and the evidence a player can observe. Naming and exact data representation are still open. Composition should be understandable and bounded, not an unrestricted random pile of modifiers.

Examples of meaningful combinations:

- HIGH LOAD on an INFECTOR: recognizable abnormality and simple termination counterplay.
- DELAYED structure plus a later SPIKING operation: initially credible traffic that surprises the player. Overt Threats V1 now supports this composition.
- HIGH LOAD plus HOPPING: obvious hostile evidence, harder identity addressing. Recognition and handling difficulty can differ.
- An otherwise ordinary benign outlier with a permitted LOAD keyword: the same behavior is real without a hostile objective.

Some combinations should be excluded because they conflict, erase useful evidence or produce accidental extremes. Others can be allowed with tuned parameters or scope constraints. Current Overt Threats V1 retains primary/optional secondary selection but temporarily permits only one of HIGH LOAD, LOW LOAD, WAVING, SPIKING or OVERLOAD per generated INFECTOR plan, including secondary selection. Repeated HIGH LOAD is excluded. Operation deviation and LONG WORK retain their existing compatibility constraints; unsupported optional secondary choices may resolve to none. Do not assume every design combination works with the current generator.

**MASKED and destination mismatch implementation addition (December 9, 2026):** Ordinary hostile identity selection includes MASKED alongside HOPPING and REACTIVE. INFECTOR signature selection includes destination mismatch as a primary or compatible secondary choice. The two dimensions can coexist. Mismatch eligibility uses the effective scene PURPOSE destination set, route and plan validation; a BREACH retarget remains outside that set. Neither identity nor destination mismatch changes the attack objective, infection effect, hostile frequency, LOGS evidence rules, or command authorization. See [Generated Identity Behaviors](connections-generated-identity-v0.md) and [Purpose & Anomaly Generation](connections-purpose-anomaly-generation-v0.md) for the implementation contract and provisional scene values.

Validate the resulting plan against real operation/route legality, finite nonnegative demand, positive work, effect applicability, timing, lifecycle, and fair intervention windows. An INFECTOR must be able to progress; raising its LOAD should not accidentally make delivery too quick to stop. A generated LOADER retains productive WORK while requesting excess nonproductive LOAD and can complete naturally or withdraw at its maximum lifetime. Rules should come from objective/behavior semantics, not special-case compensation for a player's performance. Keep seeded generation reproducible for a given configuration, retain the sampled baseline, and record selected behaviors, parameters, scopes and resulting concrete plan.

### Architecture direction — not a prescribed refactor

We want to be able to add a behavior without scattering a new `IsThisSpecialThing()` test across generation, host, inspection, rendering, and recording.

Prefer a shared **composition vocabulary and contract**, with appropriate implementation seams for each behavior. Static plan transforms, scoped runtime contributions, structural changes and identity mechanics can continue to have different executors. Reuse existing code when it works. A routing behavior needs routing access; a terminal-facing behavior may need presentation support. Those real dependencies should be explicit, not concealed in an over-generalized modifier engine.

Future architectural review should identify which responsibilities are unnecessarily hard-coded in each objective's generation, which metadata can be represented generically, and which hooks are genuinely required by new mechanics. Prefer incremental migration with parity tests for existing behavior. Do not add a universal scripting language, generic entity-modifier graph, whole new director or wholesale runtime replacement merely to make the names uniform. No API/class/schema design is approved here.

### Current implementation inventory and gaps

Historical implementation inventory at `741a06e` (before Productive LOAD and Overt Threats V1):

- Ordinary hostile generation already chooses objective before compatible PURPOSE. `ConnectionTrafficDirector.BuildPurposePlan`, `ComposeLoader`, `ComposeInfector`, `ApplyInfectorSignature`, `ApplyAnomaly`, `AddKeyword` and `AttachWaving` implement distinct selection paths. LOADER picks immediate/OVERLOAD/SPIKING independently of structure. INFECTOR picks among four static signatures and WAVING; OVERLOAD and SPIKING are not currently INFECTOR signature choices. Benign outliers use their own static/temporal recipe. Identity selection occurs separately after ordinary hostile construction.
- `ConnectionBehaviorRuntime` already supports scoped timed adjustment, OVERLOAD, SPIKING and WAVING. Static changes are concrete plan values rather than active timed modifier entries. Identity modes use separate runtime machinery. These are useful existing seams, not evidence of a unified composer.
- At the historical `741a06e` inventory, generated connection LOGS inherited ordinary PURPOSE schedules and there was no general suspicious evidence generator. Generated Hostile LOGS Evidence V0 now substitutes authored clues into existing hostile PURPOSE slots after objective and operation composition, without guaranteeing a clue. The manual zero-ambient-weight `logs-checkout-evidence` fixture remains unchanged. WORK still governs emission and benign logs remain ordinary. PR #150 subsequently added successful LOGS command/binding recording. See [the focused implementation note](connections-generated-hostile-logs-v0.md).
- Current attack selection also includes reconnaissance, direct Payloads, Worms, Payload launchers, direct duels and connection-delivered duels. Their actual selection weights and successful admission are distinct from ordinary LOADER/INFECTOR generation. Do not replace these paths as an incidental consequence of unifying ordinary keywords.

Sources: [Purpose and Anomaly Generation](connections-purpose-anomaly-generation-v0.md), [Behavior Foundation](connections-behavior-foundation-v0.md), [Generated Identity Behaviors](connections-generated-identity-v0.md), [PURPOSE LOGS](connections-purpose-logs-phase3-implementation.md), and the actual source/scene settings. Older numeric phase notes below are historical.

### Current development boundary

The December 8 accepted gameplay baseline includes [Threat Tuning V1](connections-threat-tuning-v1.md), [Productive LOAD V0](connections-productive-load-v0.md), [Overt Threats V1](connections-overt-threats-v1.md) and [Shift Credit V0](connections-business-reliability-shift-v0.md). Both canonical scenes author 1.5× legitimate processing workload. Generated temporal INFECTORs and ambient reconnaissance, launcher and duel carriers now use overt nonproductive LOAD signatures. Exact implemented weights, magnitudes, evidence windows and scope are in the focused contracts and serialized scenes, not this design grammar. Shift completion uses fixed nominal-duration CREDIT rather than raw WORK, without changing processing or importance failure costs.

The Generated Hostile LOGS Evidence V0 slice adds independent per-entry frequency and four difficulty weights to ordinary LOADER/INFECTOR PURPOSE plans. These are early playtest controls, not a threat sophistication score. Future run progression or hacker design could tune LOGS frequency and difficulty separately from claimed PURPOSE credibility, operation/LOAD deviations and other observable signatures, while attack frequency, potency and consequences remain independently adjustable. No combined subtlety model or director is selected here.

Advanced human playtests on December 8 (seeds 961175309 and 1215891385) completed product launch and financial audit respectively with zero legitimate failures; the player reported rewarding skill and attention and accepted the gameplay stack for merge. These are encouraging expert-player observations, not final difficulty calibration or novice-player evidence. Automated Play Mode attempts for Shift Credit V0 remained blocked by Editor Search startup; do not describe those attempts as passes.

The desired pressure comes from company demand and actionable threats working together. Keep the accepted baseline while exploring operational pacing/pressure and actionable generated LOGS evidence as independent design slices. Do not infer a need for higher difficulty merely from successful expert play. Additional behavior variety, composer cleanup, performance tool redesign and subtler threats remain later design space. Direct intrusions should remain relatively rare; preventable connection-delivered intrusions remain desirable.

The next larger milestone is consecutive shifts and run progression. Do not make reconciliation an open-ended prerequisite. See [#140](https://github.com/abeering/uptime-game/issues/140) for the broader progression and playtest context.

---

## Historical design and implementation provenance

The entire previous THREATS document (except its repeated title) follows unchanged. Its sections preserve original discussion, decisions, examples, and inbound anchor links. Its older distinction between anomaly/signature and keyword describes the implementation and historical terminology; the unified design vocabulary above is the current direction. Historical scheduling, phase numbers, tuning values, and implementation proposals do not supersede current scene/runtime truth or authorize new work.


> **Status:** Active working design foundation; original working baseline updated October 26, 2026, with a **November 4, 2026 disguise/difficulty design addendum** below. Captures current design agreements and unresolved questions. **Not** a claim that the proposed changes have been implemented, or that provisional tuning values are final.
>
> **Scope:** Uptime's **Connections** prototype. Packet remains separate and playable. This page is the conceptual entry point for ambient threat generation; the linked focused contracts and current runtime/serialized scene remain authoritative for implemented behavior.

**Ambient Hostile Activity V2 implementation note (October 30, 2026):** The Advanced Scenario's one hostile opportunity clock now selects ordinary hostile connections, Reconnaissance, Payloads, or Worm outbreaks. The LOADER/INFECTOR recipe below remains the ordinary connection branch of that selection; it does not describe the distinct Payload or Worm motion mechanics. Initial 4:2:2:1 activity weights, a 30-second mean interval, a 50% Variable Payload chance, and a 70% SCAN JAMMED Worm chance are provisional playtest settings. The four-node scene leaves the new ambient weights at zero. See [Ambient Hostile Activity V2](connections-ambient-hostile-activity-v2.md) for the implementation and measurement notes. Earlier proposals and open questions below retain their original design provenance.

**Phase 2 implementation note:** The generic WORK rate foundation is implemented on the current review branch: scoped timed factors multiply (neutral 1×, explicit 0× valid), and allocated LOAD remains authoritative while productive WORK can pause. This does not yet put ambient LOADERs into attack-active mode or decide their termination policy. Earlier open questions below retain their design provenance; the basic factor composition and 0× inspection wording are now implemented for this slice.

**Phase 3 implementation note (review branch):** Generated LOADERs now select their objective before a compatible weighted PURPOSE. Single and DELAYED structures combine independently with immediate, OVERLOAD, or SPIKING patterns. Elevated LOAD is sampled around 80–120% of target capacity and exceeds normal demand. OVERLOAD and SPIKING activate after a sampled 5–15 seconds in the attack operation; SPIKING then alternates 5 seconds quiet and 2 seconds elevated. Attack-active LOADERs keep requesting LOAD while productive WORK is 0×. They withdraw 30–60 simulated seconds after actual activation unless killed or canceled first. Withdrawal is a distinct resolution with no direct Health penalty. These are provisional four-node playtest values. The Phase 2 note and design questions below preserve their earlier provenance. See the [Phase 3 review](../Review/ConnectionsLoaderGenerationV0/README.md).

**Phase 4 implementation note (review branch):** INFECTOR/DELIVERY now has STANDARD and DELAYED carrier structures. DELAYED retains the full sampled PURPOSE arc and appends one delivery operation. Anomalous carriers sample high LOAD / low LOAD / operation deviation / WORK-only long duration at 65/10/15/10 relative weights, with compatible optional secondary changes; the existing 10% subtle branch is a genuinely unchanged normal arc. High LOAD receives supporting WORK so it does not shorten the nominal delivery window. Provisional minimum targets are 25 seconds total and 18 seconds of a final-only evidence stage. The generator records its decisions internally, while benign outliers keep their original recipe and remain able to resemble malicious traffic. These are implementation choices for the current four-node scenario; earlier design discussion and open questions below retain their provenance. See the [Phase 4 review](../Review/ConnectionsInfectorGenerationV0/README.md).

## Current authority checkpoint — December 1, 2026

The phase notes and original sequence below preserve design history. Current [independent business demand](connections-independent-business-demand-v0.md) supersedes the population/coverage controller: legitimate arrivals do not compensate for player performance, congestion or connection retirement. The hostile clock is a separate seeded exponential clock. [Small](connections-small-readable-baseline-v0.md) is now five nodes, Advanced nine; both retain 2.5× legitimate processing workload with unscaled business credit. Small deliberately disables benign outliers/subtle delivery and uses HIGH LOAD/WAVING weights 60/40; that readable-baseline experiment does not remove richer signatures from the generator or establish universal tuning. Single HIGH LOAD can still overlap legitimate 2.5× intensity.

[Operation LOGS](connections-purpose-logs-phase3-implementation.md), Probe, active CACHE rerouting and API allocation are implemented; they are not new prerequisites proposed here. Current scene values and focused contracts override historical weights, four-node references and open implementation questions below. Multi-step counterplay, new attack surfaces and the new keyword catalogue remain unselected ideas. No new transit-node processing, automatic failover or dynamic pressure compensation is implied.

## The game-design premise

Uptime's player is defending a network that is doing real, legitimate work. Hostile activity is interesting because it interferes with that work, blends into it, or exploits it—not because the simulation labels a connection as malicious.

**Canonical PURPOSES supply the legitimate behavioral baseline; threat genera define the attacker's goal; attack signatures, structure, and temporal tactics determine what can be observed and how the attack plays out.**

Keep these concepts distinct:

| Concept | Role |
|---|---|
| **PURPOSE** | The expected business activity: claim, eligible destination(s), operation sequence, normal LOAD, and normal WORK. It is primarily an **investigative expectation** and secondarily world-building. |
| **Genus / objective** | What a hostile connection tries to achieve. Initially **LOADER** or **INFECTOR**; not an exhaustive taxonomy. |
| **Anomaly / signature** | A measurable mismatch with the legitimate PURPOSE baseline: LOAD, WORK, or operation deviation. Anomaly is **evidence**, not a threat verdict. |
| **Disguise sophistication / recognizability** | How readily the player can distinguish a hostile connection from the *legitimate traffic actually appearing in this run*. An independent gameplay/difficulty lever, not the attack's objective, severity, or simply an anomaly count. |
| **Attack pattern / tactic** | How and when pressure appears: immediate high LOAD, OVERLOAD, SPIKING, etc. |
| **Connection structure** | The number/order of operations; **DELAYED** means the original normal PURPOSE arc is retained and **an additional malicious operation is appended**. This can apply to LOADERs and INFECTORs. |
| **Payload** | What an INFECTOR installs on delivery (e.g. Phantom LOAD, Blackout, Spawner); separate from the carrier's investigative signature. |
| **Information presentation** | What PURPOSE, operation kind, activity description, and evidence the player can observe. Not necessarily equal to hidden intent or a future independent classification. |

The canonical PURPOSE is **not** a placeholder label applied after making arbitrary hostile traffic. Normal and hostile connections share a credible legitimate baseline. A LOADER can *abuse the actual functionality* of Customer Authentication by forcing it to consume excessive processing capacity; it need not be fictionally pretending to do something entirely unrelated. An INFECTOR can use the same purpose as cover for delivering a persistent infection.

We do **not** need to redesign PURPOSE, introduce UNKNOWN/UNCATEGORIZED, implement independent classification, or add node *types* to complete this generation pass. Those are interesting open lines of inquiry. Preserve the current PURPOSE system for now.

## Disguise sophistication is a first-order difficulty lever (working direction, November 4)

A central tuning question for a level, run, or villain is **"How well do hostile entities disguise themselves?"** It is distinct from **how often they attack**, **how much damage they can cause**, and **how quickly the player must respond**. The same underlying attack can demand radically different amounts of recognition and investigation depending on its cover.

This is also a **learning-curve tool**, not just a way to punish experienced players. A first-time player may benefit from a threat whose claimed PURPOSE is conspicuously fake or unique: "What's that?" can teach "That doesn't belong on this network" and establish the idea of hostile traffic. That is a valid deliberately overt encounter, *even though it is not a canonical legitimate PURPOSE*. It should not require adding the fake claim to the benign PURPOSE catalog. Later, familiar business activity can conceal the exact same attack.

| Illustrative disguise | What the player learns / must notice |
|---|---|
| **Overt / no convincing cover** | A clearly hostile or nonexistent PURPOSE, or a connection that immediately behaves outrageously. Recognizing the threat is almost the whole lesson; execution still matters. |
| **Plausible but conspicuous** | A credible-sounding claim that *rarely or never occurs legitimately in this run*. A player learns the business's normal traffic and realizes something doesn't fit. |
| **Credible cover, visible mismatch** | A frequent benign PURPOSE with abnormal LOAD, WORK, operation arc, or temporal behavior. The player compares this instance to a learned baseline. |
| **Convincing cover, deeper tell** | Purpose and routine behavior largely fit; the player may need context, detailed inspection, eventual operation logs, or a scarce Probe to identify or act on the threat. The clue need not live in the same tool for every attack. |

**The legitimacy of a disguise is relational.** A label is only good camouflage if the player also encounters credible, benign uses of it. A hostile connection that is the *only* source of "Application Updates" quickly teaches the player that the label means danger—even if the words sound innocuous. Conversely, adding meaningless benign lookalikes for every new attack is not automatically the solution. Some attacks should be intentionally obvious.

**Disguise quality is not merely "fewer anomalies."** A threat may have ordinary LOAD but suspicious logs; another may have outrageous LOAD but mundane logs; another may be easy to recognize yet difficult to address because its identity changes. These are distinct axes of *recognition*, *investigation cost*, and *counterplay*. The player should be rewarded for interpreting evidence, not reduced to blind guessing or a mandatory inspect-everything sequence. Benign outliers remain important: one mismatch is evidence, not automatic proof of hostility.

**Disguise should eventually vary per encounter.** The future Level Director/run difficulty, villain's cleverness and preferred tactics, and authored story beats can influence the **distribution** of covers and tells selected when an attack is created. They need not force every connection into the same tier. A sophisticated villain can still send something absurdly obvious, a beginner level can occasionally introduce a more demanding clue, and a single villain can mix overwhelming overt attacks with subtle ones. Attack frequency, objective, consequence, and disguise sophistication should remain separable controls.

The ambient connection recipe below still selects **genus/objective before a compatible PURPOSE baseline**. This addendum records a future *composition decision about the cover and available evidence*, not a requirement to insert a new step, invent a `DisguiseTier` enum, or replace the canonical-purpose generator. Deliberately false PURPOSE claims can be special authored/tutorial cases; ordinary generated camouflage should remain grounded in recognizable legitimate behavior.

**What to preserve for later development:** when authoring an attack or extending runtime generation, ask *what observable evidence distinguishes this instance from legitimate traffic, how familiar is its cover in this particular run, and how much attention should recognizing it cost?* Eventually those decisions can be made per spawned threat and recorded for testing; no specific probabilities, tiers, schema, dynamic adaptation, or implementation phase is selected here.

**Playtest provenance:** the manual [Payload Launcher V0 (PR #99)](https://github.com/abeering/uptime-game/pull/99) example claims "Application Updates", which is not part of the regular ambient benign PURPOSE mix. That made its cover easy to memorize, even though the underlying operation-to-Payload mechanic was fun. This is a useful demonstration of the lever—not necessarily a defect to repair in a deliberately simple first prototype.

## Ownership: ambient Traffic Director versus Level Director

**Ambient `ConnectionTrafficDirector` is the source of relatively random background connections.** It ensures a tunable amount of legitimate network activity and a tunable amount/mix of ambient hostility. It respects meaningful PURPOSE → eligible target mapping, but does **not** attempt coordinated campaigns, hand-pick ideal victims, or intelligently plan simultaneous attacks. The genus and variants of any particular ambient threat may still be random.

**Level Director + events are the future orchestration layer.** They can increase or decrease ambient density and threat pressure, enable/disable ambient generation altogether, and schedule deliberately overlapping or targeted attacks, possibly with several concrete spawn plans. The Packet prototype already explored coordinated packet spawns; this does not imply its scheduling code transfers directly to Connections.

A separate `ThreatDirector` or threat-planning MonoBehaviour is **not an established requirement**. A genus-specific connection composer may be useful to both the ambient Traffic Director and eventual Level Director, but coordinated planning belongs conceptually to the **Level Director**, not the ambient producer. Do not add architecture just to satisfy a hypothetical class diagram.

### Ambient population / coverage objective

**Phase 1 implementation note (PR #40):** Connections now uses option (b) from the earlier scheduling question below: a benign population controller and a separate stochastic hostile arrival clock in one Traffic Director. The exact long-term rates and Level Director controls remain open; the original alternatives below record the design question that led to this choice.

Benign ambient activity exists to keep the network **occupied enough for attacks to have somewhere to hide**, without being perpetually crowded.

The emerging tuning question is whether to replace or augment “spawn every N seconds ± jitter” with a **soft occupancy / coverage goal over time**:

- Coverage means **how many legitimate active logical connections** occupy the network across a window—not “cover all targets” or “send traffic to every node.”
- The default should be *generally busy, not constantly saturated*. Natural lulls and occasional high-roll crowding should still occur.
- The ambient director still selects valid PURPOSES and random eligible targets; target diversity should arise mainly from the purpose catalog and meaningful destination mappings.
- Maintain or measure **benign occupancy separately from hostile occupancy**. A persistent LOADER should not satisfy the ordinary-traffic coverage goal merely by staying alive.
- Use simulation/recorder evidence (active population over time, zero/one-connection stretches, overlap distribution, contention, benign service outcomes) rather than assuming a shorter fixed spawn interval solves the design problem.
- Actual coverage algorithm, desired range, smoothing window, and random process are **not yet decided**. Do not turn a soft goal into an artificial guarantee that the network never goes quiet.

**Ambient threat scheduling remains open:** either (a) classify a fraction of ordinary ambient arrivals as hostile, or (b) generate benign coverage and hostile attempts through separate stochastic processes. We want control over the *amount/mix* of ambient threat pressure without creating an obviously patterned threat signal. Two threats should be able to arrive almost together, or far apart. The Level Director should eventually be able to tune these controls independently.

## Two ambient generation recipes

### Benign

1. Randomly select a canonical PURPOSE from the current valid/weighted catalog.
2. Choose a random eligible target for that PURPOSE; derive a valid route.
3. Sample its defined normal operation(s), requested LOAD, WORK, and activity descriptions.
4. Optionally apply the existing small chance of a **benign outlier**, using shared signatures/tactics.
5. Queue the concrete connection and record its baseline/changes internally.

No advanced target prioritization or attack planning is needed to generate ordinary business traffic.

### Hostile

1. Decide to spawn **an ambient threat** (arrival process still TBD).
2. **Choose its genus first:** LOADER or INFECTOR.
3. Let the chosen genus define compatible PURPOSES/targets and the parameters it needs.
4. Select a compatible canonical PURPOSE, eligible target, and sample a **normal baseline**.
5. Compose the genus-specific attack from that baseline, including structure, timing, signature, LOAD, WORK, behavior, and (for INFECTOR) payload.
6. Validate mechanical viability, queue a normal `ConnectionSpawnPlan`, and record both the sampled baseline and the final plan.

For hostile generation **genus comes before PURPOSE choice**; benign generation simply rolls PURPOSE. Both still share the canonical purpose catalog and normal sampling rules. The genus dictates the transformation—not an undifferentiated “make it anomalous” operation.

## Genus 1 — LOADER

### Objective and player challenge

A LOADER attempts to **degrade legitimate services by consuming node LOAD while it is active**. The active pressure is meant to be obvious *when it happens*. Its difficulty comes from onset, timing, misdirection/attribution, congestion, prioritization, and the player's need to act—not from hiding the magnitude of a full attack.

Unlike an INFECTOR, LOADER success is **not** successful WORK completion. It is the actual interference caused to legitimate service while the attack runs. Killing it stops future pressure but cannot undo past disruption. A loud LOADER on an otherwise empty node might do little damage; ambient random generation should not always “solve” that for the attacker by finding the busiest node.

### Selected generation decisions

- **Attack LOAD is derived relative to the selected target node's LOAD capacity** (Option B), rather than simply multiplying the PURPOSE's sampled normal LOAD. Exact fractions/ranges are playtest tuning, not agreed values.
- Retain the sampled PURPOSE as the connection's overall claimed purpose. It can meaningfully represent functionality being abused.
- **Structure and attack pattern are independent dimensions.**
- A single-operation LOADER can begin in high-LOAD attack mode, or run normally before an OVERLOAD/SPIKING activation.
- **DELAYED appends one additional malicious operation after the complete sampled normal PURPOSE arc.** Its appended operation may itself be immediate high LOAD, OVERLOAD, or SPIKING.
- The time *before* a temporal attack's first activation is a **meaningful, variable tuning input**, not a fixed keyword delay.
- Operation kind remains READ / WRITE / EXECUTE; a suspicious activity/WORK description in the appended operation can communicate a changed phase without mutating PURPOSE or inventing a new operation kind. Exact description honesty/visibility is open.

### Composition matrix

| Structure | Immediate high LOAD | OVERLOAD | SPIKING |
|---|---|---|---|
| **Single-operation attack** | High attack LOAD from activation | Normal-demand opening, then sustained high demand | Normal-demand opening, then recurring high-demand bursts |
| **DELAYED appended attack** | Full normal PURPOSE arc, then obvious high-LOAD added operation | Full normal arc, then added operation that escalates after its own onset delay | Full normal arc, then added operation that starts recurring bursts |

Here **DELAYED is an arc-composition choice**, not a fourth competitor to OVERLOAD/SPIKING and not a separate genus. In the current code OVERLOAD and SPIKING are timed modifiers which can be scoped to a connection or operation; for an appended attack operation, **operation-scoped timing** is a natural fit so the timer does not begin during earlier benign stages. No new named “DELAYED keyword” is required just to append a stage.

**EASY / MEDIUM** from exploration described relative player difficulty, not distinct runtime types: immediate high LOAD is straightforward to identify; timed escalation and intermittent spikes complicate attribution. The word “Packet Flood” as an alternative claimed PURPOSE, and UNKNOWN/UNCATEGORIZED, remain exploratory rather than selected generation rules.

### Attack state and a general-purpose WORK rate scalar

**Selected direction:** An attacking LOADER needs an **attack-active versus not-attack-active state**, and a general-purpose, real-time adjustable **WORK rate multiplier**. Attack mode changes productive progress, not the amount of requested/allocated LOAD or the connection's original total WORK.

Rule at this design document's pre-Phase-2 baseline:

    WORK progress per second = allocated LOAD

Universal rule now implemented by the Phase 2 foundation:

    WORK progress per second = allocated LOAD × workRateMultiplier

- Normal operation defaults to **1.0×**.
- A LOADER's initial attack mode may set **0.0×**: it continues requesting/receiving LOAD and contending normally, but makes no WORK progress and therefore does not naturally complete via WORK while attack-active.
- Other positive values, e.g. 0.25×, 0.5×, 2.0×, remain available for future scaling, throttling/efficiency mechanics, or finite variants. The scalar is a **general runtime dimension**, not a hardcoded LOADER-only exemption.
- This is **different** from the current `workDelta` modifier, which changes the total WORK requirement rather than the **rate of WORK completion**. Do not silently reinterpret `workDelta`.
- Existing proportional LOAD allocation stays authoritative. Zero productive progress does not mean zero resource consumption, nor necessarily “stalled due to allocation.”
- Connection- and operation-scoped timed behaviors can now change the factor. For the Phase 2 foundation, simultaneous factors multiply, with 1× neutral and 0× dominating. Avoid building an overly broad general modifier framework ahead of later slices.

**SPIKING nuance:** Once a LOADER is in its *attack-active phase*, its WORK rate can remain 0× **during quiet intervals between spikes**. Attack-active state is distinct from “requested LOAD happens to be elevated at this instant.” The spike timer continues to progress in simulation time even while WORK progress is zero.

For temporal patterns, the **pre-attack period still needs to survive** long enough for the planned onset. It may require enough baseline WORK, or a carefully selected pre-activation progress rate, to avoid natural completion just before the attack starts. **Do not** return to calculating huge total WORK merely to fake a sustained attack after activation.

At 0×, an attack will not resolve by ordinary WORK completion unless its state changes. A player kill, an explicit end-of-attack/attacker event, or other connection termination can end it; whether ambient LOADERs require an automatic timeout is **unresolved and important for population stability**. Do not silently make every ambient LOADER immortal and thereby create irreversible accumulation.

### LOADER spawn parameters (conceptual; not all need serialized fields)

| Parameter | Responsibility |
|---|---|
| `purpose / target` | Cover identity, valid node and route, initial normal operations |
| `structure` | Single attack operation or DELAYED appended operation |
| `pattern` | Immediate sustained, OVERLOAD, SPIKING |
| `attackLoadFraction` | Desired elevated LOAD relative to target node capacity |
| `preAttackDelay` | Variable initial wait before the attack first becomes active, where applicable |
| `spikeNormalInterval` / `spikeElevatedInterval` | Temporal rhythm while SPIKING |
| `workRateMultiplier` | Effective productive WORK scaling, e.g. 1× normally and 0× attack-active |
| `exitPolicy` | How persistent LOADERs eventually end; **open design**, separate from WORK computation |

Avoid treating `attackDuration` or spike count as a required *WORK budget* when attack-active rate is zero. Those can still become constraints/tuning parameters if explicit attack termination or finite variants are later selected.

### LOADER generation viability checks

- A normal-looking pre-attack interval is genuinely normal, not already inflated to peak LOAD.
- OVERLOAD and SPIKING reach their first intended activation before a baseline operation would complete.
- Spiking timelines continue independently of WORK advancement.
- Once attack-active at 0×, LOAD is still allocated and impacts benign service.
- One active LOADER does not count as enough benign population for ambient coverage.
- A LOADER can be killed; allocation releases; the recorder and any status/ETA output do not misdescribe 0× productive progress as no LOAD.
- Natural termination and optional timeout semantics are explicit rather than accidental.

## Genus 2 — INFECTOR

### Objective and player challenge

An INFECTOR attempts to **deliver a typed infection**, generally by successfully completing a carrier operation. The infection remains after the carrier retires and presents a new problem (e.g. Phantom LOAD, Blackout, or Spawner). Killing the carrier *before* delivery can prevent the pending infection; killing it afterward does not clean the node.

An INFECTOR's carrier is typically designed to resemble a compatible benign PURPOSE. Its anomaly signatures are **investigative clues** rather than the essence of the attack.

### INFECTOR spawn inputs

| Parameter | Responsibility |
|---|---|
| Infection type / payload parameters | What happens on successful delivery; payload is independent of carrier LOAD |
| Compatible PURPOSE / valid target | Which legitimate operation(s) may carry this payload |
| Structure | Existing purpose arc with delivery, or DELAYED append of one malicious delivery operation |
| Evidence signature | High LOAD, low LOAD, operation deviation, WORK-only duration deviation, potentially rare no-anomaly |
| Signature magnitude / placement | Where the mutation occurs and how detectable it may be |
| Delivery window | The time the player has before delivery in nominal uncongested execution |

A high-LOAD carrier signature **must not accidentally shrink the investigation window** by leaving WORK unchanged. Generate LOAD and supporting WORK with intentional delivery timing. This is a *different* reason to change total WORK than LOADER persistence, now served by a 0× attack rate.

**WORK-only deviation remains important and distinct:** normal-looking requested LOAD, but abnormally large WORK and hence an unusually long nominal duration. The player notices “Why is this still running?” rather than high consumption. Keep it **rare, not removed**, at current introductory tuning. Actual slowdown from allocation contention must not automatically be treated as evidence of malicious WORK.

**Working early INFECTOR anomaly weights (proposed, not yet implemented):**

- High LOAD: **65%**
- Low LOAD: **10%**
- Operation deviation: **15%**
- WORK-only deviation: **10%**

A subtle carrier with *no anomaly* is a future/rare case requiring other plausible detection channels; do not make the early game rely on evidence the player cannot obtain. Legitimate **benign outliers** must remain possible so deviation ≠ confirmed hostility.

**DELAYED applies to INFECTOR too:** generate and retain the normal PURPOSE arc, then append a malicious delivery operation. The additional operation may carry a strange activity description; ordinary READ/WRITE/EXECUTE and stable claimed PURPOSE are sufficient for now. Avoid automatically changing PURPOSE or leaking hostile identity in inspection.

Unlike a sustained LOADER, an INFECTOR must advance toward completion: the 0× attack-active rate is not its default delivery mechanic.


### Keyword idea: SIGNALING (one-shot completion tell)

Preserved from [PR #127](https://github.com/abeering/uptime-game/pull/127), reconciled December 1, 2026. This is outside the accepted Small baseline; it does not alter current signatures, threat windows, service danger or departure presentation.

**Exploratory; not an implemented behavior or an implementation request.** An operation delivering a negative completion effect (for example, an INFECTOR installing an infection) would briefly spike its **requested LOAD exactly once** near the end of its WORK—illustratively at about **99% completion**, with the threshold, magnitude, and duration tunable—then finish and apply its effect through ordinary completion. This is not a repeated high/low cycle or a sustained attack, and the spike does not replace or trigger early delivery.

**Player-facing intent: "I just did something bad."** This would be a fleeting, consequence-adjacent tell, not an actionable warning or a new interception window. Even if the burst begins slightly before success, its intended reading is at or just after the harmful act, perhaps only caught by someone watching the network. It need not appear on every hostile operation.

**Vocabulary distinction:** Existing `SPIKING` repeats brief elevated-demand windows, `OVERLOAD` escalates and stays elevated, and `WAVING` smoothly oscillates. Working-name `SIGNALING` is a **single completion-linked burst**. It is neither a threat genus nor an automatic proof of hostility.

**Open:** Exact trigger relative to successful completion/effect; ensuring visibility when 99%→100% and connection retirement occur in one simulation step; whether the real LOAD spike should change allocation/WORK timing; preventing an interrupted or failed delivery from falsely signaling success; and possible benign lookalikes. Naming and implementation remain undecided.

## Investigation and fiction boundaries

The player should be able to compare observed LOAD and *nominal duration* with expected behavior for the claimed PURPOSE. A typical-range comparison may eventually appear in verbose inspection, in a separate service reference, or through optional difficulty assistance. **Not yet decided**; no new command or classifier is authorized by this document.

Separately, UNKNOWN/UNCATEGORIZED might represent genuinely unrecognized legitimate activity or incomplete classification and should not become an automatic threat marker. Independent classification, probes, logs, tracing, node scanning, and richer source evidence are future ideas rather than prerequisites for this generator.

PURPOSE is useful because legitimate traffic usually behaves consistently with it; attackers exploit or imitate that consistency. Activity descriptions and operation history may communicate the malicious phase, but should not replace actual simulated evidence.

## Design baseline versus selected direction (historical)

At this document's original review baseline, Connections code already had:

- A seeded `ConnectionTrafficDirector` generating six ecommerce purpose templates, with sampled normal LOAD and independent WORK, plus a single 13.5 ± 1.5 second ambient arrival schedule, hostile chance, and LOADER/DELIVERY objective roll.
- High/low LOAD, WORK, and operation mutations; benign outliers; OVERLOAD and SPIKING behaviors; manual delayed threat profiles; typed infection-delivery effects and persistent node infections.
- A `ConnectionSpawnPlan` → `SimulationHost` execution path, proportional target-node allocation, operation arcs, and a run recorder storing original and final values and internal generation decisions.
- `kill`, `inspect` / `inspect -v`, and basic node cleaning; the current inspector does not show a canonical-purpose baseline or work-rate scaling.

**Not yet implemented at that review baseline** (Phase 1 ambient scheduling and Phase 2 WORK rate have since landed):

- Occupancy/coverage-aware benign ambient generation; independently tunable benign/threat opportunity streams if chosen.
- Objective-aware LOADER composition with capacity-relative attack strength, variable onset, DELAYED appended attack, and an attack-active state that changes productive WORK rate.
- A general **WORK rate multiplier** in allocator/progress semantics.
- INFECTOR composition with intentional delivery windows, the proposed weighted anomaly mix, and optional DELAYED appended delivery.
- An actual Connections Level Director that tunes ambient parameters or owns coordinated attack events.

Implementations must continue to respect the *working branch's actual code and scene*. Existing legacy Threats/Traffic/Behavior documents explain implemented slices or older proposals; they are not automatically updated to this new design.

## Historical Codex sequence (retained for provenance)

The original A–D sequence below is no longer an implementation queue: objective-aware LOADER/INFECTOR generation and WORK-rate support landed; independent business demand superseded population-responsive scheduling. Existing methods, timing and scene tuning remain authoritative. Preserve the rationale without rebuilding completed phases or restoring the old controller.

**A. Population/coverage baseline.** Read the latest director/scene and recorder; instrument and tune time-weighted benign active counts, overlaps, and gaps. Explore a *soft target* approach, not guaranteed node coverage. Preserve randomness, allow lulls/high rolls, and avoid counting persistent threats as benign background. Keep adversary orchestration out of the Traffic Director.

**B. WORK-rate foundation.** Add a general effective per-operation/connection WORK rate scalar (default 1×); scale productive progress after LOAD allocation while leaving demanded/allocated LOAD, total WORK, and `workDelta` meaning unchanged. Test 0×, positive values, mid-operation transitions, operation scope, zero allocation, completion, kill, and recorder/inspect correctness.

**C. Objective-aware LOADERs.** Compose immediate, OVERLOAD, and SPIKING attack patterns, plus DELAYED appended variants, with capacity-relative peak LOAD, varied initial time-to-attack, explicit attack-active state, and a 0× attack productive-rate default. Test all six structural combinations and pending-onset viability. Define or consciously defer an ambient-LOADER exit policy instead of allowing unbounded accumulation accidentally.

**D. INFECTOR timing and signatures.** Choose payload and compatible PURPOSE; preserve nominal delivery opportunity when mutating carrier LOAD, support rare WORK-only long-duration anomalies and the proposed signature weights, and add DELAYED appended deliveries. Preserve benign outliers and evidence ambiguity.

Throughout: retain seeded determinism, stable purpose baselines, source/target validity, accurate recorded normal-vs-final plans, actual Network Health consequences, and manually invokable witnesses. **No mandatory new ThreatDirector; no coordinated campaign logic in the ambient director.** The Level Director can later tune ambient parameters, turn ambient off, and supply intentional overlapping spawn plans.

## Original playtest questions and later status

Questions 1–3 are historical implementation choices: independent demand and a separate hostile clock were selected, and ambient LOADERs withdraw after their authored attack duration. Their pacing remains tunable. Questions 4–8 retain future design value, but logs/Probe and intentional delivery-window generation now exist; those are not missing systems. No particular weight, keyword or new genus is approved here.

1. **Population control:** soft occupancy target, adaptive arrival rate, rolling window, or another randomized controller? What active-count distribution actually feels busy rather than crowded?
2. **Hostile opportunity scheduling:** roll threat as part of ambient arrivals or maintain a separate tunable stochastic stream? Ensure near-simultaneous threats and long gaps remain possible.
3. **LOADER lifetime:** Do ambient permanent 0× attacks need a finite termination/recovery mechanism, attacker-initiated exit, or just an explicit policy in the Level Director? What prevents unattended attacks accumulating without meaningful play?
4. **Temporal variety:** weights for immediate/OVERLOAD/SPIKING and DELAYED, onset-delay ranges, peak capacity fractions, and the minimum useful number of spikes.
5. **WORK rate semantics:** Phase 2 now uses multiplicative scoped factors and shows `WORK PAUSED` / `ETA PAUSED` at 0× with positive LOAD. Future attack-state priority and deeper player explanation remain open.
6. **INFECTOR delivery timing:** how long should baseline and anomalous carriers take, and where should an appended delivery operation fit in that window?
7. **PURPOSE / information evolution:** how disguise sophistication varies across levels, villains, and individual encounters; how actual benign PURPOSE frequency affects cover; future node types, unknown/unclassified behavior, reference baselines, logs/probes/trace, and degree of trustworthy activity descriptions.
8. **Future genera:** THROTTLER, TUNNELER, other attackers—are they distinct objectives, tactics, payloads, or attack surfaces?

## Future genera are possibilities, not scope

LOADER and INFECTOR are the first two *genera*, not a complete hostile taxonomy. Later objectives may impair productive work without consuming equivalent LOAD (a possible **THROTTLER**), establish a new route/access surface (possible **TUNNELER**), or behave in ways we have not named. A new genus should pose a **meaningfully different player problem**, not merely relabel an anomaly or the same attack at another magnitude.

Coordinated or multi-surface campaigns belong to future Level Director design. They should be able to reuse genus-specific connection composition without making the ambient Traffic Director “smart.”

A separate [attack-surface and anomaly brainstorm](connections-attack-surface-and-anomaly-brainstorm.md) collects possible new **network objects, interaction requirements, and behavioral keywords**, including LINK PARASITES, ACCESS LEASES, CIRCUITS, SIEGES, PASS-THROUGH, and REVERSING. These are not automatically additional LOADER/INFECTOR genera or ambient hostile-generation recipes; they remain unselected design exploration.

## Related sources

- [Connections Current State](Current_State.md) — working baseline and code authority.
- [Purpose & Anomaly Generation V0](connections-purpose-anomaly-generation-v0.md) — current canonical PURPOSE profiles and implemented anomaly handling.
- [Threats V0](connections-threats-v0.md) — earlier threat slices, operation delivery, and LOAD keyword provenance.
- [Behavior Foundation](connections-behavior-foundation-v0.md) — effective WORK/LOAD and implemented timed modifier semantics.
- [Infections V0](connections-infections-v0.md) — node payloads, application, and removal.
- [Network Health V0](connections-network-health-v0.md) — real service degradation consequences.
- [Run Recorder V0](connections-run-recorder-v0.md) — generation provenance, snapshots, and marks.
- [Threat Investigation Ideas](connections-threat-investigation-ideas.md) — investigative tooling proposals, not an implementation contract.
- [Shared Uptime Design](../Design/Uptime_Design.md) — broader game/Level Director direction.
