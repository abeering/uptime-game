# Connections — Topology Generation V1

**Working design · December 14, 2026 · [#174](https://github.com/abeering/uptime-game/issues/174)**

The [offline evolution lab V1.1](../research/topology-evolution-v1/README.md) can grow one installation from three to nine internal nodes. The [Unity snapshot experiment](connections-topology-snapshot-loading-v0.md) now plays exact states in a standalone scene, and the player reported that the ordinary five-internal-node shift felt totally fine. Progression, acquisition decisions and larger-network balance remain experiments. [Current State](Current_State.md) remains the reference for implemented prototype behavior.

## What an expansion should do

A player should recognize yesterday's network and be able to explain what changed. Each offer adds one internal node. It can also redirect an existing branch, introduce an entrance or move equipment. A service can give growing traffic somewhere to do work even if it has no special command. More places to watch is a real cost.

For now, allow runs to share most of the catalog. Acquiring a second instance can be interesting if it serves a different branch. The immediate test is whether the arrangement changes where the operator looks, probes or intervenes. If CACHE is always the easy choice, record what the operator could see and what other offers would have done for that traffic.

## Initial catalog

Start with API1, AUTH1, DB1 and one external interface, EXT1. The lab connects EXT1 to API1 and branches from API1 to AUTH1 and DB1. Keep type and instance separate throughout a run. A moved DB1 is still DB1. DB2 is another service.

The operation column describes **the lab's illustrative legitimate workload**. These examples neither restrict all future operations nor add production PURPOSEs. In particular, a transit hop can carry any operation without processing it.

| Type | Job and preferred position | Operations in the lab | Value of acquiring it and responsibility |
| --- | --- | --- | --- |
| API | Distribute traffic near the middle, sometimes at ingress. Also a destination. | EXECUTE pricing, READ/WRITE checkout, service fallbacks | Put a policy on routes that matter. The existing FAST LANE prioritizes one PURPOSE under contention. Concurrent optimization is a candidate replacement. |
| AUTH | Handle sign-ins near WEB or API, usually shallow. Limited transit is acceptable. | EXECUTE authentication | Give sign-ins a destination or another instance to share them. Watch pressure here if other routes also depend on this branch. |
| DB | Store business data on a deeper service leaf near API. | READ lookups and READ/WRITE work where applicable | Spread storage work across destinations. Future table degradation could reward spending spare capacity on maintenance. |
| CACHE | Serve eligible reads on a reachable leaf, often off API. | Selected READs only | Relieve the ordinary destination. Choose which PURPOSE benefits, watch CACHE's own LOAD and weigh the cost of redirecting active work. |
| WEB | Receive public traffic close to an EXT and branch to AUTH or API. Can also serve requests. | READ/EXECUTE storefront | Give incoming traffic a common point of observation. Admission control remains exploratory. |
| JOBS | Run background work on a side branch near API, QUEUE or FILES. May front a separate entrance. | READ/WRITE inventory and a dispatch fallback | Move batch work away from interactive services. Scheduled jobs, including malicious ones spawned by infections, are a possible later responsibility. |
| QUEUE | Route or receive dispatch work between producers and workers, often near API or JOBS. | WRITE/EXECUTE dispatch | Separate dispatch from interactive work. A manageable backlog is a possible future system. |
| FILES | Store files near the edge of a branch, often near JOBS. | WRITE/READ archive | Give archive traffic a dedicated destination. Monitor its own bursts. No special shell required. |
| RPT | Serve reports deeper in a branch near API, JOBS or FILES. | READ exports and an archive fallback | Separate reporting demand from DB work. A second reporting destination can share that demand. |
| EXT | External origin with one physical link on the left boundary. Outside the internal count. | Origin for every operation family | Open a different approach to services. A second entrance can reduce coverage from one probe and split attention. |

### Mechanics and their status

- **Implemented in Connections.** [CACHE](connections-operation-routing-cache-v0.md) routes matching READs to the configured node at 0.25× WORK and 0.5× requested LOAD. Changing the selection can redirect active reads and discard current processing progress. [API](connections-api-configuration-v0.md) weights allocation for a matching claimed PURPOSE whose actual route includes that API. Both policies can benefit matching hostile claims. The current SSH bindings designate one node of each kind. Duplicating a card in the lab gives no guarantee of another configurable slot in Unity.
- **Proposed in [node interactions and functional topology](connections-node-interactions-functional-topology.md).** Productive DB work, especially WRITE, could degrade individual tables. VACUUM would spend LOAD now to restore later efficiency. API could instead reduce the combined cost of concurrent matching traffic passing through or ending there, with no gain for a lone match. WEB admission control needs a clearer player decision. None of these effects enter lab scores as simulated performance.
- **Later possibilities.** JOBS and QUEUE may support work that exists independently of a connection. An IDS could inspect a limited number of passing connections over time. FIREWALL could replace an EXT and expose trace or block controls. A LOAD BALANCER might extend API if there is a useful distribution decision at this scale. An upgraded identity and multiple SSH operations accessible with Tab could make a replacement feel substantial. These ideas are outside the initial draw.

### Traffic principles confirmed by the snapshot experiment

For the next topology experiment, retain the current Connections traffic model:

- Legitimate PURPOSE eligibility follows compatible infrastructure. The current snapshot uses DB for product lookups, AUTH for login, API for pricing and checkout, JOBS then DB for inventory, RPT then DB for sales, WEB for storefront, QUEUE for dispatch and FILES for archive. The lab catalog above remains illustrative; its other suggested fallbacks are not implemented PURPOSE routing.
- The existing Run Director formula sets total arrival demand. Eligibility renormalizes the relative PURPOSE mix; an additional compatible destination divides that eligible demand among instances rather than increasing the arrival rate.
- CACHE has no native legitimate PURPOSE. Its configured READ routing and efficiency provide its current value.
- Company event eligibility is settled from available services before composing a shift manifest. Incompatible authored events use recorded alternatives within the same circumstance.
- Generation does not reactively compensate for current LOAD, active connection count or player performance. Differences in planned demand should come from the resolved shift and compatible service set, not live avoidance of pressure.

These principles do not decide extra node benefits, when acquisitions occur or how a topology advances between shifts. The [snapshot review](../Review/ConnectionsTopologySnapshotV0/README.md) distinguishes its successful five-node human playtest from unprofiled interactive performance, larger-network balance and presentation concerns.

## Construction rules

### Fixed board

- One visible network surface at the existing scale and 32% terminal split. Center smaller installations without enlarging instruments. Use at most nine 192 × 192 internal instruments in a conceptual 3 × 3 grid and up to three 40 × 192 permanent external interfaces on the left.
- Ordinary physical edges may turn multiple times. They cannot cross or run through unrelated equipment. Waypoints add no simulation hops. Two edges can use one face when their attachments, lanes and summaries fit.
- Traffic never moves or resizes equipment. Deliberate rearrangement between shifts is allowed. Keep space for future exceptional surfaces separate from permanent infrastructure.

### Hard checks in V1.1

These are the lab's current acceptance tests. Some deliberately narrow the space of layouts until we have Unity evidence.

1. Keep a connected graph with unique occupied slots and instance IDs, distinct endpoints, one link per pair and one to three EXT leaves. DB and CACHE are leaves. Preserve existing IDs and types. Each expansion adds one internal node and at most one new EXT.
2. Every modeled purpose must have a reachable service. Reject a layout that sends every route to non-JOBS services through JOBS. A specialized entrance into JOBS can work if the rest of the business has another way in.
3. Use orthogonal straights, a single elbow through vacant space, or two turns through an interior gap. Exclude diagonals, perimeter detours and backtracking. Keep the full route clear, including the bend.
4. Allow at most two attachments per face, with shared ports offset by ±48. A bent edge can share a face at **one end only**. Reserve an exclusive face and summary position at the other end. Test every link's reserved space simultaneously using the [lab dimensions](../research/topology-evolution-v1/README.md#clearance-model).
5. If a type cannot fit, record what failed and try the next eligible type. Fewer choices or a stopped branch are useful diagnostics. Bounded search can miss feasible layouts.

**Example.** In a square of four cards, connect the top pair and each vertical pair. An extra route from upper left to lower right can leave the shared upper-left right face, bend down through the middle and enter the lower-right left face. Connecting the bottom pair as well takes that receiving face. V1.1 rejects that combination of paths. The four-sided square itself is fine. Try reconnecting a neighbor before discarding the acquisition.

The [authored Endgame review](../Review/ConnectionsEndgameV0/README.md) and the [separate geometry experiment in #176](https://github.com/abeering/uptime-game/pull/176) are useful evidence. The latter showed a diagonal lane wrapping around an API corner at three connections and colliding with a neighboring face region at six. A clear centerline alone says little about a busy link. Keep the lab's orthogonal shared-face cases available for direct testing in Unity.

### Placement and flow preferences

- Prefer short routes that move from a recognizable entrance through distribution to a service. Favor WEB, API and sometimes AUTH near ingress. Give additional entrances a reason to exist, such as a distinct branch. Penalize repeated entrances to the same destination and long detours through unrelated services.
- Look at legitimate paths, including an established compatible fallback destination when a service is absent. A layout such as EXT2 → JOBS → API → WEB → AUTH should lose to one with a cleaner approach to AUTH. A future origin preference by PURPOSE should follow the business fiction. First try fixing the graph.
- Compare two APIs using routes to *other* destinations. If they see almost exactly the same routes, the second offers little control. If one covers a useful subset, even adjacent APIs can make sense. Prefer a JOBS leaf over inserting it ahead of API for all traffic.
- Reward unchanged neighborhoods, positions and recognizable routes. Weigh these against better distribution, clearer attachments and the function of the new node. Moving an existing card can preserve more of the working network than forcing every old card to stay put.

## How the tree grows

The seed, lab version and settings determine the whole tree of offers. A branch records a particular history even if another branch reaches an equivalent layout. Inspecting a sibling, playing well or changing a policy never rerolls future offers. The implementation can compute the tree progressively as long as the result stays reproducible.

First draw candidate types for the **resulting internal count**, using adjustable [availability windows](../research/topology-evolution-v1/README.md#default-growth-settings). Then compare ways to place each candidate. Add a leaf, insert a transit node, transfer a branch or reconnect locally. The search can reposition ingress, move up to two existing internal cards and redraw retained edges. Some offers add an entrance or a loop. A score ranks arrangements for that offer. It is no measure of which acquisition a player should prefer.

There is **no deadline for EXT2**. A narrow entrance may make [PROBE](connections-probe-v0.md) unusually effective. Another entrance may shorten useful routes or change which API sees them. It can also increase travel and supervision. A physical link carries no processing capacity in the current allocator, so distributing links alone supplies no LOAD bonus. Keep single-ingress outcomes possible and measure the tradeoff before guaranteeing an extra entrance.

## Questions to take into play

1. Can the operator recognize an expansion, predict the route of a familiar PURPOSE and find an effective probe location?
2. With the same demand, when would the operator volunteer for a second entrance? When would they always take CACHE? Compare the reasons with actual routes and processing outcomes.
3. If offers feel interchangeable, distinguish a missing node benefit from a run that gives the operator no reason to value it. Longer-lived circumstances, company communications and hacker behavior could signal needs several shifts ahead without spelling out the solution.

Start with [playable snapshots](connections-topology-snapshot-loading-v0.md). Use the findings to choose which node interactions to prototype, then test acquisition choices between shifts. [Employment Run](connections-employment-run-v0.md) integration, acquisition timing, economy, difficulty and development after nine nodes remain open. Later growth could replace, specialize, remove or reconnect equipment.

The older [node catalog](../Design/topology-nodes.md), [grammar](../Design/topology-grammar.md) and [system proposal](../Design/toplogy-system-v1.md) preserve earlier ideas. This experiment applies the fixed-board and Connections decisions above.
