"""Draws the main menu and small UI textures: Pedals, Logo Wheel, Logo Background, Logo (app icon),
Cluster Icons and UI Frame.

The old textures give the shapes, this script only shades them. Cell sizes like 5.4 pixels do not fit
into whole pixels, so the cells are measured with bounds() instead of resizing the image.
"""
import math
import random

from PIL import Image

from common import original, save

BASE='e161110'


def bounds(N,size,cell,off):
    return [min(size,max(0,math.floor(i*cell+off+.5))) if 0<i<N else (0 if i==0 else size) for i in range(N+1)]


# cells across, cells down, pixels per cell, offset of the grid
GR={'Pedals':(200,200,5.4,0,0),'Logo Background':(200,150,5.4,0,0),'Logo Wheel':(50,50,5.4,.4,.2),'Logo':(200,201,5,0,-3)}


def load(n):
    im=original(n,BASE)
    N,M,c,ox,oy=GR[n]
    bx,by=bounds(N,im.width,c,ox),bounds(M,im.height,c,oy)
    px=im.load()
    g=Image.new('RGBA',(N,M))
    q=g.load()
    bad=0
    for j in range(M):
        for i in range(N):
            if by[j+1]<=by[j]:
                continue
            q[i,j]=px[(bx[i]+bx[i+1])//2,(by[j]+by[j+1])//2]
            bad+=sum(px[x,y]!=q[i,j] for y in range(by[j],by[j+1]) for x in range(bx[i],bx[i+1]))
    if bad:
        print(n,'pixels off the grid:',bad)
    return g,bx,by,im.size


def store(g,bx,by,size,n):
    im=Image.new('RGBA',size)
    for j in range(g.height):
        for i in range(g.width):
            if by[j+1]>by[j]:
                im.paste(g.getpixel((i,j)),(bx[i],by[j],bx[i+1],by[j+1]))
    save(im,n)
    return im


def comps(g,test):
    W,H=g.size
    px=g.load()
    seen=set()
    out=[]
    for y in range(H):
        for x in range(W):
            if (x,y) in seen or not test(px[x,y]):
                continue
            st=[(x,y)]
            seen.add((x,y))
            c=set()
            while st:
                a,b=st.pop()
                c.add((a,b))
                for i,j in((1,0),(-1,0),(0,1),(0,-1)):
                    p=(a+i,b+j)
                    if 0<=p[0]<W and 0<=p[1]<H and p not in seen and test(px[p]):
                        seen.add(p)
                        st.append(p)
            out.append(c)
    return out


def edge(p,s):  # 1 lit edge, -1 shaded edge, 0 inside
    x,y=p
    br=(x+1,y) not in s or (x,y+1) not in s
    tl=(x-1,y) not in s or (x,y-1) not in s
    return 0 if br==tl==False else -1 if br and not tl else 1 if tl and not br else 0


A=lambda c:c+(255,)


def pedals():
    g,*b=load('Pedals')
    q=g.load()
    W,H=g.size
    rnd=random.Random(4)
    M=[(226,229,234),(200,203,209),(176,179,186),(152,155,163),(120,123,131)]
    col=lambda *cs:(lambda c:c[3] and c[:3] in cs)
    src=g.copy().load()
    solid={(x,y) for x in range(W) for y in range(H) if src[x,y][3]}
    screws=comps(g,col((205,201,201),(185,185,185)))
    metal=comps(g,col((166,166,166)))
    dark=comps(g,col((31,31,31)))
    scr=set().union(*screws)
    for c in metal:
        if len(c)>400:  # aluminium plate
            full=c|scr
            top=min(p[1] for p in c)
            h=max(p[1] for p in c)-top
            for x,y in c:
                s=(x*.8+(y-top)*.55)%64
                k=2
                if 6<s<20:
                    k=1
                elif 24<s<28:
                    k=1
                elif 44<s<58:
                    k=3 if (y-top)>h*.55 else 2
                if rnd.random()<.025:
                    k=min(3,k+1)
                e=edge((x,y),full)
                up=src[x,y-1][:3]==(31,31,31) if y else 0
                lf=src[x-1,y][:3]==(31,31,31) if x else 0
                if e==1:
                    k=0
                if e==-1:
                    k=4
                # shadow cast by the rubber strips
                if (up or lf) and (x-2,y-2) in full:
                    k=4
                q[x,y]=A(M[k])
        else:  # START and gear
            for p in c:
                q[p]=A((226,229,234) if edge(p,c)!=-1 else (188,191,198))
    for c in dark:
        back=any((x+i,y+j) not in solid for x,y in c for i,j in((1,0),(-1,0),(0,1),(0,-1)))
        for p in c:
            x,y=p
            e=edge(p,c)
            if back:
                oe=(x-1,y) not in solid or (x,y-1) not in solid
                ob=(x+1,y) not in solid or (x,y+1) not in solid
                q[p]=A((78,80,88) if oe and not ob else (14,14,16) if ob else (44,45,50) if (x+1,y+1) in solid and ((x-2,y) not in solid or (x,y-2) not in solid) else (32,33,37))
            else:
                q[p]=A((92,94,102) if e==1 else (14,14,16) if e==-1 else (40,41,46))
    # hex bolts
    for x0,x1,y0,y1 in [(min(p[0] for p in c),max(p[0] for p in c),min(p[1] for p in c),max(p[1] for p in c)) for c in screws if len(c)>12]:
        cx,cy=(x0+x1)/2,(y0+y1)/2
        r=max(x1-x0,y1-y0)/2+.5
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                d=math.hypot(x-cx,y-cy)
                l=(-(x-cx)*.7-(y-cy)*.7)/max(d,.1)
                if d>r:
                    continue
                if d>r-1.2:
                    k=(244,246,250) if l>.35 else (96,99,107) if l<-.35 else (176,179,186)
                elif d<1.7:
                    k=(38,39,44) if l>-.4 or d<1 else (86,88,96)
                else:
                    k=(212,215,221) if l>0 else (184,187,194)
                q[x,y]=A(k)
    return store(g,*b,'Pedals')


def wheel():
    g,*b=load('Logo Wheel')
    s=g.copy().load()
    q=g.load()
    W,H=g.size
    c=24.5
    for y in range(H):  # it spins, so shading only depends on the radius
        for x in range(W):
            if not s[x,y][3]:
                continue
            d=math.hypot(x-c,y-c)
            a=math.degrees(math.atan2(y-c,x-c))%18
            k=s[x,y][:3]
            if k==(239,191,4):
                v=(255,226,112) if d>18.6 else (206,146,14) if d<6 else (236,182,30) if d<12 else (250,206,58)
            elif d<6:
                v=(150,153,162) if d<1.2 else (92,95,103) if d<2.3 else (30,31,35)
            elif d>23:
                v=(16,16,18) if a<6 else (40,41,45)
            elif d>21.6:
                v=(28,29,32)
            elif k==(47,47,47):
                v=(74,76,83)
            else:
                v=(48,49,54) if d>20.4 else (36,37,41)
            q[x,y]=A(v)
    return g,store(g,*b,'Logo Wheel')


def logo():
    g,*b=load('Logo Background')
    s=g.copy().load()
    q=g.load()
    W,H=g.size
    WH=(255,255,255)
    K=(0,0,0)
    GY=((166,166,166),(158,155,155))
    C3={(129,196,255):((176,218,255),(96,162,222)),(22,88,142):((42,120,182),(14,64,106)),(231,34,46):((250,84,80),(180,18,32))}
    solid={(x,y) for x in range(W) for y in range(H) if s[x,y][3]}
    disc={(x,y) for x,y in solid if s[x,y][:3] in GY}
    cx=(min(p[0] for p in disc)+max(p[0] for p in disc))/2
    cy=(min(p[1] for p in disc)+max(p[1] for p in disc))/2
    cal={p for c in comps(g,lambda c:c[:3]==(231,34,46) and c[3]) for p in c if p[1]>50}
    cx0=min(p[0] for p in disc)
    r=cy-min(p[1] for p in disc)
    cx=cx0+r
    let=[c for c in comps(g,lambda c:c[:3]==WH and c[3])]
    rows=sorted({p[1] for c in let for p in c})
    split=next(y for y in range(50,110) if not any(s[x,y][:3]==WH and s[x,y][3] for x in range(W)))
    lines=((rows[0],split-1),(split+1,rows[-1]))
    for c in let:
        y0,y1=lines[0] if min(p[1] for p in c)<split else lines[1]
        for p in c:
            t=(p[1]-y0)/(y1-y0)
            v=(255,255,255) if t<.42 else (238,240,245) if t<.7 else (218,222,230)
            if (p[0],p[1]+1) in solid and s[p[0],p[1]+1][:3]==K or s[min(W-1,p[0]+1),p[1]][:3]==K:
                v=(172,178,192)
            q[p]=A(v)
    for x,y in solid:
        k=s[x,y][:3]
        if k==K:
            q[x,y]=A((74,76,84) if (x-1,y) not in solid or (x,y-1) not in solid else (10,10,12))
        elif (x,y) in disc:
            d=math.hypot(x-cx,y-cy)
            a=math.degrees(math.atan2(y-cy,x-cx))
            h=abs(math.cos(math.radians(a+135)))
            v=(222,225,231) if h>.93 else (194,197,204) if h>.7 else (164,167,175) if h>.4 else (138,141,150)
            if k==(158,155,155):
                v=(92,95,103)
            if d>r-.7:
                v=(116,119,127)
            if d<5:
                v=(116,119,127)
            q[x,y]=A(v)
        elif (x,y) in cal:
            q[x,y]=A((255,104,96) if edge((x,y),cal)==1 else (166,14,28) if edge((x,y),cal)==-1 else (226,34,46))
        elif k in C3:
            up=s[x,y-1][:3] not in C3
            dn=s[x,y+1][:3] not in C3
            q[x,y]=A(C3[k][0] if up else C3[k][1] if dn else k)
    return g,store(g,*b,'Logo Background')


def icon(bg,wh):  # app icon = logo + wheel on a dark plate
    g,bx,by,size=load('Logo')
    s=g.load()
    ob,*_=load('Logo Background')
    ow,*_=load('Logo Wheel')
    o=ob.load()
    w=ow.load()
    best=min((sum(s[x,y+dy]!=o[x,y] for y in range(0,150,3) for x in range(0,200,3) if o[x,y][3] and 0<=y+dy<201 and o[x,y][:3]==(255,255,255)),dy) for dy in range(-10,60))
    dy=best[1]
    bw=min((sum(s[x+i,y+j]!=w[x,y] for y in range(0,50) for x in range(0,50) if w[x,y][3]),i,j) for i in range(90,140) for j in range(80,140))
    miss=0
    for y in range(201):
        for x in range(200):
            i,j=x-bw[1],y-bw[2]
            c=s[x,y]
            if not c[3]:
                continue
            if 0<=i<50 and 0<=j<50 and w[i,j][3]:
                new,oldc=wh.getpixel((i,j)),w[i,j]
            elif 0<=y-dy<150 and o[x,y-dy][3]:
                new,oldc=bg.getpixel((x,y-dy)),o[x,y-dy]
            else:
                new,oldc=A((42,42,42)),A((42,42,42))
            miss+=oldc!=c
            g.putpixel((x,y),new)
    if miss:
        print('icon cells that did not match the old composition:',miss)
    return store(g,bx,by,size,'Logo')


def small():
    im=original('Cluster Icons',BASE)
    q=im.load()
    for y in range(48):
        ys=[j for j in range(24) if any(q[x,j+24*(y//24)][3] for x in range(24))]
        t=((y%24)-ys[0])/(ys[-1]-ys[0])
        for x in range(24):
            if q[x,y][3]:
                q[x,y]=A((255,236,110) if t<.3 else (255,212,24) if t<.68 else (240,168,8))
    save(im,'Cluster Icons')
    im=original('UI Frame',BASE)
    q=im.load()
    f=im.copy()
    p=f.load()
    for y in range(8):
        for x in range(8):
            c=q[x,y]
            if not c[3]:
                continue
            if c[:3]==(166,166,166):
                p[x,y]=A((206,209,216) if y==0 or (x==0 and y<7) else (118,121,130))
            elif y==1:
                p[x,y]=A((66,68,75))
            elif y==6:
                p[x,y]=A((16,16,19))
            else:
                p[x,y]=A((34,35,39))
    save(f,'UI Frame')


if __name__=='__main__':
    pedals()
    wg,_=wheel()
    bg,_=logo()
    icon(bg,wg)
    small()
