# One skip to a yard: two or three stood about together looks like the plan repeating itself. The others become something else a yard has. Safe to run again.
import struct,math,re
F='Assets/HardGraft/Resources/World/town.bytes'; b=bytearray(open(F,'rb').read()); o=0
def R(f):
    global o; v=struct.unpack_from('<'+f,b,o); o+=struct.calcsize('<'+f); return v
def S():
    global o; n=R('H')[0]; s=bytes(b[o:o+n]).decode(); o+=n; return s
def L(f): return [f() for _ in range(R('i')[0])]
P=lambda:R('ff'); R('ii'); cls,profs,models,bk,surf,kinds,names=[L(S) for _ in range(7)]; S(); L(lambda:(S(),R('Bff'),R('B'),S(),L(P))); L(lambda:(P(),R('B'))); L(lambda:(R('HHH'),L(P)))
L(lambda:(R('HBBBBHB'),P(),R('ffii'),R('8f'))); L(lambda:R('BB8f')); L(lambda:R('BB4fi')); L(lambda:R('H5f')); n=R('i')[0]; at=o; items=[R('H4f') for _ in range(n)]
s=open('Tools/Town/parks.mjs').read(); SK=[re.search(k+r": '(\w+)'",s)[1] for k in('skip','skip2','dumpster')]; one=[t for t in range(n) if names[items[t][0]] in SK]; to=[names.index(x) for x in('made.yard.drums','made.yard.tyres','made.yard.stillage','made.yard.boards') if x in names]
kept=[]; c=0
for t in one:
    q=items[t]
    if any(math.hypot(q[1]-k[1],q[2]-k[2])<34 for k in kept): struct.pack_into('<H',b,at+t*18,to[t%len(to)]); c+=1
    else: kept.append(q)
open(F,'wb').write(b); print(len(one),'skips and big bins,',c,'changed')
