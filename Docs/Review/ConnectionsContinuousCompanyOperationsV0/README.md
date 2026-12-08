# Connections — Continuous Company Operations & Opening Pacing V0 review

Implementation branch from consolidated `main` `969ec4f87bdbf63db57e53e3763f47cebaf5f267`. Scope is Connections Small and Advanced. The [older procedural composition](../ConnectionsProceduralShiftV0/README.md), [Small baseline](../ConnectionsSmallReadableBaselineV0/README.md), and [independent demand](../ConnectionsIndependentBusinessDemandV0/README.md) captures remain historical evidence; this folder contains the new policy's evidence.

## Authored settings and contract

| Setting | Small `Connections.unity` | Advanced `ConnectionsAdvanced.unity` |
| --- | ---: | ---: |
| Company Operations mode at scene load | Disabled | Disabled |
| Opening grace | 3 s | 3 s |
| Initial ordinary demand policy | UniformWindow | UniformWindow |
| Initial uniform window | 7 s | 7 s |
| Later ordinary demand mean | 23.225807 s, exponential | 20 s, exponential |
| Procedural event count when mode is selected | 20 | 20 |
| First event start | 45–60 s | 45–60 s |
| Later event start gap | 65–85 s | 45–70 s |
| CREDIT objective / legitimate workload | 800 / 1.5× | 1250 / 1.5× |

The 20 events are a finite, frozen schedule, not a required number of events before victory. A shift longer than the schedule can exhaust it. Plans remain pending until dispatch; a planned event neither reserves a connection ID nor generates an actual request. The selected event type, recurrence rule, opening position, source, placement and per-instance arrival seed are in the full manifest. Event receipts and connection resolutions, rather than the manifest, establish what happened. The 260-ID pool remains finite. No ambient mean, hostile clock/mix, cap magnitude/duration, request recipe/quantity, importance probability, ending rule, or Packet behavior was changed.

The circumstance openings are Advanced Product Launch `advertising-campaign → promotional-email`, Small Product Launch `promotional-email`, Financial Audit `inventory-verification → sales-history-export`, Advanced Virality `storefront-surge`, and Small Virality `product-curiosity`. Product promotion/advertising and audit sales export occur once. Product conversion, audit inventory/reconciliation, and all Virality events may recur. Optional once-only continuation uses a 25% draw when eligible; the current authored catalogs have no once-only types left outside their openings. A synthetic catalog in the composition witness exercises that capability without adding game events. A short configured count truncates the opening prefix.

## Checks actually run

Unity 6000.3.11f1 compiled and ran these batch Editor witnesses in an isolated temporary project copy on 2026-12-08. New artifacts were copied here; old review captures were not overwritten.

| Witness | Result | Evidence |
| --- | --- | --- |
| CompanyShiftCompositionWitness | 208 assertions passed | [checks](composition-checks.txt), [20-event Financial Audit manifest](financial-audit-manifest.json) |
| SmallReadableBaselineWitness | 209 assertions passed | [checks](focused-checks.txt) |
| IndependentBusinessDemandWitness | 1,097 assertions passed, including 259 opening seeds per scene and paired lifecycle scenarios | [checks](deterministic-checks.txt), [opening sample](opening-samples.csv), [paired demand](paired-demand.csv), [outcomes](outcomes.csv) |
| CompanyOperationsWitness | 62 assertions passed, including overlapping cap ownership and Disabled/Standalone behavior | [checks](company-operations-checks.txt), [cap comparison](cache-comparison.csv) |
| RecorderWitness | Passed metadata, JSON persistence, lifecycle and parity checks | Unity batch log; new metadata assertion checks `UniformWindow` / `7` |

For the 20-event Financial Audit witness at seed 1701, the first event starts at 48.54 s and the twentieth at 1053.78 s; the manifest contains 10 inventory verifications, 9 revenue reconciliations and 1 once-only sales export. Initialization froze the manifest and pending instructions without generating any company requests in **29 ms**. Diagnostic recorder export completed in **26 ms** and wrote **265,797 bytes** in this isolated run. These measurements establish no obvious initialization/export regression for this fixture; they do not measure Play Mode rendering or a long human session.

The opening seed sample shows first ideal demand at 4.71 s for `961175309`, 9.69 s for `1215891385`, and 9.39 s for `190528411` in both scenes; observed spawn is the next 0.02 s simulation boundary in the diagnostic. The 180-second sample still has later quiet intervals: the largest ideal demand gap is 59.87 s in Advanced seed `1215891385`, and 61.13 s in Small seed `961175309`. The new bound only applies to the initial ideal due time; subsequent waits remain exponential. Reset replay, cap rescaling, explicit disable/re-enable, legacy `Exponential` opening fixtures, hostile independence, outages and admission accounting are covered by the witnesses.

## Generated-scene fixed-step diagnostics

The [summary](simulation-summary.csv) and [timeline](simulation-timeline.csv) come from `ContinuousCompanyOperationsSimulationWitness.Run`: canonical scenes, generated traffic and host `StepSimulation(.02f)`, Procedural Shift selected, seed fixed, API/CACHE policy set at 6 s and CACHE refreshed at 95 s where reached. The host simulated ordinary threat selection and company dispatch, but it did not run Unity Play Mode `FixedUpdate`, accept player commands, render UI, or model a skilled human. The runs ended through their normal objective/Integrity/failure rules.

| Scene / seed | First connection / ambient | Company announcements after briefing | Company requests generated / admitted / completed / unresolved at end | Company CREDIT | Ending |
| --- | ---: | --- | --- | ---: | --- |
| Small / `961175309` | 4.72 / 4.72 s | 53.06 promotion; 123.41 conversion | 6 / 6 / 3 / 3 | 152.79 | CORE breach at 155.78 s; 385.67 total CREDIT, 0 failures |
| Advanced / `961175309` | 4.72 / 4.72 s | 53.06 advertising; 104.73 promotion; 159.26, 209.77, 266.49 conversion | 27 / 27 / 11 / 11 | 639.38 | Fired at 305.63 s; 960.33 total CREDIT, 6 failed jobs / 10 units |
| Advanced / `1215891385` | 9.70 / 9.70 s | 47.68 inventory; 112.91 export; 182.62 reconciliation; 245.60 inventory; 302.89 reconciliation | 15 / 15 / 10 / 5 | 987.31 | CORE breach at 350.79 s; 1171.69 total CREDIT, 0 failures |

The final company requests in those runs dispatched at 145.17, 299.95 and 310.89 s respectively. The longest gap between any two spawned connections was 21.06, 18.12 and 29.20 s respectively. The Advanced `1215891385` diagnostic therefore shows company activity beyond the historical final dispatch at 156.98 s, though its different play and ending preclude direct duration or outcome comparison. Repeated conversion and audit notification lines should be reviewed for fatigue, and sustained caps should be reviewed for suppressed ambient variety in an interactive run. These diagnostics are not human gameplay acceptance.

## Play Mode attempt and manual review

An ordinary generated Play Mode capture was attempted for Small `961175309` and Advanced `961175309` / `1215891385` through `ContinuousCompanyOperationsPlayWitness.Run` in the isolated Unity project. Unity entered the Play transition but raised `ArgumentOutOfRangeException` in `UnityEditor.Search.SearchDatabase.GetDefaultSearchDatabase` before the runner started. The stalled Editor was stopped. No Play Mode metrics or visual/audio acceptance are claimed. The witness remains available in the branch for an Editor environment that can enter Play.

For manual review, open each canonical scene at 16:9, set **Company Operations Director → Mode = Procedural Shift**, leave Event Count 20 and the authored timing untouched, disable randomized seed and enter `961175309` or `1215891385`, then start Play. Verify first ordinary connection, announcement cadence, `inspect` output and command focus while traffic grows, company cap overlap and ambient variety, CREDIT/failure ledger, and the ending. Use the recorder's manifest to separate planned future events from generated, admitted, unresolved and completed requests. Test Disabled and Standalone Promotion separately for their existing behavior. Note whether repeated notifications become tiring or sustained company caps crowd out ordinary arrivals; these are playtest questions, not results established by the batch witnesses.
