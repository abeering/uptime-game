# Connections — Procedural Shift Composition V0

**Current Advanced Conversion Push tuning:** The Product Launch repeatable recipe now uses two Checkouts and one Cart Price Calculation. Its initial three/two composition remains provenance in older review captures; see the [focused tuning note and paired observation](connections-conversion-push-tuning-v0.md).

**Current continuation, Continuous Company Operations & Opening Pacing V0:** In Procedural Shift mode, Small and Advanced now precompose 20 event instances at initialization. The setting remains positive and configurable; 20 is a finite experimental horizon, and an unusually long shift can outlast it. First-event placement and scene-specific gaps remain 45–60s then Small 65–85s or Advanced 45–70s. The circumstance's authored opening is scheduled in order; a shorter configured fixture takes its prefix. Later slots choose from repeatable types and eligible once-only types, with a 25% optional once-only chance when one remains, while avoiding consecutive repeats when an alternative exists. Composition uses the existing seeded selection RNG; placement and per-instance arrival streams remain separate. The full manifest adds `compositionPolicy = opening_sequence_recurrence_v0`, `openingEventTypeIds`, and per-instance `repeatable`, `openingSequenceIndex`, and `selectionSource`. These are planned events, not admitted requests or credit. Disabled and Standalone Promotion retain their behavior. The historical two-distinct-event evidence below remains a record of the earlier policy; its exact-manifest comparison is superseded by [new evidence](../Review/ConnectionsContinuousCompanyOperationsV0/README.md).

The authored catalogs retain nine Advanced and six Small event types. Product Launch opens with Advanced advertising then promotion or Small promotion, followed by repeatable conversion pushes; advertising and promotion are once-only. Financial Audit opens with inventory then sales export; inventory and Advanced reconciliation repeat, while export is once-only. Accidental Virality opens with Advanced storefront surge or Small product curiosity; all of its eligible types repeat. Existing request quantities, recipes, importance, caps, and standalone promotion wording are retained; repeatable notification lines were adjusted so later occurrences read naturally. This is provisional composition content, not a new narrative system.

**Current continuation:** [Small Parity & Readable Baseline](connections-small-readable-baseline-v0.md) adds an explicitly selected Small catalog and slower Small event spacing. This document retains the accepted Advanced catalog/fixture contract; Advanced remains variant0 with its existing settings. Small variant1 has two-event pools, modest traffic and separately recorded tuning.

Connections implementation, stacked on accepted-but-unmerged #141 at `8b6d2f1a95541f69c9ffd3ab04387eb4e789ba7c`. #139, #141, main and protected experimental refs are preserved. [Review evidence and Play Mode instructions](../Review/ConnectionsProceduralShiftV0/README.md).

## Three explicit modes

In **ConnectionsAdvanced → SimulationHost → Company Operations Director**, **Mode** replaces the old enable checkbox:

- **Disabled (0, committed default):** no automatically scheduled company plans; ordinary Advanced remains unchanged.
- **Standalone Promotion (1):** accepted #141 experiment, with the same opening at5s, event at60s, seven requests, probabilities and seeded timing. Existing **Promotional Email** tuning remains authorable.
- **Procedural Shift (2):** one circumstance and two distinct event types by default, frozen at reset. **Procedural Shift → Force Circumstance** chooses Random, Product Launch, Financial Audit or Accidental Virality. **Event Count** allows1–3 (the pool size), without replacement. Use Disabled rather than zero events. Invalid count/ranges fail explicitly.

Choose a mode before Play, or change it and type `restart`. Inspector changes do not rewrite a running plan. The accepted reactive CACHE and live API policy remain independent of composition. No UI, scene objects, company identities, defenses or scoring rules are added. Small's scene is untouched.

## Composition and placement

`CompanyShiftComposer` accepts authored settings, run seed and the standalone promotion's traffic settings; it never reads workload population, health, WORK objective progress, threat state or player configuration. It chooses one of three circumstances uniformly when Random is selected, selects types from that circumstance's three-entry pool, and constructs immutable plans with stable scheduling order. Default first start is uniform45–60s; later starts add a uniform45–70s gap. Event traffic spans an authored window, and unfinished processing can overlap the next event. There is no projected LOAD planner, adaptive response, completion gate or guarantee every event will start or resolve.

The composition uses separate seeded streams: selection `seed XOR 0x43E7041`, placement `seed XOR 0x43E7051`. Each event instance receives a stable FNV-derived arrival seed from `seed XOR 0x43E7031` and its instance ID, independent of other instances' arrival draws. The retained standalone fixture uses its original arrival seed directly, preserving the accepted schedule. Ordinary/hostile recipe and arrival streams remain separate; event recipes/importance retain their existing independent streams. Concrete logical IDs and finite admission resources remain shared, as documented in [Company Operations V0](connections-company-operations-v0.md).

`CompanyEventPlan.Id` is an instance ID; `EventTypeId` is a separate stable content ID. Procedural instances are `shift-event-01`, `shift-event-02`, etc. Identical type instances can be constructed/scheduled with different IDs without collisions in instruction provenance or owner-qualified caps. V0 selection remains without replacement. Each plan copies value instructions into a read-only collection; the composed list is read-only. Settings edits cannot mutate an existing plan. Reset discards old pending work/caps and reconstructs from the same seeded inputs.

## Authored event content

The existing canonical PURPOSE recipes and Advanced destination overrides supply all operations, WORK/LOAD, anomalies, scene-authored legitimate scaling, original business value and service budgets. The current Advanced scene uses 1.5× scaling; this contract's original 2.5× setting is historical. Events add no workload/duration multipliers and invent no PURPOSEs or destination overrides. Sales exports execute ordinarily at RPT; inventory reconciliation ordinarily targets JOBS. Reactive CACHE may redirect eligible current/future READs through its existing rules.

| Circumstance / type ID | Traffic and IMPORTANT probability | Rhythm / ambient cap |
| --- | --- | --- |
| Product launch / `promotional-email` |5 Product Lookups50%,2 Checkouts75% |Accepted2-lookup burst+irregular singles through60s; mean60 cap for60s |
| Product launch / `advertising-campaign` |4 Storefront25%,2 Product Lookups40% |2 storefront at+2; later singles through48s; mean60 cap for50s |
| Product launch / `conversion-push` |2 Checkouts75%,1 Cart Pricing50% |1 checkout at+2; irregular later requests through52s; mean60 cap for55s |
| Financial audit / `sales-history-export` |3 Sales Exports100% |1 at+2;2 irregular through55s; mean90 cap for60s |
| Financial audit / `inventory-verification` |4 Inventory Reconciliations85% |1 at+2;3 irregular through50s; mean90 cap for55s |
| Financial audit / `revenue-reconciliation` |2 Sales Exports100% |Closely spaced singles at+2/+8; mean90 cap for35s; processing may continue much longer |
| Accidental virality / `storefront-surge` |8 Storefront5% |3 at+1;5 irregular through50s; mean60 cap for55s |
| Accidental virality / `product-curiosity` |6 Product Lookups5% |2 at+2;4 irregular through48s; mean60 cap for50s |
| Accidental virality / `impulse-purchases` |3 Checkouts20%,2 Cart Pricing10% |1 checkout at+2; irregular remaining traffic through50s; mean60 cap for55s |

These exact initial counts are provisional playtest content, not difficulty calibration. `CompanyBusinessEvents` owns each type's quantities, PURPOSEs, probabilities, rhythm, cap and contextual message. The extracted `CompanyArrivalPlanBuilder` only materializes authored Burst/Irregular/Sustained groups into concrete relative-time instructions. The initial fixed-count catalog uses bursts and bounded irregular groups; existing exponential Sustained authoring is retained, including in the standalone promotion settings. There is no universal event scaling formula. The other eight constructors are narrow source-authored content rather than a new asset/content framework.

Ambient caps retain the existing most-restrictive-owner rule and proportional remaining exponential-wait rescaling, without RNG draws, occupancy feedback or catch-up. Ending one instance cannot release another's cap. Base Advanced mean20s, hostile cadence/composition, importance5% ambient, failure costs/allowance, node capacities and allocator remain unchanged.

## Briefing ownership

The shift composition layer schedules one `shift-briefing` IM at configurable5s, using the existing company Operations speaker. It explains product launch, financial audit or accidental virality. Each event activity emits one short contextual IM at its own start, without counts, mechanical instructions or CACHE advice. Event constructors contain no opening circumstance briefing. The old `PromotionalEmailEventConstructor.Build` API remains a compatibility entry point delegating standalone briefing+activity assembly to the composition layer, preserving its original instruction IDs/times. In procedural mode only promotion traffic/launch/cap settings are reused; its standalone opening and start-time fields are ignored.

## Raw recording and early endings

Additive schema4 data records:

- `run.companyOperations.mode` and copied procedural settings. The retained legacy `promotionalEmailEnabled` field describes Standalone Promotion only; use Mode for the three-way selection.
- `company_shift_planned` and `run.companyShift`: selected circumstance, composition/placement seeds, briefing time, selected instance/type IDs, planned event starts, per-instance arrival seed, exact planned request counts and first/last scheduled traffic bounds.
- Existing `company_event_planned` retains every frozen instruction, now with separate event type ID. A briefing plan is separately labeled and excluded from the selected-event manifest.
- Company instruction/generation/admission receipts and `plan_queued` carry instance and type provenance. Actual event `timeSeconds` remains distinct from planned instruction/start time. Request records retain importance roll/chance/assignment, and existing business receipts retain consequences.
- Existing connection resolution, business credit/failure, shift ending reason/time and final snapshots reveal completed, failed and unresolved generated requests. Queue/admission/generation errors remain truthful; undispatched future requests never become fake connections or failures.

Join manifests to planned instructions and actual dispatch, then request IDs to admission/resolution/final snapshots. This distinguishes never-started events, partial traffic dispatch, fully dispatched traffic with outstanding connections, and generated requests that all reached terminal outcomes. Cap release can remain pending even after all traffic has dispatched; instruction completion and request completion are separate facts. No runtime event score, lifecycle evaluator or effectiveness metric is introduced. Review classifications are derived offline from raw logs.

The ordinary WORK target1500, allowance10 and existing success/failure/CORE precedence and freezing remain. The engine does not extend a shift, postpone/reschedule an event or require all event requests to resolve. A successful shift may end with unfinished event work. This limitation is intentional for the next human playtest.

## Provenance and deferred scope

[Issue #140](https://github.com/abeering/uptime-game/issues/140) preserves umbrella direction. Its earlier anticipatory-CACHE and proposed WORK-budget guarantees are superseded/deferred by the accepted #141 mechanics and this implementation brief; the historical issue is not rewritten. Multiple circumstances, company identity catalogs, video briefing, progression/difficulty scaling, villain integration, projected demand optimization, investigative fairness/PROBE balance and new defenses/scoring remain outside this PR.
