"""Compare finalized V0 harness runs without changing or filtering their workloads."""
import argparse
import json
from pathlib import Path

from investigate_connections_performance import percentile, read_csv, summarize


SETTINGS = ("unity", "machine", "os", "cpu", "gpu", "api", "resolution", "quality", "vSync",
            "targetFps", "fixedDelta", "timeScale", "pipeline", "msaa", "editor", "development", "batch", "instrumentation")


def metrics(root, case):
    path = root / (case + ".csv")
    if not path.exists():
        path = root / (case + ".csv.gz")
    rows = [r for r in read_csv(path) if float(r["simulation_s"]) >= 1]
    times = [float(r["frame_ms"]) for r in rows]
    result = dict(median_ms=percentile(times, .5), p95_ms=percentile(times, .95),
                  p99_ms=percentile(times, .99), max_ms=max(times), frames=len(times),
                  lane_solves=max(int(r["lane_solves"]) for r in rows),
                  gc_collections=sum(int(r["gc0"]) for r in rows),
                  gc_allocated_bytes=sum(max(0, int(r.get("GC Allocated In Frame", -1))) for r in rows),
                  gc_ms=sum(max(0, int(r.get("GC.Collect", -1))) for r in rows) / 1e6)
    event_path = root / (case + ".events.csv")
    if not event_path.exists():
        event_path = root / (case + ".events.csv.gz")
    groups = {event["event"]: [r for r in rows if abs(int(r["frame"]) - int(event["frame"])) <= 2]
              for event in read_csv(event_path)}
    groups["departure-lifecycle"] = [r for r in rows if r["stage"] == "departures"]
    result["events"] = {}
    for name, near in groups.items():
        record = {}
        for column in ("frame_ms", "Layout_ms", "LaneOrder_ms", "IdentityLayout_ms", "Layout_calls", "GC Allocated In Frame"):
            values = [float(r[column]) for r in near if column in r and float(r[column]) >= 0]
            record[column + "_max"] = max(values) if values else None
        result["events"][name] = record
    # Membership counts are read after the burst settles, before the first Payload.
    entered = [r for r in rows if 7.5 <= float(r["simulation_s"]) <= 9.5]
    result["lane_solves_after_arrival"] = max(int(r["lane_solves"]) for r in entered)
    return result


def compare(before, after, output):
    summarize(before, write=False); summary = summarize(after, write=False)
    cases = sorted(w["case"].removesuffix(".workload.json") for w in summary["workloads"])
    comparisons = []
    for case in cases:
        prefix = case.split("-", 1)[0]
        repeat = case.rsplit("-r", 1)[1]
        reference = f"{prefix}-full-r{repeat}"
        if not (before / (reference + ".outcomes.txt")).exists():
            reference = f"{prefix}-full-r0"
        left = json.loads((before / (reference + ".csv.environment.json")).read_text())
        right = json.loads((after / (case + ".csv.environment.json")).read_text())
        changed = [key for key in SETTINGS if left.get(key) != right.get(key)]
        identical = (before / (reference + ".outcomes.txt")).read_text() == (after / (case + ".outcomes.txt")).read_text()
        comparisons.append(dict(case=case, reference=reference, settings_changes=changed,
                                outcomes_identical=identical, before=metrics(before, reference), after=metrics(after, case)))
    result = dict(before=str(before), after=str(after), comparisons=comparisons,
                  all_outcomes_identical=all(c["outcomes_identical"] for c in comparisons),
                  settings_equivalent=all(not c["settings_changes"] for c in comparisons))
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps(dict(cases=len(comparisons), all_outcomes_identical=result["all_outcomes_identical"],
                          settings_equivalent=result["settings_equivalent"])))
    if not result["all_outcomes_identical"] or not result["settings_equivalent"]:
        raise SystemExit("Before/after workload or environment mismatch; see comparison JSON.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    compare(args.before, args.after, args.output)


if __name__ == "__main__":
    main()
