# Connections — Employment Run V0

This focused implementation adds consecutive shifts to Connections. Packet remains independent. The two canonical scenes retain their standalone defaults; enable `Run Enabled` on the `RunDirector` attached to `SimulationHost` to play a run. The active scene and its serialized tuning remain authority for standalone play.

## Ownership and lifecycle

`RunDirector` owns an in-memory `RunState` (employment ID, run seed, shift number, completed summaries, cumulative active uptime and topology) and resolves concrete `ShiftSettings`. `SimulationHost` remains the simulation clock and outcome owner. Traffic, company composition and the recorder retain their existing owners. The recorder is observational.

An active shift starts with the existing full `ResetSimulation` path. CORE breach, failure units, then CREDIT remain the ending precedence. Reaching CREDIT immediately completes the shift; unfinished requests are retained in its diagnostic snapshot and do not become failures. The director captures that snapshot in `RunFinished`, waits until the recorder's `finally` finalization finishes, then enters Preparation or Employment Ended. It never resets inside the callback.

Preparation reuses the reset path without starting recording or company operations. The simulation clock does not advance. It clears active paths, infections, transient sessions, demand queues and configuration. The gameplay terminal clears its history, recall and draft; it shows the completed result, next target and topology. The terminal relinquishes typing until a fresh Enter press. Employment Ended retains the final network and uses the terminal for the final result and fresh-run prompt. Active `restart` starts a fresh employment run; standalone `restart` keeps its prior single-shift behavior.

## Resolution and controls

The four independent Inspector growth defaults confirmed by playtest are Legitimate `0.10`, Hostile `0.25`, Event `0.00`, and CREDIT `0.25`. For shift `N`, each multiplier is `(1 + growth)^(N-1)` calculated directly. Small's common baseline is 23.225807-second ordinary mean, 45-second hostile mean, 65–85-second subsequent company event gap and 800 CREDIT. Means and later event gaps are divided by their multiplier; CREDIT is multiplied. Event growth of zero keeps the subsequent company gap at 65–85 seconds across shifts. The opening grace, bounded first ordinary arrival, briefing and first event timing remain unchanged. Event-owned ambient mean caps divide by the legitimate multiplier. Event quantities and internal timing remain authored. The manifest is still finite at 20 events.

The `RunDirector` Inspector exposes mode, starting shift, fixed or randomized run seed, four growth values, and topology policy. Shift seeds are a deterministic hash of run seed and shift number; direct entry and sequential progress resolve identical settings. Starting later fabricates neither completed shifts nor prior uptime. Settings must stay finite and positive; extreme shift numbers can exceed floating-point range and are rejected, without a gameplay victory cap.

Default topology is Small for shifts 1–2 and Advanced from shift 3. Fixed Small and fixed Advanced are available for pressure-only tests. Both authored scenes are in Editor Build Settings. Scene replacement carries only `RunState`, configuration and the latest result; the next scene opens in Preparation with its actual network visible. Advanced's standalone demand and CREDIT defaults are never used in Run mode. Authored Advanced routing/content remains scene-specific. No procedural topology or upgrade selection exists.

## Recording

Each active shift receives its own existing schema-4 recording. Additive `run` metadata stores employment run ID/seed, shift number/seed, effective settings, topology, developer-later-start flag and cumulative uptime at start/end. At completion it also stores observed ordinary arrivals/admissions, event requests, hostile opportunities/activities, peak active connections, peak requested LOAD and peak LOAD shortfall. These diagnostics do not control outcomes. The recorder retains its own recording ID and bounded journal. Preparation creates no recording. Recording failure is shown in the terminal and does not decide gameplay progression; a writer still finishing prevents a new writer from accumulating.

## Review boundary

`RunDirectorWitness` checks baseline/default/zero growth, deterministic entry, topology policy, later shifts, finite validation, scene bindings, scaled company gaps and preparation reset. `RunDirectorPlayWitness` exercises success, scene expansion, FIRED, CORE BREACHED, linked recordings and fresh restart in actual Play Mode when Run mode is enabled on Small in a disposable project copy. Existing shift, traffic, company and recorder witnesses remain relevant. Manual Play Mode review must cover 16:9 layout; Small shift 2 to Advanced shift 3; fixed Small/Advanced; direct shift 5; dense labels; `inspect`, `logs`, CREDIT and Integrity; command focus and fresh Enter; reset of CACHE/API, tools and sessions; and separate linked recordings. Human playtesting, rather than the formula alone, determines whether shift 1 and shift 5 feel right.

[Validation results and deterministic generated diagnostics](../Review/ConnectionsEmploymentRunV0/README.md) distinguish Edit Mode model observations from Play Mode acceptance.

Future Preparation may host tool and topology drafts with network previews. Upgrades, drafting, a system shell, permanent saves and final score are outside this V0.

The separate [Topology Progression Experiment V0](connections-topology-progression-v0.md) reuses this Run Director formula and Preparation lifecycle in the opt-in snapshot scene. It does not change the authored Small → Advanced run described here.
