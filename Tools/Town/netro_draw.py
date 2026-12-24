exec(open('Tools/Town/netro_map.py').read())
import cv2,numpy as np
def draw(x0,x1,z0,z1,k,out):
    im=np.full((int((z1-z0)*k),int((x1-x0)*k),3),235,np.uint8); Q=lambda p:(int((p[0]-x0)*k),int((z1-p[1])*k)); A=lambda l:np.array([Q(p) for p in l],np.int32)
    for n,kd,p in opn: cv2.fillPoly(im,[A(p)],(170,215,170))
    cv2.fillPoly(im,[A(river)],(215,190,150)); cv2.polylines(im,[A(canal)],False,(215,190,150),max(1,int(10*k))); cv2.polylines(im,[A(burn)],False,(215,190,150),max(1,int(5*k)))
    cv2.polylines(im,[A(rail)],False,(120,120,200),max(1,int(16*k)))
    for a,h,y,f in pl:
        q=f; cv2.polylines(im,[A([(q[0],q[1]),(q[2],q[3]),(q[4],q[5]),(q[6],q[7])])],True,(190,190,190),1); cv2.circle(im,Q(h),max(1,int(3*k)),(120,120,120),-1)
    for s in st:
        cv2.polylines(im,[A(s[4])],False,(60,60,60) if not s[3] else (30,30,200),max(1,int(s[1][1]*k)),cv2.LINE_AA)
    for s in st:
        if s[3] or len(s[4])>5 or k>1: m=s[4][len(s[4])//2]; cv2.putText(im,s[0],Q(m),0,.36,(150,0,0),1,cv2.LINE_AA)
    cv2.imwrite(out,im)
