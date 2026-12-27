# The windows that get a proper frame, sashes and full panes made for them (TownWindows.cs), in place of the smeared ones baked into the older house models.
# From windows-measured.txt (each pane as measured off the models) to Resources/World/windows.txt. A line with eleven fields is a whole opening:
# model, f or b, room, left, bottom, right, top, how far out its left and right edges are, panes across, panes up. The bays are written out below face by face,
# from the scan BayMeasure.cs makes: each is one window with one room behind it. Run from the project folder.
import math,struct,collections
R2=2**.5; src=[l.split() for l in open('Tools/Town/windows-measured.txt') if len(l.split())>=9]
def framed(m): return not m.startswith('ns') or 41<int(m[2:5])<57 or m in('ns030','ns031')
count=collections.Counter(l[0] for l in src)
b=open('Assets/HardGraft/Resources/World/town.bytes','rb').read(); o=0
def R(f):
    global o; v=struct.unpack_from('<'+f,b,o); o+=struct.calcsize('<'+f); return v
def S():
    global o; n=R('H')[0]; s=b[o:o+n].decode(); o+=n; return s
def L(f): return [f() for _ in range(R('i')[0])]
P=lambda:R('ff'); R('ii'); cls,profs,models,bk,surf,kinds,names=[L(S) for _ in range(7)]; S(); L(lambda:(S(),R('Bff'),R('B'),S(),L(P))); L(lambda:(P(),R('B'))); L(lambda:(R('HHH'),L(P)))
trade={models[p[0][3]] for p in L(lambda:(R('HBBBBHB'),P(),R('ffii'),R('8f'))) if profs[p[0][2]] in('shops','highstreet','offices')}
# Bays: (side the face looks to, how far out, its two ends along the face) for the two sides, u0 u1 z for the front, and bottom and top; then the same upstairs.
def left(w,c0,c1): return ((c0-w)/R2,(c1-w)/R2,(c0+w)/R2,(c1+w)/R2)
def right(w,c0,c1): return ((w-c1)/R2,(w-c0)/R2,(w+c1)/R2,(w+c0)/R2)
OUT=.035
A=[(1.34,2.80,left(2.34+OUT,-.06,.47),(-1.19,-.41,2.14+OUT,2.14+OUT),right(1.21+OUT,1.05,1.60)),(3.98,5.30,left(2.34+OUT,-.06,.44),(-1.13,-.45,2.10+OUT,2.10+OUT),right(1.21+OUT,1.05,1.56))]
B=[(1.10,2.70,left(3.07+OUT,-.62,-.20),(-2.07,-1.13,2.12+OUT,2.12+OUT),right(.83+OUT,1.65,2.06))]
C=[(1.04,2.80,(-.045,.275,2.379,2.638),(.57,1.47,2.68+OUT,2.68+OUT),(1.733,1.888,2.55,2.215))]
D=[(.98,2.57,left(1.67+OUT,1.14,1.68),(.15,1.09,2.47+OUT,2.47+OUT),right(2.62+OUT,.30,.82))]
E=[(1.04,2.37,left(4.63+OUT,1.10,1.62),(-1.86,-1.10,4.49+OUT,4.49+OUT),right(2.54+OUT,3.18,3.71))]
T=[(1.60,2.92,left(2.32,-.05,.46),(-1.13,-.19,2.14+OUT,2.14+OUT),right(1.39,.88,1.38))]
MORE={'T':[(50,-1.26,4.05,-.90,5.09,1.29,1.29,2,2),(51,.88,4.05,1.26,5.09,1.29,1.29,2,2)]}
BAYS={'1wziw98c':A,'dfcrutfw':A,'ns051':A,'ns052':A,'wp616slp':B,'qfn6cfjv':C,'ns042':C,'ns043':C,'ns044':C,'k6ilm3yo':D,'ns048':D,'ns049':D,'ns050':D,'103qu7uv':E,'tyeutkk8':T,'ns055':T,'ns056':T}
out=[]; by=collections.OrderedDict()
for l in src: by.setdefault((l[0],l[1]),[]).append([int(l[2])]+[float(x) for x in l[3:9]])
made=0
for (m,s),panes in by.items():
    if s=='f' and m in BAYS:
        room=40
        for v0,v1,*faces in BAYS[m]:
            lo,hi=min(f[0] for f in faces),max(f[1] for f in faces); panes=[p for p in panes if not (p[1]<hi+.08 and p[3]>lo-.08 and p[2]<v1-.1 and p[4]>v0+.1)]
            for i,(u0,u1,z0,z1) in enumerate(faces): out.append((m,s,room,u0,v0,u1,v1,z0,z1,2 if i==1 and u1-u0>.7 else 1,2)); made+=1
            room+=1
        if BAYS[m] is T: panes=[p for p in panes if p[2]<3.9]; out+=[(m,s,*q) for q in MORE['T']]
    if not framed(m) or count[m]>60:
        # A pane set at the very plane of a bay's angled glass sinks half behind it.
        for p in panes:
            k=(p[6]-p[5])/max(.01,p[3]-p[1])
            if abs(k)>.12: p[5]+=.03; p[6]+=.03
        out+=[(m,s,*p) for p in panes]
        continue
    zs=collections.defaultdict(list)
    for p in panes: zs[p[0]].append(max(p[5],p[6]))
    for p in panes:
        z=max(zs[p[0]]); 
        if z-min(p[5],p[6])>1.5: p[5]=p[6]=z
    n=len(panes); g=list(range(n))
    def f(i):
        while g[i]!=i: i=g[i]
        return i
    for i in range(n):
        for j in range(i):
            a,c=panes[i],panes[j]
            if a[0]!=c[0] or abs((a[5]+a[6])-(c[5]+c[6]))/2>.13 or abs((a[6]-a[5])/(a[3]-a[1])-(c[6]-c[5])/(c[3]-c[1]))>.35: continue
            du=max(a[1],c[1])-min(a[3],c[3]); dv=max(a[2],c[2])-min(a[4],c[4])
            if du<.13 and dv<.13 and (du<-.05 or dv<-.05): g[f(i)]=f(j)
    G=collections.defaultdict(list)
    for i in range(n): G[f(i)].append(panes[i])
    for q in G.values():
        u0,v0,u1,v1=min(p[1] for p in q),min(p[2] for p in q),max(p[3] for p in q),max(p[4] for p in q); w,h=u1-u0,v1-v0
        shop=(m in trade or m=='vfkgffjv') and v0<2.9; light=2.0<v0<2.9 and h<.75; full=sum((p[3]-p[1])*(p[4]-p[2]) for p in q)/(w*h)
        if shop or light or w<.3 or h<.55 or w>2.6 or full<.6: out+=[(m,s,*p) for p in q]; continue
        def bands(a,b):
            c=sorted((p[a],p[b]) for p in q); k=1; e=c[0][1]
            for x,y in c[1:]:
                if x>e-.03: k+=1
                e=max(e,y) if x<=e-.03 else y
            return k
        across,up=bands(1,3),bands(2,4); z=max(max(p[5],p[6]) for p in q); slope=sum((p[6]-p[5])/(p[3]-p[1]) for p in q)/len(q); slope=0 if abs(slope)<.12 else slope; e=.025
        out.append((m,s,q[0][0],u0-e,v0-e,u1+e,v1+e,z+OUT-.01-max(0,slope*w),z+OUT-.01+min(0,slope*w),min(4,across),min(3,max(up,2 if h>1 and across<3 else 1)))); made+=1
with open('Assets/HardGraft/Resources/World/windows.txt','w',newline='\n') as w:
    for l in out: w.write(' '.join(l[:2])+f' {l[2]} '+' '.join(f'{x:.3f}'.rstrip('0').rstrip('.') for x in l[3:9])+(f' {l[9]} {l[10]}' if len(l)>9 else '')+'\n')
print(made,'openings with frames;',len(out),'lines;',len({l[0] for l in out if len(l)>9}),'models')
