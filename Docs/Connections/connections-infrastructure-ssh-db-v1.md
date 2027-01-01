# Connections — Infrastructure monitoring, SSH and DB V1 implementation

**CORRUPTOR V1 continuation:** the [infection/attack implementation](connections-corruptor-db-attack-events-v1-implementation.md) adds table-specific productive wear and SSH-local maintenance obstruction. The #185 model, ordinary maintenance and evidence below remain the baseline.

Implementation from main `f3174c1`, including merged performance PR #183. The
[agreed combined design](connections-tabbed-monitoring-infrastructure-ssh-v1.md)
is the milestone authority. This is a playable experiment with provisional
numbers; it does not implement the proposed replacement API, new PURPOSEs,
a generic scheduler, or additional resource types. Packet is unchanged.

## Workspace and ownership

Small, Advanced, Endgame and the topology snapshot scene have one monitoring
window. Tab switches NETWORK / INFRASTRUCTURE while the permanent workspace owns
input. Shift+Tab also switches the two views. The existing 32% terminal split,
node identities and simulation transforms remain. Infrastructure instruments
expand from those same anchors over 0.28 unscaled seconds into 296×220 instruments; route/traffic art fades
out, without rebinding routes, moving nodes or resetting any clocks. Instruments
are reusable serialized prefabs, instantiated once per actual topology binding.
Hidden infrastructure instruments do not poll telemetry; visible instruments
update at 5 Hz; geometry animates at frame rate. There is still one shared network layout
owner; monitoring never asks it for another solve. Its lifecycle/geometry stays
available for return to NETWORK. Existing overlays remain in their shared layer.

The scene instances inherit the shared SSH prefab's 700×660 frame. Selection
rows, active text bounds and keyboard hints stay inside that frame at both
supported resolutions; scene-local legacy size overrides are removed.

SSH owns its own Tab / Shift+Tab while active. API/CACHE have CONFIGURATION and
ACTIVITY; DB instances have MAINTENANCE and ACTIVITY. CLEAN and INTRUSION block
background Tab. A call can own Escape while typing/Tab still belong to SSH.
Closing an interruption restores SSH; closing SSH restores the selected monitoring
view and terminal. Native TMP Tab events are consumed without submitting a draft.

API/CACHE display at most five choices, including the explicit NONE row. Arrows
scroll the highlight, printable characters filter, Backspace removes characters,
and Enter commits the highlighted canonical ID. Case, spaces and separators are
ignored for partial matching of existing labels/IDs. Empty results cannot commit.
The current policy remains visible independently of search and browsing never
changes it. Choices use the existing compatible PURPOSE catalog, not live traffic
or hidden intent. API includes compatible ordinary routes using that API and
compatible READ purposes whose potential CACHE route uses it. This is anticipatory
catalog eligibility: selecting the PURPOSE does not grant a benefit until the
actual committed route traverses API. CACHE's READ catalog remains independent
of that transit requirement. Existing weights, caps, reactive redirects, discarded
progress and hostile eligibility remain unchanged.

## DB state, commitment and evidence

Every DB / DB-numbered node owns an independent schema of **products, customers,
orders, inventory**. A fresh shift/Preparation binding creates healthy tables,
empty bounded activity and no VACUUM. No maintenance debt carries across shifts.

Each actual DB operation commits one table with its actual destination/route.
A stable FNV hash of canonical connection ID, natural-load seed, operation index
and DB instance selects one allowed table. No scheduling RNG is consumed. A
same-operation return to that DB reuses its prior access object and table;
CACHE decisions that retain the same destination do not reroll access. A CACHE
READ has no DB access. Already performed wear remains after a redirect/kill.

| Existing canonical PURPOSE | READ expected tables | WRITE expected tables | EXECUTE expected tables |
| --- | --- | --- | --- |
| product-lookup | products, inventory | products | products, inventory |
| customer-login | customers | customers | customers |
| cart-pricing | products, inventory | orders | orders |
| order-submit / logs-checkout-evidence | orders, customers | orders | orders |
| inventory-sync | inventory, products | inventory | inventory |
| sales-export | orders, products | orders | orders, products |
| queue-dispatch / file-archive | orders, inventory | inventory | inventory |
| All other authored, diagnostic, hostile, fallback or later compatible IDs | products, orders | orders, inventory | inventory |

The last row is an explicit compatibility fallback, not a new PURPOSE or a change
to destination eligibility. Missing optional nodes and duplicate DBs retain their
existing traffic bindings. `DatabaseSchema.Expected` is the executable mapping.
Observed table names are not inferred from claimed activity text.

A committed access is **planned** during traversal. It enters DB ACTIVITY on the
first processing allocation boundary, including a zero-efficiency operation
waiting there; it is not displayed as completed WORK. ACTIVITY retains the most
recent 32 accesses per DB, ordered by observation, with five navigable rows.
Rows follow the existing known-identity/alias rules (with the observed label retained for history), actual operation/table, claimed PURPOSE,
actual productive WORK and current/prior/waiting outcome. They carry no hostile
color or automatic anomaly classification. The compact instrument shows counts,
lowest efficiency, maintenance and only the most recent observation.

The current inspect operation token includes the actual table and a planned
suffix before processing. Existing LOGS keep their authored earned activities;
no table names or contradictory replacement logs are invented. Recorder schema 4
has additive DB tuning/policy metadata, concrete per-operation behavior data,
planned routing table/observation state, `db_access_began`,
`db_operation_completed`, `db_vacuum_started/canceled/completed`, and DB snapshots
with table efficiencies, actual access history and maintenance. Recording remains
observational. Developer zero fixtures additionally emit `db_developer_zero`.

## WORK, wear and VACUUM

Only actual positive productive WORK degrades a table. Requested LOAD,
nonproductive LOAD, traversal, idle time and canceled unperformed WORK do not.
All operations in an allocation segment use the same pre-wear rate snapshot;
stable iteration order does not give later peers a different throughput factor.
Positive table efficiency multiplies the existing productive rate, with original
WORK, requested LOAD, CREDIT and deadline preserved. At exactly zero, the whole
operation-owned demand (including nonproductive components) and WORK rate are
zero. It remains active and can time out normally. Other tables and reservations
are unaffected.

**Numerical precision decision:** efficiencies use 10,000 basis points, with
fractional wear retained in a double accumulator. Each step of wear is 0.01
percentage point. This allows ordinary productive wear to reach exact zero in
finite time rather than asymptotically retaining an infinitesimal LOAD request.
It is not a nonzero floor. Even the last positive basis point has its proportional
rate; actual further productive WORK consumes it. UI displays up to two decimal
places so a positive table is not mislabeled zero. VACUUM resets fractional wear.

| Provisional Inspector tuning on SimulationHost | Default |
| --- | ---: |
| READ efficiency fraction lost per productive WORK | 0.00004 |
| WRITE efficiency fraction lost per productive WORK | 0.00012 |
| EXECUTE efficiency fraction lost per productive WORK | 0.00008 |
| Maintenance attention threshold | below 70% |
| VACUUM requested LOAD / required WORK | 3 / 60 |
| Accelerated behavior probability per generated hostile operation | 3% |
| Additional accelerated fraction lost per productive WORK | 0.003 |
| Completion behavior probability / damage fraction | 2.5% / 0.35 |
| Unexpected-access probability | 3% |

Thus 1,000 ordinary READ/WRITE WORK costs roughly 4/12 percentage points.
Uncontended VACUUM takes 20 simulation seconds. It competes with connections
under the existing capped proportional allocation, with neutral weight 1 after
baseline/infection/defense reservations. It is not a guaranteed reservation,
API/CACHE PURPOSE or generic job. One active VACUUM per DB; other DB instances can
maintain independently. Offline nodes pause maintenance and request no maintenance
LOAD. Cancellation discards progress without restoration. Work can keep wearing
the table throughout maintenance. Successful completion restores only that table
to 100% atomically, and surviving waiting demand returns at the next allocation
boundary. Table efficiency never slows VACUUM itself.

## Hostile composition and reproducible scenarios

Generated hostile concrete stages receive three independent deterministic rolls
from a separate DB stream, derived from traffic seed, connection ID and operation
index. Stages carry the variation through copying and retargeting; it activates
only at an actual DB. Existing traffic clocks, IDs, RNG draws, PURPOSE choices,
company/hacker schedules, CREDIT targets and topology offers are unchanged.
`DatabaseBehavior` also authors each dimension independently on an OperationStage.

Accelerated wear applies only to productive WORK performed by that operation.
A completion chunk applies once to its committed table only after completion;
killing beforehand prevents it. Unexpected access chooses an existing table
outside the expected set. These can occur separately or together; none depends on
an infection. Killing the source leaves prior damage behind.

Editor/development-player terminal commands provide forced fixtures without
changing the ordinary spawn catalog or frequency:

```text
dbtest DB wear
dbtest DB damage
dbtest DB access
dbtest DB combined
dbtest DB zero
```

Use the actual instance ID (`DB1`, `DB2`) on snapshots. The receipt reports the
fixture ID and actual table. Each uses existing `sales-export`, READ, 24 WORK,
2 LOAD and no other effect. `wear` adds 0.025 fraction/WORK; `damage` applies a
full 1.0 completion chunk; `access` changes actual table only; `combined` composes
all three. `zero` is a legitimate waiting-recovery fixture, immediately zeroing
its committed table. It is explicitly developer setup, not ordinary gameplay.
Fixtures do not bypass routing or maintenance capacity. Accelerated wear can
stall its own operation before a completion effect; use `damage` alone to see a
prompt completed zeroing chunk. Repeat after restart for identical IDs/tables.

[Review, automated evidence and manual guide](../Review/ConnectionsInfrastructureSshDbV1/README.md)
record actual validation results and remaining playtest limits.
