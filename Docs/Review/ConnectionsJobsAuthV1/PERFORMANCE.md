# Rendered JOBS/AUTH performance evidence

Runtime source `8f32cfc`; merged-main reference `b19cd55`. Both native macOS
**development players**, Unity 6000.3.11f1, rendered at 1920×1080 with Metal/URP,
Ultra, 4× MSAA, vSync off, target60, normal timeScale1/fixedDelta0.02. Hardware:
MacBookPro16,2, Intel i5-1038NG7, Iris Plus integrated graphics, 16GB memory.
Every case records a focused, non-batch player. Automated builds/Editor witnesses
and measured players ran sequentially; the user's original Editor remained open.
These are single-machine observations with sequential, unrandomized run order.

The existing V0/#183 harness and analyzer are extended with an optional
`--workload` switch. Ordinary default behavior is unchanged. Each case lasts30
simulation seconds; warmup below1s is excluded from distributions, but all later
lifecycle and GC spikes remain. Timed events and ±2-frame windows, raw buffered
frames, environment, fixed-step outcomes and workload receipts are retained.
No tree-load/transition or passive-recorder toggle timing is claimed in this pass;
real consecutive progression is covered separately in the review guide.

## Correctness and ordinary-traffic comparison

28 native cases: main/feature ordinary at3/5/9 nodes, two repeats each; four new
nine-node workloads, two repeats each in full and no-layout diagnostic variants.
All28 workload receipts pass (expected arrivals, three completed short ordinary
jobs, two resolved real Payloads, no recorder error or unintended run ending).
All14 exact transcript comparisons pass: six main/feature pairs and eight
full/no-layout pairs. [Manifest and checksums](Performance/manifest.json).

[Ordinary before/after comparison](Performance/ordinary-comparison.json) verifies
equivalent recorded settings and identical physical/simulation transcripts.
Numbers below are the range across the two repeats, in milliseconds.

| Ordinary board | Main median | Feature median | Main p95 | Feature p95 | Main p99 | Feature p99 |
| --- | --- | --- | --- | --- | --- | --- |
| 3 nodes | 17.15–17.31 | 17.22–17.29 | 33.25–34.20 | 33.79–34.52 | 36.81–37.86 | 37.91–39.15 |
| 5 nodes | 17.29 | 17.30–17.34 | 34.49 | 34.29–34.62 | 36.99–38.22 | 37.30–37.50 |
| 9 nodes | 17.40–17.42 | 17.37–17.39 | 34.98–35.44 | 35.21–35.63 | 37.73–39.25 | 38.72–38.91 |

The9-node maximum remains a dense-arrival spike: main274–307ms, feature259–276ms.
Unity's total measured GC Allocated In Frame counter is297–306MiB/main versus
302–309MiB/feature over those cases; this is not evidence of an allocation
improvement. Scoped allocation probes are unavailable (`allocationProbe=0`), so
zero per-scope byte columns must **not** be interpreted as zero allocation.
The observed ordinary workload shows no material distribution regression here;
it does not establish a universal budget or eliminate existing arrival stalls.

## New controlled workloads

All use the existing24 long +3 short ordinary-connection timeline and two real
Payloads at10s/18s. They add six concrete1000-WORK/2-LOAD DB tasks at3s, with two
slots; no local task resource model is substituted. Synthetic profile assignment
in these opt-in cases allows real account revocation, independently of production
PURPOSE generation. Their scheduling interventions are deterministic, not player
input. The separate native SSH witness covers keyboard operation.

- **jobs-static:** Six queued tasks, no scheduling edits, cancel at20s.
- **jobs-churn:**24 scheduled pause/reorder interventions from8s to19.5s,
  retaining execution identities across real suspension and establishment; cancel
  at20s. “24” counts controls, not24 distinct connections or successful resumes.
- **account-revocation:** Disable svc_inventory at12s, revoke matching ordinary
  and task work, re-enable17s and create three future ordinary attempts.
- **combined:** Churn plus account disable12s; DISRUPT every AUTH at13s for5s;
  six new ordinary attempts during fail-open14s; restore stored enforcement18s
  overlapping the second Payload; enable19s and create three future attempts.
  Tasks already killed by revocation are not resurrected. There are nine extra
  ordinary arrivals in this case and three in account-revocation, explicitly
  checked by the analyzer rather than concealed as identical workloads.

| Full rendering | Median | p95 | p99 | Maximum |
| --- | --- | --- | --- | --- |
| Static tasks | 17.36–17.45 | 35.83–35.89 | 39.00–40.55 | 299–313 |
| Task churn | 17.43–17.45 | 36.17–36.73 | 45.55–46.70 | 302–325 |
| Revocation | 17.30 | 34.25–35.13 | 39.49–40.31 | 319–341 |
| Combined | 17.36–17.38 | 35.58–36.01 | 47.82–53.45 | 291–293 |

Raw summaries: [static](Performance/jobs-static/summary.json),
[churn](Performance/jobs-churn/summary.json),
[revocation](Performance/account-revocation/summary.json),
[combined](Performance/combined/summary.json).

The largest whole-case spikes remain around the existing dense arrival burst.
In ±2-frame event windows, task membership changes reach67.6ms in churn; account
disable reaches79.3ms in revocation. Combined fail-open/future-arrival bursts reach
128.5/130.1ms. These are real short responsiveness costs, not discarded outliers
or a claim of uninterrupted60fps. All full stress captures have at most **one
Layout pass per measured frame**, including batch revocation; #183's callback
coalescing and lane/packing searches remain intact. [189 fidelity checks](layout-fidelity-checks.txt)
also match. Diagnostic no-layout cases retain exact task/account/WORK outcomes,
separating rendering cost from simulation behavior; they are not a player-facing
optimization or substitute presentation.

## Reproduction and artifacts

Use the existing `scripts/investigate_connections_performance.py` in a disposable
project. Build merged main and feature separately with `--mode build`; never build
or run another validation process concurrently with a measured player. The script
copies the project into a disposable location; reusing a
cached project requires deliberately synchronizing its source first.

Example feature stress invocation after building `/tmp/jobs-auth/Performance.app`:

```sh
python3 scripts/investigate_connections_performance.py \
  --output /tmp/jobs-auth --reuse-project --mode player \
  --sizes 9 --variants full,no-layout --repeats 2 \
  --workload jobs-churn --label jobs-churn --no-transition --no-passive
```

Repeat for `jobs-static`, `account-revocation`, `combined`. Ordinary reference and
feature use `--workload ordinary --sizes 3,5,9 --variants full --repeats 2`.
`compare_connections_performance.py <main-captures> <feature-captures> --output
<comparison.json>` checks settings/outcomes and computes before/after metrics.
The existing `--summarize <capture-dir>` accepts the committed gzip CSV files;
keep them alongside their environment, workload and outcome companions. Metadata
retains original temporary paths as provenance. `manifest.json` pins checksums
of the209 retained performance files and all14 comparisons. No binary player
bundle or generated performance scene is committed.
