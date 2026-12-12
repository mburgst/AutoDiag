#!/usr/bin/env python3
"""Independent Python reference for the sample selection and online moments; not C# execution."""
from random import Random
from statistics import correlation, StatisticsError
from math import sqrt, isclose

def moments(pairs):
    n=0; mx=my=xx=yy=xy=0.0
    for x,y in pairs:
        n+=1; dx=x-mx; dy=y-my
        mx+=dx/n; my+=dy/n
        xx+=dx*(x-mx); yy+=dy*(y-my); xy+=dx*(y-my)
    if n<3 or xx<=0 or yy<=0:return None
    return max(-1,min(1,(xy/sqrt(xx))/sqrt(yy)))

def selected(rows, gap):
    unique=[(i==0 or rows[i-1][0]!=row[0]) and (i==len(rows)-1 or rows[i+1][0]!=row[0]) for i,row in enumerate(rows)]
    levels=[]; rates=[]
    for i,(t,x,y) in enumerate(rows):
        if not unique[i] or x is None or y is None:continue
        levels.append((x,y))
        if i:
            pt,px,py=rows[i-1]; dt=t-pt
            if unique[i-1] and 0<dt<=gap and px is not None and py is not None:rates.append(((x-px)/dt,(y-py)/dt))
    return levels,rates

def ref(pairs):
    if len(pairs)<3:return None
    try:return correlation(*zip(*pairs))
    except StatisticsError:return None

rows=[(0,1,30),(1,2,30),(1,3,30),(2,4,30),(3,None,30),(10,5,30),(11,6,30)]
a,b=selected(rows,2)
assert len(a)==4 and len(b)==1 and moments(a) is None and moments(b) is None
rng=Random(17017)
for i in range(500):
    rows=[]; t=0
    for j in range(rng.randrange(1,150)):
        t+=rng.choice([0,1,1,2,7]); x=rng.choice([None,rng.uniform(-100,100)]); y=rng.choice([None,rng.uniform(-100,100)])
        rows.append((t,x,y))
    for pairs in selected(rows,3):
        a,b=moments(pairs),ref(pairs)
        assert (a is None and b is None) or (a is not None and b is not None and isclose(a,b,abs_tol=1e-10))
print('PASS: 1000 independent correlation comparisons and explicit duplicate/gap case; not a C# execution.')
