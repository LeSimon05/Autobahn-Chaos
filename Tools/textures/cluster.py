"""Draws "Cluster" in the style of the BMW ID8 display (200 x 100 cells, 5.4 pixels per cell).

"Cluster Speed" is the same with a speed scale instead of the health scale, for the mode Vollgas. Its
numbers belong to the range of the speed bar in UIController. "Best Mark" is the mark of the best speed on it, in
the three M colors (26 x 3 cells, 1 pixel per cell, the game stretches it to the 5.4 pixels of the cluster).

The windows for the two bars stay transparent, the game moves the bars behind them. The script also
writes "Cluster preview" with the bars at different levels.
"""
import math

from PIL import Image

from common import SPRITES, original, output_folder, save

old=original('Cluster','995ceb8')
N,M=200,100
bx=[round(i*5.4) for i in range(N+1)]
by=[round(j*5.4) for j in range(M+1)]
s=[[old.getpixel(((bx[i]+bx[i+1])//2,(by[j]+by[j+1])//2)) for i in range(N)] for j in range(M)]
WH=(255,255,255)
LB,DB,RD=(129,196,255),(22,88,142),(231,34,46)
BLUE,BLUE2=(44,156,255),(32,128,222)
RED,RED2=(255,44,62),(222,26,46)
PAN,PAN2,LINE=(11,24,50),(9,19,40),(19,40,78)
MST=[(26,72,128),(17,38,88),(88,20,44)]
# First row and last column of every number on the speed scale. It ends at 330 km/h like in the BMW M4 (G82 LCI),
# which has marks at 270 and 210 as well.
SPEEDS={6:('330',35),34:('270',13),62:('210',25),89:('150',39)}
SPEED_START,SPEED_END=150,330
GLYPHS={'0':'###/#.#/#.#/#.#/###','1':'.##/#.#/..#/..#/..#','2':'###/..#/###/#../###','3':'###/..#/###/..#/###','5':'###/#../###/..#/###',
        '7':'###/..#/..#/.#./.#.','S':'###/#../###/..#/###','P':'###/#.#/###/#../#..','E':'###/#../##./#../###',
        'D':'##./#.#/#.#/#.#/##.'}


def rows(col,left):
    return {j:[i for i in range(N) if (i<100)==left and s[j][i][:3]==col and s[j][i][3]] for j in range(M)}


def write(g,text,x,y):
    for k,ch in enumerate(text):
        for j,row in enumerate(GLYPHS[ch].split('/')):
            for i,c in enumerate(row):
                if c=='#':
                    g[y+j][x+k*4+i]=WH+(255,)


def draw(fine=True,speed=False):
    g=[[(0,0,0,255)]*N for _ in range(M)]
    # the bars are visible from row 8 to row 91
    o,n=rows(LB,True),rows(DB,True)
    top,bot=8,91
    # corners of both lines, read from the old texture
    xo={j:min(o[j]) for j in range(top,bot+1) if o[j]}
    xn={j:min(n[j]) for j in range(top,bot+1) if n[j]}
    if fine:
        def path(x):
            m=min(x.values())
            flat=[j for j in x if x[j]==m]
            a,b=flat[0],flat[-1]
            k=(a+b)/2
            return {j:round(m+(x[top]-m)*max(0,(k-1-j))/(k-1-top) if j<k else m+(x[bot]-m)*max(0,(j-k-1))/(bot-k-1)) for j in range(top,bot+1)}
        xo,xn=path(xo),path(xn)
    for j in range(top,bot+1):
        a,b=xo[j],xn[j]
        for i in range(a+2,b):
            g[j][i]=(0,0,0,0)
            g[j][N-1-i]=(0,0,0,0)
        for i in (a,a+1):
            g[j][i]=BLUE+(255,)
            g[j][N-1-i]=RED+(255,)
        for i in ((b,) if fine else (b,b+1)):
            g[j][i]=BLUE2+(255,)
            g[j][N-1-i]=RED2+(255,)
    if fine:  # no gaps between the steps of the thin line
        for x,w,c,d in ((xo,2,BLUE,RED),(xn,1,BLUE2,RED2)):
            for j in range(top,bot):
                p,q=x[j],x[j+1]
                for i in range(min(p,q)+w,max(p,q)):
                    g[j][i]=c+(255,)
                    g[j][N-1-i]=d+(255,)
    # marks at 75, 50 and 25 percent, on the speed scale at two and one third
    for j in (29,50,71):
        for i in range(xo[j]+2,xo[j]+5):
            if not speed:
                g[j][i]=(176,216,255,255)
            g[j][N-1-i]=(255,190,196,255)
    if speed:
        for j in (36,64):
            for i in range(xo[j]+2,xo[j]+5):
                g[j][i]=(176,216,255,255)
    # rails above and below
    for j in list(range(0,top))+list(range(bot+1,M)):
        for i in range(N):
            c=s[j][i]
            if c[:3]==LB:
                g[j][i]=BLUE+(255,)
            if c[:3]==RD:
                g[j][i]=RED+(255,)
    # glass panels: slanted gaps like in the original, black border towards the lines
    d=lambda j:-(j-17)*.42
    for j in range(18,88):
        l,r=xn[j]+5,N-1-xn[j]-5
        for i in range(l,r+1):
            u=i-d(j)  # position along the top edge
            gap=[62,74,146]
            if any(0<=u-k<1.6 for k in gap):
                continue
            # free strips left and right, where the original shows speed and gear
            if u<62 and 40<=j<52:
                continue
            if u>146 and 40<=j<52:
                continue
            g[j][i]=(PAN if j<52 else PAN2)+(255,)
    # thin lines on the glass
    for i in range(N):
        for j in (40,):
            if 76<i-d(j)<146 and g[j][i][:3] in (PAN,PAN2):
                g[j][i]=LINE+(255,)
    # M stripes, fading towards the bottom
    for j in range(18,60):
        t=1 if j<28 else .78 if j<34 else .58 if j<40 else .36 if j<46 else .2 if j<53 else .1
        for k,c in enumerate(MST):
            for w in range(6):
                i=math.floor(118+k*6+w+d(j)+.5)
                p=g[j][i][:3]
                if p in (PAN,PAN2,LINE):
                    g[j][i]=tuple(round(v*(1-t)+u*t) for v,u in zip(p,c))+(255,)
    # lettering, the 25 moves up by one cell onto its mark
    for j in range(M):
        for i in range(N):
            if s[j][i]==WH+(255,):
                g[j-1 if 68<=j<=76 else j][i]=WH+(255,)
    if speed:
        white=lambda y,a,b:[(i,j) for j in range(y,y+5) for i in range(a,b) if g[j][i]==WH+(255,)]
        for y in (6,26,48,69,89):  # the health scale
            for i,j in white(y,0,60):
                g[j][i]=(0,0,0,255)
        assert not any(white(y,0,60) for y in range(0,M,5)),'a part of an old number is left'
        for y,(text,right) in SPEEDS.items():
            write(g,text,right+2-4*len(text),y)
        old_word=white(9,60,100)
        for i,j in old_word:
            g[j][i]=(0,0,0,255)
        write(g,'SPEED',min(i for i,j in old_word),9)
    im=Image.new('RGBA',(1080,540))
    for j in range(M):
        for i in range(N):
            im.paste(g[j][i],(bx[i],by[j],bx[i+1],by[j+1]))
    return im


# The window of the bar is 18 cells wide, so it shows six cells of every color. The rest lies behind the frame.
def best_mark():
    im=Image.new('RGB',(26,3))
    for j in range(3):
        for i in range(26):
            k=(i-4+j-1)//6  # one cell further to the left in every row, slanted like the stripes of the M logo
            im.putpixel((i,j),(LB,DB,RD)[min(2,max(0,k))])
    return im


# cluster with its bars, as the game shows it at the given health and fuel (0 to 1)
# best: where the mark of the best speed sits (0 to 1)
# the colors and the needle height repeat the values of the bars in GameScene
def preview(f,hv,fv,score='47',icons=0,best=None,FB=(16,100,212),FR=(208,16,42),TB=(9,32,62),TR=(56,12,24),needle=11):
    im=Image.new('RGB',(1080,540))
    for v,cx,c,t in ((hv,215,FB,TB),(fv,865,FR,TR)):
        im.paste(t,(cx-125,42,cx+125,497))
        y=42+round((1-v)*455)
        if y<540:
            im.paste(c,(cx-125,y,cx+125,min(540,y+455)))
            im.paste(WH,(cx-125,y,cx+125,min(540,y+needle)))
        if best is not None and cx<540:
            y=42+round((1-best)*455)
            x=540+round(max(-392,-248-149*best/.69 if best<.69 else -397+128*(best-.69)/.31))  # like GetWindowX in UIController
            im.paste(best_mark().resize((140,16),0),(x-70,y))
    im.paste(f,(0,0),f)
    n=Image.open(SPRITES/'numbers.png').convert('RGBA')
    tot=len(score)*60+(len(score)-1)*20
    x0=540-tot//2
    for k,ch in enumerate(score):
        c=int(ch)
        t=n.crop((c%4*3,c//4*5,c%4*3+3,c//4*5+5)).resize((60,100),0)
        im.paste(t,(x0+k*80,220),t)
    if icons:
        q=Image.open(SPRITES/'Cluster Icons.png').convert('RGBA')
        for k,cx in enumerate((411,669)):
            t=q.crop((0,k*24,24,k*24+24)).resize((130,130),0)
            im.paste(t,(cx-65,367),t)
    return im


if __name__=='__main__':
    b=draw()
    save(b,'Cluster')
    v=draw(speed=True)
    save(v,'Cluster Speed')
    save(best_mark(),'Best Mark')
    o=Image.new('RGB',(2170,1640),(255,0,255))
    o.paste(preview(b,1,1,'0'),(0,0))
    o.paste(preview(b,.62,.38),(1090,0))
    o.paste(preview(b,.2,.15,'128',1),(0,550))
    o.paste(preview(b,.75,.5,'86'),(1090,550))
    level=lambda kmh:(kmh-SPEED_START)/(SPEED_END-SPEED_START)
    o.paste(preview(v,level(210),.6,'210',best=level(222)),(0,1100))
    o.paste(preview(v,level(270),.4,'270',best=level(222)),(1090,1100))
    o.save(output_folder()/'Cluster preview.png')
