# Connections — Offline topology evolution lab V1.1

[Download the standalone HTML](uptime_topology_evolution_lab_v1_1.html) · [Design decisions](../../Connections/connections-topology-generation-v1.md) · [Proposed Unity experiment](../../Connections/connections-topology-snapshot-loading-v0.md) · [#174](https://github.com/abeering/uptime-game/issues/174)

Save the HTML using **Download raw file** on GitHub or open it directly from a checkout. Open the local file in a desktop browser with JavaScript enabled. The lab contains its own scripts and styles and runs offline. The network area represents just the game board. Its size on the page does not change the game's terminal split.

## First comparison

1. Keep seed `1701` and the initial settings. Wait for **Tree complete**. Expect 1,093 states, 729 paths to nine and no invalid states.
2. Choose **Revisit CACHE1 → DB2**. Branch `r.3.2` has five internal nodes. Inspect the two departures from API1's right face in **Clearance**. Click a link to isolate its reserved space. Toggle summaries and rails independently.
3. Press **1**, **2** and **3** in turn. Compare the same starting network under **Changes**, **Expected flow** and **Trace route**.

| Offer | What changes | Question for the operator |
| --- | --- | --- |
| `r.3.2.1` | API2 takes EXT1 and AUTH1. API1 keeps the database and cache branch. | Which requests can a policy at API1 still reach? |
| `r.3.2.2` | JOBS1 attaches to API1 as a leaf. | Which work gets a new destination? |
| `r.3.2.3` | FILES1 and a new EXT2 both attach to AUTH1. | What would one probe on the old entrance miss? |

Use **→** to follow, **←** to go back and **C** to toggle clearance. Click any stage to compare an earlier choice. **Full tree** lets you filter by internal count, branch ID or layout feature and **Inspect** an existing state. **Reset path** clears choices without drawing another tree. **Tuning** changes generation settings when applied.

### Saving a finding

- **Export path JSON** records the current comparison, its sibling offers, route or active edge where applicable, and the visible path. The lab fills future previews with the first available option. Inspecting a branch also places it on the path. Use `selected`, `review`, `preview` and each state's `selection` to distinguish decisions from inspection and defaults. Record the exact `states[].id` you mean.
- **Export tree JSON** in **Full tree** saves all branches once generation completes. It can be large. A seed, version, settings and branch ID usually suffice for review. Keep a path export for exact coordinates. Offer numbers can change when settings or the engine change.
- Use the endpoint key such as `API1~DB2` when discussing a physical link. Short labels such as `E3` belong to the current comparison.

## Default growth settings

The root is fixed to API1, AUTH1, DB1 and EXT1. Each column below is the **number of internal nodes after the addition**, independent of shift number. The first six rows are relative draw weights. A zero excludes a type at that size. The final three rows are chances to *try* an extra feature in a candidate search. Geometry and scoring can still favor an alternative.

| Type or opportunity | 4 | 5 | 6 | 7 | 8 | 9 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| API, DB, WEB (each) | 1 | 1 | 1 | 1 | 1 | 1 |
| AUTH | 0.55 | 0.55 | 0.65 | 0.75 | 0.80 | 0.85 |
| CACHE | 1 | 1 | 1 | 1 | 1 | 1 |
| JOBS | 0.4 | 1 | 1 | 1 | 1 | 1 |
| RPT | 0.4 | 0.4 | 1 | 1 | 1 | 1 |
| FILES, QUEUE (each) | 0 | 0.4 | 1 | 1 | 1 | 1 |
| Second entrance | 18% | 34% | 38% | 44% | 46% | 50% |
| Third entrance | 0% | 0% | 0% | 14% | 30% | 42% |
| Additional loop | 0% | 8% | 15% | 22% | 28% | 30% |

Try different acquisition types without replacement within a decision, aiming for three offers. Each instance already owned multiplies that type's weight by 0.68. CACHE has an additional 1.08 multiplier. Only the next entrance is considered, and loop opportunities stop at two independent cycles. The diagnostics explain rejected types and why a particular placement won. Scores are local to a candidate type.

## Clearance model

A route must fit simultaneously with every other route, including their hypothetical summaries. The lab sweeps a 90-unit band with square corners, offsets paired attachments by 48 units each way and reserves one 130 × 134 rectangle per edge. The example fits six 56 × 29 identities and six 12-unit rails with 2-unit gaps. Six is a drawing assumption, never a traffic cap.

A rectangle can overlap its own band. Other bands and rectangles need 6 units of separation. Allow 3 units to unrelated cards and the board boundary. A bend beside a shared attachment needs a free approach at its other end. Real lane packing, sockets, labels, summary placement and transitions still need Unity review.

## What the flow overlay means

Six example business PURPOSEs and three illustrative workloads (storefront, dispatch and archive, marked †) supply fixed relative demand. Select the first available service type in each purpose's preference list, share weight equally across its instances and entrances, and route by fewest hops with sorted neighbor IDs breaking ties. The optional CACHE scenario directs selected READs to available cache instances. These policies illustrate possible coverage, including configurations beyond today's SSH bindings.

An edge's share is the fraction of modeled demand whose route touches it. One operation can touch several edges. The overlay does not simulate timed arrivals, deadlines, simultaneous LOAD, threats or player actions. Adding a service does not increase total demand.

## Recorded checks

V1.1 default settings, December 14, 2026. Counts below describe branches, including different histories that reach equivalent layouts. To reproduce, generate each seed, inspect **Full tree** or filter a tree export to `depth === 9`. Count EXT nodes and check `space.shared > 0`.

| Seed | All states | Paths to nine | One EXT at nine | Shared face at nine |
| --- | ---: | ---: | ---: | ---: |
| 1701 | 1,093 | 729 | 29 | 633 |
| 42 | 1,093 | 729 | 60 | 661 |
| 9001 | 1,093 | 729 | 96 | 652 |
| 314159 | 1,093 | 729 | 122 | 648 |
| 2026 | 1,092 | 728 | 68 | 602 |
| 77 | 1,093 | 729 | 84 | 643 |
| **Total** | **6,557** | **4,373** | **459** | **3,839** |

All states passed the lab validator. Every branch could reach nine. Seed `2026` at `r.2.1.2.1.2` had only two offers. For seed `1701`, 310 of 1,092 expansions moved existing equipment, 707 removed at least one old link and 562 redrew a retained link. These counts overlap. The 729 endings gave 726 distinct combinations of labeled slots and endpoint pairs.

### Why keep the second entrance optional?

A single entrance survived in 10.5% of all final branches. A player who always prefers offers without another entrance can often keep one. With equal seed weights and uniform choices among the preferred offers, the probability of finishing with one entrance rose to 87.3%. At 18 of 424 single-entrance decision points, every option added EXT2. This can occur naturally without a deadline.

For a concrete comparison, take `1701 / r.3.2.3`. Recompute the overlay with only EXT1 active, keeping FILES1 and the same internal links. Then split the same demand evenly between both entrances.

| Modeled quantity | EXT1 only | Both entrances |
| --- | ---: | ---: |
| Largest share passing through any single edge | 100% | 50% |
| Share bypassing API1 | 0% | 9.8% |
| Mean hops per operation | 1.60 | 1.91 |

This example adds a place to watch and increases average travel. Other layouts can behave differently. Across the sample, 189 of 395 first additions of EXT2 still had an internal edge carrying over half the modeled demand. In 81 of 395, the second entrance lowered average hops compared with the same expansion using only EXT1. These are calculations from the example routes. Actual probe effectiveness depends on who arrives, when the probe runs and which connections are eligible.
