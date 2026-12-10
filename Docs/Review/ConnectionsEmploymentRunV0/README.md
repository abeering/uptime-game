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

## Human playtests (December 9–10, 2026)

Two consecutive human-operated employment runs on the reviewed Run V0 implementation (PR #153 head `a3ad87c34e649fe6f06f948d167b92cf7da970f6`). Both used run seed **1496606488**, Northstar Market, SPREAD, Small shifts 1–2 and Advanced from shift 3. The same player understands the implementation and business recipes unusually well; this is expert-play evidence, not onboarding or general difficulty calibration.

PR #153 was accepted after these tests and merged into main as `0e3a29aa7a6b0a8f50f7fcb29bcd5a2e541781f5`. The original 25% growth defaults were not changed by the merge.

| Setting | Original run A | Revised run B |
| --- | ---: | ---: |
| Ordinary demand growth | 25% | 10% |
| Hostile opportunity growth | 25% | 25% |
| Company event frequency growth | 25% | 0% |
| CREDIT growth | 25% | 10% |
| Completed shifts | 5 | 9 |
| Active uptime, including final shift | 1437.926s (23:58) | 2827.837s (47:08) |
| Final shift / ending | 6 / FIRED | 10 / CORE BREACHED |
| Completed legitimate connections | 119 | 173 |
| Failed legitimate connections | 8 | 25 |
| Failure units summed across shifts | 12 | 39 |
| Hostile opportunities | 38 | 196 |

### Per-shift observations

Times are simulation seconds; ordinary/event columns are actual arrivals and generated requests, not uncapped demand forecasts. Hostile opportunities are not equivalent to individual spawned threats: activities can fail admission or produce follow-ups/descendants. LOAD shortfall is the recorder's peak total network shortfall, not a time average. CREDIT is immutable nominal-duration credit for completed legitimate connections. A new shift resets its failure counter.

| Run / shift | Seconds | Circumstance | CREDIT target / actual | Ordinary / event | Hostile opportunities / activities | Peak active / peak shortfall | Completed / failed jobs | Failure units |
| --- | ---: | --- | --- | --- | --- | --- | --- | ---: |
| A1 | 272.829 | Virality | 800 / 807.38 | 8 / 10 | 4 / 4 | 7 / 3.70 | 15 / 0 | 0 |
| A2 | 342.950 | Audit | 1000 / 1011.59 | 11 / 5 | 7 / 7 | 7 / 8.55 | 13 / 0 | 0 |
| A3 | 176.781 | Virality | 1250 / 1290.60 | 11 / 16 | 4 / 4 | 15 / 1.78 | 21 / 0 | 0 |
| A4 | 205.167 | Audit | 1562.5 / 1593.00 | 15 / 11 | 6 / 6 | 13 / 10.86 | 21 / 0 | 0 |
| A5 | 232.193 | Virality | 1953.12 / 1981.00 | 14 / 37 | 10 / 10 | 20 / 14.28 | 31 / 1 | 1 |
| A6 | 208.006 | Launch | 2441.41 / 1046.11 | 9 / 32 | 7 / 7 | 19 / 40.97 | 18 / 7 | 11 |
| B1 | 272.829 | Virality | 800 / 807.38 | 8 / 10 | 4 / 4 | 7 / 3.77 | 15 / 0 | 0 |
| B2 | 323.501 | Audit | 880 / 973.46 | 10 / 4 | 6 / 6 | 7 / 4.78 | 12 / 0 | 0 |
| B3 | 169.439 | Virality | 968 / 997.17 | 9 / 13 | 4 / 4 | 13 / 2.96 | 16 / 0 | 0 |
| B4 | 231.733 | Audit | 1064.80 / 1140.19 | 14 / 9 | 8 / 8 | 10 / 6.99 | 16 / 2 | 6 |
| B5 | 220.970 | Virality | 1171.28 / 1200.39 | 9 / 16 | 10 / 10 | 12 / 8.51 | 18 / 0 | 0 |
| B6 | 316.385 | Launch | 1288.41 / 1322.68 | 8 / 22 | 14 / 14 | 11 / 19.28 | 20 / 4 | 4 |
| B7 | 353.245 | Audit | 1417.25 / 1460.64 | 14 / 13 | 28 / 28 | 14 / 12.75 | 18 / 2 | 6 |
| B8 | 275.307 | Launch | 1558.97 / 1582.72 | 12 / 18 | 26 / 26 | 16 / 21.38 | 22 / 1 | 1 |
| B9 | 437.818 | Audit | 1714.87 / 1737.26 | 16 / 18 | 49 / 48 | 14 / 15.45 | 21 / 4 | 8 |
| B10 | 226.611 | Virality | 1886.36 / 1108.17 | 16 / 16 | 47 / 45 | 22 / 42.66 | 15 / 12 | 14 |

### A: business overload dominated the defeat

The operator enjoyed the early/middle progression, alternating relative calm and urgent intervention. By shift 6 the network felt unreadable and overwhelmed. The issue was not simply an increased count of enemies. Product Launch's increasingly overlapping Conversion Push events concentrated legitimate demand on API: of 41 legitimate requests, 24 targeted API, including 21 company-event requests. Five Conversion Push events began between 104.75s and 203.53s. A heavily overloaded API stopped completing jobs for the last roughly two minutes; both integrity points were lost to sustained overload. Only 43% of the CREDIT target was reached. The failure limit, rather than a CORE breach, ended the shift.

This motivated separating the four progression knobs. A generous event cadence and independent business demand can still produce meaningful operational pressure without escalating company-event overlap at the same rate as the adversary. Revised B6 completed the same circumstance with four failure units and twice as many hostile opportunities across its longer duration. Its peak active connection count was 11 rather than 19. Keep the revised growth settings as an experimental baseline; they are not a final balance change.

### B: hostile throughput became the limiting factor

B9 had 49 opportunities in 437.818s (6.72/min), B10 had 47 in 226.611s (12.44/min). The configured mean interval in B10 was 6.04s, but the observed median gap was 3.24s. Eleven opportunities occurred before 60s; eight more from 60s to 75s; 15 gaps were under two seconds. This supports the operator's impression of extremely frequent arrivals. The player reported that even a PROBE on a crowded edge was difficult to interpret: too hard to distinguish hostile, legitimate and slowed traffic.

The operator also reported eventually taking hands off the keyboard in B10 as overlapping intrusions and other pressures made recovery feel impossible. The final submitted terminal command was `kill k8` at 163.92s, then the DB duel was conceded at 167.48s; no subsequent command was submitted before the 226.61s ending. Earlier threats had already caused substantial damage.

- 69.60s: Phantom LOAD infection damages API (2→1); sustained overload removes its remaining Integrity at 79.60s.
- 77.00s: AUTH loses one Integrity through overload; 105.77s: CACHE loses one through a duel.
- 167.48s: DB loses one Integrity through the conceded duel; 200.85s: sustained overload removes its remaining Integrity.
- 225.67s: WEB receives Spawner, losing its first Integrity. At 226.61s a Blackout delivery removes its remaining Integrity, completing EXT1–WEB–API–DB. Seven legitimate failures at that boundary take failure units from five to fourteen; CORE BREACHED has precedence over FIRED.

The final cascade is mechanically promising: multiple existing attack/effect types, overload and actual topology interact. The concern is the route to that outcome: too much pressure depends on a rising quantity of otherwise familiar threats rather than a changing decision problem.

Submitted command counts (not success counts):

| Command | B7 | B9 | B10 |
| --- | ---: | ---: | ---: |
| INSPECT | 13 | 3 | 5 |
| LOGS | 2 | 0 | 0 |
| PROBE | 6 | 13 | 4 |
| KILL | 16 | 32 | 17 |
| INTERCEPT | 2 | 8 | 0 |

The sample suggests that late-run frequency can squeeze out investigation. It is not proof of the player's reasoning or a causal comparison at equal shift length. Do not compensate simply by making every threat subtler. Overt behavior is preferred because players have an actionable reason to investigate; LOGS should generally confirm suspicion.

### Additional qualitative feedback / next direction

- Keep the baseline's successful arcade pressure and near misses. The operator knows the entire ruleset and company event vocabulary; design for mastery as well as learning. Familiar mechanics should combine into unfamiliar circumstances even for someone who has read the wiki or played hundreds of hours.
- Need more observable signals beyond LOAD (e.g., deliberate PURPOSE/destination mismatch, identity behavior), and possibly another attack surface after evaluating the existing repertoire.
- API prioritization is too situational and cognitively expensive relative to its perceived benefit. CACHE is a better reference for proactive, broadly useful network configuration. Preserve API for now rather than retuning it to force use.
- Teach deliberate sacrifice of low-value legitimate traffic early (see separate docs PR #154). The choice of sacrifice can create agency even when no threat is currently obvious.
- Crowded-edge readability, including PROBE, is functional rather than merely aesthetic. See #138 and #155.
- Next design discussion: [Attack Events — first design pass](../../Connections/connections-attack-events-design.md). Explore purposeful coordination, exploitation of BACKDOOR/SCAN JAMMED, contextual PORT SCANNED suspicion and meaningful hacker communication at relatively modest traffic volumes. Do not finalize difficulty based on these two runs.

### Evidence and review limits

The 16 supplied schema-4 JSON recordings were parsed directly during review. Run A has 6,681 events and 1,489 snapshots; B has 14,310 events and 3,001 snapshots. Checked per-file contiguous event sequence, single final `shift_ended`, final snapshot/metadata/result agreement, sum of `business_work_credit.businessWork` against final CREDIT, sum of business-failure units, common employment IDs and seeds, cumulative active uptime and shift ordering. No discrepancy found in those checks. Both endings and repeated shift transitions were exercised in human play; this does not mean the earlier blocked automated Play Mode witness passed, nor that all direct-start, fixed-topology, restart or input edge cases were independently tested.

The runs share a seed and the first six circumstances, not a controlled intervention schedule. Three growth knobs changed together and the player's choices, shift lengths and derived traffic histories differ. These are exploratory human observations; no new Unity simulation or counterfactual replay was run during the documentation pass.

Original recordings remain with the playtest discussion/local operator, not committed to the repository. Employment IDs and run IDs allow locating the source recordings:

- A employment `50fa847a1c92443c9df9d942e21c8660`, ordered recording IDs `92347cbe`, `fe992218`, `34ae95ce`, `9f964da6`, `c93bac5c`, `0ee37acd`.
- B employment `26c335ef49554a10ba6a2819194f3d3c`, ordered recording IDs `543e757c`, `3b3dc44f`, `d6db50a2`, `ff11d3f5`, `d07d03ea`, `6374a0cd`, `d3087f4e`, `93ead89d`, `9e962b67`, `35e55c6e`.
