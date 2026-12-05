# Connections Overt Threats V1 review

Base: draft #146 at `1087d8f438f050cf756f2649c2311f20ef6470a9`. [Contract and tuning](../../Connections/connections-overt-threats-v1.md).

`Assets/Editor/OvertThreatWitness.cs` contains the bounded eight-seed, 128-INFECTOR-per-seed-per-scene sample and controlled temporal checks. Run **Tools → Connections → Run Overt Threat Witness** or `-executeMethod Uptime.Connections.EditorTools.OvertThreatWitness.Run` in an isolated Unity 6000.3.11f1 project. Its `generated-samples.csv` records signatures, target, matched normal LOAD, productive LOAD, peak excess, nominal/conservative delivery duration and final WORK correction. Compare with preserved prior generation and Productive LOAD evidence in `Docs/Review/ConnectionsThreatTuningV1` and `Docs/Review/ConnectionsProductiveLoadV0`.

Additional relevant regression checks: INFECTOR, Behavior, Productive LOAD, Traffic, Recorder, LOADER and Small Readable Baseline witnesses. Manual 16:9 Play Mode review of both scenes, including Advanced seed `1061150862`, is required for readability, threat completion and shift outcome evidence. Automated checks establish mechanics, not a human investigation verdict.

## Bounded generated evidence

The final `OvertThreatWitness` passed in an isolated Unity 6000.3.11f1 copy. It sampled eight fixed seeds × 128 INFECTORs in each canonical scene, replayed seeded plans, checked all 25 conflicting LOAD-signature pairs, checked SPIKING/OVERLOAD operation-deviation append scope, verified conservative stage and delivery windows, and completed controlled temporal INFECTOR and short-carrier effects. The unmodified PR #146 tuning sample in `ConnectionsThreatTuningV1/sample-counts.csv` provides the earlier eight-seed × 128-plan primary counts below; the new sample uses the same seed list but generation draws diverge after the new choices.

| Scene | Primary | PR #146 sample | Overt V1 sample |
|---|---|---:|---:|
| Small | HIGH LOAD | 631 | 358 |
| Small | WAVING | 393 | 254 |
| Small | SPIKING / OVERLOAD | 0 / 0 | 259 / 153 |
| Advanced | HIGH LOAD | 590 | 355 |
| Advanced | WAVING | 209 | 206 |
| Advanced | SPIKING / OVERLOAD | 0 / 0 | 188 / 141 |
| Advanced | Operation / LOW LOAD / LONG WORK | 88 / 55 / 57 | 53 / 29 / 22 |
| Advanced | Subtle | 25 | 30 |

Small's 1,024 plans have no secondary signature because all positive weights are LOAD patterns and the temporary compatibility rule excludes another LOAD pattern. Advanced has 170 selected secondaries: 138 operation deviations, 21 LONG WORK, three each HIGH LOAD/SPIKING/OVERLOAD, two WAVING, and 854 none. Its primary subtle count is 30. The optional secondary roll remains 15% of anomalous plans; compatible renormalization determines the selected secondary mix.

Peak requested LOAD, defined as productive base plus the sampled maximum excess for each operation, has median/max 5.61/21.88 in Small and 5.31/18.39 in Advanced. Against the target's 10 LOAD capacity, 46/1,024 Small and 37/1,024 Advanced plans have a peak operation above capacity. A generated HIGH LOAD signature's strongest changed-operation demand is 2.667–3.328× matched calibrated legitimate demand in Small and 2.667–3.331× in Advanced. The earlier 2.5–4× multiplier implied 1.667–2.667× at the same 1.5× legitimate calibration. The new temporal plans can exceed these ratios when 3–6 excess LOAD is added to a small normal request; the sample's maximum signature ratio is 7.91× Small and 8.62× Advanced. These are plan peaks, not sustained allocated LOAD or measured play difficulty.

Selected temporal onset spans 2.01–7.96 seconds in Small and 2.00–8.00 seconds in Advanced. The recorded conservative post-excursion stage window has minimum 15.02 seconds Small and 4.61 seconds Advanced; the stage guard itself requires at least two seconds, while final-operation first-deviation cases use the 18-second target. See the per-plan CSV for nominal and conservative delivery times and correction WORK. The six 120-plan carrier samples in `carrier-selection.csv` cover all three behaviors in every family/scene, with each kind appearing 34–46 times; the controlled samples retain nominal WORK and completion effects.

## Validation status

Unity compiled the isolated project. `OvertThreatWitness` passed its 2,048-plan and controlled checks; `InfectorWitness` passed its structures, delivery, interruption, Spawner lineage, seeded replay and JSON checks; `SmallReadableBaselineWitness` passed 62 assertions; `ProductiveLoadWitness` passed 226 checks. Traffic, Behavior and Recorder witnesses also passed. The Recorder witness's first run stopped at its stale Small signature-weight assertion; that assertion was updated to the authored weights and additive metadata, then the full witness passed. The earlier base branch's broad Resource inspect-header geometry/identity assertion remains outside this focused witness set.

An automated Play Mode capture was attempted in the same isolated project with Procedural Shift and seeds 1701 (Small) and 1061150862 (Advanced). Unity's QuickSearch startup emitted `ArgumentOutOfRangeException` in `SearchDatabase.GetDefaultSearchDatabase`. The process produced no run summary or saved Play receipt within the capture bounds and was stopped. No Play Mode outcome, threat-completion frequency, sustained contention, Integrity consequence or legitimate failure frequency is claimed from that attempt. Run **Tools → Connections → Run Overt Threat Play Capture** in a working local Editor or follow the manual 16:9 review below; record actual outcomes without tuning company traffic or deadlines.

For human review, start both canonical scenes at 16:9 with generated traffic. Use `inspect -v <id>`, `load <node>`, and `work <node>` on rising/falling temporal demand, then let or prevent a delivery. Check label crowding, scrollable history and prompt focus during simultaneous company requests. In Advanced, set seed `1061150862` before Play Mode and use Procedural Shift. Record successes, failure units, hostile completions, Integrity changes and ending; the historical successful outcome is not a target.
