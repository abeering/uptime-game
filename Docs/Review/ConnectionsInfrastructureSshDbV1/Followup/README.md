# PR #185 — targeted post-playtest corrections

Human playtesting accepted the functional Infrastructure/SSH/DB implementation.
This follow-up addresses two corrections; the accepted mechanics and tunings
retain their existing contracts. The original milestone evidence is preserved
in the parent directory.

## SSH frame containment

The shared SSH prefab already authors a **700×660** frame, but all four scene
instances retained **660×550** size overrides from the original shell. Those
stale overrides put the five-row viewport and keyboard footer beyond the frame.
Only the two size overrides per instance are removed. Scene instances now inherit
the shared prefab dimensions; rows, typography, panels and interaction grammar
retain their existing authored layout. The authoring helper preserves inheritance
when rebuilding the milestone UI.

The rendered witness now checks every active text RectTransform and selection
button rectangle against the SSH frame, plus the complete frame against the
Game View. Its existing text-overflow checks remain. Full/scrolled API choices,
filtered choices, DB table/cancel rows, informational pages and CACHE configuration
are exercised at **1920×1080 and 1280×720**. This directly checks containment rather
than treating text fitting inside its own rectangle as proof of frame containment.

## API catalog eligibility through CACHE

API selection now includes a compatible PURPOSE when an ordinary route uses API,
or when the PURPOSE has a READ that can use a potential CACHE route through API.
It does not require CACHE to be selected already. Canonical ordering, compatibility
filtering, explicit NONE and the existing single slot remain.

The allocation rule is unchanged: the selected claimed PURPOSE receives the
existing weight only when its **actual committed route** traverses the authored
API node. Selection alone does not grant weight on a bypass route. Clearing CACHE
can return an operation to a bypass route and remove that weight normally.

The deterministic counterexample uses the temporary witness graph:

```text
Ordinary DB route: EXT1 — AUTH — DB
Potential CACHE:  EXT1 — AUTH — API — CACHE
```

Both service destinations remain leaves. No production topology changes are
made. The witness checks anticipatory READ selection, an EXECUTE-only negative
case, ordinary API eligibility, missing CACHE, a CACHE route bypassing API,
deterministic catalog ordering, live weight application/removal, neutral bypass
allocation, capped weighted shares and redistribution, independent targets,
zero transit LOAD, original value/deadline, and existing clearing behavior.

## Validation and review

[Mechanical receipt](mechanical-checks.txt) contains **35 passing checks**, including
the existing API Configuration and Operation Routing/CACHE witnesses. The four
scene frames all inherit their intended dimensions. Updated normal Game View
review passed **420 checks** in the [keyboard/containment receipt](game-view-checks.txt).
The 14 SSH captures cover seven panel states at both resolutions. Representative
captures: [scrolled API list at 1920×1080](Captures/api-scrolled-1920x1080.png),
[scrolled API list at 1280×720](Captures/api-scrolled-1280x720.png),
[DB maintenance at 1920×1080](Captures/db-active-vacuum-1920x1080.png) and
[DB maintenance at 1280×720](Captures/db-active-vacuum-1280x720.png).
Compilation and Play Mode run in a disposable local Unity 6000.3.11f1 project.

```sh
Unity -batchmode -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructureWitness.TargetedCorrections -quit -logFile /tmp/ssh-corrections.log
Unity -projectPath /tmp/copy -executeMethod Uptime.Connections.EditorTools.InfrastructurePlayWitness.Run -logFile /tmp/ssh-game-view.log
```

For manual review, open Connections at either supported 16:9 resolution. Enter
`ssh api`, clear the filter and scroll to the last PURPOSE. Check all five row
backgrounds and the bottom keyboard hint against the frame. Repeat with `ssh cache`
and DB MAINTENANCE, including its fifth CANCEL row during VACUUM. Tab to ACTIVITY,
then Escape back to the retained monitoring view and terminal focus. API route
eligibility can be reproduced with the deterministic witness above.
