"""Writes the TrueType font "Autobahn Pixel": 3 x 5 capitals like on the cluster, 100 units per pixel.

To add a character, add its rows to G. Afterwards the TextMesh Pro font asset has to be updated in Unity.
"""
import math
import struct

from common import ROOT, output_folder

G={
'A':'###/#.#/###/#.#/#.#','B':'##./#.#/##./#.#/##.','C':'###/#../#../#../###','D':'##./#.#/#.#/#.#/##.',
'E':'###/#../##./#../###','F':'###/#../##./#../#..','G':'####/#.../#.##/#..#/####','H':'#.#/#.#/###/#.#/#.#',
'I':'#/#/#/#/#','J':'..#/..#/..#/#.#/###','K':'#.#/#.#/##./#.#/#.#','L':'#../#../#../#../###',
'M':'#...#/##.##/#.#.#/#...#/#...#','N':'#..#/##.#/#.##/#..#/#..#','O':'###/#.#/#.#/#.#/###','P':'###/#.#/###/#../#..',
'Q':'####/#..#/#..#/#.##/####','R':'###/#.#/##./#.#/#.#','S':'###/#../###/..#/###','T':'###/.#./.#./.#./.#.',
'U':'#.#/#.#/#.#/#.#/###','V':'#.#/#.#/#.#/#.#/.#.','W':'#...#/#...#/#.#.#/##.##/#...#','X':'#.#/#.#/.#./#.#/#.#',
'Y':'#.#/#.#/###/.#./.#.','Z':'###/..#/.#./#../###',
'0':'###/#.#/#.#/#.#/###','1':'##./.#./.#./.#./###','2':'###/..#/###/#../###','3':'###/..#/.##/..#/###',
'4':'#.#/#.#/###/..#/..#','5':'###/#../###/..#/###','6':'###/#../###/#.#/###','7':'###/..#/..#/..#/..#',
'8':'###/#.#/###/#.#/###','9':'###/#.#/###/..#/###',
'%':'#.#/..#/.#./#../#.#','-':'.../.../###/.../...','+':'.../.#./###/.#./...','/':'..#/..#/.#./#../#..','.':'./././././#'[2:],
',':'../../../.#/#.',':':'./#/./#/.','!':'#/#/#/./#','?':'###/..#/.##/.../.#.','(':'.#/#./#./#./.#',')':'#./.#/.#/.#/#.',
'\u2190':'..#../.#.../#####/.#.../..#..','\u2192':'..#../...#./#####/...#./..#..'}
P=100
names=['.notdef',' ']+list(G)
glyphs=[]
adv=[]


def contour(rows):
    done=[]
    act={}
    for j,r in enumerate(rows+['.'*len(rows[0])]):
        runs=set()
        i=0
        while i<len(r):
            if r[i]=='#':
                k=i
                while k<len(r) and r[k]=='#':
                    k+=1
                runs.add((i,k))
                i=k
            else:
                i+=1
        for q in [q for q in act if q not in runs]:
            done.append((q[0],q[1],act.pop(q),j))
        for q in runs:
            act.setdefault(q,j)
    return [[(x0*P,(5-j1)*P),(x0*P,(5-j0)*P),(x1*P,(5-j0)*P),(x1*P,(5-j1)*P)] for x0,x1,j0,j1 in sorted(done)]


def glyf(c):
    if not c:
        return b''
    pts=[p for q in c for p in q]
    xs=[p[0] for p in pts]
    ys=[p[1] for p in pts]
    b=struct.pack('>hhhhh',len(c),min(xs),min(ys),max(xs),max(ys))
    e=-1
    for q in c:
        e+=len(q)
        b+=struct.pack('>H',e)
    b+=struct.pack('>H',0)+bytes([1]*len(pts))
    px=py=0
    X=Y=b''
    for x,y in pts:
        X+=struct.pack('>h',x-px)
        Y+=struct.pack('>h',y-py)
        px,py=x,y
    b+=X+Y
    return b+b'\0'*(-len(b)%4)


for n in names:
    if n in G:
        rows=G[n].split('/')
        assert len(rows)==5 and len({len(r) for r in rows})==1,(n,rows)
        glyphs.append(glyf(contour(rows)))
        adv.append((len(rows[0])+1)*P)
    else:
        glyphs.append(b'')
        adv.append(3*P)
N=len(names)
loca=[0]
for g in glyphs:
    loca.append(loca[-1]+len(g))
cm={}
for i,n in enumerate(names[1:],1):
    cm[ord(n)]=i
    if 'A'<=n<='Z':
        cm[ord(n.lower())]=i
codes=sorted(cm)
segs=[(c,c,(cm[c]-c)&0xffff) for c in codes]+[(0xffff,0xffff,1)]
sc=len(segs)
es=1
while es*2<=sc:
    es*=2
sub=struct.pack('>HHHHHHH',4,16+8*sc,0,sc*2,es*2,int(math.log2(es)),(sc-es)*2)
sub+=b''.join(struct.pack('>H',s[1]) for s in segs)+b'\0\0'+b''.join(struct.pack('>H',s[0]) for s in segs)+b''.join(struct.pack('>H',s[2]) for s in segs)+b'\0\0'*sc
cmap=struct.pack('>HHHHIHHI',0,2,0,3,20,3,1,20)+sub
asc,desc=600,-200
nm=[(1,'Autobahn Pixel'),(2,'Regular'),(3,'Autobahn Pixel Regular 1.0'),(4,'Autobahn Pixel'),(5,'Version 1.0'),(6,'AutobahnPixel-Regular')]
st=b''
rec=b''
for i,t in nm:
    e=t.encode('utf-16-be')
    rec+=struct.pack('>HHHHHH',3,1,0x409,i,len(e),len(st))
    st+=e
T={'OS/2':struct.pack('>HhHHHhhhhhhhhhhh10sIIII4sHHHhhhHHIIhhHHH',4,400,400,5,0,500,500,0,0,500,500,0,300,100,200,0,b'\0'*10,1,0,0,0,b'NONE',0x40,min(codes),max(codes),asc,desc,0,asc,-desc,1,0,300,500,0,32,1),
'cmap':cmap,'glyf':b''.join(glyphs),
'head':struct.pack('>IIIIHHQQhhhhHHhhh',0x10000,0x10000,0,0x5F0F3CF5,3,800,3786912000,3786912000,0,0,500,500,0,8,2,1,0),
'hhea':struct.pack('>IhhhHhhhhhhhhhhhH',0x10000,asc,desc,0,max(adv),0,0,500,1,0,0,0,0,0,0,0,N),
'hmtx':b''.join(struct.pack('>Hh',a,0) for a in adv),'loca':b''.join(struct.pack('>I',o) for o in loca),
'maxp':struct.pack('>IHHHHHHHHHHHHHH',0x10000,N,100,25,0,0,2,0,0,0,0,0,0,0,0),
'name':struct.pack('>HHH',0,len(nm),6+12*len(nm))+rec+st,'post':struct.pack('>IIhhIIIII',0x30000,0,-100,50,0,0,0,0,0)}


def cs(b):
    b+=b'\0'*(-len(b)%4)
    return sum(struct.unpack('>%dI'%(len(b)//4),b))&0xffffffff


k=len(T)
es=1
while es*2<=k:
    es*=2
o=struct.pack('>IHHHH',0x10000,k,es*16,int(math.log2(es)),k*16-es*16)
off=12+16*k
body=b''
ho=0
for t in sorted(T):
    d=T[t]
    if t=='head':
        ho=off
    o+=struct.pack('>4sIII',t.encode(),cs(d),off,len(d))
    d+=b'\0'*(-len(d)%4)
    body+=d
    off+=len(d)
f=bytearray(o+body)
struct.pack_into('>I',f,ho+8,(0xB1B0AFBA-cs(bytes(f)))&0xffffffff)
(output_folder()/'Autobahn Pixel.ttf').write_bytes(f)
same=bytes(f)==(ROOT/'Assets'/'Fonts'/'Autobahn Pixel.ttf').read_bytes()
print('Autobahn Pixel.ttf:','same as in the project,' if same else 'differs from the project,',N,'glyphs')
