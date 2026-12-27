# Nothing left standing on its own: every garden gate, fence and wall in the plan is brought to meet the house, the next boundary or a post.
# The plan set them out by each house's size on paper; the houses themselves are narrower or stepped, so gates stopped short of the wall and fences short of the corner.
#  gates: slid along the passage to where there's house beside them, and the gap that's left closed with a panel; one that can't meet anything goes (its number stays, for old saves: width 0).
#  ends: run on to the house or fence just ahead of them, or cut back to the corner they overshoot, or closed to the one beside them.
#  scraps: a few feet of fence joined to nothing at all go.
# House outlines are measured off the models themselves (Hard Graft > Town > Measure building outlines, kept in outlines.txt). Run from the project folder; safe to run again.
import struct,math,collections,sys
import numpy as np
from scipy.spatial import cKDTree
F='Assets/HardGraft/Resources/World/town.bytes'; raw=open(F,'rb').read(); o=0
def R(f):
    global o; v=struct.unpack_from('<'+f,raw,o); o+=struct.calcsize('<'+f); return v
def S():
    global o; n=R('H')[0]; s=raw[o:o+n].decode(); o+=n; return s
def L(f): return [f() for _ in range(R('i')[0])]
P=lambda:R('ff')
R('ii'); cls,profs,models,bk,surfn,kinds,names=[L(S) for _ in range(7)]; S(); L(lambda:(S(),R('Bff'),R('B'),S(),L(P))); L(lambda:(P(),R('B'))); L(lambda:(R('HHH'),L(P)))
plots=L(lambda:(R('HBBBBHB'),P(),R('ffii'),R('8f'))); L(lambda:R('BB8f')); at=o; bounds=[list(q) for q in L(lambda:R('BB4fi'))]; gates=[list(q) for q in L(lambda:R('H5f'))]; end=o; items=L(lambda:R('H4f'))
OUT={}
for l in open('Tools/Town/outlines.txt'):
    f=l.split()
    if len(f)>1 and f[1]!='none': OUT[f[0]]=np.array([[int(v) for v in q.split(',')] for q in f[1:]],float)*.1+.05
def world(p,x,z,yaw): a=math.radians(yaw); return np.stack([x+p[:,0]*math.cos(a)+p[:,1]*math.sin(a),z-p[:,0]*math.sin(a)+p[:,1]*math.cos(a)],1)
B=np.concatenate([world(OUT[models[p[0][3]]],*p[1],p[2][0]) for p in plots if models[p[0][3]] in OUT]+[world(OUT[names[t[0]]],t[1],t[2],t[3]) for t in items if names[t[0]] in OUT]); bt=cKDTree(B)
K=lambda q:bk[q[0]]; LOOSE={'grave','goal','knee'}; V=lambda x,y:np.array([x,y],float); hy=lambda v:math.hypot(v[0],v[1]); CELL=4.0
grid=collections.defaultdict(set)
def cells(a,b): return {(x,y) for x in range(int(math.floor(min(a[0],b[0])/CELL)),int(math.floor(max(a[0],b[0])/CELL))+1) for y in range(int(math.floor(min(a[1],b[1])/CELL)),int(math.floor(max(a[1],b[1])/CELL))+1)}
def ends(k):
    t,i=k
    if t=='b': q=bounds[i]; return V(q[2],q[3]),V(q[4],q[5])
    g=gates[i]; a=math.radians(g[3]); d=V(math.cos(a),-math.sin(a))*g[4]/2; return V(g[1],g[2])-d,V(g[1],g[2])+d
def put(k):
    for c in cells(*ends(k)): grid[c].add(k)
def lift(k):
    for c in cells(*ends(k)): grid[c].discard(k)
for i,q in enumerate(bounds):
    if K(q) not in LOOSE and hy(V(q[4]-q[2],q[5]-q[3]))>.05: put(('b',i))
for i,g in enumerate(gates):
    if g[4]>.1: put(('g',i))
def near(p,r):
    s=set()
    for c in cells(p-r,p+r): s|=grid.get(c,set())
    return s
def seg(p,a,b): d=b-a; l=d@d; t=0 if l<1e-9 else min(1,max(0,(p-a)@d/l)); q=a+d*t; return hy(p-q),q
def nearest(p,skip=(),r=1.6):
    best=(r,None,None)
    for k in near(p,r):
        if k in skip: continue
        d,q=seg(p,*ends(k)); 
        if d<best[0]: best=(d,q,k)
    return best
def house(p): return bt.query(p)[0]
def loose(p,skip,r=.3): return house(p)>r and nearest(p,skip,r)[1] is None
def ahead(p,u,far,wide=.13):
    """How far straight on to a house wall."""
    v=V(-u[1],u[0]); best=None
    for i in bt.query_ball_point(p+u*far/2,far/2+.2):
        w=B[i]-p; t=w@u
        if -.1<=t<=far and abs(w@v)<=wide and (best is None or t<best): best=t
    return best
def cross(p,u,far,skip):
    best=None
    for k in near(p+u*far/2,far/2+.3):
        if k in skip: continue
        a,b=ends(k); d=b-a; den=u[0]*d[1]-u[1]*d[0]
        if abs(den)<1e-6: continue
        w=a-p; t=(w[0]*d[1]-w[1]*d[0])/den; s=(w[0]*u[1]-w[1]*u[0])/den; e=.12/max(.1,hy(d))
        if .02<t<=far and -e<=s<=1+e and (best is None or t<best): best=t
    return best
N=collections.Counter(); wood=bk.index('fence')
def add(kind,h,a,b,plot): bounds.append([kind,h,*map(float,a),*map(float,b),plot]); put(('b',len(bounds)-1))
def plotat(p): 
    best=(9e9,-1)
    for i in ct.query(p,8)[1]:
        q=np.array(plots[i][3]).reshape(4,2); s=[(q[(j+1)%4]-q[j])[0]*(p[1]-q[j][1])-(q[(j+1)%4]-q[j])[1]*(p[0]-q[j][0]) for j in range(4)]
        if all(v>=-.6 for v in s) or all(v<=.6 for v in s): return int(i)
    return -1
ct=cKDTree([np.array(p[3]).reshape(4,2).mean(0) for p in plots])
def owner(p,mates,skip):
    # The same make of fence as what it carries on from.
    for k in mates: return bounds[k[1]][6]
    best=(9,None)
    for k in near(p,3):
        if k[0]=='b' and k not in skip and K(bounds[k[1]])=='fence' and bounds[k[1]][6]>=0: best=min(best,(seg(p,*ends(k))[0],bounds[k[1]][6]))
    return best[1] if best[1] is not None else plotat(p)
# ---- gates
for i,g in enumerate(gates):
    if g[4]<=.1: continue
    me=('g',i); a,b=ends(me); mates=[k for k in near(V(g[1],g[2]),g[4]/2+.4) if k[0]=='b' and any(min(hy(x-y) for x in (a,b))<.16 for y in ends(k)) and hy(ends(k)[1]-ends(k)[0])<3.2 and abs((ends(k)[1]-ends(k)[0])@V(math.sin(math.radians(g[3])),math.cos(math.radians(g[3]))))<.15] if g[5]>0 else []
    free=[p for p in(a,b) if loose(p,(me,))]
    if not free: continue
    c=V(g[1],g[2]); y=math.radians(g[3]); n=V(math.sin(y),math.cos(y))
    if g[5]>0:
        best=None
        for p in free:
            u=(p-c)/hy(p-c); far=p; other=c-(p-c)
            # The whole line from the far post to the house: gate, and any bit of fence that goes with it.
            for m in mates:
                for e in ends(m):
                    if (e-c)@u<(other-c)@u-.1: other=e
            for s in [0]+[s*q*.1 for q in range(1,34) for s in(1,-1)]:
                t=ahead(p+n*s,u,1.7)
                if t is None or (abs(s)>.05 and loose(other+n*s,(me,*mates),.3)): continue
                # Not inside the house.
                if abs(s)>.05 and house(c+n*s)<.25: continue
                cost=abs(s)*.45+max(0,t)
                if best is None or cost<best[0]: best=(cost,s,t,u,p)
        if best and len(free)<2:
            _,s,t,u,p=best
            if abs(s)>.05:
                for k in (me,*mates): lift(k)
                g[1]+=n[0]*s; g[2]+=n[1]*s
                for _,m in mates:
                    for j in(2,4): bounds[m][j]+=n[0]*s; bounds[m][j+1]+=n[1]*s
                for k in (me,*mates): put(k)
                N['gate slid to the house']+=1
            if t>.2: add(wood,170,p+n*s,p+n*s+u*(t+.05),owner(c-(p-c)+n*s,mates,(me,))); N['gap by a gate closed']+=1
            continue
    ok=True
    for p in free:
        u=(p-c)/hy(p-c); d,q,k=nearest(p,(me,*mates),1.5)
        if q is not None and (q-p)@u>.6*d and k[0]=='b': b0=bounds[k[1]]; add(b0[0],b0[1],p,q,b0[6]); N['front gate joined up']+=1
        elif (t:=ahead(p,u,1.7)) is not None: add(wood,170 if g[5]>0 else 95,p,p+u*(t+.05),owner(c-(p-c),mates,(me,))); N['gap by a gate closed']+=1
        else: ok=False
    if not ok and (g[5]>0 or len(free)>1):
        lift(me); g[4]=0; N['gate to nowhere taken out']+=1
        for m in mates:
            if sum(loose(e,(m,)) for e in ends(m)): lift(m); bounds[m[1]][4:6]=bounds[m[1]][2:4]
# ---- ends
def behindwall(k): 
    a,b=ends(k); m=(a+b)/2; return K(bounds[k[1]])=='hedge' and any(x!=k and x[0]=='b' and K(bounds[x[1]])=='lowwall' and seg(m,*ends(x))[0]<.65 for x in near(m,1))
SOLID={'fence','wall','palisade','chain','rail','stone','picket','dwarf','lowwall','villa','hedge','parapet'}
for i in range(len(bounds)):
    k=('b',i); q=bounds[i]
    if K(q) not in SOLID or K(q)=='parapet': continue
    for e in(0,1):
        a,b=ends(k); l=hy(b-a)
        if l<.06 or behindwall(k): break
        p,far=(a,b) if e==0 else (b,a); u=(p-far)/l
        if not loose(p,(k,)): continue
        new=None; t=ahead(p,u,1.6 if K(q)!='hedge' else .9); x=cross(p,u,1.5,(k,))
        if t is not None and (x is None or t<x): new=p+u*(t+.03); why='run on to the house'
        elif x is not None: new=p+u*x; why='run on to the next'
        else:
            cut=None
            for m in near(p,1.6):
                if m==k: continue
                for y in ends(m):
                    d,z=seg(y,a,b); s=hy(z-p)
                    if d<.25 and .25<s<1.35 and s<l-.4 and (cut is None or s<cut): cut=s
            if cut: new=p-u*cut; why='cut back to its corner'
        if new is not None:
            lift(k); q[2+2*e],q[3+2*e]=float(new[0]),float(new[1]); put(k); N[why]+=1; continue
        if K(q) in('fence','wall','palisade','chain','rail'):
            d,z,m=nearest(p,(k,),1.35)
            if z is None: 
                h,j=bt.query(p)
                if h<1.3: z=B[j]
            if z is not None: add(q[0],q[1],p,z,q[6]); N['closed to the one beside it']+=1
# A stub that sticks out and stops.
for i,q in enumerate(bounds):
    if K(q) in('fence','wall') and .06<hy(V(q[4]-q[2],q[5]-q[3]))<2.3 and any(loose(e,(('b',i),)) for e in ends(('b',i))): lift(('b',i)); q[4:6]=q[2:4]; N['stub taken off']+=1
# ---- scraps
ids=sorted({k for s in grid.values() for k in s}); up={k:k for k in ids}
def root(k):
    while up[k]!=k: up[k]=up[up[k]]; k=up[k]
    return k
fast=set()
for k in ids:
    for p in ends(k):
        if house(p)<.4: fast.add(k)
        for m in near(p,.4):
            if m!=k and seg(p,*ends(m))[0]<.4: up[root(k)]=root(m)
G=collections.defaultdict(list)
for k in ids: G[root(k)].append(k)
left=collections.Counter()
for r,ks in G.items():
    if any(k in fast for k in ks): continue
    total=sum(hy(ends(k)[1]-ends(k)[0]) for k in ks); kind=tuple(sorted({K(bounds[k[1]]) if k[0]=='b' else 'gate' for k in ks})); own=any(k[0]=='b' and bounds[k[1]][6]>=0 for k in ks)
    # Bits of field and waterside fence left between two gaps, and single posts in the middle of one.
    least=4.5 if own else 16 if set(kind)<={'picket','chain','rail','palisade','stone','dwarf'} and 'gate' not in kind else 5 if kind==('hedge',) else 2.2
    if total<least:
        for k in ks:
            lift(k)
            if k[0]=='b': bounds[k[1]][4:6]=bounds[k[1]][2:4]
            else: gates[k[1]][4]=0
        N['scrap taken out']+=1
    else: left[(kind,'<5' if total<5 else '<20' if total<20 else 'long')]+=1
print(dict(N)); print('standing alone still:',dict(left))
if '--dry' not in sys.argv:
    body=struct.pack('<i',len(bounds))+b''.join(struct.pack('<BB4fi',*q) for q in bounds)+struct.pack('<i',len(gates))+b''.join(struct.pack('<H5f',*g) for g in gates); open(F,'wb').write(raw[:at]+body+raw[end:])
