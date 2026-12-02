"""Summarize recorded CSVs and compare actual legacy/incremental controlled stress exports.
Run: python3 analyze.py /tmp/uptime-recorder-evidence
"""
import argparse
import csv
import gzip
import hashlib
import json
from pathlib import Path
import statistics


def percentile(values, q):
    values = sorted(values)
    return values[min(len(values)-1, int(len(values)*q))]


def first_difference(a, b, path=''):
    if type(a) != type(b): return path, a, b
    if isinstance(a, dict):
        if a.keys() != b.keys(): return path+'.keys', list(a), list(b)
        for k in a:
            diff=first_difference(a[k],b[k],path+'.'+k)
            if diff:return diff
    elif isinstance(a, list):
        if len(a)!=len(b):return path+'.length',len(a),len(b)
        for i,(x,y) in enumerate(zip(a,b)):
            diff=first_difference(x,y,f'{path}[{i}]')
            if diff:return diff
    elif a!=b:return path,a,b


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('input',type=Path,nargs='?',default=Path(__file__).resolve().parent);args=parser.parse_args()
    root=Path(__file__).resolve().parent
    summary={'frame_capture_caveat':'Host stalls included, not removed; normal-speed frame-time acceptance is not established. GC.GetAllocatedBytesForCurrentThread reported zero and is unavailable, not zero allocation.', 'frames':{},'stress':{}}
    frame_paths=list(args.input.glob('*-frames.csv'))+list(args.input.glob('*-frames.csv.gz'))
    for path in sorted(frame_paths):
        frame_text=gzip.open(path,'rt').read() if path.suffix=='.gz' else path.read_text()
        stem=path.name.removesuffix('.gz').removesuffix('.csv')
        rows=list(csv.DictReader(frame_text.splitlines()));frame=[float(r['frame_ms']) for r in rows];recorder=[float(r['recorder_ms']) for r in rows]
        summary['frames'][stem.removesuffix('-frames')]={
            'frames':len(rows),'real_seconds':float(rows[-1]['real_seconds']),'simulation_seconds':float(rows[-1]['simulation_seconds']),
            'frame_p50_ms':percentile(frame,.5),'frame_p99_ms':percentile(frame,.99),'frame_max_ms':max(frame),'frames_over_1000_ms':sum(v>1000 for v in frame),
            'recorder_total_ms':sum(recorder),'recorder_max_ms':max(recorder),'pending_bytes_max':max(int(r['pending_bytes']) for r in rows),
            'pending_records_max':max(int(r['pending_records']) for r in rows),'event_count':int(rows[-1]['event_count']),'snapshot_count':int(rows[-1]['snapshot_count']),
            'process_mono_used_start':int(rows[0]['mono_used_bytes']),'process_mono_used_end':int(rows[-1]['mono_used_bytes'])}
        target=root/(stem+'.csv.gz')
        if path.resolve()!=target.resolve():
            with gzip.open(target,'wt') as output:output.write(frame_text)
    for variant in ['legacy','incremental']:
        path=args.input/(variant+'-stress.csv')
        if path.exists():
            rows=list(csv.DictReader(path.open()));summary['stress'][variant]=rows
            (root/path.name).write_text(path.read_text())
    final=args.input/'finalization.csv'
    if final.exists():(root/final.name).write_text(final.read_text())
    a,b=(next((p for p in [args.input/(variant+'-stress.json'),args.input/(variant+'-stress.json.gz')] if p.exists()),args.input/(variant+'-stress.json')) for variant in ['legacy','incremental'])
    if a.exists() and b.exists():
        def read_bytes(p):
            return gzip.open(p,'rb').read() if p.suffix=='.gz' else p.read_bytes()
        old,new=json.loads(read_bytes(a)),json.loads(read_bytes(b))
        excluded={'runId','startedUtc','endedUtc','lastSavedUtc'}
        for log in [old,new]:
            for k in excluded:log['run'].pop(k,None)
        # Additive metadata introduced for truthful recording enable/disable mid-simulation.
        if new['run'].get('recordingStartedAtSeconds',0)==0:new['run'].pop('recordingStartedAtSeconds',None)
        diff=first_difference(old,new)
        summary['stress_equivalence']={'equal':diff is None,'first_difference':diff,'events':len(old['events']),'snapshots':len(old['snapshots'])}
        (root/'recording-hashes.txt').write_text('\n'.join(hashlib.sha256(read_bytes(p)).hexdigest()+'  '+p.name.removesuffix('.gz') for p in [a,b])+'\n')
        if diff:raise AssertionError(diff)
    (root/'performance-summary.json').write_text(json.dumps(summary,indent=2)+'\n')
    print(json.dumps(summary,indent=2))


if __name__=='__main__':main()
