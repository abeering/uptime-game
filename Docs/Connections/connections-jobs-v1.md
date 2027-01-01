# Connections — JOBS and scheduled TASKS V1

**Status: agreed mechanical direction, January 1, 2027.** Working design for a later implementation pass; not executable behavior or final balance. The specific task catalogue, generation parameters and hostile content remain to be chosen. This builds on the existing [topology progression](connections-topology-progression-v1.md), [infrastructure monitoring and SSH](connections-infrastructure-ssh-db-v1.md), [connection lifecycle](connections-lifecycle-v1.md), [operation routing and CACHE](connections-operation-routing-cache-v0.md), and [business reliability and shift objectives](connections-business-reliability-shift-v0.md).

## Intent

JOBS introduces controllable background business work and a reason for legitimate internal-origin connections. It adds another time horizon to the player's existing workload: not just whether a connection should survive, but **which work should run now and which can wait**.

Acquiring JOBS should be a tradeoff. Background scheduling gives the player an opportunity to defer work that would otherwise compete with time-sensitive traffic, and can allow foreground services to finish sooner. It also introduces internal activity, a queue of obligations and another place requiring attention. JOBS need not be a universally beneficial upgrade, nor must a finished first version establish an optimal acquisition economy. The exact foreground-to-background work substitution is still open; do not simply promise a global LOAD reduction or silently add uncompensated legitimate demand.

Keep the mechanic as small and honest as API, CACHE and DB. The new management interaction is an ordered list and a global play/pause toggle, not a second resource simulation, task editor, or bespoke minigame for every kind of work.

## Entity and ownership

- TASK is a first-class scheduled obligation owned by one JOBS instance. It is specific to JOBS, in the same spirit as tables being specific to DB. Other nodes can initiate scheduling and receive execution traffic, but do not own general-purpose TASK queues. QUEUE and VACUUM retain their existing identities; do not generalize them into this mechanic.
- Each JOBS instance owns its own ordered queue and a tunable positive number N of concurrent execution slots. Duplicate JOBS nodes therefore have separate queues, controls and capacity; they can serve different portions of the network.
- A task has a stable identity, source/provenance, intended target and ordinary operation definition, preserved execution progress, deadline, existing business importance where applicable, and an eventual terminal outcome. It can be waiting, connecting/running, suspended, completed or failed/canceled. This is a conceptual lifecycle, not a required class or enum layout.
- A task exists independently of a visible connection while waiting or suspended. A running task uses exactly one ordinary internal-origin execution connection. There is no independent local task WORK loop, extra CPU/memory/storage resource, or duplicate LOAD for the task itself.

## Three ways to create a task

All three paths enqueue the same entity in the same queue. The distinction is how it came to exist, not three different scheduling systems.

1. **Autonomous legitimate work.** When JOBS exists it can receive scheduled legitimate tasks without a corresponding incoming connection. A clean JOBS does not spontaneously generate hostile tasks.
2. **Direct scheduling.** An external connection to JOBS completes a scheduling operation at an actual compatible JOBS destination. That successful completion creates a task.
3. **Indirect scheduling.** A tunable fraction (conceptually one in N eligible completions, not a fixed tuning) of ordinary WRITEs to another node can cause a single new, short internal connection from that actual node to JOBS. Completing its scheduling operation creates a task.

Example of the third path:

```text
EXT1 → API1    WRITE completes, eligible one-shot follow-up
API1 → JOBS1   scheduling connection establishes and completes
JOBS1          task enters the ordered queue
JOBS1 → DB1    execution connection starts when task occupies a slot
```

The API example is illustrative; scheduling is not a new persistent infection or installed spawner on API. A successful selected WRITE produces **one** internal scheduling connection, not a recurring child generator, and does not enqueue the task directly. Killing the carrier before the triggering completion prevents that follow-up; killing the internal scheduler before its own scheduling completion prevents the task. Likewise killing a direct scheduler before completion prevents creation. A completed scheduling effect is not undone retroactively by killing its former source.

Preserve causal provenance for the original operation, scheduling attempt, task and execution connection. Actual routing, compatible targets and topology availability are authoritative. If the requisite JOBS or a compatible reachable execution target does not exist, do not create phantom work or route to an unrelated service just to preserve a roll. Use normal connection generation and arrival/availability behavior for physically legal internal paths, including when the network is temporarily impaired. Do not recursively turn task execution WRITEs into new schedulers by default.

This gives us meaningful internal-origin legitimate motion using the existing connection grammar, rather than a second visual traffic system.

## Execution, order and suspension

A playing JOBS automatically executes the first N unfinished tasks in its queue (or fewer if fewer are present). An illustrative initial setting is two slots, not a settled tuning. The slot is occupied by the task even while its execution connection is establishing. Reordering or cancellation recomputes which tasks are in the active set; a new task normally joins the end of the ordered list.

Each admitted task initiates a normal JOBS-to-target connection, with the usual physical traversal, destination/operation eligibility, inspection, behaviors and resource allocation. The actual destination requests LOAD and performs productive WORK using the existing rules. API and CACHE policies, DB table access and degradation, and relevant consequences should apply through the ordinary operation model rather than task-only copies. An incoming scheduler can itself request LOAD at JOBS as ordinary destination traffic; an outgoing task does not consume a second copy of the destination's LOAD at JOBS merely because it originated there.

Moving a task out of the first N, or pausing JOBS, **suspends** its execution:

- The connection departs from the visible network, stops traversal/processing and releases its LOAD. This is suspension, not a kill, timeout, failure or successful completion.
- Its already performed WORK is preserved; its deadline continues to count down.
- On admission again, the same task reconnects normally from JOBS along a legal route, with ordinary establishment/travel time. No instantaneous reappearance at its former target, arbitrary extra cooldown or new task is required.
- Maintain normal operation-specific route/redirect semantics. For example, suspension should not by itself discard performed WORK; if an ordinary changed CACHE destination requires a progress reset under the existing routing contract, that interaction must be resolved explicitly rather than granting a free redirect or ignoring the real route.

A reorder within the active set or within the waiting set does not unnecessarily reconnect anything. Only membership changes affect execution. Global PAUSE suspends all scheduler-owned execution connections for that instance; incoming scheduling connections, new arrivals and deadlines continue. PLAY admits the current first N. Other nodes, other JOBS instances and unrelated traffic are unaffected.

This intentionally has no independent hold flag per task. A player can move a task down the queue to favor a different obligation, or pause all execution to free resources. The limitations of those two controls are part of the experiment.

## Deadlines and outcomes

The pressure is a choice between **destination, execution time and deadline**. The player needs to know where the work competes for capacity, approximately how long it would take at nominal uncontended allocation, and how much time is left before it must finish. Existing IMPORTANT weighting may make some failures more consequential; do not create a separate importance economy.

- A task's deadline begins when the task is created. It is an absolute simulation deadline and runs while waiting, paused, suspended, connecting or processing. Neither first execution nor reconnecting resets it. The task-owned execution connection must not impose a contradictory, freshly restarted service deadline.
- Queue and suspended tasks consume no processing LOAD. Pausing and reordering are not failures in themselves. Their costs are elapsed deadline time, normal reconnection time and possible loss of opportunities to earn business CREDIT.
- Successful execution completes the task once. A legitimate task that misses its deadline, is canceled, or whose execution actually fails has a permanent failure outcome. A queued task can expire without ever having acquired a connection ID. Use ordinary deadline/terminal-boundary semantics and existing business consequences, not a second failure counter.
- Killing the live task-owned connection with the existing `kill` command cancels the task outright. It is not put back in the queue, and no retry or fresh ID is generated. Do not confuse an ordinary infection-spawner child from JOBS with a task-owned execution connection.
- The queue's cancel control must also cancel a task that has not started, is suspended, or is currently running. It has the same underlying terminal consequence as canceling its work through the live connection, including preventing any uncompleted hostile effects. Release the execution slot and admit the next eligible task normally.
- A real terminal connection failure (e.g. timeout/availability cancellation) also resolves the associated task once, rather than silently requeuing it. At shift end, follow the existing run boundary and unfinished-work treatment; do not manufacture cancellation failures by tearing down presentation or rebinding the next topology.

A legitimate task's successful business CREDIT and failed business obligation use the existing shift accounting. The task and its execution connection are one obligation; never award both a duplicate connection and task credit or charge both a connection and task failure. The exact allocation of credit/failure across an original foreground operation, any scheduling connection and the background obligation is an outstanding content/accounting decision. Preserve actual independent business work where applicable, but do not accidentally count a scheduling relay as another complete business job merely because it has a connection ID.

## Player controls: two SSH panels

`ssh JOBS1` (or the actual instance ID) uses existing contextual Tab and Escape ownership. There are exactly two proposed panels for this baseline.

**CONTROL**

- Shows PLAYING / PAUSED and execution slot use.
- Enter toggles the scheduler's PLAY / PAUSE state.
- No effect on unrelated connections or other JOBS nodes.

**QUEUE**

- The ordered list shows a stable task ID, associated connection ID if assigned/known, target, remaining nominal execution time, deadline time remaining and existing IMPORTANT indication where applicable.
- Distinguish the currently executing top N from waiting/suspended tasks, and indicate paused or connecting state when relevant.
- Up / Down selects a task; Left moves it one position earlier; Right moves it one position later. **X cancels the selected task**, whether executing or waiting.
- Selection follows task identity through reordering and live queue updates. For a list longer than the visible panel, a simple keyboard-scrollable viewport (e.g. five rows as in existing SSH) is sufficient.

Tab switches these two panels; Escape closes the current SSH window under the existing shared LIFO rules. No individual pause buttons, new terminal TASK command language, third ACTIVITY panel, mouse requirement, task-editing UI or extra selection grammar. Ordinary `inspect`, `logs` and `kill` continue to address the actual live connection.

Example queue display, illustrative labels and numbers only:

```text
JOBS1  PLAYING  2/2

TASK  CONN  TARGET  EXEC LEFT  DUE IN
T01   B4    DB1        12s      30s   RUN
T02   Q2    FILES1      8s      18s   RUN
T03   —     DB1         5s      14s   WAIT  !
T04   —     API1        9s      55s   WAIT
```

If DB1 is under pressure, the player might move T01 behind other work or pause all tasks to let short-lived foreground traffic drain. T03's short remaining time but early deadline and higher importance may instead justify advancing it. Resuming the queue is a resource/timing decision, not an automatic answer to every overload.

## Identity and the three surfaces

Use a separate stable queue identity (e.g. T03, scoped unambiguously to its JOBS owner and shift) and an ordinary connection ID assigned on the task's first actual dispatch. Keep that connection's identity associated with the same task across suspension and resume, rather than rerolling the finite per-shift connection ID pool on every reconnect. A never-started task has no connection ID. This is one logical execution with multiple establishment intervals, not multiple business outcomes.

The actual connection uses the existing canonical ID allocation and visible identity/alias/revelation rules. The queue must not reveal a hidden canonical ID, hostile truth or otherwise bypass the investigation grammar. Do not introduce a special kill syntax. A small distinctive presentation marker (a clock-like glyph is a candidate) identifies **scheduler-controlled** connections, so the player knows they can defer them through SSH. It does not classify their intent. Ordinary internal-origin connections, including unrelated Spawner children and scheduling calls, should not acquire the marker merely for having an internal origin.

| Surface | Proposed player-visible information |
| --- | --- |
| NETWORK | Existing JOBS LOAD instrument; compact occupied/available execution slots (e.g. 2/2) and a clear PAUSED state. Ordinary execution paths and IDs carry the scheduler-control marker. No task list or deadline inventory. |
| INFRASTRUCTURE | Compact running/slot and waiting counts, pause state, and one useful deadline summary (e.g. NEXT DEADLINE: DB1 · 14s), alongside existing LOAD. Keep the card glanceable: no full queue, per-task controls or hidden hostility labels. |
| SSH | Full operational queue and CONTROL panels above. The player can understand, reorder, pause or cancel work without leaving the existing keyboard-driven workspace. |

These are information and interaction requirements, not final visual styling. Preserve the shared monitoring board, its animation, fixed topology limits, terminal split, contextual Tab and independent Escape/input ownership. Avoid reopening the broader presentation overhaul merely to add JOBS.

## Hostile pathways and future breadth

The principal new surface for the hacker is the ability to turn legitimate-looking scheduled work into internal traffic and compete for the same queue slots. Hostile tasks must have a causal origin: for example a genuinely successful malicious scheduling operation, or a future infection on JOBS that creates malicious tasks. An otherwise clean scheduler must not invent malicious autonomous tasks from nowhere. A clean JOBS accepting a malicious external/internal scheduling connection is a candidate distinct from infection-driven autonomous spawning; exact hostile scheduling definitions and infection behavior have not been selected.

Execution follows the ordinary connection grammar so a task can eventually carry the same kinds of harmful behaviors as other connections, or contribute to pressure on DB maintenance, API routes and other services. It does not need a bespoke destructive effect for every task type. Pausing/reordering manages the consequences of work; it does not clean an infection or guarantee a malicious task is neutralized forever. Canceling the task before harmful completion does prevent that completion.

For now, leave named business/hostile task recipes, company/hacker event compositions, persistent JOBS infections and exact eligibility/behavior for a subsequent design decision. Do not add a generic scheduler to every infrastructure type or assume a universal rule that all internal traffic is legitimate.

## Remaining decisions before implementation

- Choose a small initial compatible workload catalogue and source/target mapping (including how existing PURPOSEs and ordinary direct JOBS operations relate to scheduling). The sample API/DB/FILES labels above do not add production purposes.
- Decide the scope of the first hostile task pathways and any eventual attack-event content. Retain ordinary existing hostile connections in networks without JOBS.
- Pick provisional configurable concurrency, spawn opportunities, deadline slack, execution WORK/LOAD and importance mix. Establish planned, manageable load distribution rather than reacting to live utilization or quietly retuning the established progression baseline. Decide how much foreground work is shifted into background work and account for its real business value once.
- Choose supported starting states, exact queue-ID format and compact presentation marker. Preserve per-shift reset and independent duplicate-instance ownership.
- Resolve technical edge cases for retained connection identity, deadlines and actual-path changes under suspension, and ensure recording can explain each task's source, queue changes, dispatch/suspension/resume, and final outcome independently of view state.

Implementation review should demonstrate the three creation paths, interrupted schedulers, ordinary internal routing and interactions with API/CACHE/DB, deadline handling while paused/waiting, reordering across the slot boundary, progress-preserving reconnect without ID churn, cancellation by X and by kill, exact-once business receipts, duplicate JOBS independence and no-JOBS compatibility. Use deterministic fixtures and rendered/keyboard witnesses as appropriate, including heavy-route churn against the existing performance baseline. Do not replace the topology generator or build new progression rules as part of this mechanic.
