# Infrastructure monitoring, SSH & DB V1 review

Connections implementation from current main `f3174c1` after merged #183.
[The milestone design](../../Connections/connections-tabbed-monitoring-infrastructure-ssh-v1.md)
and [implementation reference](../../Connections/connections-infrastructure-ssh-db-v1.md)
separate the agreed rules from actual mapping, precision and provisional tuning.
Packet, topology trees, progression formula, company/hacker clocks, PURPOSE
catalog, CREDIT targets and lane/packing search quality are retained.

**Human functional acceptance:** the user accepted the playable implementation.
The subsequent [targeted corrections and updated evidence](Followup/README.md)
address SSH frame containment and API catalog eligibility through CACHE. The
original milestone evidence below remains preserved.

## Review in Unity

Open `Assets/Scenes/Connections.unity` for ordinary Small play. Use a normal
1920×1080 or 1280×720 Game View. The snapshot scene remains the opt-in progression
environment; its Run Director controls retain their defaults.

1. Type part of an `inspect` command, press Tab twice and check the draft/caret,
   network anchors and live simulation. INFRASTRUCTURE has truthful LOAD and
   node-specific summaries. NETWORK keeps existing routes and threat overlays.
2. Enter `ssh api`. Type `product look`, use arrows/Enter to favor the matching
   PURPOSE, then Tab to ACTIVITY. Backspace returns to the full catalog; arrows
   scroll beyond five rows. NONE clears. Repeat with `ssh cache`; only READs
   redirect under its existing rules. Filtering must never change a policy.
3. Enter `dbtest DB zero` in the Editor/development player. Note the fixture ID
   and table, then `ssh DB`. Arrows compare all four tables. Enter starts VACUUM;
   choose CANCEL with arrows/Enter to abandon it, then start it again and Escape.
   Maintenance continues for 60 granted WORK (20 seconds at uncontended LOAD 3).
   Its table jumps to 100%; surviving waiting operations resume normal demand.
4. Restart between `dbtest DB wear`, `dbtest DB damage` and `dbtest DB access`.
   These independently force accelerated WORK wear, a completion-only zeroing
   chunk, and an unexpected existing table. `combined` composes them. Use the
   same actual DB instance ID in snapshots, such as `DB1` or `DB2`. Investigate
   the connection through `inspect`, ordinary `logs`, and SSH ACTIVITY; compare
   its table with the [expected mapping](../../Connections/connections-infrastructure-ssh-db-v1.md#db-state-commitment-and-evidence).
   Access rows do not identify hostility for you. Kill before completion to
   prevent discrete damage; already performed wear must remain.
5. Open SSH from INFRASTRUCTURE. A passive IM should leave input alone; a call
   may own Escape while Tab still changes SSH panels. INTRUSION/CLEAN must block
   background Tab and restore SSH afterward. Escape closes one surface only,
   then eventually restores the terminal and selected monitoring view.
6. In `ConnectionsTopologySnapshot.unity`, enable Run and Topology Progression
   on Run Director, fixed seed 1701. The existing `offer` / `confirm` workflow
   leads through 3–9 internal nodes. DB duplicates maintain independent tables;
   each new shift starts healthy with no carried VACUUM. Check ordinary demand,
   keyboard focus, crowded labels, overlays and CREDIT pacing through several
   real earned shifts. Automated forced wins do not assess that balance.

No manual Profiler setup is required. Human attention, usefulness, physical
keyboard/IME behavior and balance remain playtest judgments.

## Reproduce automated checks

Use a disposable copy under `/tmp`, with the installed Unity 6000.3.11f1 Editor.
Do not run authoring, fixture mutations or forced transitions in a dirty working
scene. `InfrastructureAuthoring.Apply` authors the committed prefabs/references;
normal reviewer tests do not need to run it again.

```sh
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructureWitness.Run -quit -logFile /tmp/db-mechanics.log
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructureWitness.Regressions -quit -logFile /tmp/db-regressions.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructurePlayWitness.Run -logFile /tmp/db-game-view.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructureProgressionWitness.Run -logFile /tmp/db-progression.log
```

The Play checks use the ordinary focused Game View and authored Screen Space
Overlay canvas, native frame screenshots, simulation time scale 1 and injected
Input System keyboard/text events. They do not replace the camera or use an
offscreen RenderTexture approximation. Terminal fixture commands enter the
existing submission event; selectors and contextual tabs consume runtime keys.
The controlled Small fixture disables ambient generation/service timeout and
Integrity, shortens maintenance to 6 WORK, and keeps the normal CREDIT strip.
It checks real active API/CACHE routes, zero-table recovery, passive IM/call,
CLEAN/INTRUSION interruption, filter/scroll/no-match/clear behavior and text fit.
The progression check retains ordinary Run Director settings, uses forced shift
completion solely to test consecutive binding/recording/reset, and captures
representative intermediate/duplicate/nine-node instruments at both resolutions.

The deterministic witness records expected/observed LOAD/WORK/efficiency,
completion, release, baseline, independent targets, neutral/weighted maintenance,
offline pause, zero timeout/recovery, CACHE return, actual access, behavior
composition and recording. The historical exact-rate regression wrapper sets
only DB wear rates to zero on scene open, isolating those fixtures' older
contracts; the new DB tests exercise wear explicitly. Failure lines remain in
the receipt and must not be interpreted as a passing suite just because Unity
closed normally.

The retained #182/#183 performance harness is also available:

```sh
python3 scripts/investigate_connections_performance.py --output /tmp/db-performance --variants full,no-layout --sizes 3,5,9 --repeats 1
python3 scripts/investigate_connections_performance.py --output /tmp/db-performance --reuse-project --mode player --label ordinary --occupancy 3 --variants full --sizes 3,5,9 --repeats 1 --no-transition --no-passive
```

Read the [validation results](Validation.md), text receipts, normal Game View
captures and compressed performance evidence beside this guide. Performance
measurements are machine/workload observations, not universal frame guarantees.
