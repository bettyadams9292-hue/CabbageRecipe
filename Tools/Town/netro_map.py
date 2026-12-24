exec(open('Tools/Town/netro_town.py').read())
items=L(lambda:R('H4f')); cars=L(lambda:(R('3fHB'))); lamps=L(lambda:R('4fB')); signs=L(lambda:(S(),R('3f'))); flat=L(lambda:R('H3f')); stops=L(lambda:R('H3fB')); drops=L(lambda:R('3f')); zeb=L(lambda:R('H3f'))
river=L(P);canal=L(P);burn=L(P);rail=L(P); opn=L(lambda:(S(),R('B')[0],L(P))); gx,gz,gw,gh=R('ffii')
land=bytearray()
for _ in range(R('i')[0]):
    v,c=R('BH'); land+=bytes([v])*c
