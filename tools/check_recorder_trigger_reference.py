"""Independent reference checks; does not execute the C# implementation."""
import json
from pathlib import Path
from datetime import datetime
from bisect import bisect_left, bisect_right

root = Path(__file__).resolve().parents[1]
fixture = json.loads((root / 'examples/trigger-voltage-demo.json').read_text())
assert fixture['source'] == 'simulation'
frames = fixture['frames']
times = [(datetime.fromisoformat(f['capturedAt']) - datetime.fromisoformat(frames[0]['capturedAt'])).total_seconds() for f in frames]
values = [next(v['value'] for v in f['values'] if v['id'] == 'voltage') for f in frames]
# Independent reference: collect separated below-threshold groups, merging groups
# when no sample reaches the re-arm level between them.
threshold, hysteresis = 12.5, 0.2
low = [i for i, v in enumerate(values) if v < threshold]
triggers = []
for i in low:
    begin = triggers[-1]+1 if triggers else 0
    if any(v >= threshold+hysteresis for v in values[begin:i]):
        triggers.append(i)
assert triggers == [2, 7]
assert [(bisect_left(times, times[i]-2), bisect_right(times,times[i]+2)-1) for i in triggers] == [(0,4),(5,9)]
# Enumerate slot grids independently for delayed selections. On a given tick
# a metric is serviced once; older due times must be considered before priority.
intervals = {'rpm':250,'voltage':1000}
pending = {k:list(range(0,2001,v)) for k,v in intervals.items()}
selected = []
for t in [0,250,1250]:
    due = sorted((slots[0], k != 'rpm', k) for k,slots in pending.items() if slots and slots[0]<=t)
    if due:
        k=due[0][2]
        served=[x for x in pending[k] if x<=t]
        pending[k]=[x for x in pending[k] if x>t]
        selected.append((k,len(served)-1))
assert selected == [('rpm',0),('voltage',0),('rpm',4)]
print('PASS: independent synthetic fixture crossing/window and delayed dispatch reference; no C# execution.')
