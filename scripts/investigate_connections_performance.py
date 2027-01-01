"""Run rendered Connections comparisons in a disposable Unity project, or summarize evidence.

No third-party Python packages. Authored project scenes/settings are never modified.
"""
import argparse
import csv
import gzip
import json
import math
import plistlib
import re
import shutil
import subprocess
from pathlib import Path


def percentile(values, p):
    values = sorted(values)
    return values[max(0, math.ceil(p * len(values)) - 1)] if values else None


def read_csv(path):
    opener = gzip.open if path.suffix == ".gz" else open
    with opener(path, "rt", newline="") as stream:
        return list(csv.DictReader(stream))


def summarize(root, write=True):
    summaries, checks, stutters, workloads, event_windows = [], [], [], [], []
    for path in sorted(root.glob("n*-r*.csv*")):
        if not re.fullmatch(r"n\d+-.+-r\d+\.csv(?:\.gz)?", path.name):
            continue
        name = path.name.removesuffix(".gz").removesuffix(".csv")
        if not (root / (name + ".workload.json")).exists():
            continue  # A running capture may be exporting its CSV; only finalized cases count.
        rows = read_csv(path)
        environment_path = root / (name + ".csv.environment.json")
        scope_allocations = json.loads(environment_path.read_text()).get("allocationProbe", 0) > 0 if environment_path.exists() else None
        # Warmup is explicit; lifecycle spikes after 1s are retained in overall results.
        measured = [r for r in rows if float(r["simulation_s"]) >= 1]
        for stage in ["all"] + sorted({r["stage"] for r in measured}):
            selected = measured if stage == "all" else [r for r in measured if r["stage"] == stage]
            times = [float(r["frame_ms"]) for r in selected]
            result = dict(case=name, stage=stage, frames=len(times), median_ms=percentile(times, .5),
                          scope_allocations_available=scope_allocations,
                          p95_ms=percentile(times, .95), p99_ms=percentile(times, .99), max_ms=max(times),
                          over_33_ms=sum(t > 33.3333 for t in times), over_50_ms=sum(t > 50 for t in times),
                          gc0=sum(int(r["gc0"]) for r in selected if int(r["gc0"]) >= 0)
                          if any(int(r["gc0"]) >= 0 for r in selected) else None,
                          max_summaries=max(int(r.get("summaries", 0)) for r in selected),
                          max_active=max(int(r["active"]) for r in selected))
            for column in selected[0]:
                if column.endswith(("_ms", "_bytes", "_us")) and column != "frame_ms":
                    values = [float(r[column]) for r in selected if float(r[column]) >= 0]
                    if column.endswith("_bytes") and column not in ("managed_bytes", "native_bytes") and scope_allocations is not True:
                        values = []
                    result[column + "_mean"] = sum(values) / len(values) if values else None
                    result[column + "_p95"] = percentile(values, .95)
                    result[column + "_max"] = max(values) if values else None
            summaries.append(result)
        for row in sorted(measured, key=lambda r: float(r["frame_ms"]), reverse=True)[:15]:
            stutters.append(dict(case=name, **row))
        events_path = root / (name + ".events.csv")
        if not events_path.exists():
            events_path = root / (name + ".events.csv.gz")
        if events_path.exists():
            for event in read_csv(events_path):
                near = [r for r in rows if abs(int(r["frame"]) - int(event["frame"])) <= 2]
                values = dict(case=name, event=event["event"], simulation_s=float(event["simulation_s"]),
                              event_frame=int(event["frame"]), window="event frame +/- 2")
                for field in ("frame_ms", "Layout_ms", "LaneOrder_ms", "IdentityLayout_ms", "PayloadCreate_ms",
                              "PayloadRender_ms", "RailMesh_ms", "PillMesh_ms", "GC Allocated In Frame", "GC.Collect",
                              "Canvas.BuildBatch", "TMP.GenerateText", "Simulation_ms", "RecorderSubmit_ms"):
                    available = [float(r[field]) for r in near if field in r and float(r[field]) >= 0]
                    values[field + "_max"] = max(available) if available else None
                event_windows.append(values)
    for path in sorted(root.glob("n*-full-r*.outcomes.txt")):
        size, _, repeat = path.stem.removesuffix(".outcomes").split("-")
        expected = path.read_text()
        peers = list(root.glob(f"{size}-*-{repeat}.outcomes.txt"))
        for peer in peers:
            if peer == path:
                continue
            checks.append(dict(reference=path.name, comparison=peer.name,
                               identical=peer.read_text() == expected))
    for path in sorted(root.glob("n*.workload.json")):
        workload = json.loads(path.read_text())
        task_path = path.with_name(path.name.replace(".workload.json", ".task-workload.json"))
        task_workload = json.loads(task_path.read_text()) if task_path.exists() else None
        extras = {"jobs-static": 0, "jobs-churn": 0, "account-revocation": 3, "combined": 9}
        task_valid = task_workload is None or (task_workload["workload"] in extras
            and len(task_workload["tasks"]) == 6
            and all(t["outcome"] in ("Killed", "Canceled") for t in task_workload["tasks"]))
        expected_jobs = workload.get("longJobs", 24) + 3 + (extras.get(task_workload["workload"], 0) if task_workload else 0)
        workloads.append(dict(case=path.name, valid=task_valid and workload["jobs"] == expected_jobs and workload["completed"] == 3
                              and workload["payloads"] == workload["resolvedPayloads"] == 2
                              and not workload["recorderError"], task_workload=task_workload, **workload))
    output = dict(summary=summaries, outcome_comparisons=checks,
                  all_outcomes_identical=all(c["identical"] for c in checks) if checks else None,
                  workloads=workloads, all_workloads_valid=bool(workloads) and all(w["valid"] for w in workloads),
                  event_windows=event_windows)
    if write:
        (root / "summary.json").write_text(json.dumps(output, indent=2) + "\n")
    if write and stutters:
        with (root / "slowest-frames.csv").open("w", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=list(stutters[0]))
            writer.writeheader(); writer.writerows(stutters)
    print(json.dumps(dict(cases=sum(s["stage"] == "all" for s in summaries),
                          comparisons=len(checks), all_outcomes_identical=output["all_outcomes_identical"])))
    if not output["all_workloads_valid"] or output["all_outcomes_identical"] is False:
        raise SystemExit("Performance workload validation failed; see summary.json.")
    return output


def run(args):
    source = Path(__file__).resolve().parents[1]
    output = args.output.resolve()
    project = output / "project"
    output.mkdir(parents=True, exist_ok=True)
    if not project.exists():
        shutil.copytree(source, project, ignore=shutil.ignore_patterns(
            ".git", "Library", "Temp", "Logs", "obj", ".vs", ".idea", "mono_crash*"))
    elif not args.reuse_project:
        raise SystemExit("Disposable project already exists. Choose a new output or explicitly --reuse-project.")
    unity = [str(args.unity), "-projectPath", str(project)]
    label = args.label + "-" if args.label else ""
    common = ["-uptimePerformance", "-performanceVariants", args.variants,
              "-performanceSizes", args.sizes, "-performanceRepeats", str(args.repeats), "-performanceWorkload", args.workload,
              "-performanceTransition", "false" if args.no_transition else "true",
              "-performanceOccupancy", str(args.occupancy), "-performancePassive", "false" if args.no_passive else "true"]
    if args.mode in ("all", "build"):
        subprocess.run(unity + ["-batchmode", "-executeMethod", "Uptime.Connections.EditorTools.PerformanceInvestigation.Build",
                       "-performanceBuild", str(output / "Performance.app"), "-quit", "-logFile", str(output / "build.log")], check=True, timeout=1800)
    # Never run the two measured processes concurrently.
    if args.mode in ("all", "player"):
        bundle = output / "Performance.app"
        with (bundle / "Contents/Info.plist").open("rb") as stream:
            executable = plistlib.load(stream)["CFBundleExecutable"]
        evidence = output / (label + "player")
        subprocess.run([str(bundle / "Contents/MacOS" / executable)] + common +
                       ["-performanceOutput", str(evidence), "-logFile", str(output / (label + "player.log"))], check=True, timeout=2400)
        summarize(evidence)
    if args.mode in ("all", "editor"):
        evidence = output / (label + "editor")
        subprocess.run(unity + ["-executeMethod", "Uptime.Connections.EditorTools.PerformanceInvestigation.RunEditor"] +
                       common + ["-performanceOutput", str(evidence), "-logFile", str(output / (label + "editor.log"))], check=True, timeout=2400)
        summarize(evidence)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--summarize", type=Path)
    parser.add_argument("--unity", type=Path, default=Path("/Applications/Unity/Hub/Editor/6000.3.11f1/Unity.app/Contents/MacOS/Unity"))
    parser.add_argument("--output", type=Path, default=Path("/tmp/uptime-performance-v0"))
    parser.add_argument("--mode", choices=("all", "build", "player", "editor"), default="all")
    parser.add_argument("--reuse-project", action="store_true")
    parser.add_argument("--variants", default="full,no-layout,no-payload,no-identity,no-recording,no-scopes")
    parser.add_argument("--sizes", default="3,5,9")
    parser.add_argument("--repeats", type=int, default=1)
    parser.add_argument("--workload", choices=("ordinary", "jobs-static", "jobs-churn", "account-revocation", "combined"), default="ordinary")
    parser.add_argument("--occupancy", type=int, default=24)
    parser.add_argument("--label", default="")
    parser.add_argument("--no-transition", action="store_true")
    parser.add_argument("--no-passive", action="store_true")
    args = parser.parse_args()
    if args.summarize:
        summarize(args.summarize)
    else:
        run(args)


if __name__ == "__main__":
    main()
