# Connections — Threat Tuning V1

**Overt Threats V1 follow-up:** [The subsequent generation pass](connections-overt-threats-v1.md) supersedes this page's INFECTOR signature weights, HIGH LOAD multiplier and generated hostile WAVING parameters. The table below remains the exact earlier tuning commit and provenance.

**Productive LOAD V0 follow-up in the same draft:** [The subsequent mechanics correction](connections-productive-load-v0.md) replaces generated LOADER zero-rate freezing with excess nonproductive demand and normal WORK. The exact tuning table below is unchanged; earlier mechanics/evidence statements here describe the tuning-only commit.

Connections implementation based on consolidated main `741a06e20dc03b0a0c52974e61284100fc7deb7d`, including incremental recorder #144. This is a provisional tuning pass for the two canonical scenes, not threat-generation architecture or a human playtest acceptance verdict. Small remains the primary readable environment; Advanced retains mixed-activity pressure. [Measured evidence and manual review](../Review/ConnectionsThreatTuningV1/README.md).

## Exact authored settings

| Inspector/serialized setting | Small before | Small V1 | Advanced before | Advanced V1 |
|---|---:|---:|---:|---:|
| Legitimate workload multiplier | 2.5 | **1.5** | 2.5 | **1.5** |
| Hostile mean interval (simulation seconds) | 54 | **45** | 30 | **25** |
| Ordinary hostile weight | 4 | **5** | 4 | **5** |
| Reconnaissance weight | 2 | 2 | 2 | 2 |
| Payload weight | 2 | 2 | 2 | 2 |
| Worm weight | 1 | 1 | 1 | 1 |
| Payload launcher weight | 1 | 1 | 1 | 1 |
| Direct Duel weight | 1 | **0.25** | 1 | **0.25** |
| Connection-delivered Duel weight | 1 | 1 | 1 | 1 |
| Benign outlier chance | 0 | 0 | 0.08 | **0.02** |
| Subtle delivery chance | 0 | 0 | 0.10 | **0.02** |
| INFECTOR HIGH LOAD weight | 60 | 60 | 50 | **60** |
| INFECTOR LOW LOAD weight | 0 | 0 | 10 | **5** |
| INFECTOR operation deviation weight | 0 | 0 | 15 | **10** |
| INFECTOR long WORK weight | 0 | 0 | 10 | **5** |
| INFECTOR WAVING weight | 40 | 40 | 15 | **20** |
| INFECTOR DELAYED chance | 0.10 | 0.10 | 0.33 | 0.33 |
| LOADER DELAYED chance | 0.15 | 0.15 | 0.35 | 0.35 |

Only the bold values change. Native scene YAML ordering/spacing and every other authored value are retained. Both scenes retain Generated mode; Company Operations remains explicitly opt-in, with its existing Disabled/Standalone/Procedural modes and unchanged content.

## Mechanical scope

The 1.5× multiplier is one global provisional calibration of legitimate processing demand. It is not a difficulty curve or a value scheduled to change during a run. Existing scaling happens after sampling/anomaly composition, affects only legitimate processing WORK and LOAD proportionally, and adds no RNG draws. Canonical PURPOSE recipes, nominal WORK/LOAD duration, original business WORK value and nominal-duration-based service budget remain. Historical 2.5× mechanical fixtures explicitly request 2.5× where their congestion examples depend on it; current authored values and 1.5× behavior are checked separately. See the preserved [workload contract](connections-legitimate-workload-v0.md).

Hostile opportunities retain the independent seeded exponential clock and one configured weighted choice. No fixed spacing, occupancy response, adaptive scheduling, clusters or burst sampler is added. Weights are relative, not probabilities. Existing direct Duel scheduling, preventable connection-carrier delivery, race/consequences and global slot behavior remain.

Small retains all readable-baseline anomaly settings. Advanced reduces intentional benign outliers and subtle deliveries and favors HIGH LOAD/WAVING among anomalous INFECTOR primaries. DELAYED probabilities remain intentionally unchanged: an initially normal connection becoming visibly abnormal remains desirable. Subtle versus anomalous selection precedes structure selection, so a changed subtle fraction can change the *unconditional* measured DELAYED proportion even when the configured DELAYED probability is unchanged.

LOAD magnitude formulas, attack WORK correction, 25s delivery/18s final-evidence windows, keyword onset/periods, compatible secondary signatures, natural variation, identity probabilities and objectives are unchanged. At 1.5× legitimate demand, a single 2.5–4× HIGH LOAD signature is theoretically 1.67–2.67× its matched legitimate LOAD; compounding signatures and temporal behavior still need contextual interpretation. No hostile amplification or presentation/classification change is made.

Company composition/traffic/caps/importance, ambient legitimate arrival rates, business targets/failure limits, CACHE/API/OVERCLOCK/PROBE, service timeouts, Integrity, allocation, LOGS, network visuals/topology and Packet are unchanged. `THREATS.md` is deliberately untouched while its design reconciliation proceeds separately.

## Expectations versus observations

The old activity sum is 12; the new sum is 12.25. In each scene, the shorter mean gives 1.2× expected opportunity frequency. Ordinary share changes from 4/12 to 5/12.25, yielding **1.46939× ordinary selected opportunities per simulation minute**. Direct share changes from 1/12 to 0.25/12.25, yielding **0.29388× direct selections**, approximately 70.6% fewer. These are theoretical selected-opportunity rates, before production rejection and run endings. Other unchanged-weight families gain approximately 17.6% expected selections per simulation minute, rather than exactly 20%, because the total weight changed.

The bounded multi-seed comparison uses the actual generator/director before/after settings in memory, checks exact replay and selection-roll intervals, and reports selection counts separately from successful production and rejected slot/availability attempts. Fixed opportunity-count samples are not elapsed-time traffic rates or evidence that the resulting play feels better. Ordinary Play Mode examples retain current objectives/hostiles/company operations; recorded failure is valid evidence and is not repaired by changing tuning or discarding seeds.

## Recording and review

Existing schema-4 metadata records workload, hostile mean, readability/structure/signature settings and the five earlier activity weights. This pass adds `run.traffic.directDuelActivityWeight` and `connectionDuelActivityWeight`; `hostile_activity_selected` already records both and continues to do so. Missing fields in historical metadata mean unavailable metadata, not proof that Duel weights were zero; inspect the historical selection events. The journal/export format and cadence are unchanged.

Manual review: open Small or Advanced at 16:9, set **ConnectionTrafficDirector → Randomize Seed = false**, enter the desired seed, and set **CompanyOperationsDirector → Mode = Procedural Shift** with its ordinary Random circumstance. Play/restart to regenerate. Use Advanced seeds **2046222214** and **992129755**, plus Small **1701**. Keep other authored values. Their former human successes at 1.5× are context, not exact replays after weights change. Configure CACHE/API as useful, investigate suspected connections, and mark observations. Assess surprise from DELAYED attacks, visibility of HIGH LOAD/WAVING, benign ambiguity, direct versus preventable carrier intrusions, company pressure and recovery opportunities. Check input focus and label crowding without redesigning either surface. Stop and share the ordinary JSON exported under `Logs/UptimeRuns/`.

Human playtesting decides whether this feels right. Automated counts, script policies and successful/failed sample shifts do not establish fairness or enjoyment.
