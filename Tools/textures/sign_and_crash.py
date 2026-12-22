"""Draws the 9-sliced textures "Sign" and "Sign Button" of the death screen and generates Crash.wav."""
import array
import math
import random
import wave

from PIL import Image

from common import ROOT, output_folder, save


def hx(s):
    return tuple(int(s[i:i+2],16) for i in (0,2,4))+(255,)


def rounded(n,cut):  # cut[i] = transparent pixels at the start of row i (mirrored)
    m=[[True]*n for _ in range(n)]
    for y,c in enumerate(cut):
        for x in range(c):
            for a,b in ((x,y),(n-1-x,y),(x,n-1-y),(n-1-x,n-1-y)):
                m[b][a]=False
    return m


def inset(m,k):
    n=len(m)
    r=m
    for _ in range(k):
        r=[[r[y][x] and all(0<=a<n and 0<=b<n and r[b][a] for a,b in ((x-1,y),(x+1,y),(x,y-1),(x,y+1))) for x in range(n)] for y in range(n)]
    return r


# sign: blue rim, white line, blue field
n=24
im=Image.new('RGBA',(n,n),(0,0,0,0))
outer=rounded(n,[4,2,1,1])
line=inset(outer,2)
field=inset(outer,4)
p=im.load()
for y in range(n):
    for x in range(n):
        if not outer[y][x]:
            continue
        rim=not inset(outer,1)[y][x]
        if field[y][x]:
            c=hx('1450a8')
        elif line[y][x]:
            c=hx('f3f4f7') if y<n-4 else hx('d5dae4')
        elif rim:
            c=hx('5d8fd6') if (y<2 or (x==0 and y<n-4)) else hx('0a2c62') if (y>=n-2 or x==n-1) else hx('0f3f86')
        else:
            c=hx('0f3f86')
        p[x,y]=c
# light upper and dark lower edge of the field
for x in range(n):
    col=[y for y in range(n) if field[y][x]]
    if col:
        p[x,col[0]]=hx('2463c2')
        p[x,col[-1]]=hx('0f4390')
save(im,'Sign')
# button: white plate
n=12
im=Image.new('RGBA',(n,n),(0,0,0,0))
outer=rounded(n,[2,1])
inner=inset(outer,1)
p=im.load()
for y in range(n):
    for x in range(n):
        if outer[y][x]:
            p[x,y]=hx('ffffff') if inner[y][x] and y<n-3 else hx('b9c3d6') if inner[y][x] else hx('0a2c62')
save(im,'Sign Button')
# crash: thump, crunch, bending metal, falling bits
sr=48000
N=int(sr*1.1)
rnd=random.Random(7)
exp=math.exp
sin=math.sin
tau=2*math.pi
out=[]


def lowpass(x,fc):
    a=1-exp(-tau*fc/sr)
    y=[]
    v=0.0
    for q in x:
        v+=a*(q-v)
        y.append(v)
    return y


metal=[(311,.16,.22),(478,.13,.2),(743,.11,.16),(1187,.08,.13),(1931,.06,.09)]
for ch in range(2):
    crunch=lowpass(lowpass([rnd.gauss(0,1) for _ in range(N)],2600),2600)
    tear=lowpass([rnd.gauss(0,1) for _ in range(N)],5200)
    rough=[rnd.random()**2 for _ in range(N//240+1)]
    ph=[rnd.random()*6 for _ in metal]
    bits=[0.0]*N
    for _ in range(14):
        st=int(sr*rnd.uniform(.12,.75))
        L=min(int(sr*rnd.uniform(.01,.035)),N-st)
        f=rnd.uniform(1800,5200)
        g=rnd.uniform(.05,.16)*exp(-st/sr/.5)
        for k in range(L):
            bits[st+k]+=sin(tau*f*k/sr)*exp(-k/sr/.007)*g
    x=[]
    for i in range(N):
        t=i/sr
        v=1.1*sin(tau*(38*t+57*.06*(1-exp(-t/.06))))*exp(-t/.13)+crunch[i]*exp(-t/.09)*3.2+tear[i]*rough[i//240]*exp(-t/.2)*1.1+bits[i]
        for (f,d,g),q in zip(metal,ph):
            v+=sin(tau*f*t+q)*exp(-t/d)*g
        x.append(math.tanh(v*1.2)*min(1,i/48)*min(1,(N-i)/4800))
    out.append(x)
peak=max(abs(v) for c in out for v in c)
d=array.array('h',(int(v/peak*.8*32767) for pair in zip(*out) for v in pair))
w=wave.open(str(output_folder()/'Crash.wav'),'wb')
w.setnchannels(2)
w.setsampwidth(2)
w.setframerate(sr)
w.writeframes(d.tobytes())
w.close()
same=(output_folder()/'Crash.wav').read_bytes()==(ROOT/'Assets'/'Audio'/'Crash.wav').read_bytes()
print('Crash.wav:','same as in the project' if same else 'differs from the project')
