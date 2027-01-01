# Connections — CORRUPTOR & DB attack events V1 implementation

Implementation from merged #185, main `fd5eb4a`. The [agreed design](connections-corruptor-db-attack-events-v1.md)
is preserved from the published `docs/connections-corruptor-db-attack-events-v1`
branch. This is a Connections gameplay experiment with provisional tunings.
Packet, ordinary traffic/company/hacker clocks, topology offers, CREDIT and
API/CACHE allocation/routing keep their existing owners.

## Infection, productive wear and maintenance

`InfectionKind.Corruptor` is appended to the existing enum. Delivery still happens
once on ordinary operation completion, after actual WORK. READ, WRITE and EXECUTE
all qualify. A successful installation needs an actual DB and its committed
`DatabaseAccess.Table`; a CACHE completion is rejected as `actual_db_table_required`.
The original intended DB and any prior access abandoned during a redirect cannot
receive a remote effect. Forced non-DB PURPOSE plans are rejected before queuing.
Ambient admission is checked against the concrete final DB route at plan time.

One instance per DB follows existing duplicate-kind rejection, captured PID CLEAN,
SCAN, provenance and reset rules. A duplicate to another table neither replaces
nor refreshes it. The instance records the actual table. It is covert, has zero
LOAD, no immediate table damage, no direct Health or Integrity damage and no idle
wear. Installation does not add a visible NETWORK or INFRASTRUCTURE flag.

Only the existing positive productive-WORK callback contributes extra wear:

```text
wear = actual WORK × (ordinary operation wear
                     + hostile stage extra wear
                     + CORRUPTOR wear if this actual DB/table is infected)
```

This applies to legitimate activity as well as hostiles. Existing basis-point
precision, fractional accumulation, same-segment rate snapshots and zero-table
LOAD/WORK suppression remain. Other tables and DBs have no CORRUPTOR contribution.
CLEAN removes the cause, not any prior damage. A new VACUUM must repair the table.

Starting VACUUM on an infected table returns `VACUUM BLOCKED`, without creating a
job. Other tables are unaffected. Successful delivery cancels an active VACUUM
on that table, discards its progress and restores nothing. The existing allocation
refresh releases maintenance LOAD. It is cancellation rather than Blackout pause.

**Boundary ordering:** productive WORK and discrete damage settle first;
`StepVacuums` then restores completed maintenance; infection completion effects
are applied afterward in the existing stable completion order. A VACUUM completing
in the same segment as delivery therefore restores its table first, and that
restoration is not undone. A still-incomplete job is interrupted. The tie is
explicitly witnessed; frame rate does not determine it.

Only SSH MAINTENANCE appends `VACUUM BLOCKED` to the affected row. Its local header
retains `VACUUM INTERRUPTED / <table>` after an interruption, including when the
window was closed. The notice remains until another maintenance job starts or
the shift resets; CLEAN does not falsify the historical interruption. The normal
infrastructure summary simply returns to VACUUM IDLE. Refused player actions use
the existing terminal receipt convention. Installation/interruption produce no
unsolicited terminal messages. ACTIVITY retains actual access and known identities
without classifying rows as malicious.

## Concrete coordinated recipes

The existing optional coordinated-event outcome and single active dispatch slot
own both recipes. There is no additional opportunity clock or general event graph.
Existing Formation/BACKDOOR/Recon weights and the default-disabled flag remain.
Unavailable selections use the existing one-attempt ordinary fallback. Forced
commands report unavailability without silently substituting an event.

Plans use existing compatible PURPOSE/operation pairs for the actual DB instance.
A narrow `DatabaseBehavior.AuthoredTableId` fixes the recipe access before route
commitment. The planner selects only real tables in the PURPOSE's expected set;
ordinary generation leaves this field empty. Copies, queue records, CACHE
redirects and return-to-DB decisions retain it. No new PURPOSE is added.

- **Corruption Exploitation:** the opening ordinary INFECTOR must actually install
  CORRUPTOR on the planned DB/table. A kill, failed/CACHE execution or duplicate
  rejection abandons the sequence. After its sampled delay, dispatch one or two
  ordinary hostile WORK participants only if that exact installed instance still
  exists. Early CLEAN prevents dispatch. Emitted participants remain independent
  after retirement/CLEAN and have no infection or extra-wear effect of their own.
- **Maintenance Sabotage:** the opening hostile must complete and apply a positive
  actual discrete-damage chunk to the planned table. After the sampled stagger,
  emit one ordinary CORRUPTOR carrier for that table. Dispatch does not inspect
  player maintenance. Interception prevents delivery; a real completion may
  interrupt maintenance or arrive after it finished. If initial damage reaches
  zero, the second operation waits with zero demand/WORK and normal deadline;
  nothing forces progress or preserves a protective efficiency floor.

Targets, concrete participant IDs, sampled delay, scheduling, retirement and
prevention reasons use existing attack receipts. Slot retirement never kills
emitted participants. Reset/shift end use existing event ownership.

## Provisional Inspector settings

| Owner / field | Default |
| --- | ---: |
| SimulationHost → Database Tuning → CORRUPTOR wear per WORK | 0.003 efficiency fraction |
| Traffic Director → CORRUPTOR infection weight | 0 (ambient opt-in) |
| Hostile Activity → Coordinated Events Enabled / selector weight | false / 1 (unchanged) |
| Existing Formation / BACKDOOR / Recon recipe weights | 3 / 2 / 2 (unchanged) |
| Corruption / Sabotage recipe weights | 0.5 / 0.5 |
| Opening carrier / sabotage damage WORK and LOAD | 24 / 2 |
| Exploitation participant WORK / LOAD, maximum group | 48 / 3, 2 |
| Sabotage second carrier WORK / LOAD | 16 / 2 |
| Exploitation follow-up delay | seeded 2–4 seconds |
| Sabotage carrier stagger | seeded 4–6 seconds |
| Sabotage completion damage | 0.3 efficiency fraction |

For an optional ambient experiment, set CORRUPTOR weight to **0.25**. Its independent
per-concrete-plan admission draw uses `weight / (existing infection weights + weight)`
only for eligible DB delivery plans. Keep at least one existing infection weight
positive for the ordinary non-DB fallback draw, as in the accepted baseline. With weight zero it consumes no existing RNG
and changes no ordinary selection. Non-DB plans retain their existing infection;
Spawner children and Payload/Worm/Duel targeting are unchanged. Coordinated recipes
remain forceable while ambient events are disabled. No scene tuning is rewritten.

At 0.003, 100 productive WORK contributes 30 percentage points of extra wear,
subject to the existing efficiency clamp/precision. An idle infected table stays
unchanged. Uncontended healthy opening operations nominally take 12 seconds;
exploitation takes 16 seconds per participant before table slowdown/contending
LOAD. The second sabotage carrier nominally takes 8 seconds before slowdown.
The 30-point damage chunk and 4–6-second stagger leave an experimental repair and
interception opportunity, not a guaranteed interruption or minimum reaction time. A 40-point chunk would
make an unrepaired second carrier slower than the accepted 1.5× service budget;
the provisional 30-point choice keeps completion possible without changing
deadlines, granting LOAD or adding a floor. The witness exercises these authored
service settings, ordinary wear and 0.6-second link traversal.

## Developer scenarios and recording

Editor/development terminal commands:

```text
dbtest DB corruptor
spawn inventory-sync obj:delivery inf:corruptor
attack corruption DB
attack sabotage DB
```

Use actual `DB1`/`DB2` IDs on topology snapshots. `dbtest` queues a real compatible
carrier for ORDERS, 24 WORK / 2 LOAD, from fixed developer seed 1701. It does not
inject an infection. If that table has no compatible route/PURPOSE, it refuses.
The receipt identifies the carrier; kill it before completion to prevent delivery.
The existing `uninfect <db> corruptor` diagnostic removes the cause. Bare `infect`
does not select an arbitrary table; use real delivery through `dbtest`/`spawn`.

Additive schema-4 records include `infectionTableId`, aggregate
`corruptorProductiveWork` and `corruptorWear` on removal and infection snapshots,
`attackTableId`, completed actual DB damage, and attributed
`db_vacuum_refused` / `db_vacuum_interrupted`. The latter retains discarded VACUUM
WORK and source carrier/operation. Aggregate wear is the extra contribution before
shared clamping and basis-point rounding, not a claim of additional remaining
capacity beyond zero. Existing plan definitions carry the authored table.
There is no per-fixed-step corruption event or new recorder history/cache.

[Validation receipts, rendered evidence and manual playtest guide](../Review/ConnectionsCorruptorDbAttacksV1/README.md).
