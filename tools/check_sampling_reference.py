#!/usr/bin/env python3
"""Independent integer-slot reference; does not execute C# or the UI."""
import random
rng=random.Random(920)
checks=0
for interval in (250,500,1000,2000):
    for _ in range(250):
        now=0; due=interval; skipped=0; last_slot=0; expected_skipped=0
        for _ in range(100):
            now+=rng.randrange(0,interval*5+1)
            # Equivalent to the proposed scheduler, compared with discrete slot indices.
            sample=now>=due
            if sample:
                slots=(now-due)//interval+1
                skipped+=slots-1;due+=slots*interval
            slot=now//interval
            expected=slot>last_slot
            if expected:
                expected_skipped+=slot-last_slot-1;last_slot=slot
            assert sample==expected and skipped==expected_skipped and due==(last_slot+1)*interval
            checks+=1
print(f'PASS: {checks} independent slot calculations; no C# execution.')
