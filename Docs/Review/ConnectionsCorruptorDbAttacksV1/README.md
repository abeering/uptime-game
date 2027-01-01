# CORRUPTOR & DB attack events V1 — review

Connections implementation from merged #185 (`fd5eb4a`). The [agreed design](../../Connections/connections-corruptor-db-attack-events-v1.md)
and [implementation/tuning reference](../../Connections/connections-corruptor-db-attack-events-v1-implementation.md)
are the scope. Human playtesting of this new slice remains open.

## Evidence

Validation uses Unity **6000.3.11f1** in disposable local project copies. The
working human Editor and Packet scenes are untouched.

- **103 passing checks** in the [mechanical receipt](mechanical-checks.txt): delivery by READ/WRITE/EXECUTE,
  pre-completion kill, duplicate rejection, actual CACHE completion, idle/no LOAD,
  legitimate and hostile productive wear, table/DB independence, zero-table
  waiting, active/other-table maintenance, same-boundary restoration, captured
  PID CLEAN, generic SCAN, actual recipe success/prevention, deterministic replay,
  authored service settings and scene/reset binding.
- [Existing regression receipt](regressions.txt): Infection, DB Infrastructure,
  Operation Routing/CACHE, Recorder and Coordinated Attack witnesses pass.
  Historical exact-rate cases use #185's existing ordinary-wear isolation; the
  separate DB/CORRUPTOR witnesses exercise wear directly. The existing #183
  [layout fidelity check](layout-fidelity.txt) also passes **189 exact fingerprints**.
- [BACKDOOR baseline receipt](backdoor-main-baseline.txt): its old presentation
  witness dereferences a null status view at line 99 on both this branch and
  untouched merged #185. Earlier rate checks run, but this suite is **not** claimed
  to pass. The presentation witness is left unchanged.
- **158 passing checks** in the [native Game View receipt](game-view-checks.txt) and [captures](Captures):
  actual Screen Space Overlay at **1920×1080** and **1280×720**, local blocked and
  interrupted rows, truthful activity, CLEAN input handoff and resumed VACUUM.
  Checks include active text overflow/SSH frame bounds and contextual keyboard
  ownership. Automatic injection demonstrates mechanics, not human readability.
- **481 passing checks** in the [progression receipt](progression-checks.txt): actual consecutive pinned-tree
  shifts from three to nine internal nodes, including duplicate DBs, retained
  CREDIT growth/offer commands, real carrier traversal, local obstruction and
  fresh healthy/no-infection reset. Existing progression checks remain enabled.
- [Development build](build.txt): four authored Connections scenes in a native
  macOS development player. This is compilation/build evidence, not a new
  standalone performance sweep or Packet playtest.

[Representative native run](representative-run.json.gz) is a gzip-compressed
schema-4 diagnostic export from the sabotage/maintenance scenario. Internal
records include concrete plans, DB/table access, actual damage, infection and
interruption attribution. [Tested source manifest](source-manifest.json) hashes
changed Assets and authored Connections scenes/prefabs to identify the measured
implementation. The normal SSH run has eight captures and the progression run
has eight. The progression entrypoint enables run flags only in its disposable
snapshot scene. Original #185 evidence stays in its own review folder.

## Reproduce

Use a disposable project copy with Packages, ProjectSettings, Assets and the
committed Docs (including the #183 fidelity baseline). These
methods intentionally exit that validation Editor. The regression runner returns
failure for the known BACKDOOR presentation exception; inspect the receipt.

```sh
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.CorruptorWitness.Run -quit -logFile /tmp/corruptor-mechanics.log
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.CorruptorWitness.Regressions -quit -logFile /tmp/corruptor-regressions.log
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.CorruptorWitness.Build -quit -logFile /tmp/corruptor-build.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.CorruptorPlayWitness.Run -logFile /tmp/corruptor-ssh.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructureProgressionWitness.RunCorruptor -logFile /tmp/corruptor-progression.log
```

Mechanics witnesses isolate ambient demand to establish causality. Exact allocator
cases use zero ordinary wear unless wear is the subject. A separate recipe case
restores ordinary READ/WRITE/EXECUTE wear, the new 0.003 CORRUPTOR rate, **1.5×**
service tolerance and **0.6 seconds/link** to check viable ordinary completion and
sabotage interception/maintenance timing. Progression uses real frame-driven
traversal. Its forced successful shift endings exercise binding/reset, not earned
human completion of seven shifts.

## Short manual playtest

For repeatable developer runs, turn Traffic Director **Randomize Seed** off and
set **Seed = 1701** before Play. A disposable scene with Auto Generation off
isolates the forced fixtures; normal gameplay defaults stay unchanged. Restart
between scenarios. For repeatable topology runs, use Run Director fixed run
seed 1701 with progression enabled.

1. Open `Assets/Scenes/Connections.unity` in Play Mode at either supported 16:9
   resolution. Run `dbtest DB corruptor`, inspect the returned carrier, and let it
   finish. On Small this ORDERS fixture uses the existing Sales Report Export READ.
   `ssh DB` should show **ORDERS / VACUUM BLOCKED** even before significant wear;
   Enter refuses locally. Other tables remain selectable. NETWORK/INFRASTRUCTURE
   should show ordinary operating symptoms without a corruption/obstruction flag.
2. Close SSH and `spawn sales-export` a few times. In SSH ACTIVITY, find actual
   ORDERS accesses and watch their productive WORK wear ORDERS faster. Activity
   on PRODUCTS does not wear ORDERS. Idle time alone does nothing. `scan DB` gives
   only INFECTED. `clean DB` uses ordinary PID selection; successful CLEAN leaves
   efficiency unchanged. Return to SSH and start VACUUM; LOAD and work advance
   normally, and restoration happens all at once.
3. Restart. Select **Sales Report Export** in `ssh cache` before
   `dbtest DB corruptor`. Let the carrier complete at CACHE: DB should stay clean
   and maintainable. Restart and kill another fixture before completion to prevent
   installation without changing CACHE. For naturally generated carriers, inspect
   their real operation kind; WRITE/EXECUTE do not redirect through CACHE.
4. Restart and `attack corruption DB`. Killing the opener prevents exploitation.
   On another attempt allow installation, then CLEAN promptly before the short
   delay; no follow-up should dispatch. If allowed, one or two WORK participants
   remain ordinary interceptable connections. Killing those limits damage, while
   CLEAN removes the remaining cause and VACUUM repairs the table.
5. Restart and `attack sabotage DB`. After the first real damage chunk, start
   VACUUM on the damaged table. Watch for a staggered second connection. Let it
   finish once: the job disappears and reopening SSH shows **VACUUM INTERRUPTED**
   and the blocked row. Repeat and kill the second carrier; repair can finish.
   A previously zeroed table makes that carrier wait rather than forcing damage
   or infection. Earlier finished maintenance is not retroactively undone.
6. Repeat SSH checks at the other resolution. Use arrows/Enter and Tab/Shift+Tab
   through MAINTENANCE/ACTIVITY, interrupt with CLEAN, then Escape back to the
   retained monitoring view and terminal prompt. In the topology snapshot scene,
   use actual DB1/DB2 IDs and play consecutive offers; new shifts start healthy
   with no infection, VACUUM or historical interruption notice.

The defaults preserve disabled coordinated selection and ambient CORRUPTOR
weight zero. Force commands work without enabling ambient selection. Optional
ambient settings and all provisional magnitudes are in the implementation note;
this PR makes no final balance or human attention claim.
