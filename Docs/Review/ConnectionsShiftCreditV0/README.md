# Connections Shift Credit V0 — validation and review

Branch `codex/connections-shift-credit-v0` is stacked on Overt Threats V1 PR #147. This phase changes the Connections shift objective unit and two scene targets. Packet and processing WORK are outside its scope.

## Expected versus observed

The Unity 6000.3.11f1 batch Editor checks below ran against an isolated copy of this branch. Their deterministic assertions passed in Small and Advanced unless a row names one scene.

| Case | Expected | Observed |
| --- | --- | --- |
| Concrete two-operation plan | `30/3 + 80/4 = 30` credit | 30; 2.5× workload and IMPORTANT/event copies retain 30 |
| Whole successful arc | `40/5 + 60/5 + 100/5 = 40`; intermediate operations grant zero | 40 after final resolution; one receipt; duplicate resolution grants zero extra |
| Runtime WORK change | Base `40/5 = 8` despite increased or reduced processing WORK | 8 on either successful completion |
| Failed arc | No credit; full 40 becomes lost; one failure | 0 credited, 40 lost, one failure |
| IMPORTANT | Same credit as ordinary; failure cost remains weighted | Two 40-WORK/4-LOAD jobs grant 20 total; failure witness passes |
| CACHE and rerouting | Base `100/5 = 20` retained after CACHE; mixed arc `8/4 + 20/4 + 8/4 = 9` | 20 and 9 respectively; one receipt per completed job |
| Authored Witness c1/c2/c3 | Each uses its full operation arc, including multi-operation c3 | All three match the sum of authored WORK/LOAD |
| Shift ledger and recorder | `eligible = credited + lost + unfinished`; new policy ID | Equality and `completed_legitimate_connection_nominal_duration_credit_v0` asserted in both scenes |
| Scene objectives | Small 800; Advanced 1250 | Serialized targets and canonical scene witnesses pass |
| Advanced scenario seeds | 1569938791 selects product launch; 190528411 selects financial audit | Composer seed assertions pass; Play Mode outcomes remain unverified |

Passing batch methods: `BusinessShiftWitness.Run`, `BusinessImportanceWitness.Run`, `LegitimateWorkloadWitness.Run`, `OperationRoutingCacheWitness.Run`, `ApiConfigurationWitness.Run`, `CompanyOperationsWitness.Run`, `CompanyShiftCompositionWitness.Run`, `RecorderWitness.Run`, `ThreatTuningWitness.Run`, `ReactiveCacheWitness.Run`, `CanonicalSceneWitness.Run`, `IndependentBusinessDemandWitness.Run`, and `SmallReadableBaselineWitness.Run`. The latter needed its existing `ConnectionsProceduralShiftV0/selected-plans.csv` input copied into the isolated project. The first sandboxed Editor launch could not connect to Package Manager IPC; subsequent elevated batch launches compiled and ran.

Ordinary Play Mode was attempted in the isolated project for Small seed 1701 and Advanced seeds 1569938791 and 190528411. All three stopped before a gameplay result at `UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase` (`ArgumentOutOfRangeException` during Editor startup/indexing). The Small process was stopped after 120 seconds; Advanced attempts were bounded at 50 seconds each. These are **not** Play Mode passes or balance observations.

## Manual Unity review

1. Open each canonical scene in Unity at 16:9. Confirm the compact strip reads `CREDIT 0 / 800` or `CREDIT 0 / 1250`, keeps the terminal/network proportions, and leaves connection WORK/progress and `work <nodeId>` output unchanged.
2. In Play Mode, complete a legitimate multi-operation connection. Check that CREDIT appears only after final completion, its temporary `+N CREDIT` receipt fits the strip, and the ending panel uses CREDIT. Inspect multiple connections and confirm command input focus and label crowding remain acceptable.
3. In Advanced Procedural Shift, use seeds 1569938791 and 190528411. Confirm product launch and financial audit respectively, ordinary traffic and threats, event dispatch, and the 1250 CREDIT objective. Record observed outcomes; prior historical endings are not acceptance targets for the new unit.
4. Review a new exported recording for the policy ID, fixed `businessWorkValue`, one `business_work_credit` per successful legitimate connection, and `eligible = credited + lost + unfinished`. Keep historical recordings under their original policy interpretation.
