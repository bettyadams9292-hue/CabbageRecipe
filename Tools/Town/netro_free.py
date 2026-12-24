exec(open('Tools/Town/netro_draw.py').read())
from scipy import ndimage as nd2
X0,X1,Z0,Z1,C=-2200,2200,-1100,1500,4
W,H=(X1-X0)//C,(Z1-Z0)//C
ob=np.zeros((H,W),np.uint8); rd=np.zeros((H,W),np.uint8)
g=lambda l:np.array([[(p[0]-X0)/C,(p[1]-Z0)/C] for p in l]).round().astype(np.int32)
for a,h,y,f in pl:
    q=f; cv2.fillPoly(ob,[g([(q[0],q[1]),(q[2],q[3]),(q[4],q[5]),(q[6],q[7])])],1)
for s in st: cv2.polylines(rd,[g(s[4])],False,2 if s[3] else 1,max(1,int(s[1][1]/C)+1))
dist=cv2.distanceTransform(1-ob,cv2.DIST_L2,5)*C
if __name__=='__main__':
    k=2; im=np.full((H,W,3),255,np.uint8); im[dist<5]=(200,200,200); im[(dist>=5)&(dist<9)]=(180,220,255); im[ob>0]=(120,120,120); im[rd==1]=(0,0,0); im[rd==2]=(0,0,220)
    cv2.polylines(im,[g(canal)],False,(220,120,0),2);cv2.polylines(im,[g(burn)],False,(220,120,0),1); cv2.polylines(im,[g(river)],True,(220,120,0),1)
    im=im[::-1]; im=im[(Z1-880)//C:(Z1+700)//C,(-1500-X0)//C:(1420-X0)//C]; im=cv2.resize(im,None,fx=2.4,fy=2.4,interpolation=0)
    for x in range(-1400,1401,200): cv2.putText(im,str(x),(int((x+1500)/C*2.4),12),0,.4,(200,0,200),1)
    for z in range(-600,801,200): cv2.putText(im,str(z),(0,int((880-z)/C*2.4)),0,.4,(200,0,200),1)
    cv2.imwrite('Docs/netro-free-land.png',im); print(im.shape)
