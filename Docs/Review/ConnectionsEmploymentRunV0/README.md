# Employment Run V0 validation

Unity 6000.3.11f1 compiled the implementation in an isolated project copy on December 9, 2026. Batch Edit Mode checks passed: `RunDirectorWitness` (default/zero growth, deterministic seeds, topology policies, later shifts, finite settings, fresh Enter, both scene bindings, company gap/cap scaling and preparation reset), `BusinessShiftWitness` (101 assertions including same-boundary CORE precedence), `CompanyShiftCompositionWitness` (208 checks), `IndependentBusinessDemandWitness` (1,097 assertions), `TrafficWitness`, and `RecorderWitness` (metadata, lifecycle and JSON export).

An actual Play Mode attempt with `RunDirectorPlayWitness` reached Unity's recurring Editor Search `SearchDatabase.GetDefaultSearchDatabase` startup exception and did not enter the witness sequence. Its lifecycle, keyboard, scene-transfer and per-shift recorder assertions are **not** claimed as passed Play Mode checks. Run it in a disposable project copy with `Run Enabled` on the Small scene, without `-quit`; it exits the validation Editor itself. Human 16:9 review remains required.

## Generated model observation

[`diagnostics.csv`](diagnostics.csv) comes from `RunDirectorDiagnosticsWitness` in the isolated Editor project. It uses the same deterministic run seed 1701 with shift-derived seeds and actual Connections simulation steps, Procedural Shift composition and authored scene content. It applies no player interventions and stops at the authoritative ending or 480 simulated seconds. It is a model observation, not Play Mode acceptance or evidence that the difficulty is enjoyable.

| Scenario | Ending / duration | Ordinary / event requests | Hostile opportunities / activities | Peak active / LOAD shortfall | CREDIT / failure units |
| --- | --- | --- | --- | --- | --- |
| Small shift 1 | ShiftComplete / 227s | 10 / 8 | 3 / 3 | 9 / 4.1 | 852 / 0 |
| Small shift 5 | CoreBreached / 109s | 8 / 2 | 6 / 6 | 9 / 12.1 | 98 / 4 |
| Advanced shift 5 | Fired / 242s | 9 / 19 | 13 / 13 | 25 / 63.9 | 361 / 12 |

The Advanced shift 5 sample had only nine ordinary arrivals across 242 seconds despite a 9.5-second uncapped mean. Event-owned caps and seeded timing may both contribute; the result warrants review of effective demand before any rebalance. The Advanced sample reached the failure limit well before its 1,953 CREDIT target. A single seed with no operator actions cannot calibrate survival odds or fun. None of these observations changed the proposed growth rates.

The finite 20-event manifest is bounded. None of these samples exhausted it; unusually long shifts may run past the last authored event. The shift resolution rejects nonfinite or nonpositive effective settings at very high shift numbers. There is no chosen final shift.

## Manual Play Mode review

At 16:9 in a disposable project copy, enable Run mode on Small with fixed seed 1701. Play shifts 1–3 through actual CREDIT completion and inspect the Small-to-Advanced preparation transition. Confirm traffic disappears, the network and terminal remain docked, the clock and recorder stop, and held Enter does not start the next shift. Press a fresh Enter; check prompt focus, `inspect`, `logs`, API/CACHE reset, tool availability, labels under parallel traffic and separate linked recordings. Also enter shift 5 directly with fixed Small and fixed Advanced policies, then test FIRED/CORE BREACHED and fresh restart. Compare generated diagnostics with observed Play Mode and human decisions.
