"""Instrument an isolated Unity validation copy, never the working project.
Run before both versions of RecorderPerformanceWitness; scopes count only outermost calls.
"""
import argparse
from pathlib import Path
import re

p = argparse.ArgumentParser(description=__doc__)
p.add_argument('project', type=Path)
a = p.parse_args()
path = a.project / 'Assets/Scripts/Connections/ConnectionsRunRecorder.cs'
s = path.read_text()
# Intentionally limited to this one class's methods; balanced braces preserve nested blocks.
start = s.index('public sealed class ConnectionsRunRecorder')
pattern = re.compile(r'\b(?:public|private)\s+(?:static\s+)?(?:void|bool|int|RunEvent)\s+(\w+)\([^;{}]*?\)\s*\{', re.S)
edits = []
for m in pattern.finditer(s, start):
    if m.group(1) in ('RevealDirectory',):
        continue
    op = m.end()-1
    depth, end = 1, op+1
    while depth:
        if s[end] == '{': depth += 1
        if s[end] == '}': depth -= 1
        end += 1
    edits += [(op+1, '\nusing (RecorderProfileProbe.Measure("'+m.group(1)+'")) {\n'), (end-1, '\n}\n')]
for pos, value in sorted(edits, reverse=True): s = s[:pos]+value+s[pos:]
path.write_text(s)
(a.project / 'Assets/Scripts/Connections/RecorderProfileProbe.cs').write_text('''
#if UNITY_EDITOR
using System;
using System.Diagnostics;
namespace Uptime.Connections {
public static class RecorderProfileProbe {
 public static long Ticks, Bytes, SaveTicks, SnapshotTicks;
 private static int depth;
 public readonly struct Scope : IDisposable {
  readonly long start, bytes; readonly string name; readonly bool outer;
  public Scope(string n) { name=n; outer=depth++==0; start=Stopwatch.GetTimestamp(); bytes=GC.GetAllocatedBytesForCurrentThread(); }
  public void Dispose() { depth--; if(!outer)return; long t=Stopwatch.GetTimestamp()-start; Ticks+=t; Bytes+=GC.GetAllocatedBytesForCurrentThread()-bytes;
   if(name=="Save")SaveTicks+=t; if(name=="CaptureDueSnapshot"||name=="CaptureSnapshot")SnapshotTicks+=t; }
 }
 public static Scope Measure(string n)=>new Scope(n);
 public static void Clear(){Ticks=Bytes=SaveTicks=SnapshotTicks=0;}
}
}
#endif
''')
print(f'Instrumented {len(edits)//2} methods in {path}')
