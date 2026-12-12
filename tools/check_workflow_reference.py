#!/usr/bin/env python3
"""Independent specification check for the packaged Q5 workflow, not execution of C#."""
import itertools
import json
from pathlib import Path
p = json.loads((Path(__file__).resolve().parents[1] / 'examples/q5-cruise-workflow.json').read_text())
stages = p['stages']
ids = set()
for s in stages:
    assert s['id'] not in ids and set(s['requires']) <= ids
    ids.add(s['id'])

def evaluate(facts):
    out = {}
    for s in stages:
        known_mismatch = any(facts.get(c['evidenceId'], 'Missing') not in ('Missing', c['state']) for c in s['conditions'])
        unknown = any(facts.get(c['evidenceId'], 'Missing') == 'Missing' != c['state'] for c in s['conditions'])
        deps = [out[r] for r in s['requires']]
        if known_mismatch or 'not-matched' in deps: status = 'not-matched'
        elif any(x != 'applicable' for x in deps): status = 'blocked'
        elif unknown: status = 'waiting-evidence'
        else: status = 'applicable'
        out[s['id']] = status
    return out

states = ['Expected', 'Unchanged', 'Unexpected', 'Missing']
count = 0
for origin, engine, pedal in itertools.product(states, repeat=3):
    f = {'resume.16':origin, 'resume.01':engine, 'brake-pedal.01':pedal}
    r = evaluate(f)
    assert (r['transfer']=='applicable') == (origin=='Expected' and engine=='Unchanged')
    assert (r['inhibit']=='applicable') == (origin=='Expected' and engine=='Expected')
    assert (r['collect-origin']=='applicable') == (origin=='Missing')
    assert (r['collect-engine']=='applicable') == (engine=='Missing')
    assert (r['pedal']=='applicable') == (pedal=='Missing')
    count += 1
print(f'PASS: {count} independent Q5 workflow truth-table combinations; not a C# execution.')
