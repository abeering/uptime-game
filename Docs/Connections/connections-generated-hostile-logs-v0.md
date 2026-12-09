# Connections — Generated Hostile LOGS Evidence V0

**Status:** Focused implementation branch from `main` after merged PRs #149 and #150. Connections only. Runtime code and serialized scene settings are authoritative; these defaults are provisional playtest values.

## Concrete plan composition

`ConnectionTrafficDirector` first samples the ordinary PURPOSE operation arc and composes a hostile LOADER or DELIVERY recipe. It then visits every existing planned log entry on the concrete hostile arc. Each entry has an independent 10% chance to have only its activity/result replaced. The replacement receives the original normalized WORK fraction; operation count, entry count, WORK, LOAD, effects, deadline, and route stay fixed. Neither replacement nor the fictional text applies an infection or other consequence.

The two canonical scenes serialize the same Inspector defaults: 10% replacement chance, with difficulty weights 50 blatant / 30 recognizable / 15 subtle / 5 contextual. The difficulty draw occurs separately for each selected entry. Zero probability preserves the ordinary corpus; 100% replaces all eligible entries. Zero total difficulty weight also leaves the ordinary corpus. There is no minimum clue count, per-connection difficulty, hostile verdict, or player-facing difficulty label.

An authored vocabulary includes objective-specific LOADER and DELIVERY observations and, where possible, infection-specific preparation language for Phantom LOAD, Blackout, Spawner, Payload Spawner, and Backdoor. Contextual options use ordinary business activities from a different claimed PURPOSE, matched to the actual READ/WRITE/EXECUTE operation. Examples include `denial.of.service.execute START`, `malware.install START`, `security.policy.bypass OK`, `worker.pool.expand OK`, and an unrelated `receipt.fetch OK` during a READ. `START` and `prepare` describe observations, not successful delivery. The authored manual `logs-checkout-evidence` and other fixed profiles are untouched.

Evidence selection uses a per-plan random source derived from the run seed and concrete ID. It does not advance traffic scheduling, recipe, identity, or benign random streams. The Inspector controls are independently adjustable; future hacker/run sophistication may tune LOGS frequency and difficulty alongside claimed PURPOSE credibility, operation deviation, LOAD behavior, and other signatures. No combined subtlety score or progression system exists in this slice.

The current Payload Launcher, Port Scan, and Duel carrier generators have no existing planned log entries, so they receive no evidence from this pass. Non-PURPOSE fixed profiles also keep their authored schedules. The Spawner child path composes a hostile PURPOSE plan and uses the same substitution pass.

## Deterministic sample and timing

`GeneratedHostileLogsWitness` sampled ten seeds and 180 hostile plans per seed in each canonical scene at the serialized defaults. It compared each plan with a zero-probability replay of the same seed. Observed results:

| Scene | Plans | Eligible entries | Replaced | Difficulty counts: blatant / recognizable / subtle / contextual | Plans with no clue |
| --- | ---: | ---: | ---: | ---: | ---: |
| Small | 1,800 | 38,111 | 3,659 (9.6%) | 1,855 / 1,097 / 496 / 211 | 253 (14.1%) |
| Advanced | 1,800 | 42,117 | 4,050 (9.6%) | 2,053 / 1,196 / 590 / 211 | 271 (15.1%) |

Both samples included LOADER plans and DELIVERY plans carrying each of the five infection kinds. Multiple clues per plan and wholly ordinary hostile streams both occurred. These counts are deterministic for the sampled seeds and scene settings, not a guarantee about a short shift.

In the focused Small-scene WORK witness, the first entry from the same generated DELIVERY plan was earned at 1.09 simulation seconds under ordinary WORK and 0.55 seconds under the existing Backdoor 2× WORK condition. The planned entry was absent at arrival; the recorder captured its concrete planned content and later emitted content, including in the saved JSON export. Killing that plan froze its earned tail. The existing `OperationLogsWitness` also covers contention, completion boundaries, zero productive WORK, and interruption using exact fixtures.

Timing remains a playtest limit. Replacement does not move milestones toward the beginning, so a clue can arrive late, be displaced from the five-line default tail, remain unearned during poor allocation, or never arrive before a LOADER withdraws or a connection is killed. Accelerated WORK can expose a clue sooner in absolute time while also shortening the response window before a DELIVERY completion. No evidence is guaranteed before a harmful effect. This pass leaves threat duration and WORK unchanged.

## Validation and manual review

The focused witness checks zero/full replacement, all four single-category weight configurations, slot and WORK-fraction preservation, seeded replay, benign schedules, unchanged non-LOGS generation decisions, generated emission, kill cutoff, recorder plan/emission events, and the two no-log carrier families plus Port Scan. The existing PURPOSE, Operation Logs, Traffic, and Recorder witnesses provide regression coverage. See the PR handoff for which checks actually passed on this branch.

In Unity 6000.3.11f1, open **Small** `Assets/Scenes/Connections.unity` and **Advanced** `Assets/Scenes/ConnectionsAdvanced.unity` separately at 16:9. Leave each scene in its normal generated mode, watch several hostile arrivals, and use `logs <id>` / `logs -n 20 <id>` while WORK advances. Compare with benign PURPOSE connections, observe multi-connection label crowding and prompt focus, kill a connection before later milestones, and inspect retained emitted history. Check the saved run journal/export for `plan_queued` planned entries and `connection_log_emitted` records. Try `spawn logs-checkout-evidence` to confirm the authored fixture remains intact. Human attention cost and fairness under real traffic require Play Mode judgment.
