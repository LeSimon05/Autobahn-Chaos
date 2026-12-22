"""Draws "Main Car" (64 x 128 cells) and "fuel can" (64 x 64 cells), 4 pixels per cell.

The old drawing gives the outline and says what each cell is (paint, glass, stripe, lettering).
"""
from PIL import Image

from common import original, save

BASE='e161110^'
# colors of the old car, one letter for each kind of surface
CLS={(0,0,0,0):'.',(255,255,255,255):'#',(0,0,0,255):'a',(245,245,245,255):'b',(129,196,255,255):'c',(231,34,46,255):'d',(22,88,142,255):'e',(230,230,230,255):'f',(183,175,175,255):'g',(255,0,0,255):'h',(1,102,177,255):'i'}


def can():
    o=original('fuel can',BASE).resize((64,64),Image.NEAREST)
    a=o.load()
    im=Image.new('RGBA',(64,64))
    px=im.load()
    HI,LT,BA,SH,DK=(255,128,104),(250,58,46),(226,22,24),(178,10,18),(120,4,14)
    red={(x,y) for x in range(64) for y in range(64) if a[x,y][3] and a[x,y][0]>100}
    hose={(x,y) for x in range(64) for y in range(64) if a[x,y][3]}-red
    groove={p for p in red if a[p][0]==204}
    body={p for p in red if p[1]>=20}
    handle=red-body
    def dist(p,dx,dy,s,m=9):
        k=0
        while k<m and (p[0]+dx*(k+1),p[1]+dy*(k+1)) in s:
            k+=1
        return k
    for p in body:
        x,y=p
        t,l,b,r=dist(p,0,-1,body),dist(p,-1,0,body),dist(p,0,1,body),dist(p,1,0,body)
        if 27<=x<=43 and y<24:
            t=max(t,2) if (x,y-1) in red else t
        tl=dist(p,-1,-1,body)
        br=dist(p,1,1,body)
        c=BA
        if b<1 or r<1 or br<1:
            c=DK
        elif b<4 or r<3 or br<3:
            c=SH
        elif t<1 or l<1 or tl<1:
            c=LT
        elif t<3 or l<3 or tl<2:
            c=HI if (t==1 or l==1 or tl==1) and x+y<62 else LT
        px[p]=c+(255,)
    # stamped pattern: upper left wall in shadow, lower right edge catches light
    for x,y in groove:
        px[x,y]=(DK if (x-1,y) not in groove or (x,y-1) not in groove else SH)+(255,)
    for x,y in body-groove:
        if 18<x<53 and 25<y<54 and ((x-1,y) in groove or (x,y-1) in groove) :
            px[x,y]=LT+(255,)
    # tube handle
    for p in handle:
        x,y=p
        t,l=dist(p,0,-1,red),dist(p,-1,0,red)
        b,r=dist(p,0,1,red),dist(p,1,0,red)
        c=BA
        if y<=14:
            c=LT if t<1 else HI if t==1 else BA if t==2 else DK if b<1 else SH
        elif x<32:
            c=LT if l<1 else HI if l==1 else BA if r>0 else SH
        else:
            c=DK if r<1 else SH if r==1 else BA if l>0 else LT
        px[p]=c+(255,)
    # rubber hose with a metal tip and a yellow collar at the can
    for x,y in hose:
        up=(x,y-1) not in hose
        rt=(x+1,y) not in hose
        c=(98,100,108) if (up and y<9) or (rt and y>=5) else (52,53,58) if (x,y+1) in hose and (x-1,y) in hose else (18,18,20)
        if x<=6:
            c=(206,210,218) if y==3 else (150,154,164) if x<=5 or y==3 else (150,154,164)
        if y>=17:
            c=[(196,136,14),(246,190,36),(255,226,110)][min(2,x-17)]
        px[x,y]=c+(255,)
    return im


def car():
    o=original('Main Car',BASE).resize((64,128),Image.NEAREST)
    a=o.load()
    im=o.copy()
    px=im.load()
    W,H=64,128
    k=[[CLS[a[x,y]] for x in range(W)] for y in range(H)]
    at=lambda x,y: k[y][x] if 0<=x<W and 0<=y<H else '.'
    HI,BA,S1,S2,S3=(255,255,255),(243,244,247),(222,225,231),(193,197,207),(156,161,174)
    def put(x,y,c):
        px[x,y]=c+(255,)
    def run(x,y,dx,dy,cls,m=12):
        n=0
        while n<m and at(x+dx*(n+1),y+dy*(n+1)) in cls:
            n+=1
        return n
    # --- white paint
    for y in range(H):
        for x in range(W):
            # BMW logo stays as it is
            if k[y][x]!='#' or (30<=x<=33 and 3<=y<=6):
                continue
            # roof with the number: below
            if 50<=y<=81 and 18<=x<=45:
                continue
            l,r,t,b=(run(x,y,-1,0,'#'),run(x,y,1,0,'#'),run(x,y,0,-1,'#'),run(x,y,0,1,'#'))
            c=BA
            if y<36:  # bonnet and front wings
                if x<32:
                    # falls off towards the crease
                    if at(x+1,y)=='f' or at(x+2,y)=='f':
                        c=S1
                    elif l<1:
                        c=HI
                    if at(x-1,y)=='f':
                        c=HI
                else:
                    if at(x-1,y)=='f':
                        c=S2
                    elif at(x-2,y)=='f':
                        c=S1
                    elif at(x+1,y)=='f' or at(x+2,y)=='f':
                        c=S1
                    if r<1 and x>50:
                        c=S2
                    elif r<2 and x>50:
                        c=S1
                if y in (2,3) and 22<=x<=41:
                    c=HI if y==2 else BA
                if 12<=x<=51 and at(x,y+1) in 'a' and y>30:
                    c=S2
                elif 12<=x<=51 and at(x,y+2) in 'a' and y>30:
                    c=S1
            elif y<=83 or (y<=87 and (x<10 or x>53)):  # door pillars and sills
                if x<32:
                    c=HI if x<=6 else S1 if at(x+1,y)=='a' else BA
                else:
                    c=S2 if x>=57 else S1
                if at(x,y-1)=='a':
                    c=S1
            else:  # rear wings and boot
                if x<32:
                    c=HI if l<1 and x<8 else BA
                    if r<1:
                        c=S1
                else:
                    c=S2 if r<1 else S1 if r<2 or x>54 else BA
                    if l<1 and x>50:
                        c=HI
                if 12<=y<=114 and 14<x<49:
                    ls,rs=run(x,y,-1,0,'#',40),run(x,y,1,0,'#',40)
                    if y==106:
                        c=S2
                    elif y==107 or y==114:
                        c=S1
                    elif ls<1:
                        c=HI
                    elif rs<1:
                        c=S2
                    elif rs<3:
                        c=S1
                    else:
                        c=BA
            put(x,y,c)
    # --- creases stay visible, lit side lighter
    for y in range(33):
        for x in range(W):
            if k[y][x]=='f':
                put(x,y,(204,208,217) if x<32 else (168,173,186))
    # --- roof: bright behind the number, rounded at the edges
    for y in range(50,82):
        for x in range(W):
            if k[y][x]!='#' or not 17<=x<=46:
                continue
            l=x-20 if y<78 else x-19
            r=43-x if y<78 else 44-x
            c=BA
            if y<=50:
                c=HI
            elif l<=0:
                c=HI
            elif r<=0:
                c=S2
            elif r<=1:
                c=S1
            if y>=81:
                c=S2
            elif y>=79 and c==BA:
                c=S1
            if x in(17,46) :
                c=S1 if x==17 else S2
            put(x,y,c)
    # --- glass: dark blue tint with sky reflections
    G0,G1,G2,G3=(12,14,20),(24,29,40),(44,54,72),(86,102,128)
    def glass(y0,y1,fn):
        for y in range(y0,y1+1):
            for x in range(9,55):
                if k[y][x]=='a' and not (y<50 and (x<11 or x>52)):
                    put(x,y,fn(x,y))
    def wind(x,y):
        s=x+ (y-36)*1.0
        c=G0 if y>40 else G1
        if 24<=s<31:
            c=G2
        elif 33<=s<35:
            c=G2
        if y==36:
            c=G3 if x<36 else G2
        return c
    glass(36,49,lambda x,y: wind(x,y) if 11<=x<=52 and not(y>=44 and (x<=11 or x>=52)) else G0)
    def rear(x,y):
        s=x+(y-82)*1.0
        c=G0 if y<100 else G1
        if 46<=s<56:
            c=G2
        elif 59<=s<62:
            c=G2
        if y>=105:
            c=G2
        elif y==82:
            c=(4,5,8)
        return c
    glass(82,105,rear)
    for y in range(44,84):  # side windows
        for x in list(range(8,16))+list(range(48,56)):
            if k[y][x]!='a':
                continue
            s=(x if x<32 else x-40)+ (y-44)
            c=G0
            if x<32 and at(x-1,y)!='a':
                c=G2
            elif x>32 and at(x+1,y)!='a':
                c=G1
            if (16<=s<21 or 23<=s<25) :
                c=G2
            put(x,y,c)
    # --- headlights, mirrors, rear apron
    for y in range(8,12):
        for x in range(W):
            if k[y][x]!='g':
                continue
            top=at(x,y-1)!='g'
            bot=at(x,y+1)!='g'
            put(x,y,(112,122,142) if bot else (232,240,250) if (x in (9,10) or x in (52,53)) and y==9 else (164,176,196))
    for y in range(42,46):
        for x in range(W):
            if k[y][x]=='b':
                put(x,y,HI if y==42 and x<32 else BA if y==42 else S1 if x<32 else S2)
    for y in range(114,124):
        for x in range(W):
            if k[y][x]=='b':
                put(x,y,HI if y==115 else BA if y<121 else S1)
            elif k[y][x]=='f':
                put(x,y,(S1 if x<32 else S2) if y<119 else S2 if x<32 else S3)
    return im


if __name__=='__main__':
    save(car().resize((256,512),Image.NEAREST),'Main Car')
    save(can().resize((256,256),Image.NEAREST),'fuel can')
