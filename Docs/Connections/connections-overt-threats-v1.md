# Connections — Overt Threats V1

Implementation based on Productive LOAD draft #146 at `1087d8f438f050cf756f2649c2311f20ef6470a9`. This provisional baseline favors recognizable resource behavior while retaining competing legitimate and hostile activity. It does not settle the eventual subtle-threat mix. See [validation and sample evidence](../Review/ConnectionsOvertThreatsV1/README.md).

## Generated INFECTOR selection

Advanced subtle delivery stays at 2%, Small at 0%; Small/Advanced DELAYED chances remain 10%/33%, the optional secondary chance remains 15%, and infection and identity choices are unchanged. STANDARD uses the existing sampled-operation selection. DELAYED keeps the complete sampled normal arc and appends one delivery operation. The sampled normal PURPOSE and final attack remain separate recorder evidence.

| Primary signature weight | Small | Advanced |
|---|---:|---:|
| HIGH LOAD | 35 | 35 |
| WAVING | 25 | 20 |
| SPIKING | 25 | 20 |
| OVERLOAD | 15 | 15 |
| Operation deviation | 0 | 5 |
| LOW LOAD | 0 | 3 |
| LONG WORK | 0 | 2 |

Only one of HIGH LOAD, LOW LOAD, WAVING, SPIKING or OVERLOAD may occur in a plan, including secondary selection. Repeated HIGH LOAD is excluded. Operation deviation and LONG WORK remain eligible under their existing restrictions. This is a temporary generator constraint; authored keyword execution is unchanged. A selected temporal behavior is operation scoped and is not copied by a later operation-deviation append.

HIGH LOAD samples 4–5× normal LOAD and scales that operation's WORK by the same ratio, retaining its nominal processing duration. This multiplier applies only to generated INFECTORs; benign HIGH LOAD keeps its earlier recipe.

| INFECTOR temporal signature | Excess nonproductive LOAD | Onset | Rhythm |
|---|---:|---:|---|
| SPIKING | 4–6 | 2–5 s | quiet 4–6 s, elevated 2–3 s |
| OVERLOAD | 3–5 | 3–8 s | sustained until operation ends |
| WAVING | peak 3–5, zero trough | 2–5 s | smooth positive-only 12–20 s period |

Normal productive LOAD and WORK remain. These signatures use the existing timed behavior executor and nonproductive LOAD flag. Authored and benign WAVING remain signed productive behavior. No LOADER withdrawal or zero-rate pause is attached to an INFECTOR.

## Evidence windows and WORK

The 25-second total delivery and 18-second final-operation evidence goals remain. For temporal signatures, a conservative productive rate includes the positive bound of enabled natural variation and any other productive behavior. Excess nonproductive LOAD is excluded. The selected stage gains only enough WORK, when needed, to reach onset plus a visible excursion and two seconds of stage evidence. The final delivery stage gains only enough further WORK to reach the 25-second conservative total and, when first deviation occurs on that stage, 18 seconds after the visible excursion. Positive WAVING uses its half-period peak, SPIKING its first elevated interval midpoint, and OVERLOAD its onset. Contention can lengthen actual duration; CACHE and BACKDOOR retain their actual rate effects. These are generation bounds, not guarantees under intervention or later route changes.

## Ambient carriers

Ambient Payload Launcher, Reconnaissance and connection-delivered Duel intrusion carriers choose SPIKING, OVERLOAD or positive-only WAVING equally. Each uses excess nonproductive LOAD 3–5 and onset 0.5–1.5 seconds. SPIKING has two-second quiet/elevated intervals, WAVING a four-to-six-second period, and OVERLOAD sustains until operation end. Existing productive LOAD, WORK, completion effects, eligibility and nominal 20/7/10-second durations stay fixed. Explicit developer calls and authored profiles opt out by default. Reconnaissance follow-up INFECTORs and infection-spawned ordinary INFECTOR children use the updated INFECTOR generator.

Run metadata records new weights and range settings. Each queued generated plan records the selected signature, operation index, behavior definition and concrete parameters. INFECTOR evidence also maps each final operation back to its sampled normal source and records temporal visible-excursion time, conservative stage duration and post-excursion window. Existing snapshots distinguish productive request, nonproductive request, allocation and actual rate. No hostile presentation marker is introduced.

## Manual review

At 16:9, play both canonical scenes with generated traffic. Inspect active temporal INFECTORs and short carriers across quiet, elevated and completion boundaries. Compare `inspect -v <id>`, `load <node>`, and `work <node>` with path density and heartbeat; check terminal scrolling, command focus and overlapping labels. Review an ordinary Advanced run with fixed seed `1061150862`, recording actual outcome and legitimate losses without expecting its prior playtest result. Compare investigative interest with competing legitimate requests.
