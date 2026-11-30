# Connections — Company Operations V0

Implementation scope: Connections only. This is an opt-in first authored event, stacked on Business Importance #139 at `cc08fcdce2840dcd92d7f3a49931427aeb6aee5b`. #139 remains unmerged; this feature does not merge it or alter Packet. [Review evidence and Play Mode instructions](../Review/ConnectionsCompanyOperationsV0/README.md).

## Constructor and execution contract

`PromotionalEmailEventConstructor` turns Inspector `PromotionalEmailSettings` into an immutable `CompanyEventPlan` containing value instructions relative to a plan start. The constructor is static authored content, without run-context scaling or circumstance selection. Generic instructions support named legitimate PURPOSE quantities with explicit importance probability, an IM, and acquisition/release of an owner-qualified ambient rate cap.

`CompanyOperationsDirector` lives on Advanced's existing SimulationHost object. It has no Update or coroutine scheduler: SimulationHost invokes it before traffic dispatch on the authoritative simulation step. Due instructions sort by absolute due time, then insertion order. An instruction is removed before callbacks, dispatched once, and recorded with planned and observed time. Dispatch occurs at the first host tick at/after its due time (normally within 0.02s). Scheduled coarse witnesses subdivide while instructions/caps remain pending. Production FixedUpdate retains its existing Duel pause gate; the canonical Duel configuration currently continues simulation, while the supported pause option also pauses these events.

Host reset now explicitly calls `BeginRun` after runtime state, traffic reset, recorder BeginRun and view binding. Do not schedule through the earlier `SimulationReset` callback: that callback precedes traffic/recording initialization. Full reset discards plans, cap ownership, pending requests and event RNG state; the opt-in plan is regenerated. Existing shift endings stop further dispatch/queue admission and recording. Disabling the component cancels its pending instructions and releases its owned caps during a live run. It cannot release other owners' caps. No end-of-event gate, score, success evaluation or shift-duration limit is introduced.

## Authored Advanced event and tuning

Select **SimulationHost → Company Operations Director** in `Assets/Scenes/ConnectionsAdvanced.unity`. Enable **Promotional Email Enabled** before entering Play Mode, or enable it during Play and use the existing restart command. It is **off by default**. Edit **Promotional Email** settings and restart to create a new concrete plan; live Inspector edits do not rewrite a running plan.

| Host time | Instruction |
| --- | --- |
| 0 | Operations IM: “We've got a major promotion today. Keep the site running.” |
| 60 | “Email's out. Site better work.”, then acquire `promotional-email/ambient` cap with mean 60s |
| 62 | 3 `product-lookup` requests |
| 75 | 2 `product-lookup` requests |
| 90 | 2 `order-submit` requests |
| 120 | Release this event's ambient cap |

The 25% IMPORTANT chance is explicit per event request, using the existing assignment/failure rules. Ordinary ambient traffic retains 15%. These timings, quantities and 60s cap are the requested provisional starting schedule, unchanged after validation. Names displayed to players are Product Detail Lookups and Customer Checkouts. The opening uses the existing CompanyDefinition Operations speaker and TextCommunicationDirector; no company UI, prefab, decorative asset or full identity catalog is added.

Small is unchanged. Advanced base mean remains 20s, legitimate workload 2.5×, WORK objective 1,500 and failure limit ten units. All capacities, hostile weights/frequency, allocator, PURPOSE recipes/weights, anomalies, business value and original service budgets remain intact.

## Ambient rate caps

ConnectionTrafficDirector owns a map of cap owner → positive mean seconds. Effective mean is the maximum of the authored base mean and all active cap means: a larger interval is a more restrictive rate. Owner keys are qualified as event ID/cap ID. Duplicate acquisition and foreign release fail explicitly. Two events cannot erase one another's caps.

On a change of effective mean, preserve the sampled wait:

`newDue = now + max(0, oldDue - now) * newMean / oldMean`

An unchanged effective mean leaves the due time exactly untouched. No RNG draw is made by a cap change; subsequent exponential samples use the effective mean. A request already due stays due, without synthesizing missed requests. Explicit ambient disable retains the existing pause/resume policy. Rate controls do not read population, resource contention, failures or resolutions. Hostile scheduling is unchanged. Releasing a cap resumes the remaining wait proportionally, without a catch-up burst.

## Generation and accounting boundaries

Company requests invoke the existing benign named-PURPOSE builder with forced legitimacy, a separate recipe RNG (`seed XOR 0x43E7011`) and separate event-importance RNG (`seed XOR 0x43E7021`). They retain ordinary anomaly sampling, concrete operation requirements/routing, 2.5× processing WORK/LOAD, pre-scaling business value, behavior/noise and service budget. All generated plans enter the existing stable scheduled queue; registration, allocation, CACHE/API, resolution and exact-once business credit/failure remain host-owned.

The existing finite ID pool and request admission are shared deliberately. Adding event requests therefore changes later assigned IDs, ID-derived identity/noise seeds, workload competition and potentially termination boundaries. Independence means event generation does not consume ambient or hostile recipe/importance/arrival RNG streams; it does not promise identical complete outcomes after adding work. Hostile recipe/cadence comparison requires equivalent execution boundaries and available shared resources. Exhaustion, invalid PURPOSEs, queue errors and admission failures are observed, not silently replaced or retried.

## Recorder additions

Existing recorder schema 4 receives additive raw fields, without high-frequency sampling or evaluation:

- `run.companyOperations`: opt-in/component state, company ID, effective independent RNG seeds and copied authored settings.
- `company_event_planned`: event ID, absolute start and the frozen relative-time instruction array.
- `company_instruction_executed`: instruction/event IDs, planned time, actual event `timeSeconds`, kind, requested quantity, generated quantity, outcome/error and applicable PURPOSE/chance/cap/message/sender. IM `delivered` plus `deliveryOutcomeKnown` distinguish success, known rejection and a thrown/unknown delivery outcome.
- `company_request_generated`: one receipt per attempted request, provenance, planned/actual time, concrete ID, importance roll/chance/assignment or honest generation/queue failure.
- Existing `plan_queued` adds `companyEventId` / `companyInstructionId`; its definition/generation records retain full recipe, route, WORK/LOAD and importance evidence.
- `company_request_admitted` / `company_request_unadmitted` join request IDs to actual registration or failure, including observer errors after a successful registration.
- `ambient_rate_cap_acquired` / `ambient_rate_cap_released`: qualified owner, cap mean, previous/new effective mean, previous/new due time and active cap count. BusinessDemand snapshots add effective mean/count; ordinary demand receipts use the current effective mean.

Existing lifecycle/route/operation/allocation/business receipts supply downstream outcomes. No event score, aggregate effectiveness metric or runtime counterfactual allocation is added. Disabled opt-in emits no company actions or rate-cap events; the recorder may still describe the disabled component.

## Deferred direction and provenance

Future constructors may accept company/shift/network context, choose circumstances and scale quantities or intensity. Future events can vary demand, directed requests and per-request importance independently from operator API preference. Full narrative identity, video briefings, content selection/catalog, progression, villains, evaluation and reactive feedback remain deferred. #115 was inspected only as historical scheduling/communication reference; its scoring, fixed-duration shift, escalation and batch evaluation were not adopted or modified. #124/#125/#126 remain historical evidence and untouched.
