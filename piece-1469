import struct
b=open('Assets/HardGraft/Resources/World/town.bytes','rb').read(); o=0
def R(f):
    global o; v=struct.unpack_from('<'+f,b,o); o+=struct.calcsize('<'+f); return v
def S():
    global o; n=R('H')[0]; s=b[o:o+n].decode(); o+=n; return s
def L(f): return [f() for _ in range(R('i')[0])]
P=lambda:R('ff')
R('ii'); cls,profs,models,bk,surf,kinds,names=[L(S) for _ in range(7)]
S()
st=L(lambda:(S(),R('Bff'),R('B'),S(),L(P))); nd=L(lambda:(P(),R('B'))); ed=L(lambda:(R('HHH'),L(P))); pl=L(lambda:(R('HBBBBHB'),P(),R('ffii'),R('8f')))
L(lambda:R('BB8f')); L(lambda:R('BB4fi')); gates=L(lambda:R('H5f'))
