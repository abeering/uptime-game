# Connections — AUTH, users and capability disruption V1

**Status: agreed working design, January 1, 2027.** This follows [JOBS and scheduled TASKS V1](connections-jobs-v1.md) and the merged [infrastructure monitoring, SSH and DB implementation](connections-infrastructure-ssh-db-v1.md). It is not implemented behavior or final content/tuning. The first experiment should combine JOBS and AUTH; wider applications of capability disruption remain design proposals.

## Intent: network-wide capabilities

AUTH is currently an ordinary service destination. Give it a distinct advantage as an investigative and enforcement tool, rather than a throughput configuration. The player can investigate and intervene on a group of related connections instead of only managing them one at a time.

Not every node's specialized ability requires traffic to physically traverse that node. AUTH remains an ordinary destination consuming LOAD for its own operations, while its identity-management capability acts across the network. Do not force authentication hops, add a universal login exchange to each connection, or rewrite topology/traffic routing. This opens future space for infrastructure whose value is information or administrative control as well as movement or processing of traffic.

## Users and expected activity

- A connection can carry a stable, readable USER identity independent of its short connection ID, asserted PURPOSE, operation kind, actual destination, and hostile classification. The identity is a property of the logical connection, not rerolled at every operation, alias change, route change or task resume. Keep user identity distinct from future source/trace information.
- Use a small, recognizable finite set of named accounts, e.g. `svc_checkout`, `svc_inventory`, `svc_reporting`, and possibly `admin`. These are illustrative names, not requirements for a new PURPOSE catalogue. A company can later have a different user roster and patterns.
- PUBLIC represents anonymous/unmanaged activity, not one shared account with credentials. It can be investigated in AUTH as a group, but cannot be disabled as an account. Neither PUBLIC nor an authenticated-looking account implies legitimate/hostile intent.
- Associate normal accounts with plausible existing PURPOSEs and destinations. One account can legitimately perform several PURPOSEs, and a PURPOSE may have several plausible users. Make patterns recognizable enough to learn, not rigid one-to-one solutions or automatic proof of malice.
- Hostile connections can use those same accounts. A subtle anomaly is an unexpected user/PURPOSE/destination association, e.g. PUBLIC traffic directly scheduling work at JOBS where a named service account is usual. This is evidence, not an automatic rejection or a hostile badge. Normal direct scheduling need not be public merely because it originates from an external ingress; external source and user are separate facts.
- Mixed legitimate and hostile activity under the same account is essential to the tradeoff. Do not provide a generated exclusively-hostile account as the default puzzle, expose attack provenance in player views, or require an actual credential/permissions/role/session system. Leave credential theft simulation, persistent account compromise, account impersonation mechanics and per-company roster expansion for later.
- Generate accounts and anomaly choices deterministically and in a topology-/PURPOSE-compatible way. Preserve established demand, difficulty and event cadence. In networks without AUTH, no identity-only clue should be the sole means of distinguishing a generated threat; ordinary connection investigation and existing threat counterplay remain useful.

## Investigation and field visibility

We are exploring infrastructure that changes what the player can know:

| Surface | Question |
| --- | --- |
| INSPECT | What is this connection doing? |
| LOGS | What has this connection been doing? |
| AUTH | Who is doing it and what other activity is associated with that user? |
| DB activity | What data is being accessed? |
| Future TRACE / FIREWALL | Where did the connection originate? |

The identity exists in model state even if no AUTH is available. AUTH provides centralized mapping and management; it need not be on the connection's route. USER in INSPECT is **an open information-friction choice**, not a universal free field. The preferred first playtest variant is to expose USER in INSPECT only while a usable AUTH capability is present, to make high-concurrency investigation efficient; retain a simple way to compare AUTH-only lookup without redesigning the interface. Do not add username to every network ID or other overview, or expose it in LOGS as a second free lookup merely to circumvent the experiment. Without a usable AUTH, preserve existing inspect output; unavailable information should not be misrepresented as PUBLIC. No new terminal search/authenticate/account commands.

## Enforcement

- Disabling a named account **kills every existing live connection belonging to that account** and refuses new attempts while it remains disabled, regardless of route or ingress. This is an intentional account-level action, not repeated ID guessing. Completed consequences are not undone. Re-enabling permits future attempts but does not bring back killed connections or periodically retry them.
- The user might have three legitimate connections and two hostile ones. They can either remove individual connections surgically or revoke the whole account to prevent recurrence. Legitimate collateral damage must matter; preserve existing business/Health consequences and exact-once terminal resolution. Do not grant credit for refused or killed traffic.
- Individual kill actions from AUTH use ordinary player kill/identity/interception semantics and resolve the actual live connection, not an omniscient canonical-ID shortcut. An account-wide revocation acts on membership, not on guessed aliases, and does not reveal hidden IDs. PUBLIC can be inspected and its individual connections killed; it cannot be globally disabled.
- Provisional implementation choices: account identity and access state are network-wide. With duplicate AUTH instances, each provides access to the same account registry while retaining its real independent destination LOAD; at least one usable AUTH is sufficient for shared authority. This avoids contradictory access policies and permits redundancy. Initialize named accounts enabled at a fresh shift with no accumulated account lockout debt; use existing run reset rules.
- For future attempts refused by a disabled account, use a bounded, ordinary resolution/accounting path (record the attempt and legitimate failure once when applicable); do not silently rewrite PURPOSE/owner, reroll into another account, suppress planned legitimate demand or endlessly retry. Exact timing of the refusal and tuning should be documented by the implementation.

## SSH — one panel, two linked sections

Use a single compact SSH interface with a **USERS** section and a **CONNECTIONS** section. The primary list is users, including PUBLIC and accounts with zero activity (particularly disabled accounts). Each user row shows its name, active connection count, and access state for managed accounts. The second section shows active connections for the selected user, with their normal visible ID, claimed PURPOSE and destination. Use scrollable limited row counts (roughly five at a time, as in existing SSH) rather than one unbounded global list.

```text
AUTH1
USERS                 ACTIVE   ACCESS      CONNECTIONS / svc_inventory
PUBLIC                   12    --          ID   PURPOSE          DEST
svc_inventory             3    ENABLED     B4   inventory-sync   DB1
svc_checkout              4    ENABLED     F7   product-lookup   CACHE1
svc_reporting             1    ENABLED     K2   queue-dispatch    JOBS1
admin                     0    DISABLED
```

| Input | Focus on USERS | Focus on CONNECTIONS |
| --- | --- | --- |
| Up / Down | Select user | Select connection |
| Left / Right | Switch section | Switch section |
| Enter | Toggle named account access | No action |
| X | No kill action (text filter may accept x) | Kill selected connection |
| Typing / Backspace | Filter by user name or currently visible connection ID | No text filter needed |

Changing the selected user refreshes the connections list. Search by connection ID locates its owner, so the same workflow works both with and without USER in INSPECT. Follow existing visible/alias knowledge and canonical matching semantics; searching must not disclose masked IDs or select an ambiguous hidden identity. Preserve selection by actual user and connection identity through live updates; never silently transfer a destructive selection to a newly arrived connection during refresh. After removal, select a sensible visible successor or clear selection.

No need for separate configuration/activity tabs or a global connection table; Left/Right transfers focus within the one panel. Preserve contextual input, Escape LIFO, and the current monitoring view on close. X is analogous to JOBS queue cancellation, but uses ordinary connection kill behavior. Keep a clear keyboard hint and visible focus. Unavailable functionality must not silently accept input.

## Monitoring views

- **NETWORK:** Existing LOAD, plus a compact active named-user count. Briefly animate the count when it changes (not on every connection activity update). No account list, connection-by-user marking or explicit automatic threat classification.
- **INFRASTRUCTURE:** Same active count plus at most one name per summary: most recently active named user, highest total LOAD user, and highest concurrent connection-count user. The first reflects new activity; the latter two summarize work across the network, not just AUTH destination LOAD. A simple count/value beside the name is useful if it fits. PUBLIC remains separately visible in SSH; treating it as an undifferentiated user in the named-account highlights would hide useful information.
- For V1 use named accounts with live connections for the active count; measure recent activity by a connection start/arrival, and highest LOAD by aggregate allocated LOAD. Resolve ties deterministically and update compact summaries at an ordinary telemetry cadence, with no per-frame global table scans or noisy repeated animation. Empty activity has a clear empty state.

These are information requirements; visual styling and broad monitoring presentation overhaul remain outside this pass.

## DISRUPTED — capability interference

**Shared design direction:** a node can remain online and continue ordinary connection processing while losing its specialized capability. Call the condition/status **DISRUPTED** provisionally (rather than confusing it with OFFLINE, SCAN JAMMED or player-disabled accounts). Distinguish damage, infection and functional disruption. An interruption may eventually be caused by a timed condition or by a persistent infection, but disruption is the capability outage, not automatically a new infection or a universal way to CLEAN timed conditions.

Preserve existing player selections and configurations during an outage. Loss of functionality is not simply loss of the ability to edit a still-effective policy. For different node types, the exact disabled function and restoration behavior need deliberate design:

| Node | Potential disrupted capability (future direction unless stated) |
| --- | --- |
| AUTH | User investigation and account enforcement unavailable. |
| API | PURPOSE prioritization ineffective, selection retained. |
| CACHE | CACHE READ redirection ineffective; actual in-flight routing semantics require a separate decision. |
| DB | VACUUM unavailable; distinguish whole-node capability disruption from CORRUPTOR's specific table obstruction. |
| JOBS | Scheduler control unavailable; whether execution continues, stops or ignores controls is explicitly open. |
| IDS / FIREWALL | Sampled inspection / source blocking unavailable (those mechanics themselves remain proposals). |

Do not automatically apply these examples to every existing node in the first experiment. No generic SSH blackout, LOAD penalty, route closure, extra base resource, automatic reconfiguration, global generator change, or rework of CORRUPTOR.

**Suggested smallest playable first slice:** a timed DISRUPTED condition on AUTH, using existing authoritative condition/application/expiry/recording infrastructure. Make it possible to reproduce via a developer control and a real successful hostile AUTH-bound operation (a bounded, eligible completion consequence; no disruption if killed before delivery). Keep its duration and selection provisional; enable natural appearance conservatively alongside ordinary hostile generation, not another attack clock. Use the existing overt node-condition presentation rather than adding a wall of status text.

While no usable AUTH remains (including duplicate-instance semantics), managed user lookup and management are unavailable, and account blocking is temporarily unenforced (provisional fail-open). Stored access decisions survive; existing traffic is not declared hostile or retargeted. If previously disabled users connect while enforcement is disrupted, those attempts are real connections with normal consequences. When a usable AUTH returns, enforce the stored blocks again, rejecting future attempts and revoking remaining live connections under disabled accounts through the ordinary terminal-outcome boundary; already completed consequences persist. No automatic erase of identity history or Configuration reset. Record capability loss, restoration and actual revocation provenance. Ordinary AUTH LOAD/WORK and non-AUTH node behavior continue; actual OFFLINE/Blackout/SCAN JAMMED behavior stays distinct. Make the information/controls unavailable rather than presenting stale control state as authoritative.

This initial fail-open and recovery rule and the precise attack source/duration are proposed experiment defaults, not final tuning. Persistent sabotage, attacker-induced account locks, disruption of other node capabilities and explicit coordinated attack recipes are follow-up design territory.

## JOBS integration and review

JOBS internal scheduling and execution connections also have identities appropriate to the concrete service/work, not a new special exemption from account enforcement. A task's scheduling provenance and execution account can be separate: an external principal does not automatically become the background worker. Choose a small consistent mapping for V1 (e.g. service identities for legitimate execution); retain it across suspension/reconnect. A disruption or account disable must not magically generate a task, create new WORK, reset task deadlines or bypass ordinary business outcome ownership.

If AUTH revokes a running or establishing task-owned connection, its task resolves permanently once, just as when the player kills it. Do not cancel unrelated waiting tasks merely because they have no connection; an attempted dispatch under a still-disabled account should resolve under the chosen ordinary refusal rule. Do not count both task and execution connection as independent failures. Test normal direct/indirect scheduling and execution while a relevant account is disabled, and after AUTH recovery.

Implementation should validate predictable user assignment, mixed intent, unexpected user associations, no/duplicate AUTH, actual active counts and aggregates, reverse lookup under identity behaviors, both inspect visibility modes, individual vs account-wide kill, blocking and re-enabling, disruption/recovery, internal scheduling and task outcomes, keyboard focus and compact display at both supported resolutions, progression rebind/reset, and exact-once recording/business accounting. Preserve existing topology evolution, presentation fidelity/performance, and Packet.
