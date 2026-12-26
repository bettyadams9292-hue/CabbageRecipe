# Stone parapets where a road runs out over open water (Brack Bypass, on to the river). Added after the plan's own walls, so nothing else is renumbered. Safe to run twice.
import struct
F='Assets/HardGraft/Resources/World/town.bytes'; b=open(F,'rb').read(); o=0
def R(f):
    global o; v=struct.unpack_from('<'+f,b,o); o+=struct.calcsize('<'+f); return v
def S():
    global o; n=R('H')[0]; s=b[o:o+n].decode(); o+=n; return s
def L(f): return [f() for _ in range(R('i')[0])]
P=lambda:R('ff')
R('ii'); cls,profs,models,bk,surf,kinds,names=[L(S) for _ in range(7)]
S(); L(lambda:(S(),R('Bff'),R('B'),S(),L(P))); L(lambda:(P(),R('B'))); L(lambda:(R('HHH'),L(P))); L(lambda:(R('HBBBBHB'),P(),R('ffii'),R('8f')))
L(lambda:R('BB8f')); at=o; bounds=L(lambda:R('BB4fi')); end=o
k=bk.index('parapet'); x=1288; e=3.65+2.6+0.16
new=[(k,115,x-e,-584.0,x-e,-640.0,-2),(k,115,x+e,-584.0,x+e,-640.0,-2),(k,115,x-e-.18,-640.0,x+e+.18,-640.0,-2)]
if any(q[0]==k and abs(q[2]-(x-e))<.01 and q[3]==-584 for q in bounds): print('already there')
else:
    b=b[:at]+struct.pack('<i',len(bounds)+len(new))+b[at+4:end]+b''.join(struct.pack('<BB4fi',*q) for q in new)+b[end:]; open(F,'wb').write(b); print('added',len(new),'after',len(bounds))
