# Connections — Attack Surfaces, Counterplay & Behavioral Anomalies (Brainstorm)

> **Status:** Open-ended idea catalogue from the November 13–18, 2026 design conversation, with a January 1, 2027 infrastructure-generation addendum. **Speculative, not an approved backlog, implementation contract, feature list, tuning decision, or Codex handoff.** Do not change gameplay because an idea is recorded here. Connections is the active experiment; Packet remains a separate, retained prototype.
>
> **Scope:** What appears in the network view, how it behaves, how the player recognizes it, and what the player might do about it. The original sections are **not a catalogue of consequences/effects**; the January addendum explores mechanical combinations with the newer infrastructure capabilities, without approving any effects. For implemented behavior, defer to [Current State](Current_State.md), focused contracts, runtime code, and serialized Unity scenes.

## Reconciliation with the December 1, 2026 baseline

Preserved from [PR #114](https://github.com/abeering/uptime-game/pull/114). All fourteen surface candidates, the prior Tunnel proposal, counterplay patterns and nine keywords below remain speculative. Current [operation routing and reactive CACHE](connections-operation-routing-cache-v0.md) already preserve identity across ordinary route changes and expose REROUTING. That implements part of the visual/lifecycle problem posed by **MIGRATING**, not a hostile migration keyword, contested routing, or automatic failover. Those distinct behaviors remain open. **PASS-THROUGH** still proposes a new interaction at transit nodes; current processing LOAD/WORK belongs to the actual operation destination, while transit through API can confer allocation-policy eligibility. Intermediate traversal is not intermediate processing.

The implemented [Company Operations](connections-procedural-shift-v0.md) layer requests legitimate business work; it is not a generic hostile encounter framework. New surfaces should respect the readable Small baseline and limited visual bandwidth before adding persistent objects or mandatory multi-step responses. None are selected for implementation by this reconciliation.

## Why this note exists

A network of Connections, Payloads, Worms, and eventually Tunnels can be extended in two different directions: **new attack surfaces** that inhabit or manipulate different parts of the network, and **behavioral anomalies/keywords** that make an existing entity act differently. A third, equally important design dimension is **counterplay**: what is the player actually asked to do?

The motivation is not to produce more ways to install an infection or cause damage. It is to preserve a wide vocabulary of distinctly recognizable, interesting, and sometimes surprising **situations**. An attack surface should ideally introduce a new sort of attention, inference, positioning, or action; its eventual consequences can be selected independently. See [Attack Pathways, Consequences & Surprise](connections-attack-pathways-and-surprise.md).

### Keep these responsibilities separate

| Layer | Design question | Example |
| --- | --- | --- |
| **Surface / entity** | Where does it live and how does it move or persist? | Link parasite attached to an edge; Circuit spanning three nodes |
| **Behavior / anomaly / keyword** | What unusual rules does a known entity follow? | Payload reverses; Connection interacts with nodes along its route |
| **Interaction / counterplay** | What can the player observe and do, including prerequisites? | Expose a shield by throttling a link, then kill during a window |
| **Consequence / effect** | What actually happens if the hostile action succeeds? | Deliberately **outside** this brainstorm |
| **Pathway / selection** | Why does this show up now, and what follows? | Existing [attack-pathways notes](connections-attack-pathways-and-surprise.md); no fixed answer here |

A counterplay verb is **not** automatically a command proposal. Examples such as detach, revoke, sever, redirect, and disarm express possible gameplay interactions; naming, costs, prerequisites, and UI remain unresolved.

## Starting point: recognizable surfaces

These are the existing or previously discussed comparison points, **not a claim of exhaustive implementation status**:

| Surface | Recognizable network behavior | Distinct player attention |
| --- | --- | --- |
| **Logical Connections** | Persistent paths traverse nodes, request target LOAD, and perform READ/WRITE/EXECUTE WORK; inspectable and killable | Observe behavior, inspect/logs, judge whether and when to kill |
| **Payloads** | Timed, hop-by-hop visible movement; final destination hidden; final approach can be intercepted | Predict destination, choose node, time interception |
| **Worms** | Branching propagation through physical topology; branch bodies are not ordinary killable connections | Follow branches, choose where and when to isolate nodes |
| **Tunnels** (prior proposal) | A new node near an existing network node establishes a singular ingress point | Recognize an added access point and decide how to close/defend it |

Reference implementations/designs: [Payload & Interception](connections-payload-interception-v0.md), [Worm Propagation & Isolation](connections-worm-isolation-v0.md), [Threat Investigation Ideas](connections-threat-investigation-ideas.md), and [THREATS](THREATS.md). Do not infer a Tunnel implementation from its inclusion here.

## A. Candidate new attack surfaces (14 ideas; preserve all)

These are **possible interactions**, not promises. The important unit is the new player problem, not a species name or predetermined effect.

### 1. LINK PARASITES — Attachments on physical edges

- **Presence:** A visible clamp/object lives on a physical link, while unrelated logical connections pass it.
- **Possible interaction:** Spot abnormalities, use an edge Probe to reveal it, then remove or disable the attachment; perhaps the link must first be quiet.
- **Different challenge:** Investigate *infrastructure occupied by something*, not a particular suspicious flow. Is removal targeted, or does it temporarily disrupt the edge?

### 2. PORT BREACHES — Contested entrances to nodes

- **Presence:** A foothold or object establishes itself at an individual node port, rather than traversing a path.
- **Possible interaction:** Inspect/close/challenge that entrance while the attempt grows; perhaps respond before it finishes anchoring.
- **Different challenge:** Defend a *place of entry*. Keep distinct from Handshakes: this is a persistent spatial attachment, not merely pre-connection negotiation.

### 3. HANDSHAKES — Activity before a connection exists

- **Presence:** Brief negotiations/attempts appear at a node perimeter before an ordinary connection is established.
- **Possible interaction:** Allow, reject, or challenge them; legitimate attempts should exist too, so rejection is not always free.
- **Different challenge:** Judge traffic at the *establishment* stage, under a short decision window, rather than terminating already-active traffic.

### 4. PIGGYBACKS — Passengers carried by another entity

- **Presence:** A second identifiable body rides an otherwise normal connection; the host might be innocent.
- **Possible interaction:** Kill the entire host at a potential benign cost, or inspect and attempt to detach the passenger. Could it detach/escape when disturbed?
- **Different challenge:** Separate host from parasite. This is a *relationship* between objects, not merely a hostile connection subtype.

### 5. ACCESS LEASES — Persistent permissions and trust

- **Presence:** A credential, session, key, or authorization relationship exists between endpoints/sources, even after associated traffic ends.
- **Possible interaction:** Inspect who has permission, identify suspect leases, revoke/challenge one; active use may complicate timing.
- **Different challenge:** Manage *trust relationships*, not things moving through the graph. Legitimate and hostile leases might look similar.

### 6. ROUTE SWITCHES — Contested network junctions

- **Presence:** A switch/controller appears at a junction and influences the path available to traffic.
- **Possible interaction:** Inspect, restore, lock, or contest the switch rather than killing each affected connection.
- **Different challenge:** Fight over *how things are routed*. Requires new routing semantics; today's drawn transit paths do not imply switch controls exist.

### 7. GHOST BRIDGES — New internal links

- **Presence:** A hostile edge gradually forms directly between two existing nodes.
- **Possible interaction:** Notice the new connectivity, sever the bridge, or protect/contest its endpoints.
- **Different challenge:** The *graph itself changes*. Unlike a Tunnel, this adds an internal relationship rather than necessarily adding an external ingress node.

### 8. SCHEDULED JOBS — Objects that live in time

- **Presence:** Visible recurring or countdown tasks persist on a node, possibly long after the initiating connection disappears.
- **Possible interaction:** Inspect the schedule, delay/cancel/disarm a task, or prioritize an imminent execution.
- **Different challenge:** Intervene in *future scheduled activity*. Must be more than a differently named Spawner or delayed effect.

### 9. QUEUE POISONING — Hostile items waiting for processing

- **Presence:** A visible backlog or queue of pending work accumulates at a node.
- **Possible interaction:** Inspect/filter/reorder/reject queue items, weighing legitimate work against unknown items.
- **Different challenge:** Manage *what is waiting*, not only what has already started doing WORK. Requires a real queue interaction, not just a LOAD spike.

### 10. SWARMS — Coordinated groups of independent units

- **Presence:** Multiple separate contacts share a collective identity/control relationship.
- **Possible interaction:** Identify a controller, break coordination, peel off individual units, or contain the formation.
- **Different challenge:** Reason about a *group acting together*. Distinct from a Worm's ancestry and physical propagation.

### 11. SIEGES — Sustained contests over a node

- **Presence:** A ring, perimeter, or several visible points of pressure surrounds one node over time.
- **Possible interaction:** Engage chosen points, open temporary weaknesses, or defend the site as a continuing contest.
- **Different challenge:** *Contest a location*, potentially selecting order and timing of engagements. Avoid reducing this to three compulsory Command Race Duels.

### 12. CIRCUITS — Hostile geometric formations

- **Presence:** Several anchors on different nodes are connected by a forming structure; a closed loop/formation is the entity.
- **Possible interaction:** Identify the vulnerable anchor/link; isolate or break one component to disrupt the formation, perhaps before it closes.
- **Different challenge:** Solve a *topological/geometric puzzle*. The shape and relationship between anchors matter more than killing all components.

### 13. TERRITORY — Regions of influence

- **Presence:** A boundary or colored region encompasses a connected part of the graph and may expand, shrink, or move.
- **Possible interaction:** Cut the perimeter, split the region, contest boundary nodes, or contain further expansion.
- **Different challenge:** Manage *areas*, not discrete travel bodies. It must play differently from a large Worm outbreak.

### 14. NAME HIJACKING — Contested service identities

- **Presence:** Visible mappings/aliases connect service names (for example, payments/accounts) to actual nodes.
- **Possible interaction:** Inspect resolution, compare intended and observed destinations, restore or contest a mapping.
- **Different challenge:** Distinguish *where a connection believes it is going* from where it actually goes. An information/identity surface, not a new kind of packet.

### Early candidates that seemed especially different

**Link Parasites**, **Access Leases**, **Circuits**, and **Sieges** were especially appealing because they depart from the existing travel-and-intercept pattern. This is a reminder of the brainstorm's energy, **not** a priority order or selection. The other ten candidates are retained in full, not rejected.

## B. Counterplay and multi-step encounter grammar

A motivating **Packet-era thought experiment**: a packet may be unblockable until its incoming edge has been throttled. This is preserved as an inspiration, **not** a statement that Packet implements this exact rule or that Connections should copy its commands.

The interesting principle is **the player can create the conditions in which an enemy becomes interactable**. The steps should be visually signaled, learnable, fast to execute, and meaningfully affected by surrounding traffic.

### Example: ARMORED Connection (unapproved)

1. A visible shield on a connection says an ordinary kill will not work.
2. The player notices its incoming edge and performs a hypothetical throttle/interruption there.
3. The shield visibly breaks and the connection becomes vulnerable for a short window.
4. The player kills it during that window.

This is a *cross-surface* sequence: intervene on the physical link, then on the logical connection. The exact commands, edge slowdown rules, shield timing, benign-traffic cost, and whether kill is rejected while shielded are **unsettled**. The shield and broken-shield states are examples of readable visual grammar, not prescribed art/UI.

### Counterplay patterns worth retaining

| Pattern | Player challenge | Potential surface |
| --- | --- | --- |
| **Expose → destroy** | Create a vulnerability, then act in a short window | ARMORED connection |
| **Locate → intervene** | Find the relevant location/object before acting | Hidden Link Parasite |
| **Contain → remove** | Stop movement/escape/propagation first | Worm, Piggyback, Swarm |
| **Disable controller → eliminate units** | Identify and break a supporting relationship | Swarm, Siege |
| **Break formation** | Choose a critical anchor or edge rather than clear everything | Circuit, Territory |
| **Interrupt → exploit** | Force a behavior/state change, then use the opening | Handshake, Route Switch, ARMORED |
| **Choose → commit** | Multiple countermeasures work but have different costs | Piggyback host versus passenger |

**Warning:** Two rote commands are not intrinsically deeper than one. If every ARMORED connection is always “throttle, kill,” with no surrounding decision, it becomes a tax on typing. Timing, competing benign work, another incoming Payload, ambiguous identity, alternate targets, or opportunity costs should make *when and where* the player takes those steps matter. Not every threat should be multi-step.

### Telegraphing and teaching

- A player should be able to recognize “this is **that** threat, so I need to do **X then Y**” without memorizing undocumented rules.
- Reusable signals might include **shield/broken shield**, **tether**, **segmented ring**, **reversal arrow**, **forming anchor links**, or **countdown**. These are possible visual cues, not UI specifications.
- Inspection may explain a limitation concisely (e.g. “SHIELDED — protected by incoming edge API–DB”), but avoid turning every encounter into a verbose checklist.
- Show honest, stateful feedback when a prerequisite is met or an action is rejected; don't secretly change mechanics or leak hidden hostile intent through generic UI.
- Reuse existing interactions where they create real decisions (kill, isolate, intercept, scan/clean, Probe); new verbs are warranted only if they create a distinct player action.

**Additional interaction verbs to explore, without approving any:** capture, redirect, detach, disarm, sever, commandeer, revoke, challenge. Ask what distinct tactical choice each represents before making a command.

## C. Behavioral anomalies / keywords on existing surfaces

This is intentionally a **separate idea pool**. The user specifically did not want to lose weird behaviors while brainstorming new entities. They need not be new consequences or new genera.

| Candidate keyword | Applies to | Unusual *behavior* | Possible interaction question |
| --- | --- | --- | --- |
| **PASS-THROUGH** | Connection | Meaningfully interacts with **every intermediate node traversed**, not only its final WORK destination | Can the player interrupt its next intermediate interaction? How is each visit signaled? |
| **REVERSING** | Payload | Reverses direction during travel; may revisit a node instead of always advancing toward a hidden end | Can the player predict/force reversal or revise interception timing? |
| **ARMORED** | Connection (possibly others) | Initially resists ordinary termination until another surface is manipulated | Which prerequisite produces a readable temporary opening? |
| **SPLITTING** | Payload | Becomes several independently moving entities | Does the player contain a parent before division or triage children afterward? |
| **TETHERED** | Payload/Connection | Maintains a live relationship to another object or anchor | Does severing the tether change its vulnerability or route? |
| **BURROWING** | Payload | Disappears/pauses inside a node and resumes later | Is there a fair, visible way to track or flush it out? |
| **PHASING** | Connection | Alternates between interactable and non-interactable states | What signals the next exposed window? |
| **FEINTING** | Payload | Presents an apparent final approach, then redirects | What evidence separates a feint from a real final approach without cheating? |
| **MIGRATING** | Connection | Changes its route or endpoint during its lifetime while retaining identity | How does inspection and lane/path continuity represent that change? |

Two specific anchors from the brainstorm deserve emphasis: **connections affecting transit nodes** (a genuine change from target-only LOAD/WORK thinking), and **Payloads that reverse direction** (a genuine change to the currently forward-only visible-hop rhythm). Neither implies a particular infection/Condition/damage effect.

These concepts are distinct from existing LOAD/WORK signatures such as OVERLOAD, SPIKING, WAVING, natural LOAD variation, and identity-hopping behavior. Those established or separately documented mechanisms provide precedent for a **composable behavior vocabulary**, not evidence that the new keyword candidates are implemented. See [Behavior Foundation](connections-behavior-foundation-v0.md), [Purpose & Anomaly Generation](connections-purpose-anomaly-generation-v0.md), and [Generated Identity Behaviors](connections-generated-identity-v0.md).

The older [Packet keyword brainstorm](../Packet/keywords.md) also preserves ideas such as Mutating, Desynced, Invulnerable, Accelerant, Drag Field, Chameleon, Leech, Linked, Carrier, Jammer, Scrambler, Cloak, Volatile, Echo, and Floodgate. **Do not silently import Packet rules into Connections**; revisit them as inspiration when ready.

## D. Composition without locking in effects

Potential combinations, meant to evoke play rather than define legal recipes:

- An **ARMORED** connection passes through a **Link Parasite** edge: the player might need to act on the link before the connection.
- A **REVERSING** Payload creates a second approach window at an unexpected node: interception becomes a prediction problem.
- A **PIGGYBACK** rides an ordinary legitimate connection that also has an **Access Lease**: preserving good work competes with detaching/revoking hostile presence.
- A **Circuit** forms while a **Siege** occupies one anchor node: the player chooses which visible structure to break first.
- A **Swarm** coordinating around a **Route Switch** could ask whether to fight the group or sever its shared route control.

Do **not** generalize this into a universal entity-modifier graph yet. Compatibility, costs, source of truth, and counterplay would need to be established by a future small experiment. The consequence of any successful attack remains separate under the [attack-pathways distinction](connections-attack-pathways-and-surprise.md).

## E. Questions for a later brainstorm (not implementation tickets)

1. **Player verb:** What concrete action is different from inspect/kill/intercept/isolate/clean? Does it require a new command at all?
2. **Visual footprint:** Can a first-time player notice where the object lives (edge, port, node, relationship, queue, region, geometry, identity)?
3. **Recognizable rule:** Can the player learn a simple rule and perceive when its prerequisites are satisfied?
4. **Decision, not rote macro:** Does timing, uncertainty, topology, competing traffic, or alternate counterplay materially change the choice?
5. **Fairness:** Which observations are always truthful, which intentions remain hidden, and which failures should be explained?
6. **Identity and lifecycle:** How does the thing spawn, persist, leave, change ownership, or outlive its source? Is it truly a new surface or an existing effect/Condition in disguise?
7. **Composition:** Which existing surfaces and keywords make it newly interesting without requiring an unbounded combinations system?
8. **Distinctness:** In human play, would this feel like a new problem or merely “another Payload/Worm/Spawner” with different art?

**Disposition:** Preserve all fourteen surface candidates, the starting Tunnel idea, the counterplay patterns, and all nine keyword candidates as an open pool. No rankings, acceptance criteria, implementation sequence, new runtime abstractions, art contract, or gameplay behavior are authorized by this note.

## F. January 1, 2027 — Infrastructure interactions and hostile generation

**Exploratory mechanical ideas only, not a new implementation phase.** This follows merged [Infrastructure monitoring, SSH & DB V1](connections-infrastructure-ssh-db-v1.md) and [CORRUPTOR & DB attack events](connections-corruptor-db-attack-events-v1-implementation.md), and the agreed but not yet implemented [JOBS](connections-jobs-v1.md) and [AUTH / DISRUPTED](connections-auth-disrupted-v1.md) designs. The combined JOBS + AUTH implementation has its own scope. Nothing in this addendum expands that scope or constitutes approved variants, keywords, attack recipes, weights, commands, or content.

The older Scheduled Jobs, Queue Poisoning and Access Leases surface ideas above remain useful inspiration. Parts now have concrete candidate substrates: tasks attached to a JOBS queue and user identity/account-level enforcement through AUTH. That does not approve the earlier proposed universal job/entity system, credential simulation, generalized permission leases, or other surface ideas.

### F1. Expanded mechanical vocabulary

The important new dimensions are not fiction or additional species of threat:

- DB table choice and efficiency, continuous productive-WORK wear, completion damage, and persistent CORRUPTOR obstruction of maintenance.
- JOBS task creation, source-to-scheduler-to-execution provenance, queue order, slot occupancy, suspension and deadlines.
- AUTH user identity, expected user/PURPOSE/destination relationships, simultaneous legitimate and hostile activity under an account, and enforcement state.
- Specialized infrastructure capability availability: DISRUPTED can affect what a node lets the player do without taking ordinary network processing offline.

These can be composed with existing PURPOSE, operation kind, origin, destination, actual route, LOAD/WORK signatures, identity deception, infections, timed Conditions and coordinated attack selection. Keep observation, effect, and selection distinct: an unexpected association is a clue, not itself necessarily a damaging behavior; an attack recipe is a way to compose independently understood behaviors, not a new entity genus.

### F2. Additional observable anomalies

| Candidate anomaly | Mechanical deviation |
| --- | --- |
| Unexpected user | A valid PURPOSE is attributed to an atypical named account or PUBLIC. |
| Unexpected user destination | An account accesses infrastructure outside its normal pattern. PUBLIC directly scheduling at JOBS is one possible example, not a universally impossible operation. |
| Unexpected origin | An otherwise ordinary PURPOSE starts internally rather than at ingress, or at an unusual internal producer. Legitimate scheduling and JOBS execution already motivate internal origins; internal alone is not proof of hostility. |
| Unexpected task PURPOSE | A scheduler-owned execution connection performs work that is not normally delegated to background tasks. |
| Unexpected table | Existing DB access variation: an actual table outside the expected set for that PURPOSE/operation. It may combine with unusual identity or origin; it is not a new DB rule. |
| Account activity burst | A normally low-concurrency user owns several simultaneous connections. This may simply be legitimate activity, or an authored hostile grouping. |

For example, a connection might have the expected PURPOSE, destination and operation kind but the wrong user; another may have the correct user and PURPOSE but be doing surprising asynchronous work or accessing an unexpected table. These are independently composable deviations, not a requirement that every hostile connection accumulate several clues. Valid but rare legitimate combinations remain possible.

Avoid turning PURPOSE-to-user mappings into a perfect classification table. PUBLIC is a category of unmanaged activity, not a globally revocable account nor a reliable threat label. Honor the agreed AUTH information boundary: absent or disrupted AUTH must not leave a generated threat with only an unavailable identity clue as its means of investigation. Existing visible identity/alias rules still apply.

### F3. Candidate hostile behaviors and consequences

Labels here are mnemonic working names, not a requirement to print them on a connection, introduce commands for them, or implement a new keyword framework.

| Candidate | Mechanical idea |
| --- | --- |
| **DELEGATING** | A successful eligible hostile operation at another node creates a single real internal scheduling connection headed to JOBS. The carrier and scheduling connection are independently interruptible stages. |
| **SCHEDULING** | Successful completion of a hostile scheduling operation at JOBS creates a malicious task in its actual queue. Its execution follows normal task admissions, traversal and outcomes; it may wait or be canceled. |
| **FANOUT** | A scheduling completion could create several bounded tasks instead of one. This is an explicit future variation beyond the agreed V1 one-task scheduling effect; not default job generation. |
| **PROMOTING** | A successful hostile operation at JOBS moves a specific existing malicious task forward in that queue. It competes for the same active slots and ordinary suspend/resume transitions rather than secretly adding a slot or resetting a deadline. The player and hacker manipulate the same underlying order. |
| **LOCKOUT** | A successful hostile operation at AUTH disables an enabled legitimate account under the account enforcement semantics (possible collateral disconnections and denied future activity). Scope, duration, recovery and resistance are unresolved; a clean, usable AUTH may allow the player to reverse the change. |
| **INTERFERING** | Delivers DISRUPTED to undermine a specialized capability while the node remains able to process ordinary traffic. The AUTH-first design has its own proposed initial effect; additional capability mappings and delivery variants remain open. |
| **RECURRING** | A persistent infection on JOBS creates malicious tasks over time. Different from an ordinary infection Spawner directly creating independent connections: the children are queued tasks subject to scheduler controls. Cleaning prevents further creation; already created tasks are separate obligations that may still require cancellation or interception. Not a new infection available by default in V1. |
| **CORRUPTOR delivery through a task** | A task-owned ordinary execution connection could be a carrier for existing table-specific CORRUPTOR, or another existing DB damage behavior. No new remote application or special immunity. Actual successful operation/table commitment still matters, including normal CACHE interception/redirect compatibility. |

A clean JOBS must not generate malicious autonomous tasks without causal provenance. Do not recursively turn every task WRITE into another scheduling call. Preserve the distinct lifecycles of carrier, scheduler, queued task, execution and any installed infection. Existing TASK suspension/cancellation, account revocation and ordinary connection terminal outcomes should not be conflated.

### F4. Generation-level groupings

Not every new situation needs a behavior flag or an additional hostile entity. Candidate generation parameters and bounded groupings:

- **Shared account:** several hostile connections use an account also used by legitimate connections. Individual kill preserves unrelated legitimate work; account-wide revocation removes many hostile attempts but may sacrifice good traffic and deny future legitimate access.
- **Account rotation:** successive hostile connections use different existing accounts. This changes account choice across newly generated connections, not the identity of an individual live connection. It is distinct from existing ID hopping; there is no need for a new username-hopping modifier.
- **Queue saturation:** several hostile schedulers create tasks that occupy limited JOBS execution slots for an extended time, putting legitimate task deadlines at risk. Consumption of time, slots and ordinary destination capacity can be the entire objective, without delivering a further infection. The player can reorder, suspend or cancel as appropriate.
- **Distributed corruption:** several otherwise ordinary-looking operations contribute extra WORK-driven wear or completion damage to the same actual DB table. Participants can include ordinary external connections and internal JOBS execution. Pressure accumulates across real accesses rather than one obviously destructive carrier.

These are possible generation ingredients: account membership, internal origin, destination/table compatibility, task duration, queue slot pressure and timing. Groups can be preplanned or depend on an earlier real hostile consequence through existing coordinated-event semantics. No proposal here adds a player-reactive account-switching director, a new hostile clock, guaranteed damage, hidden queue mutation or compensation for a badly planned legitimate workload.

### F5. Candidate coordinated attack patterns

These are illustrative causal sequences, not approved attack recipes or forced player scripts.

**Delegated infection**

```text
Hostile WRITE succeeds at API
  -> internal scheduling connection succeeds at JOBS
  -> hostile task is queued
  -> task-owned connection executes at DB
  -> successful real delivery installs infection
```

The player may stop the initial carrier, the scheduling connection, the pending task, or the execution connection before harmful completion. The forwarding/scheduling chain should have real provenance; a failed required stage cannot create the next stage anyway. The final infection uses its existing removal rules. Equivalent targets other than DB could eventually be explored.

**Authentication sabotage**

```text
Hostile traffic shares a named account
  -> independent hostile action successfully disrupts AUTH
  -> follow-up traffic arrives using the same account
```

If account revocation was protecting the network, the agreed provisional fail-open AUTH interruption may temporarily undermine that protection. Restoration reinstates existing policies under the AUTH design. A bounded follow-up can be selected around actual disruption being present without requiring the player to have previously disabled that account, forcing the opening effect to succeed, or bypassing real route/eligibility constraints.

**Maintenance pressure**

```text
Actual DB CORRUPTOR or table damage
  + legitimate and/or hostile JOBS execution pressure
  -> contention, wear and approaching task deadlines
```

Possible response: pause some background execution, use ordinary CLEAN to remove the persistent cause of damage, VACUUM the affected table to repair it, then resume work before the task deadlines expire. Pausing alone does not remove infection, and cleaning alone does not repair accumulated damage. This is one possible sequence, not a mandatory linear solution or a guarantee that every incident admits all steps. The real task deadlines and ordinary LOAD/WORK progression make timing consequential.

### F6. DISRUPTED as a reusable consequence

The broader idea is selecting a specialized capability to undermine, then applying pressure that exploits its absence. Examples:

- Disrupt API before a high-concurrency traffic surge.
- Disrupt CACHE before a READ-heavy company operation.
- Disrupt AUTH before a group of account-related attempts.
- Disrupt DB maintenance after actual table damage.
- Disrupt JOBS controls while undesirable or time-sensitive work occupies its queue.

Only the AUTH-first experiment has a proposed initial disruption scope in the working designs. The other capability effects (including ongoing CACHE redirection and JOBS execution policy during interruption) are explicitly unsettled. Do not treat these examples as authorization to implement generalized capability outages, change existing CORRUPTOR semantics, alter company schedules or make every threat a timed two-step event. Ordinary node processing should remain distinguishable from loss of the specialized administrative/optimization function.

**Disposition of this addendum:** preserve these anomalies, mechanic-level effects and generation compositions for future brainstorming after human playtesting the JOBS + AUTH foundation. They are not an implementation checklist, priority order, catalogue of required new PURPOSEs, or extension of the active Codex handoff.
