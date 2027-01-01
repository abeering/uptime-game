# Connections — Tabbed monitoring workspace, SSH and infrastructure V1 direction

**Status: working design, December 31, 2026.** This preserves the design conversation after the six-tree topology progression and performance stabilization milestones (merged #181–#183). The high-level workspace experiment is promising; it is not an implemented contract, final visual specification, approved hostile mechanic, or Codex implementation brief.

Current authority remains [Current State](Current_State.md), [the windowed workspace and Escape/communications contract](connections-windowed-workspace-comms-v0.md), [node interactions and functional topology](connections-node-interactions-functional-topology.md), [API Configuration V0](connections-api-configuration-v0.md), and [Operation Routing & CACHE V0](connections-operation-routing-cache-v0.md).

## Why another surface?

The fixed board, 3×3 internal positions, nine maximum internal nodes, three permanent ingress positions and physical routes are useful constraints. We should preserve that readable spatial foundation rather than continually adding visual noise to it. They need not define the maximum depth of the game.

The immediate connection/Payload/Worm response loop, intermittent configuration of API and CACHE, and proposed longer-term DB maintenance already create emergent situational dependencies. For example, a player may prefer not to change a useful CACHE policy while existing READs are benefiting, or may wait to isolate a Worm until the cost to legitimate connections is acceptable. These interactions are valuable. The next breadth expansion should also explore explicit mechanical prerequisites (do X before Y), relationships between surfaces, and activity on different timescales. Do not force a multi-step command sequence when one recognizable action is more interesting.

The larger ambition is to give the company and hacker additional, corresponding places to act in the world. The secondary view must not simply duplicate node status or add chores. It should make existing infrastructure more understandable, create new opportunities for investigation and intervention, and accommodate future entities without demanding more slots/edges.

## One permanent monitoring window, two perspectives

Retain the existing docked terminal, status strip and single network-side window; the permanent terminal remains the main command input. The monitoring window alone is tabbed:

| Surface | Responsibility |
| --- | --- |
| NETWORK | Immediate spatial awareness: routes, traffic, moving entities, capacity and important compact status signals. |
| INFRASTRUCTURE | Node-specific live instruments: current configuration, relevant internal activity, upcoming work, maintenance and observations. |
| SSH | A focused, machine-local environment for investigating, configuring and acting. |

`inspect` retains targeted detail; `logs` retains historical/operation evidence. Neither is replaced by a monitoring view or by SSH.

A player switches between NETWORK and INFRASTRUCTURE via contextual Tab. Both are views of the same simulation; switching must not pause, reset, reroute, rebind or change the authoritative network. Keep the same coarse internal spatial skeleton and node identities—even on a full board. In INFRASTRUCTURE the cards expand into the connection corridors; physical paths and traffic graphics are not required in that view. The expanded cards are instruments, not a second graph or a replacement topology. Transitions can be animated to make the spatial correspondence apparent: **do not lock node names, meters and internal subcomponents to pixel-identical positions**. Each view can optimize its hierarchy. This is a tabbed window in the fiction and a spatially continuous transformation in the presentation.

A previously opened SSH, CLEAN or INTRUSION window belongs to the same shared workspace, not to one tab specifically. The terminal and active keyboard/interaction state should not be re-created or relocated on switching. Keep the established 32% terminal split. The existing policy of non-modal communication and independent input ownership remains important.

The standalone HTML **Infrastructure View Lab V0/V0.1** explored a nine-node, three-ingress state from seed 1701 (`r.1.1.3.1.1.1`). The original pass held names and core instruments at the same pixel positions; V0.1 allowed the internal title and LOAD display to animate into natural expanded-card positions. The high-level result felt promising in human review. All telemetry, future mechanics and sampled command behavior in the lab were illustrative; neither the lab nor its offscreen rendering approximation establishes production behavior.

### Information rather than additional resources

- Keep the deliberately simple LOAD/WORK abstraction. Do not add CPU/MEM/DISK simulation or extra resource meters simply to fill the new canvas.
- The NETWORK can eventually breathe: use compact status symbols rather than explanatory words where recognition remains sufficient. Preserve the information needed for split-second threat responses. Do not hide existing necessary evidence behind gratuitous tab switching.
- INFRASTRUCTURE is an **instrument panel, not an inventory**. Prefer compact, changing, actionable summaries (recent or active table access, configuration, maintenance status, a limited sample/count of work). Do not list every table, session, file or job on the expanded card. Select/count rows using honest, explainable relevance, activity or recency; do not silently prioritize known-hostile entities based on hidden truth. Deeper and overflow detail may belong to the node's SSH information panel or existing commands. Everything actionable is keyboard-addressable; row IDs should cross-reference existing connection/node IDs where relevant.
- Nodes may have different instruments. API and CACHE already have real policies and eligible operation activity to display. DB's proposed table maintenance and table access provide a natural next example. AUTH's reported user/session relationships, JOBS' autonomous scheduled work and FILES' asset activity are later hypotheses, not requirements of this slice. A network-wide AUTH register for connections not traversing AUTH would need an explicit information/fiction model; do not assume it from the current graph.
- The two views provide different, complementary observations. For example, a claimed PURPOSE on a connection and the table that it actually accesses could be compared across views. Neither must automatically classify an entity as hostile. Present known observations honestly; a proposed deception mechanic would require its own rules and readable evidence.

## Contextual Tab and SSH as an interaction surface

The current [windowed workspace](connections-windowed-workspace-comms-v0.md) distinguishes typing ownership from LIFO Escape ownership. Preserve that contract. The additional direction is **window-local Tab**:

- With the permanent monitoring workspace as the current input context, Tab selects NETWORK or INFRASTRUCTURE, leaving the permanent terminal command and draft input intact.
- With an active SSH interaction window, Tab cycles that window's available panels. This can be informational pages and operational pages, not just multiple configuration operations. The player need not use a mouse to view either kind. Existing arrow/Enter selection and Escape behavior are the starting point for operational pages.
- Closing SSH returns Tab to the restored input context; when that context is the permanent workspace, restore the selected monitoring view rather than returning to NETWORK automatically. A window without contextual tabs should not silently switch the background monitoring view during its interaction.
- The exact arbitration for nested interactions and non-modal calls is a design/validation question. The working preference is that Tab follows the active input context, not simply the last visible window or LIFO Escape target: a non-modal communication that receives Escape must not steal typing or contextual Tab. A fresh Escape still acts on the established dismissal stack and must not cascade. Test no-context, interrupted SSH, CLEAN/INTRUSION, passive messages and return-to-terminal cases. A small visible Tab affordance can communicate which context has it; do not prescribe a new focus framework.

SSH becomes a place to investigate local activity and take action, not exclusively a single policy selection panel. A compact infrastructure indication can motivate opening SSH; a fuller informational page may explain what is happening, while another page permits the operation. An SSH page can present continuing events or actual diagnostics; it is not necessarily a minigame or a static encyclopedia. Future hostile activity may alter machine state, interfere with local tools or create an explicit prerequisite for an operation. Preserve truthful implemented tools until such behavior is explicitly designed.

## Proposed first combined vertical slice

Explore the three pieces together rather than building a generic tab system with no meaningful gameplay user:

1. **Infrastructure monitoring interface:** shared same-board view switching and compact per-node instrumentation, with actual available data for API/CACHE and an appropriate minimal state for other existing nodes. Test 3–9 internal nodes, fixed anchors across both views, terminal keyboard focus, independent simulation clocks and overlays. Do not reopen fixed-board topology generation, run progression, or performance stabilization.
2. **SSH contextual panels:** use at least one useful informational page alongside operational pages, accessible by contextual Tab. Reconcile the existing API and CACHE shells with this model using their actual current configuration and activity; preserve their operation semantics and current commands. No mandatory additional interaction merely because a view exists. The proposed concurrent-PURPOSE API optimization replacing FAST LANE is an independent design candidate, not silently adopted here.
3. **DB infrastructure + SSH V1:** use the previously discussed DB maintenance candidate as the first complete new node interaction, with observable state in INFRASTRUCTURE, deeper information and the maintenance operation in SSH, and real consequences on NETWORK. This combined slice is the next design target, not yet authority for specific tuning or implementation.

### DB V1 starting point

Retain the [DB working candidate](connections-node-interactions-functional-topology.md#db--activity-driven-table-maintenance): a small, company-defined abstract schema; eligible operations use an internal PURPOSE-to-table mapping; degradation accumulates through actual DB WORK, not idle time; degraded tables reduce productive WORK efficiency, not requested LOAD or original WORK/value; a targeted, timed VACUUM adds real node LOAD and restores a selected table. Maintenance continues in simulation time after SSH closes. This creates a productive cost/benefit decision without requiring perfectly maintained tables.

The expanded DB instrument can summarize maintenance state and selected relevant table activity, rather than displaying the whole schema. Idea: an SSH information panel can show the small schema/efficiency/actual access context, including observable connection identity, while an operational panel selects VACUUM and reports its progress and cost. The player can inspect/log the relevant connection independently. A legitimate sales report with an unexpected `credit_cards` access is an illustrative anomaly, not an implemented mapping or agreed hostile behavior. Actual access evidence would need to come from an authoritative modeled operation and should be consistent with any logs, not generated solely as UI decoration.

Open questions: schema/mapping coverage, actual access vs claimed PURPOSE semantics, how to expose the observations (including bounded history and concurrent operations), degradation rate and accounting, maintenance cost/duration/concurrency/interruption/restoration, whether state persists across shifts, and whether the first slice includes any new hostile anomaly or only the maintenance/observation foundation. Do not assume a general scheduled-job system is required to support VACUUM.

## Scenario seeds for the next discussion (not selected mechanics)

- **Create a maintenance opportunity.** A busy DB has a degraded table and legitimate READ traffic. The network shows actual demand and slow operations, the infrastructure instrument identifies the degraded table, CACHE can redirect compatible READs under its existing rules, and DB SSH allows selecting and starting maintenance. This is a situational dependency, not a forced CACHE prerequisite. API's existing allocation policy may help prioritize matching traffic but does not create extra capacity.
- **A policy helps the wrong traffic.** An API or CACHE policy is beneficial to a claimed PURPOSE, including a hostile connection with that claim. The operator sees the selected policy and actual eligible/rerouted activity in infrastructure/SSH, and inspects or logs a specific connection before deciding whether to retain or change the policy. Preserve the existing policy's ignorance of actual hostile intent.
- **Compare claimed and observed work.** A connection's claimed reporting PURPOSE looks ordinary on NETWORK; DB's instrument or SSH information page lists an observed unexpected table access for that ID. The operator can cross-check the expected mapping/history via SSH/inspect/logs and decide whether to intercept. Treat observed access and reported identity separately from true intent. This is a candidate for a new investigation surface, not required for the first maintenance mechanic.
- **A mechanical prerequisite.** A later hostile condition could prevent a maintenance or diagnostic operation until a particular prior action is completed. For example, an explicitly signaled local obstruction needs to be removed before restoring the affected asset. Exact conditions, readably conveyed prerequisites, consequences, alternate actions and counterplay are deliberately unapproved. The point is to investigate cross-surface cause/effect, not add arbitrary extra commands.

Scheduled jobs, tunnels, rogue ingress, deeper asset/control systems and hacker communication are preserved as future directions. They may occupy or connect these surfaces, but should earn their own gameplay role before becoming implementation scope. Do not build a generic operating-system simulator or populate every node with obligatory housekeeping.

## What to learn in play

- Does Tab feel like revealing another meaningful layer of the same network rather than leaving the game?
- Can a player form a useful decision after a brief glance, and return to NETWORK without losing their spatial orientation or existing command input?
- Does SSH information allow new investigation and meaningful operations instead of duplicating `inspect` or forcing unnecessary tabs?
- Do API, CACHE and DB make each other more interesting under real traffic without introducing AI reactions or company demand that are impossible to manage?
- Do future hostile and company activities interact with these surfaces through understandable cause, evidence and action?
- Is there a concrete mechanical prerequisite worth introducing after the baseline, beyond already-emergent capacity and timing tradeoffs?

Keep this a small, purposeful vertical slice. Retain the #182/#183 performance harness and avoid rendering/relayout duplication just to keep the hidden view live. Additional mechanics and exact presentation/input contracts should be settled before the corresponding Codex handoff.
