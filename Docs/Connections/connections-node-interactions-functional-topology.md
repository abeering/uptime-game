# Connections — Node interactions & functional topology

**Status: working design, December 10, 2026.** Post-Run V0 playtest discussion. CACHE is a successful existing mechanic; the new DB and API directions below are design candidates to prototype, not implemented contracts. WEB is exploratory. This is not an implementation brief or a final topology-generation specification.

Existing behavior remains documented in [API Configuration V0](connections-api-configuration-v0.md), [Operation Routing & CACHE V0](connections-operation-routing-cache-v0.md), and [Employment Run V0](connections-employment-run-v0.md). This direction informs, but does not silently replace, the older shared [node roles](../Design/topology-nodes.md), [topology grammar](../Design/topology-grammar.md), and [topology overview](../Design/toplogy-system-v1.md).

## The design discovery

Recent runs suggest CACHE is the more successful of the two existing SSH sessions. Its complementary relationship with READ is natural and legible. API's current FAST LANE (allocation priority) is less satisfying. The initial question was how to create similarly interesting relationships for WRITE and EXECUTE without making every node another CACHE.

The larger discovery is that a node is not just a capability to configure. Owning infrastructure can also introduce ongoing operational responsibilities. Successful, legitimate business activity can itself generate reasons to intervene, independently of hostile activity. Different node types should give the operator different ways of observing and helping the network.

| Node | Working topology role | Player responsibility | Relationship to time |
|---|---|---|---|
| CACHE | Leaf / service destination | Redirect selected READs to cheaper, faster execution | Anticipated demand, with reactive intervention also possible |
| DB | Leaf / service destination | Maintain tables degraded by business activity | Accumulated demand |
| API | Transit / distribution, also a valid execution destination | Consolidate concurrent traffic by PURPOSE | Current concurrent demand |
| WEB | External-facing boundary, possibly also a destination | Regulate incoming demand (exploratory) | Incoming demand / impending pressure (exploratory) |

These are tendencies, not a requirement that each node use a different interaction schedule. A persistent setting can have dynamic value. Changing network conditions should create reasons to revisit a node, not artificial cooldowns, temporary selection expiry, or a desire to make the player SSH more often. Leaving a good configuration alone is a successful decision. Aim for clear, fast operational judgments, not another puzzle or repetitive housekeeping task.

## CACHE — Preserve the successful reference

CACHE is a leaf, with a distinct READ-oriented service role. Its existing one-PURPOSE SSH policy redirects eligible READ operations to CACHE and reduces their processing WORK and requested LOAD. Reactive configuration changes can redirect active operations, with the existing route/progress tradeoff. Preserve that behavior and its business-value semantics; this discussion proposes no CACHE changes.

CACHE demonstrates that a node's placement and operation semantics can make a small shell interaction meaningful. DB and API should not simply replicate its speed-up with WRITE and EXECUTE labels.

## DB — Activity-driven table maintenance

**Working candidate:** DB is a leaf with a company-defined abstract schema. Normal processing on the DB gradually degrades the efficiency of individual tables, inspired by database bloat and VACUUM. This is game fiction and a deliberately small abstraction, not a PostgreSQL simulator.

- Give each DB a small collection of tables and an internal PURPOSE → TABLE mapping (potentially more than one table per PURPOSE if useful). Tables and mappings should reflect the company, rather than requiring new player-facing table identifiers on every connection. For ecommerce, illustrative tables include orders, customers, products, inventory and sessions; CHECKOUT could map to orders, for example.
- Accumulate degradation from actual WORK performed by operations targeting the DB, using that mapping. WRITE is the natural driver; whether READ also contributes, the relative weights, and the exact accounting boundary (incremental WORK versus operation/connection completion) remain tuning/design questions. Do not accrue degradation merely because time passes on an idle DB.
- Degradation affects the productive WORK rate of operations using the affected table(s), not their requested LOAD, original WORK requirement, or business value. Both READ and WRITE can suffer from degraded tables. For example, an otherwise neutral operation allocated 2 LOAD against a table at 60% efficiency produces 1.2 WORK/s. It may retain its LOAD for longer, indirectly creating contention for other operations.
- SSH displays the DB's schema, table degradation/efficiency and maintenance status. Select a table and initiate VACUUM; no additional typed SQL or vacuum command is necessary inside the shell. A timed maintenance job adds real node LOAD while running and restores the selected table, not the entire schema. Show a timed VACUUMING state and its LOAD impact. Maintenance should continue in simulation time after the SSH window closes.
- VACUUM trades current capacity for future productivity. The operator can choose quiet moments, prioritize important tables, or tolerate degradation while responding to a more urgent threat. There should be no obligation to keep every table at maximum efficiency.

A wave of successful CHECKOUT requests can tell an observant player that orders will soon need maintenance. Legitimate PURPOSEs become useful information in their own right, not merely cover to distinguish from attacks. A DB can be below capacity but slow because of degradation; a well-maintained DB can still be overloaded.

Open: schema size and generation, mapping coverage and multi-table modifier composition, degradation curve/floor, maintenance duration and LOAD cost/reservation semantics, whether maintenance can overlap or be interrupted, concurrent new degradation during VACUUM, and state persistence across shifts. Index maintenance and other DB responsibilities are possible later, not required for this candidate.

## API — Concurrent PURPOSE optimization (candidate replacement for FAST LANE)

Current API allocation priority redistributes capacity. Replace it in a future experiment with a policy that reduces the processing LOAD required by related traffic, inspired by consolidation/shared processing. The value should come from where API sits in the network and which connections are concurrently using it.

### Policy and mechanical effect

- Exactly **one selected PURPOSE per API**. The selection is persistent after SSH closes; changes are immediate at the normal simulation update boundary, with no cooldown or artificial cost. Selecting a PURPOSE does not capture a fixed cohort: current and future matching connections automatically benefit while eligible.
- Use the stable claimed PURPOSE and actual committed route to determine eligibility. API is principally a transit node but can also process traffic terminating there. Count concurrent matching connections using the node, not just traffic destined for it. The benefit belongs to those connections at their actual operation destinations, even when the destinations differ. A route change that bypasses the API removes eligibility.
- A single matching connection has no benefit; more concurrent matches produce a stronger efficiency gain. As connections arrive, finish, or change eligible route, adjust the gain dynamically. Keep the reduction bounded; exact scaling is a tuning question, not a fixed table of percentages.
- Apply a paired requested-LOAD multiplier and reciprocal productive-WORK-rate multiplier, rather than adding transit LOAD, changing allocation priority, or reducing the operation's WORK requirement. If the LOAD factor is m (0 < m ≤ 1), apply m to requested LOAD and 1/m to the WORK-per-allocated-LOAD factor. At full allocation this preserves the connection's otherwise applicable WORK speed. Under contention, reduced demand can improve actual completion times and free capacity for other traffic.
- This is efficiency, not acceleration in isolation, and should not change original business value, service deadline, processing WORK already accomplished, or unrelated effects. For example, two 4-LOAD connections with a hypothetical 0.8 LOAD factor each request 3.2 LOAD and receive a 1.25× WORK-rate factor: 6.4 combined requested LOAD instead of 8, with unchanged uncontended processing speed. The current target-node allocator can remain independent across destinations.

As with existing PURPOSE policies, a matching hostile claim should not be silently excluded based on hidden intent. Helping such traffic may be an unintended consequence. Exact behavior with partial traversal, API-origin traffic, changing aliases/claims, overlapping APIs, modifier stacking and other conditions needs design before implementation; avoid unbounded stacking. This is not an EXECUTE-only restriction: the current proposal organizes traffic by PURPOSE and topology, even though EXECUTE inspired the search.

### SSH presentation: a decision in seconds

Show a live, straightforward list of active PURPOSEs transiting or ending at the API. Make the current configured PURPOSE clear. For each row show:

| PURPOSE | Connections | Affected destination nodes | Current total requested LOAD | Total requested LOAD if selected |
|---|---:|---|---:|---:|
| CHECKOUT | 3 | DB1, AUTH1 | 8.4 | 8.4 (active) |
| PRODUCT SEARCH | 4 | DB2, WEB2 | 16.0 | 9.6 |
| LOGIN | 2 | AUTH1 | 6.0 | 4.8 |
| INVENTORY | 1 | DB1 | 3.0 | 3.0 |

Illustrative numbers only, not approved tuning. Affected nodes are actual processing destinations, not all traversed nodes. The row totals refer to the matching traffic's requested LOAD, not the sum of every affected node's full LOAD. Updating the slot removes the previous policy as well as applying the new one; a future UI could additionally show the net network/per-node impact to make that tradeoff explicit. Preserve an obvious current selection even when no traffic matches.

Select a row to apply the policy. The operator should be able to see where capacity can be recovered without doing arithmetic. Optimizing a smaller group on a struggling DB may be better than optimizing a larger group on idle destinations. The intended feeling is "this can help save the network," not finding a hidden combo or solving a puzzle.

## WEB — Boundary traffic control (exploratory)

WEB's topology role is an external-facing entry into internal services, distinct from API's distribution role. WEB can terminate some requests itself and pass others deeper into the network. It need not be the mandatory ingress for every route or every company; some services may be exposed directly.

A promising but unselected mechanic is admission control / buffering at this boundary: hold or smooth arriving traffic before it penetrates deeper, buying time for maintenance or recovery. Buffering does not erase WORK or business obligations, and excessive waiting should still have consequences. A purpose-specific concurrency limit, temporary hold/release or release-rate policy are candidate variations. Fallback responses, compression or load balancing were also brainstormed, not agreed features. The actual WEB shell, queue model, deadlines and relation to external origins remain open.

## Functional topology grammar and growth

A valid network is not just connected and visually readable. Its graph and traffic must support the operational capabilities of its node types. Strongly prefer, and where useful guarantee, mechanically meaningful roles in generated topologies.

Initial working constraints/preferences for future Connections generation:

- CACHE and DB are leaves (normally degree one), not transit hops. They must have reachable paths and meaningful eligible service traffic. CACHE needs useful READ opportunities; DB needs activity that makes maintenance relevant.
- API should occupy a transit/distribution position with downstream services and routes genuinely passing through it. It can also be a destination. A nominally central API that rarely sees concurrent matching PURPOSEs is not a useful orchestration tool.
- WEB should be an ingress/boundary node where it can influence a meaningful share of inbound demand. Keep its exact role constraint provisional until the mechanic is settled.
- Validate both graph structure and the company PURPOSE/operation mix, origin/destination choices, actual routes, and likely concurrency. Merely assigning a node type to an available position is insufficient. Generation should produce differences in how the network operates and what the player can do, not merely different silhouettes.
- Treat these as new type-specific requirements to reconcile with the older role/grammar proposals. Do not automatically import their Packet-oriented buffer, reroute, fixed spine, or numeric constraints into Connections. Exact hard versus soft validation rules, allowed exceptions, templates, and algorithm remain open.

Player-driven growth should expand the available operational tools as well as the graph. Acquiring a DB or CACHE might add a service leaf; acquiring an API might insert an orchestration point into an existing route/branch; acquiring a WEB might add an ingress or reorganize a boundary. These are examples for future topology selection and expansion, not an approved mutation catalog. Preserve existing network familiarity where possible while allowing meaningful local restructuring. Position matters: the same API on a high-traffic shared branch and on a marginal branch can have very different value.

Run V0 presently switches authored Small/Advanced topology according to its policy. Procedural topology generation, player growth choices, route restructuring, and persistence of operational state between shifts are future work. Layout readability remains important, but functional structure and appropriate traffic should be designed before visual placement.

## Next design questions

Keep the work modular: DB maintenance and the API replacement can be explored separately; WEB is still a brainstorm. Reuse current SSH interaction conventions, WORK/LOAD modifiers and actual operation-route authority where practical. Do not reopen the accepted CACHE mechanic or add a new generic resource/allocator merely to make these ideas work. Future generator experiments should consider these roles explicitly rather than settling a graph grammar in isolation from node mechanics.

The overarching goal is a network worth managing even when no one is attacking it: legitimate traffic generates maintenance obligations and opportunities for relief, and the player's topology choices determine which tools they have to respond.
