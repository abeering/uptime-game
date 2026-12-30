# Connections — Topology Progression Foundation V1

This is the working Connections topology foundation for subsequent gameplay development. It extends the [V0 progression experiment](connections-topology-progression-v0.md), whose consecutive shifts and infrastructure decisions felt good in the human playtest. After seeing database pressure in shift one, the player chose DB2 over CACHE. That is early evidence that existing mechanics can support meaningful horizontal-scaling choices; acquisition timing, benefits and balance remain experimental. The authored Small → Advanced Employment Run, standalone snapshots and Packet remain separate.

## Pinned catalog and run selection

The committed [V1.1 offline lab](../research/topology-evolution-v1/README.md) generated complete trees with its default settings for seeds **1701, 42, 9001, 314159, 2026 and 77**. Unity loads one pinned export from `Assets/Resources/TopologyTrees/` per topology run. State IDs, node identities and slots, physical paths, parent-child relationships and offer order come from the lab; Unity neither generates topology nor redraws offers. Five trees contain 1,093 states and 729 nine-node paths. Seed 2026 contains 1,092 states and 728 nine-node paths: state `r.2.1.2.1.2` has only two valid children. Preparation shows only those two offers.

| Seed | JSON bytes | SHA-256 |
| --- | ---: | --- |
| 1701 | 13,839,654 | `06f88209344a559f47a716fbd4eded5a628f4f1b6ee278e3812da7d5bdd5ac94` |
| 42 | 13,319,108 | `9105887e8b49f17cc25098a4682171c144a414d353f440d0d9549b1bd432627a` |
| 9001 | 12,938,496 | `8826b2d8ee869ee3a198cc2722e3b309717cf4688a3ca39e0b34c55f1e4ce3d2` |
| 314159 | 12,997,241 | `5c6b798894789e3fd5d24a9bce699f14c05854de843a3360de5a7efa4746d309` |
| 2026 | 13,667,301 | `9c52c2482085cc3a6506cb716ba56832957bc9bec11509295dd176b4f2beace7` |
| 77 | 14,038,364 | `9743641d2f26beafe144023e549501e162f5afd524401da2546a1a5c7e0483e9` |

The six pinned JSON assets total **80,800,164 bytes** (about 77.1 MiB). Only one is parsed during a run, but build footprint and first-load cost are larger than V0. Interactive loading and memory behavior still need human review; this milestone does not include a profiling or optimization pass.

At the start of an employment run, `TopologyTreeCatalog.Select` chooses a tree from the employment run seed with a separate deterministic integer hash. A run seed equal to one of the six lab seeds selects that tree directly. The selection is stored in run state and does not consume traffic or company random streams. The chosen tree stays fixed through shift transitions. A fresh run makes a fresh selection; a fixed seed replays the same choice. The Inspector override can force any one of the six trees for testing. The loader reads and validates only the selected tree and caches it across scene reloads, unloading it if a later run selects another tree. Each reload rebinds a fresh board and simulation from the selected immutable state.

## Scene and Inspector

Open `Assets/Scenes/ConnectionsTopologySnapshot.unity` and select **SimulationHost**. In **Run Director**, enable **Run Enabled** and **Topology Progression Enabled**. Keep the scene's existing standalone **Path Export** and **State Id** fields; they apply when progression is off. This scene is included in Editor Build Settings.

| Goal | Run Director settings |
| --- | --- |
| Normal varied runs | **Randomize Run Seed** on; **Topology Tree Override** = **From Run Seed**. |
| Repeat a whole run | **Randomize Run Seed** off; set **Fixed Run Seed** to the desired integer; **Topology Tree Override** = **From Run Seed**. A fixed seed of `1701`, `42`, `9001`, `314159`, `2026` or `77` selects that same lab tree. |
| Exercise a specific tree with varied employment seeds | **Randomize Run Seed** on; select the desired **Seed 1701/42/9001/314159/2026/77** in **Topology Tree Override**. |

Enter Play Mode. Shift one starts at root `r` with API1, DB1, AUTH1 and EXT1. After each successful shift, Preparation lists the actual children of the current state. Enter `offer <number>` to preview one on the board; another offer replaces the preview. The terminal explains acquired infrastructure, extra ingress and significant relocation or reconnection. Enter `confirm` to commit that candidate and begin the next shift. Previewing does not create a shift recording. At nine internal nodes, `confirm` starts the next shift on the same network without an acquisition. Failure ends the run; the result panel's fresh-run action restarts at root. Turn both opt-in flags off for the original standalone path snapshot. The authored Employment Run remains on `Connections.unity`.

The shift-one baseline and `(1 + growth)^(N-1)` progression remain: legitimate **0.10**, hostile **0.25**, company event **0.00**, CREDIT **0.25**. Per-shift traffic seeds and results follow the established Run Director model. Compatible infrastructure determines legitimate PURPOSE and company-event eligibility; duplicate destinations distribute eligible total demand. CACHE has no native legitimate PURPOSE. Traffic generation does not compensate for current LOAD or player results. Existing API, CACHE, PROBE and other operational tools remain available after each binding.

## Recording, validation and review

Each active shift retains its schema-4 recording. `runSeed`, shift seed, resolved settings and results accompany `topologyTreeSeed`, `topologyStateId`, `topologyAvailableOffers` and `topologySelectedOfferId`. The root shift has no prior selection. Each subsequent shift records the prior state's offers and confirmed child. Preparation and unconfirmed previews create no recordings.

The automated catalog witness checks every state, geometry, offer and identity transition in all six exports, catalog selection and scene defaults. The Play Mode witness exercises representative full progression paths, actual offer commands and previews, fresh bindings, company plans, a coordinated hostile event after expansion, linked recordings, nine-node continuation, failure and restart. These checks are automated Editor/Play Mode evidence, distinct from the successful V0 human playtest. See the PR for exact run results and asset sizes.

For review, play approximately four consecutive shifts at 16:9, changing a preview before confirming one of three infrastructure decisions. Inspect terminal focus, `inspect`/`probe`, API/CACHE controls, node readability and the recording fields. Interactive performance felt acceptable in the earlier five-node snapshot playtest but has not been comprehensively profiled across these trees. Larger-network balance, acquisition timing and benefits, and existing presentation concerns remain open.
