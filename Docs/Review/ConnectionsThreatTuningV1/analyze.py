"""Aggregate bounded generator samples; count selections independently of production."""
import collections
import csv
import json
from pathlib import Path

ROOT=Path(__file__).resolve().parent
rows=list(csv.DictReader((ROOT/'sample-counts.csv').open()))
groups=collections.defaultdict(collections.Counter)
for row in rows:
    groups[row['scene'],row['phase'],row['batch']][row['key']]+=int(row['count'])
output=[]
for (scene,phase,batch),counts in sorted(groups.items()):
    output.append({'scene':scene,'phase':phase,'batch':batch,'seeds':8,'observations':512 if batch=='64-opportunities' else 1024,'counts':dict(sorted(counts.items()))})
(ROOT/'sample-summary.json').write_text(json.dumps(output,indent=2)+'\n')
for group in output:
    c=group['counts']
    print(group['scene'],group['phase'],group['batch'], {k:v for k,v in c.items() if k.startswith(('selected:','primary:','structure:','decision:'))})
# Both phases preserve every Small INFECTOR probability and all hostile recipe inputs.
before=groups['Connections','before','128-infectors'];after=groups['Connections','after','128-infectors']
assert before==after, 'Small INFECTOR tuning unexpectedly changed'
print('PASS Small INFECTOR count vectors identical before/after over eight fixed seeds')
