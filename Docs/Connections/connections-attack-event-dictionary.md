# Uptime — Connections: Attack Event Dictionary

**Working draft, December 10, 2026.** An expandable design catalogue, not an implementation backlog, runtime schema, hacker-profile specification or balance contract. The first implementation commission is Attack Events V0; everything else here is an idea to evaluate. Packet is out of scope.

## 1. Purpose

An expert operator who knows every mechanic should still encounter situations they have not solved. Attack events create depth through the relationships between familiar activities: timing, shared targets, conditional openings, persistent footholds, competing demands on tools, topology, business context and incomplete information.

The dictionary is organized by **the tactical relationship and player decision**, not by the type of entity that happens to deliver the attack. A Worm that creates BACKDOOR followed by an INFECTOR, a subtle INFECTOR that installs BACKDOOR while another INFECTOR is already working, and an attack that exploits a pre-existing BACKDOOR infection are all variations on the same underlying pattern. Their openings, evidence and counterplay differ substantially.

Aim for coverage of the interesting interactions available in the mechanics, not every Cartesian product of keywords. If two variants create the same observable situation and decision, they may be interchangeable parameters. If a variant changes when the player can intervene, what they know, or what their response costs, it merits separate treatment even if it uses exactly the same entities.

### Design boundaries

- Keep entity mechanics and simulation outcomes authoritative. An event requests ordinary activities and observes what really happened; it does not fabricate infection, condition, interception, Integrity or connection outcomes.
- Events can be beneficial to a skilled defender. A coordinated formation might be easier to contain efficiently than independent arrivals. Do not equate complexity with a guaranteed higher loss rate.
- Provide a recognizable tell, meaningful response opportunity and a retrospectively understandable causal path. Not every attack needs overt LOAD; not every subtle attack needs mandatory LOGS auditing.
- Some openings can be prevented; some merely warn; some may already have succeeded. Make those differences intentional. An interrupted opening must not automatically trigger a worse attack unless that is a deliberate and learnable variant.
- Account for actual emitted participants and descendants. A two-part event is not automatically equivalent to one ambient threat. Bound fan-out; preserve quiet periods and readable edges.
- Never assume a condition, temporary defense or tool cooldown exists merely because it was requested. Revalidate against actual state. No hidden immunity, forced success, magic routes or dynamic difficulty punishment for good play.
- SCAN JAMMED is primarily low-stakes Worm noise and occasional friction. Do not build a whole adversary strategy around making an eight-second jam more oppressive. CLEAN LOCKED offers a different and potentially more consequential interaction because it postpones remediation.

## 2. Vocabulary and composition axes

**Event family**: reusable relationship between activities that creates a recognizable player decision. **Recipe**: a concrete combination that instantiates a family. **Variant**: alternate parameters, opening or delivery path that changes the encounter. **Instance**: one sampled execution with actual participants and outcomes. **Hacker profile**: future preferences over families, variants, strength, frequency and style. These are design terms, not required classes.

| Axis | Illustrative choices |
| --- | --- |
| Opening / delivery path | Direct ordinary hostile connection; Port Scan; Worm outbreak; direct Payload; Payload Launcher; persistent infection; direct or carrier-delivered Duel; existing network state |
| Relationship | Simultaneous; correlated timing; staggered; sequential; after real success; after real interruption; exploit existing state; one action enables another; fallback; competing responses |
| Target relationship | Same destination; same route; shared prefix; diverging routes; different ingress to one target; neighboring nodes; unrelated distant targets; compromised path; business-critical service |
| Cover / evidence | Overt LOAD; plausible PURPOSE; destination mismatch; ordinary-looking WORK; delayed arc; correlated rhythm; suspicious earned LOGS; identity behavior; visible condition; actual contextual clue |
| Consequence | Persistent infection; temporary condition; LOAD contention; service interruption; Integrity loss through existing rules; new independently defendable hostile entity; Duel; pressure on the operator's attention |
| Conditionality | None; target reached; effect applied; actual delivery completed; attack killed/canceled; existing condition active; infection still resident; tool state; actual business demand; outcome of Duel |
| Tempo / magnitude | Participant count; onset, gap and overlap; lifetime; arrival alignment; cover difficulty; effect kind; propagation budget; optional follow-up |
| Defender's meaningful choice | Observe; inspect; LOGS; PROBE; KILL; INTERCEPT; ISOLATE; SCAN; CLEAN; OVERCLOCK; CACHE/API policy; concede or contest Duel; sacrifice legitimate traffic; defer action |
| Presentation | Existing network behavior and statuses; honest sparse hacker message; no event banner; optional teaching variant with explicit framing |

### Status labels used below

- **V0** — family or variant in the first Codex commission (not yet implemented by this draft).
- **Existing** — already present as an independent mechanic or bounded compound outcome; included to document the vocabulary and avoid reimplementing it.
- **Compose** — proposed coordination using existing mechanics. May need target/timing/generation/recorder seams; not a claim that the exact recipe already executes.
- **Extend** — needs a new delivery mapping, hook, policy or behavior, or an explicitly changed mechanic. Discuss separately before implementation.

Names are provisional internal design labels, not necessarily player-visible terminology. IDs are stable catalogue handles only. Most recipes can share one family implementation or be expressed as combinations of families; no one-class-per-row requirement.

## 3. Event families and candidate recipes

### A — Formations, trajectory and interception

**Decision:** read movement, predict where a strike will become actionable and use a defense economically. Payloads currently announce their final hop in red; intermediate hops are orange. The node-wide interceptor can catch multiple final arrivals during its window at a single LOAD cost. Per-node cooldown and the existing final-hop timing matter. Isolation is not interception. Duplicate Phantom LOAD delivery is not a second guaranteed strike.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| A01 Convergence | Two Payloads share route and destination, arrive close together; one broad interception rewards recognizing the pair. | V0 |
| A02 Divergence | Share an initial route, then split to different destinations. Read the fork and defend two nodes or prioritize one. | V0 |
| A03 Staggered formation | Same destination, deliberate offset; waiting can catch both where early activation catches one. Keep a viable common window. | V0 |
| A04 Pincer | Different origins converge on one destination. The relationship is discovered later than A01; one broad interception remains efficient. | Compose |
| A05 Crossing paths | Two genuine Payloads appear on unrelated or intersecting paths, with one still orange while the other turns red. Identify actual final approaches rather than reacting to every nearby object. | Compose |
| A06 Split-and-rejoin | Two real legal routes differ for part of the journey but converge in time at one node; topology must genuinely support them. | Compose |
| A07 Launcher formation | Two killable Payload Launcher carriers produce a paired formation only if both complete; stopping one changes the remaining interception problem. Requires legal matching launch destinations/routes beyond the current fixed launcher fixture. | Extend |
| A08 Mixed origin | A direct Payload and a launcher- or Payload-Spawner-produced Payload converge or diverge. One has an upstream preventable source, the other is already in flight. | Compose/Extend (depends on launch-target control) |
| A09 Two waves | Distinct later formation after the first; choose between a common catch window or enough time for cooldown recovery. More punitive cooldown traps are a separate design, not V0. | Compose |

**Parameters:** participant count, shared-prefix length, convergence vs divergence, origin, legal route, correlated intermediate-hop timing, final-arrival spread, visual density. Early versions use two participants, not an arbitrary swarm.

### B — Foothold exploitation / BACKDOOR

**Decision:** recognize that a previous success changes the danger of ordinary-looking future activity; prevent setup, kill a carrier, or remediate a foothold. BACKDOOR doubles eligible INFECTOR WORK rate at an affected actual target, not requested LOAD; timed condition and persistent infection do not stack. PID-Select CLEAN removes a persistent infection, not the timed Worm condition. Actual operation routing can change the destination: a CACHE-routed READ elsewhere must not magically receive the originally intended node's effect.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| B01 Worm opening | BACKDOOR Worm reaches an intended target, then a matched INFECTOR follows. Preventing target entry abandons follow-up. | V0 |
| B02 Subtle foothold delivery | A credible INFECTOR delivers persistent BACKDOOR; another carrier targets that node after successful delivery. The first threat's apparent harmlessness conceals the setup. | Compose |
| B03 Mid-flight acceleration | BACKDOOR-delivery carrier and a second INFECTOR overlap. If the setup succeeds, an already-active eligible carrier suddenly accelerates. Kill either to change the outcome. | Compose |
| B04 Visible installer / credible finisher | Overt BACKDOOR installer distracts from a plausible second carrier. Acceleration, not just LOAD, may become a useful tell. | Compose |
| B05 Credible installer / overt finisher | Subtle installer finishes before an obvious INFECTOR appears. Scan/CLEAN of the apparently healthy node could remove the speed advantage. | Compose |
| B06 Existing foothold | Sample an actual persistent BACKDOOR already installed by ambient traffic; exploit it without spawning another installer. If cleaned before dispatch, explicitly abandon or downgrade. | Compose |
| B07 Expiring window | Timed condition exists but is close to expiry; an INFECTOR starts normally, accelerates only while the condition exists. Reward observing the timer instead of assuming the entire arc is accelerated. | Compose |
| B08 Refresh | A new ordinary BACKDOOR Worm entry refreshes an existing condition while eligible carriers are present. Refresh extends time, never stacks speed. | Compose |
| B09 Multiple infected destinations | One Worm reaches multiple nodes; two follow-ups target separately confirmed entries. Containment can prevent one branch without invalidating the other. Cap follow-ups. | Compose |
| B10 Durable fallback | Deliver persistent BACKDOOR during the temporary condition, maintaining acceleration after the Worm condition expires; cleaning removes only the persistent source. The existing nonstacking rule holds. | Compose |
| B11 Route-dependent window | An eligible multi-operation INFECTOR traverses targets with different BACKDOOR state; its real operation routing, speed and ETA expose the difference. No invented target override. | Compose (verify current eligibility/routing semantics) |
| B12 Delayed delivery acceleration | Keep preparatory operations normal and accelerate only the final delivery operation. More covert than all-operation BACKDOOR; separate proposed effect-scope variant. | Extend |

**Parameters:** setup surface, condition vs persistent source, relative arrival and completion timing, prerequisite exactness, target coverage, cover on each carrier, follow-up count, effect remaining lifetime, abandonment or ordinary unaccelerated fallback policy. B02–B05 do not need four different event systems.

### C — Remediation denial / lockdown

**Decision:** prevent infection, clean before lock, decide whether to wait or work elsewhere, and return before secondary consequences accumulate. The existing Surprise/Duel outcome *Breach & Lockdown* attempts an infection and applies a 15-second CLEAN LOCKED condition. The lock can exist even when installation is rejected; it blocks new CLEAN attempts, not a session already in progress. SCAN remains distinct. Do not make the status itself a diagnosis.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| C01 Breach & Lockdown | Duel loss applies infection plus timed CLEAN LOCKED to its target. Prevent the Duel, win it, or deal with the delayed cleanup. | Existing |
| C02 Lockdown delivery | An INFECTOR's successful delivery attempts infection plus CLEAN LOCKED, reusing the compound consequence instead of requiring a Duel. Particularly interesting as a named attack recipe. Define whether lock survives duplicate infection rejection; existing Duel behavior is yes. | Extend (delivery mapping) |
| C03 Lock then infect | A separate lock-producing carrier/effect precedes an INFECTOR or Payload. The first creates a real remediation restriction; prevent the later strike or prepare to wait. | Extend (independent lock delivery) |
| C04 Infect then lock | Install an infection, allow a short opportunity to begin CLEAN, then apply the lock. A CLEAN already underway can still finish; speed and foresight matter. | Extend |
| C05 Lock existing foothold | Target a node with real resident infection and apply a lock without reinfection. Existing knowledge determines urgency. | Extend (targeted lock delivery) |
| C06 Protected Spawner | Infection+lock package uses connection Spawner or Payload Spawner; tune cadence and lock duration so the first child is sometimes a relevant consequence, not an automatic one. | Extend (recipe/potency mapping) |
| C07 Protected BACKDOOR | Persistent BACKDOOR plus lock; follow-up INFECTOR benefits while remediation is deferred. No extra WORK multiplier. | Extend (compound pathway) |
| C08 Lock elsewhere | A genuine lockdown at one node draws concern while a separate attack targets another. The lock need not indicate infection if the actual installation was rejected. | Compose/Extend |
| C09 Diagnostic friction | Ordinary SCAN JAMMED Worm crosses a recently infected node; the player can still CLEAN blindly or wait. Use sparingly; no artificial PROBE denial or extended blanket tool lock. | Compose |

**Parameters:** infected kind, delivery path, lock timing, lock duration, previous knowledge, existing CLEAN session, whether lock is independently applied, secondary activity/cadence. A single compound-effect recipe can support multiple delivery paths once those mappings exist.

### D — Reconnaissance, evidence and suspicion

**Decision:** use context to decide which credible connections deserve attention. PORT SCANNED is information, not damage or proof of a subsequent attack. Existing Recon V0 preselects a follow-up and schedules it after resolution (even a kill); that behavior is intentionally revisitable. LOGS entries are earned by WORK, and not guaranteed to contain clues.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| D01 Recon only | Port Scan completes with no follow-up. The status creates concern without giving certainty. | Existing / V0 |
| D02 Overt follow-up | Target-matched obvious INFECTOR after reconnaissance. Reinforce the contextual relationship for new operators. | V0 |
| D03 Credible follow-up | Target-matched relatively normal-looking INFECTOR after reconnaissance. Inspect, LOGS or PROBE become worthwhile. | V0 |
| D04 Interrupted scout | Killed reconnaissance may abandon the attack or proceed anyway, depending on the sampled tactic; existing post-resolution delay can advance the latter. | V0 |
| D05 Quiet reconnaissance | PORT SCANNED from a Worm rather than a killable connection; follow-up only at a node actually reached. Different opening, same contextual suspicion. | Compose |
| D06 Scanned but legitimate | A real business connection arrives at the scanned node during the warning. It must remain benign; a contextual clue should not become a universal kill instruction. Use actual demand, not fabricated benign work. | Compose (context) |
| D07 Scanned cluster | Several legitimate and one credible hostile connection share a scanned destination; the player decides which to investigate with limited time. | Compose (context) |
| D08 Misdirected attention | Scout genuinely visits A while a later unrelated hostile targets B. This is distraction, not a false PORT SCANNED status. Preserve a legitimate tell at B. | Compose |
| D09 Delayed follow-up | A credible later attacker appears after the condition has expired. Longer contextual memory matters; the delay must not make all quiet periods suspicious. | Compose |
| D10 Cover discrepancy | Scanned target receives a plausible PURPOSE aimed at the wrong allowed destination. Different evidence from LOAD; route validity and the PR #157 mismatch contract remain authoritative. | Compose |
| D11 Evidence emerges | Plausible preparatory operation and earned suspicious LOGS followed by a DELAYED abnormal operation. Choosing to investigate early offers an advantage, but ordinary generated LOGS need not guarantee a clue. | Compose |

**Parameters:** scan source, success/interrupt policy, target relation, timing after resolution, follow-up probability, cover profile, LOGS density/difficulty, ordinary business overlap. The long-term goal is suspicion proportional to evidence, not mechanically audit every arrival.

### E — Distraction and divided attention

**Decision:** distinguish the most visible symptom from the most consequential threat. The conspicuous participant remains a real threat or operational cost, not a decorative fake. Success at the distraction does not erase the independently dispatched main action.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| E01 Loud / quiet | Overt LOADER at A, credible INFECTOR at B. Decide whether to relieve congestion immediately or investigate elsewhere. | Compose |
| E02 Payload diversion | Red Payload approach overlaps a killable carrier's delivery window elsewhere. Use two tools quickly or accept a consequence. | Compose |
| E03 Worm diversion | Visible Worm propagation competes with an INFECTOR or Payload elsewhere; isolation has business cost, and containing one surface cannot solve the other. | Compose |
| E04 Delayed reveal | Two credible connections, one becomes overt early and the other later. Investigating both early can outperform reacting only to symptoms. | Compose |
| E05 Same-node crisis | LOADER or existing Phantom LOAD and a Payload approach target one node. INTERCEPT adds real defensive LOAD; consider killing load first, then intercepting. | Compose |
| E06 Visible side / quiet critical | Pressure appears on a noncritical node while a credible threat targets a damaged or critical node. Rank consequences rather than blip density. | Compose |
| E07 Recovery distraction | New attack occurs elsewhere while the operator is scanning or cleaning a genuinely compromised node. Respect tool concurrency and completion rules. | Compose |
| E08 False alarm without false state | A legitimate outlier and credible hostile coincide. No invented benign outliers or classification changes; the event may select context when actual outlier exists. | Compose (context) |
| E09 Change of focus | Pending Duel countdown and a visible network problem overlap. If simulation is configured to continue during the Duel, the operator may need to prepare the network or concede the race. | Compose |

**Parameters:** primary vs secondary consequence, onset order, location separation, overlap, cover asymmetry, whether second action depends on the first or remains independent. Distraction is a relation across several other families, not necessarily its own scheduler.

### F — LOAD and capacity pressure

**Decision:** diagnose the source of real contention, choose which capacity to free and when to spend OVERCLOCK or sacrifice traffic. Existing LOADERs request excess nonproductive LOAD while retaining productive WORK; ordinary allocation rules apply. Severe sustained overload and successful infection deliveries can damage Integrity. Do not count visual load spikes as direct damage unless the host actually applies the existing effect.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| F01 Paired LOADERs | Two individually manageable LOADERs target one service and jointly cause congestion; killing either may be sufficient. | Compose |
| F02 Synchronized waves | Multiple compatible SPIKING/WAVING/OVERLOAD rhythms align temporarily, creating a recognizable correlated pattern. Relief from one changes the sum. | Compose |
| F03 Alternating waves | Two temporal LOADERs alternate excess demand so pressure persists despite quiet intervals on individual connections. Avoid automatically guaranteeing an Integrity strike. | Compose |
| F04 Phantom + LOADER | Real Phantom LOAD infection reduces available capacity; a later LOADER pushes the node toward severe overload. Clean resident cause or kill active cause. | Compose |
| F05 Phantom first / LOADER already present | An INFECTOR or Payload installs Phantom LOAD during existing contention. Network symptoms worsen after the carrier retires; repeated KILL may not solve the problem. | Compose |
| F06 Defense cost conflict | Payload targets a node near saturation. INTERCEPT consumes defensive LOAD, so saving it can cause real business degradation. An overclock or prior kill may help. | Compose |
| F07 Multi-node pressure | Two moderate LOADERs on distinct nodes pressure the global OVERCLOCK decision. Kill one, overclock one, or sacrifice nonimportant service selectively. | Compose |
| F08 Recovery-window pressure | A later ordinary threat appears during or after OVERCLOCK's temporary benefit. Read actual capacity and expiry, not a forced state change or automatic counter to activation. | Compose |
| F09 Contention anti-synergy | LOADER competes with a same-target INFECTOR; killing the LOADER can free capacity for the INFECTOR. This makes order of kills meaningful; never give hostile LOAD priority to guarantee synergy. | Compose |
| F10 Productive-work race | OVERCLOCK or removal of benign competitors can accelerate an eligible hostile alongside legitimate work. This is a systemic tradeoff, not a new malicious overclock effect. | Compose (context) |
| F11 Brief completion tell | A one-shot SIGNALING LOAD spike announces imminent negative effect; combine with existing visible pressure so the player can identify the cause afterward. SIGNALING remains an unimplemented keyword idea. | Extend |

**Parameters:** target capacity, real baseline/infection/defense demand, amplitude, phase, onset, durations, actual WORK and deadline, overlap with business load. Same-target pressure can slow the attack itself. Let this happen; do not assume every combination is stronger.

### G — Identity, shared evidence and tool economics

**Decision:** determine which connection is actionable and allocate the limited PROBE window to the most useful edge. Existing HOPPING, REACTIVE and MASKED are distinct identity modes. MASKED shows `??` until PROBE temporarily reveals the real ID; do not grant ordinary commands fabricated IDs or stack mutually exclusive identity modes. PROBE truthfully classifies its eligible connections; it does not expose Payload routes or automatically reveal infection state.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| G01 Shared-edge masks | Two MASKED carriers share an edge; one PROBE can expose both canonical identities. Reward link selection and multi-KILL. | Compose |
| G02 Separated masks | MASKED carriers on unrelated edges require a priority decision around the global PROBE cooldown. Provide other valid clues or time to act; avoid unavoidable two-edge identity traps. | Compose |
| G03 Mixed identity | One HOPPING and one MASKED attacker: players track changing alias versus absent identity using existing tools. | Compose |
| G04 Reactive diversion | A REACTIVE carrier and another threat overlap; actual failed/stale command interactions follow existing REACTIVE behavior, while the other advances normally. | Compose |
| G05 Probe reuse | Related carriers arrive through an already-probed link within its active interval, letting an attentive operator catch both. May reward proactive tool deployment. | Compose |
| G06 Probe cooldown tension | A genuinely threatening overt/identity carrier invites early PROBE; a credible threat appears later on another edge. Fixed sampled timing is preferred to directly punishing tool use. | Compose |
| G07 Shared cover, differing behavior | Two connections claim the same PURPOSE but disagree in expected route, operation or LOAD behavior. One or both may be hostile; use truthful evidence, not a guaranteed benign/hostile pair. | Compose |
| G08 Correlated ordinary behavior | Several individually plausible hostile carriers exhibit a shared temporal pattern or unusual target relation. Correlation gives a reason to inspect even if no individual threshold is obvious. | Compose |
| G09 Masked mismatch | A MASKED INFECTOR also has intentional destination mismatch. Observation identifies the problem; PROBE provides addressability. Existing PR #157 supports coexistence of these dimensions on one carrier. Pair with another activity only when useful. | Existing ingredients / Compose |
| G10 Logs timing | BACKDOOR or altered contention causes two superficially similar carriers to earn LOGS at different rates. Evidence is truthful and WORK-driven. Investigate before a later operation completes. | Compose |

**Parameters:** identity mode per participant, edge sharing, temporal overlap, evidence timing, operation destination, relative credibility, whether alternative addressability exists. Avoid converting limited PROBE into a hard mandatory lock with no other meaningful response.

### H — Propagation, containment and isolation

**Decision:** choose a containment point in the actual graph, account for legitimate service interruption and understand what can no longer be undone. Worms claim nodes once per outbreak, branch according to existing seeded rules, apply Conditions at full entry, and can be stopped by isolation before or during entry. Already departed sibling branches and applied Conditions survive appropriate containment. Isolation does not destroy Payloads.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| H01 Fork | One Worm reaches a junction and naturally branches. Isolating the junction before departure prevents more branches; later isolation saves only what is still containable. | Existing behavior / Compose (intentional context) |
| H02 Opposite ingress | Two small Worm outbreaks enter from different eligible external nodes. Choose where containment has the highest remaining value; cap total propagation. | Compose |
| H03 Mixed-condition outbreaks | One BACKDOOR Worm and one SCAN JAMMED or PORT SCANNED Worm. Different statuses matter differently; don't treat every Worm as equally dangerous. | Compose |
| H04 Worm + Payload crossing | A Worm and a Payload use related topology. Isolation can contain the Worm but the Payload still needs interception; one command is not universal defense. | Compose |
| H05 Worm + carrier | A Worm's path includes infrastructure carrying active legitimate and hostile connections. Isolation can cancel both, but may be too expensive when important service is active. | Compose (context) |
| H06 Late branch | A first outbreak ends; a previously departed sibling is still active, or a later distinct outbreak arrives. A visible clean node is not proof the entire incident is over. Do not invent surviving branches. | Compose |
| H07 Isolation recovery | A previously planned second participant encounters a temporarily isolated node. Ordinary routing/availability rules may cancel it; the event does not wait indefinitely or grant immunity. An early containment choice can genuinely defeat multiple participants. | Compose |
| H08 Condition as noise | A small, low-fan-out SCAN JAMMED or PORT SCANNED Worm adds incidental investigative friction to another event without being the decisive mechanic. | Compose |

**Parameters:** origin, legal branch options, actual reach, propagation budget, effect, relative start times, legitimate route importance, isolation opportunity. Do not force a specific Worm branch to succeed just because the recipe would be interesting.

### I — Persistent sources, multiplication and launch chains

**Decision:** determine when to stop symptoms and when to remove the source. A persistent infection can outlive the carrier that installed it. Connection Spawner and Payload Spawner produce real independently operating descendants. CLEAN stops future child attempts from the removed source, not children already dispatched. Respect each source's child-kind and route restrictions; no infinite event recursion.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| I01 Connection Spawner opening | Installer delivers a Spawner; later independently generated hostile children emerge. Identify and CLEAN the root instead of repeatedly killing symptoms. | Existing |
| I02 Payload Spawner opening | Installer delivers Payload Spawner; periodic one-hop red approaches originate internally. Intercept buys time; source removal changes future pressure. | Existing |
| I03 Paired sources | Two installers establish separate legitimate infection types at the same or different nodes, where allowed. Choosing which source to remove matters. | Compose |
| I04 Backdoor-assisted spawning | A genuine BACKDOOR at a child destination speeds an eligible connection Spawner's INFECTOR. The event may establish one of these ingredients while sampling an existing other one. | Compose |
| I05 Spawner plus formation | A known actual Payload Spawner child is paired with a second independent Payload. Correlate a legal planned arrival without suppressing the source's normal cadence. | Compose/Extend (precise scheduling seams) |
| I06 Source protection | A Spawner is paired with an overt LOADER, Worm or separate diversion to postpone investigation. CLEAN is still available unless a real lock exists. | Compose |
| I07 Launch relay | A killable Payload Launcher emits an internal Payload; another carrier or formation overlaps the resulting approach. Stop the upstream launcher or handle the later entity. | Compose (existing launcher mapping) |
| I08 Missed opener | An installed Spawner's first child causes a second real infection, potentially another allowed source. Count actual lineage and cap any extra event-owned follow-up. | Existing potential / Compose (bounded event) |
| I09 After-clean residual | A second attack is scheduled only if the operator cleans a source while descendants remain. Existing descendants continue, with no magical resurrection. Any new on-clean attack trigger is a separate design extension; don't punish remediation automatically. | Compose for residual children; Extend for new on-clean trigger |

**Parameters:** source kind, target, cadence, child pool, descendant budget, previous infection knowledge, concurrent diversion, remaining children. A condition or source can be deliberately exploited later by a different event without owning it forever.

### J — Outage, route dependence and cascading consequences

**Decision:** save the infrastructure that carries the most important service, not simply the currently busiest node. Blackout, service interruption, operation routing, CACHE, API allocation and permanent Integrity damage already interact. Blackout and isolation use ordinary route availability/cancellation rules. A Blackout can cancel hostile connections too; an event cannot bypass it to force a follow-up.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| J01 Chokepoint blackout | A Blackout carrier targets an actual transit node used by several active legitimate routes. The attack threatens more than its own destination workload. | Compose (topological targeting) |
| J02 Peripheral blackout / critical follow-up | A real outage on a peripheral node competes with a separate critical-path attack. Prioritize recovery vs prevention. | Compose |
| J03 Blackout plus Phantom | Phantom LOAD at A and Blackout at B create different problems: lost capacity versus unavailable routes. Do not use the same response blindly. | Compose |
| J04 Outage anti-synergy | A planned Blackout also cancels a hostile carrier sharing the affected route. Stopping one participant can change the efficacy of another; permit partial and even self-defeating outcomes. | Compose |
| J05 Cache pressure | An attack targets actual CACHE processing while legitimate eligible READs are redirected there. Operator can change cache policy, accepting rerouting cost and redistributed pressure. | Compose (context) |
| J06 Cache cover abuse | A hostile connection claims the same PURPOSE the operator has accelerated through CACHE. Normal routing/efficiency may benefit the attacker; preserve actual eligibility and destinations. | Compose (context) |
| J07 API preference abuse | Multiple hostile/legitimate claims match the active API priority. Reconsider the class policy or kill attackers; the existing capped allocation weight, not event-specific priority, decides service. | Compose (context) |
| J08 Route change / delayed effect | A multi-operation carrier appears plausible on its current route but a later operation has a different valid destination, possibly revealing mismatch or new consequences. Preserve identity, route establishment and actual delivery target. | Compose (verify generator eligibility) |
| J09 Chokepoint recovery | An infection is cleaned or an isolation expires while a separately planned later attack remains active. The player must decide whether to recover the route now or stop the next threat first. No automatic failover or fictional reroute. | Compose |

**Parameters:** actual route overlap, role/importance, current cache policy, actual operation destination, API priority, availability, affected connections, business deadlines. Avoid using an outdated fixed-target model where current operations can reroute.

### K — Integrity and breach-path strategy

**Decision:** protect meaningful paths through the graph and distinguish loss of service from irreversible progression toward CORE breach. Existing Integrity rules, actual damage/knowledge separation, and ending precedence remain authoritative. These recipes choose ordinary activities and target relations; they never directly deduct extra Integrity.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| K01 Double pressure | Two different existing consequence mechanisms target a node with intact Integrity: e.g. successful infection and later sustained overload. Prevent either to avert a two-hit compromise. No duplicate strike on one application. | Compose |
| K02 Finisher | Select a genuinely damaged but not compromised node and send one compatible threat. Its importance depends on the physical path and what the player actually knows. | Compose |
| K03 Sequential path | Select neighboring internal nodes on a legal ingress-to-critical route; use ordinary attacks on them in sequence. If the first doesn't compromise its node, abandon or continue as explicitly chosen variant. | Compose |
| K04 Parallel path pressure | Distinct attacks pressure two nodes on the same possible breach path. Operator can choose which link in the chain to preserve. | Compose |
| K05 Alternate path | Target distinct legal paths toward critical infrastructure. The player can defend the actual path with most imminent consequences. No synthetic link creation. | Compose |
| K06 Compromised foothold | A real compromised node is a starting context for later ordinary activity only if the corresponding attack surface allows that origin and route. Do not equate compromise with arbitrary new privileges. | Compose/Extend (origin policy) |
| K07 Decisive defender | Attack elsewhere while an existing damaged route poses a known potential breach. The player wins the encounter by protecting one strategically decisive node rather than removing every threat. | Compose |
| K08 Spread vs breach | The same event family receives a different target preference under SPREAD or BREACH. A future profile can favor broad attrition or focused path completion without a duplicate implementation. | Compose (policy integration) |

**Parameters:** legal ingress/critical paths, actual vs known Integrity, target role, damage source variety, target commitment, number of attempted strikes, prerequisite success/failure. Hidden Integrity may inform the existing attacker policy, but no ordinary UI leaks it.

### L — Intrusions and Duel consequence pathways

**Decision:** stop a killable intrusion carrier before it schedules the Duel, prepare for the countdown, commit attention to the race or concede. Only one global Duel slot exists. Simulation may or may not continue during a Duel according to existing configuration. A win prevents the stored loss plan. A loss/concession applies the existing overt Integrity strike and bounded consequence plan; immediate infection strikes follow existing suppression rules.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| L01 Direct Duel | A real countdown and one existing loss plan, without a preventable carrier. Keep direct intrusions relatively rare. | Existing |
| L02 Delivered Duel | A killable intrusion carrier schedules the race on successful completion. The same consequence has an additional preventive opening. | Existing |
| L03 Duel → Worm | Loss starts a real Condition Worm; the operator can still contain its later propagation. | Existing |
| L04 Duel → Payload Burst | Loss launches two or three real Payloads at distinct legal targets; interception is still possible. | Existing |
| L05 Duel → Formation | Replace the distinct-target burst with a sampled convergence, stagger or mixed formation using family A. Define shared effect dispatch rather than duplicating motion. | Extend (consequence mapping) |
| L06 Duel → Foothold | Loss attempts BACKDOOR setup plus a later conditional INFECTOR, using family B and normal follow-up eligibility. | Extend (event/consequence mapping) |
| L07 Duel / overt crisis | A real LOADER or Payload creates a problem around the countdown. Prepare before modal focus changes; only require simultaneous reaction if the configured simulation continues and usable interaction permits it. | Compose |
| L08 Duel interruption | Two independent carriers could request the global slot at overlapping times. Admission may reject one. No forced second race, queued spam or fabricated loss. | Compose (bounded) |
| L09 Deferred intrusion | A later separate attack is contingent on actual loss, not simply the appearance of a countdown. Winning prevents the follow-up as well. This could compose any eligible family once the hook exists. | Extend |

**Parameters:** delivery path, warning, loss-plan selection, consequence family, modal/pause configuration, real resolution, slot availability, independent vs dependent concurrent threats. The attacker does not automatically retaliate against a player for winning.

### M — Business context and operator configuration

**Decision:** protect the company's current priorities rather than play a separate whack-a-mole minigame. Company Operations and legitimate demand already produce genuine windows of high workload, different PURPOSEs, IMPORTANT jobs, fixed credit and failure consequences. The event can use actual context to select when or where it occurs; it must not fabricate a business event or change accounting.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| M01 Conversion pressure | During a real Product Launch / conversion demand episode, target the actually busy API or a route servicing that demand. The same LOADER recipe has different stakes than in a lull. | Compose (context) |
| M02 Audit pressure | During real audit/export/inventory demand, use an eligible threat at the actual service destination. Choose according to business impact and topology, not a hardcoded node name. | Compose (context) |
| M03 Virality pressure | During a real burst of lookup/read demand, exploit contention or a genuine CACHE concentration. Player configuration may alter the best response. | Compose (context) |
| M04 Low-value sacrifice | Existing non-IMPORTANT legitimate jobs and a threat compete for capacity. Killing some legitimate work can save more valuable service while incurring the actual failure cost and lost credit. No new benign recipe required. | Compose (context) |
| M05 Wrong priority | An overt diversion threatens a busy but low-consequence service while a different threat endangers an IMPORTANT job or a critical path. Distinguish volume from stakes. | Compose |
| M06 Quiet preparation | A credible setup occurs during a lull; a later ordinary threat overlaps a real business peak. Give the player a reason to investigate before there is visible operational pain. | Compose |
| M07 Interrupted service recovery | A real event's service deadline is nearing while an infection or hostile LOAD still impedes progress. The player chooses whether to clean, kill, overclock or sacrifice. Use actual deadline/credit rules. | Compose (context) |

**Parameters:** real business circumstance, actual event/demand window, active IMPORTANT traffic, route/destination, available tools, capacity, credit/failure exposure. Do not make all company peaks hostile set pieces. Context is a reusable selector dimension, not a second copy of company simulation.

### N — Timing, cadence, conditionality and communication

These are cross-cutting compositions and presentation variants. They may wrap or parameterize another family; they need not be separate event types. Grounded communication is a future presentation layer, not an essential new detector.

| ID / recipe | Coordination and interesting response | Status |
| --- | --- | --- |
| N01 Simultaneous | Two independent participants start together, with an actual shared tactical relationship (target, route, defense or objective). Not simply random volume. | Compose |
| N02 Offset | Same participants start with a sampled delay to give time to recognize the first before the second matters. | Compose |
| N03 Success gate | Follow-up occurs only if actual setup succeeds; interruption can eliminate the remainder of the plan. | V0 pattern |
| N04 Existing-state gate | Sample a real resident infection, condition, damaged node, active participant or business circumstance and exploit it. No setup attack necessary. | Compose |
| N05 Partial success | Several prerequisites or target branches succeed independently; emit only their associated eligible follow-ups. Avoid all-or-nothing rerolling. | Compose |
| N06 Failed opening / abort | The attacker intentionally backs off after interrupted setup. Quiet is a meaningful reward. | V0 pattern |
| N07 Failed opening / fallback | If setup fails, a preselected different bounded follow-up proceeds anyway. It should be independently defendable and not always stronger than the prevented attack. | Compose |
| N08 Fixed later wave | A second action is independently scheduled and survives destruction of the first; teach that simultaneous appearance does not imply dependency. | Compose |
| N09 Actual timed opportunity | Follow-up only while an existing condition or circumstance remains relevant. At expiry, abandon or fall back explicitly rather than silently extending it. | V0 pattern / Compose |
| N10 Grounded taunt | A subtle real threat or foothold already exists; sparse "try and find me" communication encourages investigation without revealing its hidden location. | Extend (communication mapping) |
| N11 Grounded warning | A real planned escalation is foreshadowed. If prerequisites fail, any subsequent message must acknowledge actual outcomes, not falsely claim it occurred. | Extend |
| N12 Thwarted acknowledgement | A rare message responds to a genuinely prevented event or successful containment. Never claim a victory the simulation did not record. | Extend |
| N13 Quiet/no-op outcome | Reconnaissance, failed setup or a sampled absence of follow-up produces no later threat. Not all suspicious openings are promises. | V0 pattern |

## 4. Coverage audit — current mechanics

This is a living checklist for omissions. It describes implemented mechanics and proposed catalogue coverage, not an inventory of implemented event recipes. Recheck runtime/scene authority whenever a mechanic changes. Historic tuning numbers in old documents do not override current settings.

| Existing ingredient | Covered interaction families | Important boundaries |
| --- | --- | --- |
| Ordinary logical connection, READ/WRITE/EXECUTE, operation arcs, WORK and actual routing | B, D, E, F, G, J, K, L, M | Existing generation, actual operation destination, normal route establishment and delivery effects. |
| LOADER, excess nonproductive LOAD, normal productive WORK | E, F, J, K, M | Allocator remains shared; LOADER can slow hostile work too. |
| INFECTOR and typed infection delivery | B, C, D, E, F, I, J, K, M | Delivery success is authoritative; no hidden free installation. |
| HIGH/LOW LOAD, LONG WORK, operation deviation, OVERLOAD, SPIKING, WAVING, DELAYED, destination mismatch | B, D, E, F, G, J | Use compatible generation combinations; DELAYED is arc structure, not a temporal LOAD signature. Natural variation is ordinary noise. |
| HOPPING, REACTIVE, MASKED and ordinary IDs | G, D, E | Existing addressability and PROBE rules; identity modes aren't freely stackable. |
| PURPOSE, generated LOGS, INSPECT, PROBE | D, G, J | Evidence truthful; earned logs may contain no clue; PROBE is edge-scoped and does not diagnose infection. |
| Payload and Payload Launcher | A, E, F, H, I, L | Final-hop telegraph, node-wide/targeted interception, actual existing consequences. |
| Worms and ISOLATE | B, D, E, H, L | Actual propagation; existing Conditions survive containment; isolation does not intercept Payloads. |
| PORT SCANNED / reconnaissance | D, H, N | Awareness only; no guaranteed follow-up. |
| SCAN JAMMED | C, H | Low-stakes noise; rejects new node scans; does not broadly disable tools. |
| CLEAN LOCKED | C, L | Existing lock prevents new CLEAN, not a running session; does not prove infection. |
| BACKDOOR timed condition and persistent infection | B, C, I | Eligible WORK rate, nonstacking, different removal/expiry rules. |
| Phantom LOAD | A, F, I, J, K | Actual installed resident demand; repeated application rules unchanged. |
| Blackout | J, K, M | Real route availability and cancellation; may hurt attacker too. |
| Connection Spawner / Payload Spawner | C, I | Real descendants, cadence and eligible child kinds; source removal doesn't erase launched children. |
| SCAN, PID-Select CLEAN, infection knowledge | B, C, E, H, I, J, K | Asynchronous real tool lifecycle; persistent source vs transient condition; don't fabricate findings. |
| INTERCEPT, OVERCLOCK, defense LOAD, cooldowns | A, E, F, G, H | Respect costs and scope; some patterns reward a single defense rather than exhausting it. |
| CACHE / API configuration | B, J, M | Ordinary hostile cover can benefit; routing and allocation remain actual, not claimed. |
| Direct / carrier Duel, concession, Surprise outcomes | C, E, L | One slot, actual race outcome and frozen consequence; no invented win/loss. |
| Integrity, CORE breach, business deadlines, IMPORTANT, CREDIT/failure units | F, J, K, M | Permanent damage and diagnostics remain separate; no direct event damage. |
| Company Operations, procedural circumstance, Run V0 | M, N | Actual shift state, no cross-shift leakage, no stealth rebalance. |
| Hacker Directives SPREAD/BREACH | K, M, N | Target preference policy, not a second attack clock. |

Explicitly deferred or proposed mechanics such as SIGNALING, TRACE/FIREWALL, attack-on-CLEAN triggers, additional attack surfaces, delivery-only BACKDOOR, new deception systems and new effect mappings can be added as ingredients once separately designed. Do not read their appearance in an Extend row as approval.

## 5. How the dictionary could evolve without becoming a giant scripting system

The dictionary should remain broader than the implementation. A practical initial structure might be a handful of code recipes with sampled parameters. The next step after V0 is to look for repeated relationships before generalizing them, not to build an event engine that supports every row.

For example, B01–B10 can share the **foothold exploitation** relationship while varying opening (Worm, installer, existing state), temporal relationship (before or during a follow-up), prerequisite (actual application, active source, target reached) and cover on each participant. A01–A09 share **formation** but vary origins, path relation and arrival spread. C01/C02 share a compound consequence but have different prevention windows. E is often a relationship between any two recipes rather than a whole new threat system. K and M frequently parameterize where and when an otherwise unchanged event occurs.

A future hacker profile might select the same family but differ in delivery preference, cover, target bias, potency, escalation rate, conditionality, willingness to abandon, communication and event frequency. This is not a single difficulty slider. A conspicuous hacker may favor frequent LOAD pressure; a methodical one may prefer credible openings and persistent footholds; a disruptive one may favor varied surfaces and attention choices. All remain subject to valid target/route eligibility and finite traffic budget.

For each recipe we actually implement, settle the following before handoff: opening, participant count, valid topology, target relation, sampled timing, dependency, evidence/tell, counterplay, success/partial/failure/abandonment, tool and business costs, bounds on fan-out, existing owner, recording, reset, and manual playtest question. Keep catalogue entries short until they become selected specifications.

## 6. Suggested next discussion after Attack Events V0

1. **B03 — Mid-flight BACKDOOR acceleration:** the simultaneous version may be more mechanically interesting than the straightforward follow-up; observe the live change in rate and its consequences.
2. **C02 — Lockdown delivery:** reuse infection + CLEAN LOCKED as a compound INFECTOR completion pathway. It is already an existing Duel consequence, not a new tool mechanic.
3. **F04/F09 — Capacity interaction:** combine resident Phantom LOAD and active pressure; explicitly test when same-target pressure helps or hinders an INFECTOR. Different order of intervention can matter.
4. **G01/G02 — Identity and tool economy:** test a pair that shares one PROBE versus two on different edges. Shared defense should often be a reward rather than pure punishment.
5. **E01 — Loud/quiet diversion:** the simplest cross-target investigation and prioritization example, without new effects.

These are suggested candidates, not the next implementation commission. Human V0 playtests may change priority.

## 7. Source map and provenance

Design references consulted: [PR #156, open design PR](https://github.com/abeering/uptime-game/pull/156), especially [Attack Events design](https://github.com/abeering/uptime-game/blob/3593c574e81d47b5e22d37eab02c7ff941ca9416/Docs/Connections/connections-attack-events-design.md), its ambient activity note and human Run V0 playtests. [PR #157](https://github.com/abeering/uptime-game/pull/157) merged MASKED and destination mismatch; the draft treats both as existing. [PR #153](https://github.com/abeering/uptime-game/pull/153) merged Run V0.

Focused references: [THREATS](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/THREATS.md), [Current State](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/Current_State.md), [Payload and Interception](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-payload-interception-v0.md), [Worm and Isolation](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-worm-isolation-v0.md), [BACKDOOR](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-backdoor-v0.md), [Entities, Conditions and Events](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-entities-conditions-events-ideas.md), [Surprise](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-surprise-v0.md), [Attack Pathways](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-attack-pathways-and-surprise.md), [Threat Signals, Investigation and Response](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-threat-investigation-ideas.md), [Overt Threats](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-overt-threats-v1.md), [Hacker Directives](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-hacker-directives-v0.md), [Employment Run V0](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-employment-run-v0.md), and the [attack surface brainstorm](https://github.com/abeering/uptime-game/blob/main/Docs/Connections/connections-attack-surface-and-anomaly-brainstorm.md).

This draft is a breadth-first design exercise grounded in those contracts and the December 10 conversation. New names, family groupings, recipe ideas, and proposed priority order are suggestions. No Unity tests, runtime implementation, repository edits, or empirical balancing were performed for this dictionary. Not all recipe-specific generator combinations, operation routing details, effect payload mappings or context hooks have been verified in code; rows explicitly marked Extend or with verification notes need additional design/inspection. Treat the coverage audit as a starting point, not proof that every possible interaction has been found.
