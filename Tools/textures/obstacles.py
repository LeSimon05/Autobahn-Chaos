"""Draws the pothole, the cone and the branch (64 x 64 cells, 4 pixels per cell).

The pothole takes its outline from the old texture, the other two are drawn from scratch.
"""
import math
import random

from PIL import Image

from common import original, save

BASE='e161110^'


def new():
    return Image.new('RGBA',(64,64),(0,0,0,0))


N4=[(1,0),(-1,0),(0,1),(0,-1)]


def cone():
    im=new()
    px=im.load()
    cx=31.5
    OR=[(255,150,62),(255,106,20),(226,78,8),(178,54,6)]
    WH=[(255,255,255),(240,240,240),(206,208,214),(160,164,174)]
    # base slab: top face, then front edge
    for y in range(49,57):
        hw={49:15,50:16,51:17,52:18,53:19}.get(y,20)
        for x in range(64):
            d=abs(x-cx)
            if d<hw:
                if y<54:
                    c=OR[1] if d<hw-1 else OR[2]
                else:
                    c=OR[2] if y<56 else OR[3]
                if y==54 and d<hw-1:
                    c=OR[0]
                if d>hw-1 and y>=54:
                    c=OR[3]
                px[x,y]=c+(255,)
    # contact shadow of the body on the base
    for y in range(49,54):
        for x in range(64):
            if ((x-cx-1.5)/15.5)**2+((y-49.5)/3.9)**2<1 and abs(x-cx)<15.5+(y-49):
                px[x,y]=OR[3]+(255,)
    def hw(y):
        return 2.2+(y-9)*(13.4-2.2)/(49-9)
    for y in range(9,53):
        for x in range(64):
            yy=min(y,49)
            w=hw(yy)
            t=(x-cx)/w
            if abs(t)>1:
                continue
            bulge=math.sqrt(1-t*t)*w*.2
            if y>49+bulge-.4:
                continue
            v=y-bulge
            band=WH if (18.5<=v<26) or (33.5<=v<42) else OR
            s=0 if -.72<t<-.38 else 1 if t<.3 else 2 if t<.74 else 3
            if t<=-.72:
                s=1 if band is WH else 2
            px[x,y]=band[s]+(255,)
    # opening at the top
    for x in (30,31,32,33):
        px[x,9]=(120,36,4,255)
    for x in (31,32):
        px[x,10]=(120,36,4,255)
    return im


def branch():
    rnd=random.Random(5)
    im=new()
    px=im.load()
    BK=[(196,150,104),(152,106,68),(112,74,46),(70,45,30)]
    segs=[ # x0,y0,x1,y1,r0,r1
     (47.3,5,45,13,.5,.9),(23.8,41,42.4,36.7,1.7,1.1),(42.4,36.7,48.4,31.6,.9,.5),(42.4,36.7,51.8,41.2,.9,.5),(46,38,51.6,37.2,.5,.5),
     (17.3,48,12.4,36.7,1.6,1.1),(12.4,36.7,8,28.6,1.0,.6),(12.8,35.6,15.3,30,.7,.5),
     (32,25.7,29.5,20.6,1.4,1.2),(29.5,20.6,27,12.9,1.1,.9),(27,12.9,21.8,8.4,.8,.5),(27.4,12.6,29.2,9.6,.6,.5),(29.2,21.2,23.8,18.8,.8,.5),
     (11.9,62,17.3,48.9,2.3,2.2),(17.3,48.9,23.8,41.2,2.2,2.1),(23.8,41.2,32.1,25.7,2.1,1.7),(32.1,25.7,45.6,12.9,1.6,1.1),(45.6,12.9,57.8,4.6,1.0,.5)]
    for x0,y0,x1,y1,r0,r1 in segs:
        dx,dy=x1-x0,y1-y0
        L=dx*dx+dy*dy
        nx,ny=-dy/math.sqrt(L),dx/math.sqrt(L)
        # normal towards the light (top left)
        if nx*-.6+ny*-.8<0:
            nx,ny=-nx,-ny
        for y in range(4,63):
            for x in range(7,59):
                t=max(0,min(1,((x-x0)*dx+(y-y0)*dy)/L))
                px_,py_=x-(x0+t*dx),y-(y0+t*dy)
                r=r0+(r1-r0)*t
                if math.hypot(px_,py_)>r+.25:
                    continue
                s=(px_*nx+py_*ny)/max(r,.8)
                c=0 if s>.45 else 1 if s>-.25 else 2 if s>-.75 else 3
                if r>1.5 and c==1 and rnd.random()<.16:
                    c=2
                if r<.8:
                    c=1
                px[x,y]=BK[c]+(255,)
    # splintered end with fresh wood
    W1,W2=(240,208,154),(206,164,110)
    for y in (61,62):
        for x in range(7,18):
            px[x,y]=(0,0,0,0)
    for x,y,c in [(10,60,W1),(11,60,W1),(12,60,W2),(13,60,W2),(10,61,W1),(12,61,W1),(13,61,W2),(12,62,W2)]:
        px[x,y]=c+(255,)
    G=[(150,196,72),(98,152,48),(58,104,40)]
    A=["..00.",".0011","00112","0112.","122.."]  # leaf pointing to the upper right
    B=[".00..","1100.","21100",".2110","..221"]
    def leaf(x,y,m):
        for j,row in enumerate(m):
            for i,ch in enumerate(row):
                if ch!='.' and 7<=x+i<59 and 4<=y+j<63:
                    px[x+i,y+j]=G[int(ch)]+(255,)
    for x,y,m in [(7,25,B),(14,27,A),(20,6,B),(28,7,A),(21,17,B),(45,4,A),(53,5,B),(48,28,A),(49,40,B),(50,34,A),(36,13,B),(33,37,B)]:
        leaf(x,y,m)
    return im


def pothole():
    rnd=random.Random(11)
    o=original('obstacle 1',BASE).resize((64,64),Image.NEAREST)
    a=o.load()
    im=new()
    px=im.load()
    solid={(x,y) for x in range(64) for y in range(64) if a[x,y][3]}
    DISC=[(i,j) for i in range(-5,6) for j in range(-5,6) if i*i+j*j<=27]
    er={p for p in solid if all((p[0]+i,p[1]+j) in solid for i,j in DISC)}
    body={(x+i,y+j) for x,y in er for i,j in DISC}&solid
    # distance to the edge
    d={}
    front=[p for p in body if any((p[0]+i,p[1]+j) not in body for i,j in N4)]
    k=0
    while front:
        for p in front:
            d[p]=k
        front=list({(p[0]+i,p[1]+j) for p in front for i,j in N4 if (p[0]+i,p[1]+j) in body and (p[0]+i,p[1]+j) not in d})
        k+=1
    xs=[p[0] for p in body]
    ys=[p[1] for p in body]
    cx,cy=(min(xs)+max(xs))/2,(min(ys)+max(ys))/2
    blob=[[rnd.random() for _ in range(40)] for _ in range(40)]
    def n(x,y,s):
        x/=s
        y/=s
        i,j=int(x),int(y)
        u,v=x-i,y-j
        return (blob[j][i]*(1-u)+blob[j][i+1]*u)*(1-v)+(blob[j+1][i]*(1-u)+blob[j+1][i+1]*u)*v
    for (x,y) in body:
        w=n(x+3,y+1,3)
        g=n(x+11,y+5,6)
        e=d[x,y]+(n(x,y,4)-.5)*2.6
        r_=math.hypot(x-cx+.01,y-cy+.01)
        ang=((x-cx)*.4+(y-cy)*.92)/r_  # +1: lower wall, lit; -1: upper wall, in shadow
        rim=.4+2.6*w  # broken asphalt edge, uneven width
        if d[x,y]<rim-.9:
            c=(112,112,115) if w>.62 else (94,94,97) if g>.4 else (82,82,85)
        elif d[x,y]<rim:
            c=(52,51,53) if ang>-.1 else (30,29,31)
        # gravel layer catching light
        elif ang>0 and e<3.6+3.2*ang:
            c=(118,95,71) if n(x+7,y+3,2)>.6 else (95,75,56)
        elif ang>0 and e<6.2+4.2*ang:
            c=(66,52,41) if n(x+2,y+8,3)>.35 else (52,41,33)
        elif ang<=0 and e<4.5-3*ang:
            c=(11,10,11)
        else:
            c=(33,28,25) if n(x,y+9,5)>.55 else (22,19,18)
        px[x,y]=c+(255,)
    # cracks: dark line, lit lower right edge where it fits into the sprite
    for p in solid-body:
        px[p]=(24,24,25,255)
    for (x,y) in solid-body:
        for q in ((x+1,y),):
            if q not in solid and 3<=q[0]<=62:
                px[q]=(98,98,101,255)
    # loose stones: a few different sizes, mostly rolled down to the lower wall
    ST=(142,136,128)
    SM=(106,100,94)
    SD=(66,61,57)
    big=[(0,0,ST),(1,0,ST),(2,0,SM),(0,1,ST),(1,1,SM),(2,1,SM),(3,1,SD),(0,2,SM),(1,2,SD),(2,2,SD)]
    mid=[(0,0,ST),(1,0,SM),(0,1,SM),(1,1,SD)]
    small=[(0,0,SM)]
    for x,y,k in [(17,41,big),(41,40,big),(27,44,mid),(48,33,mid),(12,36,mid),(34,37,mid),(23,36,small),(30,41,small),(38,44,small),(45,37,small),(21,45,small),(36,31,small),(15,32,small),(51,28,small),(27,33,small)]:
        for i,j,c in k:
            if d.get((x+i,y+j),0)>3:
                px[x+i,y+j]=c+(255,)
    # chips of asphalt lying next to the edge
    for x,y in [(12,15),(25,55),(48,53),(46,12)]:
        if (x,y) not in solid:
            px[x,y]=(104,104,107,255)
            px[x+1,y]=(80,80,83,255)
    return im


if __name__=='__main__':
    for name,image in (('obstacle 1',pothole()),('obstacle 2',cone()),('obstacle 3',branch())):
        save(image.resize((256,256),Image.NEAREST),name)
