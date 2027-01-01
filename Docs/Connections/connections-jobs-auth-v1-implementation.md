# Connections — JOBS, AUTH and DISRUPTED V1 implementation

Implementation from merged main `b19cd55` (#187 and #188). The agreed
[JOBS](connections-jobs-v1.md) and [AUTH](connections-auth-disrupted-v1.md)
source designs retain their original wording and open future directions.
This document records the concrete first content/accounting choices. These are
provisional playtest settings, not final balance. Packet is unchanged.

## JOBS model and ownership

`SimulationHost.Jobs` owns separate queues for every JOBS instance. The first
N unfinished tasks execute while PLAYING; an establishing connection occupies a
slot. `JobsTask` owns its absolute deadline and original business obligation.
Execution uses one ordinary `LogicalConnectionState`, allocator, destination,
operation route, API policy, CACHE selection, DB table and infection lifecycle.
Outgoing work consumes no second local JOBS LOAD; an incoming scheduler does
consume ordinary destination LOAD.

Tasks use owner-scoped per-shift IDs such as `JOBS1:T01`. First dispatch allocates
one ordinary canonical connection ID. Suspension retains that state and its
performed WORK, releases LOAD, removes its visible path, and stops processing and
traversal. Resume rechecks the ordinary CACHE policy and starts ordinary physical
establishment from JOBS, including the full travel time. A changed CACHE target
resets current-operation WORK under the existing routing rule. Reordering within
the active set does not reconnect. Canonical identity, user, importance, operation
state and deadline persist. Hidden identity/alias rules still apply; the `~`
marker identifies scheduler control, not hostility. Hopping identities do not
create timer boundaries while suspended; their existing absolute alias schedule
catches up on resumption. Productive behavior clocks advance only during ordinary
active processing, as before.

Ordinary kill, availability cancellation, account refusal, queue X and deadline
expiry permanently resolve the task once. Waiting tasks have no connection ID.
There is no retry, task editor, per-task hold control, generic job framework or
separate resource simulation. Shift teardown clears state without creating
cancellation failures. Duplicate JOBS instances have independent slots and PLAY.

## Initial content and business accounting

All choices use existing PURPOSEs and deterministic selections independent of
live utilization. They do not add a new legitimate arrival clock or multiply
arrivals for duplicate infrastructure. Existing company/hacker schedules and
coordinated defaults remain unchanged.

| Path | Concrete first implementation | Business ownership |
| --- | --- | --- |
| Autonomous | Substitute 4% of existing independent legitimate arrivals eligible for a non-JOBS destination; retain sampled operations/target | One task obligation; original demand admitted once; no incoming phantom connection |
| Direct | Existing `inventory-sync` to JOBS becomes a short WRITE scheduler; successful completion creates full inventory work at a DB selected by stable hash across compatible DB instances | Scheduler success transfers the original obligation to one task; CREDIT waits for execution |
| Indirect | 6% of eligible legitimate final WRITEs to non-JOBS, with no existing completion effect, split that WRITE equally between foreground and background. The completed foreground creates one actual internal WRITE scheduler to a deterministically selected JOBS | Foreground, relay and execution share the original whole business value; each phase transfers ownership rather than granting another CREDIT |
| Hostile direct | 15% of existing inventory INFECTOR plans aimed at JOBS; LOADER plans excluded. The original infector's operations/payload/evidence move to execution after a short actual scheduler succeeds | Hostile causal chain, no legitimate CREDIT/failure |

Indirect eligibility is intentionally narrow; `file-archive` and eligible
inventory/sales WRITEs are examples where available. Task execution WRITEs do not
recursively create tasks. No compatible DB/JOBS/physical route means no phantom
work; the ordinary source plan remains where substitution cannot be constructed.
A clean JOBS rejects source-free hostile tasks. Completed hostile schedulers must
match the concrete source operation, owner and execution plan. Source-operation
receipts prevent repeated creation from the same completion.

All original obligation value and IMPORTANT weighting survive transfers.
Physical scheduling WORK is overhead, not extra business CREDIT. A killed source
or relay fails the obligation once; after transfer only the task owns it.
Pending internal relay plans remain represented in unfinished shift accounting.
Completed and failed task receipts use the existing credit/failure ledgers, with
no duplicate execution receipt. This deliberately defers the entire obligation's
CREDIT until background completion, including the indirect foreground portion;
partial foreground success earns no separate CREDIT in V1.

| Inspector tuning on SimulationHost | Default |
| --- | --- |
| JOBS enabled / slots per instance | true / 2 |
| Autonomous demand share | 0.04 |
| Indirect eligible WRITE chance | 0.06 |
| Hostile inventory INFECTOR scheduling chance | 0.15 |
| Short scheduler WORK / requested LOAD | 4 / 2 |
| Task deadline from creation | max(90s, 3 × original nominal WORK/LOAD duration) |
| AUTH hostile completion disruption chance / duration | 0.05 / 25s |
| USER in INSPECT when AUTH usable | true (`showUserInInspect`) |

All chances use separate deterministic hashes/streams of the concrete connection
ID and seed; no new draws alter the existing company/hacker scheduling streams.
Autonomous work retains the sampled workload and target; direct DB choices use
sorted instance IDs, not current LOAD. Task execution does not restart an ordinary
service-time budget; its deadline is the task's original absolute deadline.

## AUTH identities and enforcement

The network has one fixed account registry per shift:

| Account | Typical existing PURPOSE association |
| --- | --- |
| PUBLIC | Most product lookups, customer login, older generic profiles |
| svc_checkout | cart-pricing, order-submit, a minority of product lookups |
| svc_inventory | inventory-sync |
| svc_reporting | sales-export |
| svc_ops | file-archive, queue-dispatch, small ordinary shared-service mix |

Ordinary association is deterministic from PURPOSE, concrete ID and existing
natural-load seed. Named service profiles use svc_ops for a deterministic 1/8
shared-service mix; product lookup uses svc_checkout for 1/4. Hostile traffic
uses the same associations, with an 8% deterministic unexpected-user subset.
This is another investigative clue, not a user-to-hostility classifier. Internal
scheduler connections retain their scheduling principal; execution uses the
PURPOSE's worker service identity. Accounts belong to logical connections and
survive rerouting/reconnection. No passwords, permissions, sessions, mandatory
AUTH traversal or production PURPOSE additions are introduced.

Any online, non-DISRUPTED AUTH enables network-wide account management. Duplicate
AUTH nodes share policies while retaining independent ordinary node LOAD. The
selected SSH instance itself must be usable. No usable AUTH means fail-open:
identities and disabled policies persist, but lookup/enforcement are unavailable.
When one usable AUTH returns, stored policy is enforced against surviving live
members. Named accounts reset enabled each shift; PUBLIC cannot be disabled.

Disabling an account uses ordinary kill on each live member, including legitimate
collateral and task executions. Future attempts are admitted to the normal attempt
lifecycle and canceled once at ingress with `AccountDisabled`; demand is not
rerolled or silently suppressed. Waiting tasks remain queued until their worker
attempt is dispatched; refusal then resolves the obligation once. Re-enable
permits future attempts and never resurrects terminated work. Account-wide control
addresses membership; individual SSH X addresses `KnownIdentity` and invokes the
existing failed-address/misdirection handling, preserving MASKED/alias protection.

Derived account counts and aggregate allocated LOAD refresh on simulation cadence
(0.2s) and at snapshots/controls. Infrastructure shows named active count, most
recent admitted named-user arrival, highest current aggregate LOAD and concurrent
count. NETWORK briefly pulses its compact count when it changes. USER appears in
INSPECT only with usable AUTH and the Inspector option enabled. AUTH-only lookup
is the comparison setting; unavailable identity is hidden, never relabeled PUBLIC.

## DISRUPTED

A timed existing condition, restricted to actual AUTH delivery in V1. An AUTH-bound
hostile plan has a 5% independent final-completion delivery opportunity in addition
to its original payload. Killing it or ending somewhere other than AUTH prevents
that delivery. The deterministic `authtest` fixture delivers the same typed
condition through an ordinary EXECUTE completion. Disruption keeps the node online
and processing ordinary LOAD but removes specialized lookup and account control.
It is overt through existing condition/status presentation. Policies remain stored;
expiry restores capability and enforcement. CLEAN does not remove this timed
condition. There are no disruption effects on other infrastructure types in V1.

## Presentation, recording and review

The existing shared SSH prefab supplies JOBS CONTROL/QUEUE and a single AUTH panel
with linked USERS/CONNECTIONS sections, up to five rows per section. The authored
INSPECT card gains one bound USER line. Existing contextual Tab, input suspension,
LIFO Escape, monitoring transform and fixed-board anchors remain. No changes to
Packet scenes, topology trees, CREDIT growth, API/CACHE algorithms, DB/CORRUPTOR
mechanics or #183 lane/packing searches are part of this milestone.

Recorder additions include concrete user/JOBS definitions, transfer lineage,
task creation/reorder/dispatch/suspension/resume/resolution, queue state, account
access/refusal/revocation, capability transitions, and snapshots of tasks/accounts.
Queued obligations carry business-demand provenance separately from connection
provenance. No presentation-only IDs become simulation keys.

[Validation, rendered measurements and exact manual steps](../Review/ConnectionsJobsAuthV1/README.md)
separate deterministic evidence from the remaining human playtest and balance
questions. Source implementation is in `JobsAuthModel`, `SimulationHost.Jobs`,
`SimulationHost.Auth`, `ConnectionTrafficDirector.Jobs`, the additive recorder and
SSH partials, and small hooks in the existing lifecycle owners.
