"""Draws "map": road, kerb, hedge and grass (425 x 800 cells, 4 pixels per cell).

Everything wraps around at the lower edge, so the texture repeats without a seam. The lane markings
have to keep their positions, because the lanes of the game depend on them.
"""
import math
import random

from PIL import Image

from common import save

W,H=425,800
R=random.Random(20)
im=Image.new('RGB',(W,H))
px=im.load()


def noise(sx,sy,seed):  # smooth noise, repeats after H rows
    r=random.Random(seed)
    ny=round(H/sy)
    nx=int(W/sx)+3
    g=[[r.random() for _ in range(nx)] for _ in range(ny)]
    s=lambda t:t*t*(3-2*t)
    def f(x,y):
        a,b=x/sx,(y%H)/H*ny
        i,j=int(a),int(b)
        u,v=s(a-i),s(b-j)
        j%=ny
        k=(j+1)%ny
        return (g[j][i]*(1-u)+g[j][i+1]*u)*(1-v)+(g[k][i]*(1-u)+g[k][i+1]*u)*v
    return f


def put(x,y,c):
    if 0<=x<W:
        px[x,y%H]=c


def get(x,y):
    return px[max(0,min(W-1,x)),y%H]


def grey(v):
    v=int(v)
    return (v,v,v+2)


GRASS_L,KERB,ROAD,GRASS_R=58,78,82,404
# --- asphalt ---------------------------------------------------------------
big,mid=noise(40,57,1),noise(9,16,2)
lanes=(132,212,292)


def asphalt(x,y):
    v=61+(big(x,y)-.5)*9+(mid(x,y)-.5)*5
    for c in lanes:
        d=abs(x-c)
        # wheel tracks and oil strip
        if d<40:
            v-=4.5*math.exp(-((d-22)/7)**2)+2.2*math.exp(-(d/5)**2)
    if x>336:
        v+=3
    q=R.random()
    if q<.045:
        v+=9
    elif q<.09:
        v-=8
    elif q<.13:
        v+=5
    return max(42,min(78,round(v/4)*4))


for y in range(H):
    for x in range(ROAD,GRASS_R+6):
        px[x,y]=grey(asphalt(x,y))


def shade(x,y,d):
    c=get(x,y)
    put(x,y,tuple(max(0,min(255,q+d)) for q in c))


# repaired patch on the shoulder, never in a lane, where they could be read as obstacles
for x0,y0,w,h in ((346,430,34,52),(352,60,30,38)):
    for y in range(y0,y0+h):
        for x in range(x0,x0+w):
            e=x in(x0,x0+w-1) or y in(y0,y0+h-1)
            shade(x,y,-12 if e else -5)


# cracks sealed with bitumen
def crack(x,y,n,dx,seed):
    r=random.Random(seed)
    fx=x
    for i in range(n):
        fx+=dx+r.choice((-.8,-.4,0,.4,.8))
        put(int(fx),y+i,grey(43))
        if r.random()<.55:
            put(int(fx)+1,y+i,grey(47))
        if r.random()<.25:
            put(int(fx)+2,y+i,grey(70))


crack(150,300,64,.15,3)
crack(276,560,80,-.12,4)
crack(372,150,70,.1,5)
crack(118,690,46,-.1,6)
crack(390,640,54,-.15,8)


# --- markings: same position and rhythm as before ----------------------------
def paint(x0,x1,y0,y1,seed):
    r=random.Random(seed)
    n=noise(3,4,seed)
    for y in range(y0,y1):
        for x in range(x0,x1):
            c=(240,240,240)
            if x==x1-1 or (y1-y0<H and y==y1-1):
                c=(202,203,206)
            if n(x,y)>.86 and r.random()<.7:
                c=(176,177,180)
            put(x,y,c)
        if y1-y0==H or y>y0:
            shade(x1,y,-10)
    if y1-y0<H:
        for x in range(x0+1,x1+1):
            shade(x,y1,-10)


paint(90,95,0,H,31)
paint(330,335,0,H,32)
for k in range(20):
    paint(170,175,20+40*k,40+40*k,100+k)
    paint(250,255,20+40*k,40+40*k,200+k)
# --- paving strip and kerb ----------------------------------------------------
kn=noise(5,5,9)
for y in range(H):
    st=(y+10)//20
    tone=(0,5,-4,2,-2)[st%5]
    for x in range(GRASS_L-4,KERB):
        v=150+tone+(kn(x,y)-.5)*10+(R.random()<.05)*10-(R.random()<.05)*12
        put(x,y,grey(round(v/5)*5))
    for x,c in ((78,(196,197,200)),(79,(176,177,181)),(80,(112,113,118)),(81,(78,79,83))):
        put(x,y,c if (y%40) else tuple(q-45 for q in c))
    for i,d in enumerate((-24,-20,-14,-8,-4)):
        shade(ROAD+i,y,d)
# interlocking stones: dark joint with a lit edge below
prof={}
for x in range(54,78):
    d=abs(x-69.5)
    prof[x]=0 if d<3 else round(d-2.5) if d<5.5 else 3+round((d-5)*.0) if d<6 else 10 if d<7 else 10+round((d-6)*.8)
for k in range(40):
    for x in range(54,78):
        y=k*20+prof[x]
        rng=range(y,y+1) if not 5.4<abs(x-69.5)<6.6 else range(k*20+3,k*20+11)
        for yy in rng:
            put(x,yy,(98,99,104))
        put(x,(max(rng))+1,(182,183,186))
# --- grass -------------------------------------------------------------------
G=[(14,66,38),(20,88,42),(28,110,44),(38,134,48),(56,156,54),(92,182,66),(142,208,92)]
gn,gm=noise(11,14,21),noise(4,5,22)
el,er=noise(3,3,23),noise(3,3,24)


def meadow(x,y,edge):
    v=3.15+(gn(x,y)-.5)*1.9+(gm(x,y)-.5)*1.5-(edge<2)*1.0
    return G[max(1,min(4,round(v)))]


for y in range(H):
    a=GRASS_L-2+round((el(40,y)-.5)*7)
    b=GRASS_R+1+round((er(40,y)-.5)*7)
    for x in range(0,a+1):
        put(x,y,meadow(x,y,a-x))
    put(a+1,y,(104,105,108))
    put(a+2,y,(124,125,128))
    for x in range(b,W):
        put(x,y,meadow(x,y,x-b))
    for i,c in ((1,(38,40,40)),(2,(92,82,66)),(3,(78,72,62))):
        if R.random()<(1,.8,.45)[i-1]:
            put(b-i,y,c)
# tufts: light blades with a dark foot
T=(("2.1.2",".212.",".030."),(".1..",".12.","202.",".30."),("1.2.1","21212",".303."),(".2.","212",".3."))
C={'0':G[1],'1':G[6],'2':G[5],'3':G[1]}


def stamp(x,y,t):
    for j,row in enumerate(t):
        for i,ch in enumerate(row):
            if ch!='.':
                put(x+i,y+j,C[ch])


for _ in range(620):
    x,y=R.randrange(16,54),R.randrange(H)
    if R.random()<.35+.65*gn(x,y):
        stamp(x,y,R.choice(T))
for _ in range(210):
    stamp(R.randrange(GRASS_R+2,W-1),R.randrange(H),R.choice(T))
# flowers
F=[((250,214,60),(214,150,24)),((246,246,240),(250,204,60)),((236,120,168),(250,214,90)),((120,160,246),(246,246,240))]
for _ in range(74):
    left=R.random()<.72
    x=R.randrange(22,53) if left else R.randrange(GRASS_R+6,W-2)
    y=R.randrange(H)
    p,m=R.choice(F)
    for i,j in ((0,-1),(-1,0),(1,0),(0,1)):
        put(x+i,y+j,p)
    put(x,y,m)
    put(x+1,y+1,G[1])
    put(x,y+2,G[1])
# hedge: overlapping round bushes, light from the top left
bs=sorted([(R.uniform(-3,13+6*gn(4,y)),y,R.uniform(6,10)) for y in range(0,H,5)],key=lambda b:b[1])
for bx,by,r in bs+[(x,y+H,r) for x,y,r in bs if y<14]:
    for j in range(-int(r)-2,int(r)+4):
        for i in range(-int(r)-1,int(r)+3):
            x,y=int(bx)+i,int(by)+j
            d=math.hypot(i,j*1.08)
            if d<=r-.4+(R.random()-.5)*1.6:
                s=(-i*.6-j*.8)/r+(R.random()-.5)*.55
                put(x,y,G[5] if s>.78 else G[4] if s>.46 else G[3] if s>.08 else G[2] if s>-.35 else G[1] if s>-.75 else G[0])
            elif d<=r+2 and i+j>r*.5 and x>=0 and get(x,y) in G[2:]:
                put(x,y,G[1])
# delineator posts on the right
for y0 in (90,490):
    for j in range(13):
        for i in range(4):
            c=(246,246,246) if i<2 else (214,216,220) if i==2 else (168,171,178)
            if 3<=j<=6:
                c=(30,31,34) if i<3 else (18,18,20)
            if j in(4,5) and i in(1,2):
                c=(255,176,40)
            put(412+i,y0+j,c)
    for i in range(7):
        put(414+i,y0+13+(i>3),G[1])
if __name__=='__main__':
    save(im.resize((W*4,H*4),Image.NEAREST),'map')
