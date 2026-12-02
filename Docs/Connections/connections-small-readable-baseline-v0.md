# Connections — Small Parity & Readable Baseline V0

**Threat Tuning V1 follow-up:** [Current provisional tuning](connections-threat-tuning-v1.md) uses 1.5× legitimate workload, 45s/25s hostile means and the agreed activity/readability mix. The original phase values and evidence below remain provenance; unchanged mechanics still apply.

Connections implementation, stacked on unmerged #142 at `66a9cbcc4da17827f218a60e2cf35e543138c96a`. Small returns as the primary human-playtest environment; Advanced remains the accepted stress scenario. [Review evidence, limitations and Play Mode instructions](../Review/ConnectionsSmallReadableBaselineV0/README.md).

## Shared machinery, explicit content

Small's existing SimulationHost now has the same `CompanyOperationsDirector` as Advanced, referencing its existing traffic director, CompanyDefinition and TextCommunicationDirector. There is no Small-specific director, new GameObject, communication surface or visible asset. Shared composition/dispatch, immutable plans, independent seeds, type/instance IDs, caps, reset, admission/accounting and ordinary shift endings remain as in [Procedural Shift Composition V0](connections-procedural-shift-v0.md).

Select **Connections → SimulationHost → Company Operations Director**:

- **Mode:** Disabled (committed default), Standalone Promotion, or Procedural Shift. Choose before Play or `restart` after changes.
- **Content Variant:** **Small**, explicitly authored. Advanced defaults to Advanced (enum0), so its scene file/settings and accepted catalog remain unchanged. The variant is never inferred from performance or topology.
- **Procedural Shift → Force Circumstance:** Random, Product Launch, Financial Audit, Accidental Virality.
- **Event Count:** default2, valid1–2 for Small's two-type pools. The shared Inspector range also serves Advanced's three-type pools; Small rejects3 rather than silently changing counts.
- **First Event Min/Max Seconds:**45/60. **Event Gap Min/Max Seconds:**65/85. **Briefing Delay Seconds:**5.

Automatic plans are validated against actual legitimate PURPOSE profiles, destination rules and physical routes before scheduling. An unavailable Storefront request is an authoring error, not a silent Product Lookup substitution or fabricated valid plan. Validation consumes no traffic RNG or IDs and checks physical geometry, not current availability; outages still admit/interrupt demand through the existing lifecycle.

## Small catalog and pacing

`SmallCompanyBusinessEvents` owns a narrow authored variant. It uses existing canonical operations and Small destinations (Sales Export and Inventory both DB), with no per-event WORK/LOAD multipliers or difficulty-scaling framework.

| Circumstance / type | Traffic / IMPORTANT chance | Authored rhythm and cap |
| --- | --- | --- |
| Product Launch / Promotional Email |3 Product Lookups50%,1 Checkout75% |2 lookups at+2;1 irregular+18–38; checkout+32–50; mean45 cap55s |
| Product Launch / Conversion Push |1 Cart Pricing50%,1 Checkout75% |cart at+2; checkout irregular+18–40; mean45 cap50s |
| Financial Audit / Sales History Export |1 Sales Export100% |+2; mean60 cap55s |
| Financial Audit / Inventory Verification |1 Inventory85% |irregular+4–22; mean60 cap45s |
| Accidental Virality / Product Curiosity |4 Product Lookups5% |2 at+2;2 irregular+18–44; mean45 cap50s |
| Accidental Virality / Impulse Purchases |1 Cart Pricing10%,1 Checkout20% |cart at+2; checkout irregular+20–42; mean45 cap50s |

Importance remains a consequence designation, not an event-membership marker or automatic preference. Checkout WRITE operations are spread rather than dumped together; ordinary stochastic traffic can still contend with them. Even one unmodified Sales Export is substantial DB work. Caps retain independently owned most-restrictive composition and proportional remaining-wait preservation. They slow ambient business requests modestly while events run and release explicitly; they never read occupancy or reject seeds.

Small standalone promotion uses the same modest3-lookup/1-checkout authoring, opening5s and event start60s. Existing **Promotional Email** fields tune this fixture and procedural promotion traffic. Contextual procedural briefing remains shift-owned; each event announces its own activity. No exact counts or CACHE advice appear in those messages.

## Small-only generator tuning

Select **SimulationHost → Connection Traffic Director** for these effective authored values:

| Parameter | Value |
| --- | ---: |
| Legitimate Mean Arrival Seconds |23.225807 |
| Hostile Mean Interval Seconds |54 |
| Important Connection Chance |0.05 |
| Benign Outlier Chance |0 |
| Subtle Delivery Chance |0 |
| Infector Delayed Chance |0.10 |
| Loader Delayed Chance |0.15 |
| Infector High Load Weight / Waving Weight |60 /40 |
| Infector Low Load / Operation / Work Long weights |0 /0 /0 |

Normal WORK spread0.25, sampled canonical LOAD variation and natural LOAD noise remain. Legitimate processing WORK/LOAD still scale2.5×, with original business value and nominal service budget unchanged. Target1000 WORK, ten failure units, IMPORTANT cost3, capacities, allocator, CACHE/API, service tolerance and all threat timings beyond requested tuning remain.

**Necessary compatibility guard:** with only HIGH LOAD and WAVING weighted, a WAVING primary has no compatible positive-weight secondary. The optional secondary selection now returns None when its compatible total is zero; a primary with no positive weights still throws. Advanced's positive compatible choices are unchanged. This avoids artificial generation failures without adding signatures or increasing their effects. Existing secondary HIGH LOAD-on-HIGH LOAD behavior remains, including compounding on the same operation; it is measured separately, not newly amplified.

## Contrast limitation — retained for human review

The requested settings remove deliberate benign outliers and subtle ordinary infectors, but do **not** guarantee an unmistakably hostile rail. Single HIGH LOAD multiplies unscaled canonical LOAD2.5–4× while equivalent legitimate LOAD already scales2.5×: only1–1.6× matched contrast, with broadly overlapping PURPOSE ranges. In the bounded generated sample the ratio spans1.003–1.580. One example is2.390 hostile versus2.317 matched benign, shared blip spacing59.734 versus60.478 pixels. Short paths can have the same visible blip count. Existing repeated HIGH LOAD signatures can be much stronger and can compound.

WAVING remains temporal evidence with ordinary onset/periods. Its unscaled base can be quieter than legitimate2.5× traffic. The shared style's spacing floor below LOAD1 can flatten part of a low-load wave; the generated18-wave sample has varying endpoint spacing, but no naturally occurring WAVING infector was encountered in the three ordinary fixed-seed examples. Do not mistake those examples for exhaustive visual validation. No renderer change, hostile amplification, shortened delivery window, new keyword or investigative/PROBE redesign is made here.

## Recording and boundaries

`run.companyOperations.contentVariant` and the procedural `companyShift.contentVariant` record Advanced0 / Small1, alongside the actual frozen settings, planned instructions and instance manifests. Standalone uses its settings/instruction plan; procedural manifests retain selected types, starts, first/last traffic, seeds and counts. Existing receipts record real admission, importance, effects, credit/failure, pending/unresolved work and actual ending. No future request is counted as a failure, and there is no event-completion gate, forced duration, goal planning or runtime difficulty evaluation.

Ordinary all-circumstance seed1701 examples completed in183.8–212.0s with scripted configuration, shorter than the provisional roughly-five-minute aim. These are playtest starting values, not a successful calibration claim; objectives and seeds were not adjusted to manufacture completion. Random lulls, different threats and player attention can produce different outcomes. Existing overload Integrity, OVERCLOCK, API processing, PROBE, infrastructure, keywords, progression and scoring remain unchanged/deferred. Advanced's scene/catalog/settings and accepted deterministic manifests are preserved.
