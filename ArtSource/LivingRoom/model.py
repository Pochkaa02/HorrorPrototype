"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
dest=Path('Assets/Resources/LivingRoom').resolve()
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('Parlor'+key)
    m.diffuse_color=(*rgb,alpha)
    m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs[0].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=1-gloss
    bs.inputs['Metallic'].default_value=metal
    palette[key]=m
    finishes.append(dict(name=m.name,label=m.name,color=[*rgb,alpha],smoothness=gloss,metallic=metal,alphaMode='BLEND' if alpha<1 else 'OPAQUE',emission=[light*c for c in rgb],baseMap=texture or ''))
for k,c in zip('wood sage edge oak ink gold red teal milk leaf sand rust blue berry moss wheat'.split(),'935832 777e6c a89c77 bc8552 302724 dcb064 a44331 41726e efe3c7 757443 e6bb81 88411e 305174 731c18 545424 e3ad48'.split()):finish(k,c,.43 if k in ('milk','teal','blue') else .28)
finish('metal','cfb487',.61,.54)
finish('steel','bfc6c6',.72,.58)
finish('iron','443d37',.31,.45)
finish('glass','b7e2dc',.83,.08,.19)
finish('glint','f5ffff',.91,.15,.33)
finish('lamp','ffca80',.57,0,1,1.12)
finish('linen','eee1c3',.08)
finish('oven','243138',.86,.28)
M={}
def part(name):
    global group
    group=name
def mesh(k,vs,fs,smooth=True):
    a,b,c=M.setdefault((group,k),([],[],[]))
    n=len(a)
    a.extend([(x*.001,z*.001,y*.001) for x,z,y in vs])
    b.extend(tuple(n+j for j in f) for f in fs)
    c.extend([smooth]*len(fs))
def block(k,x,z,y,w,d,h,r=2):
    b=bmesh.new()
    bmesh.ops.create_cube(b,size=1)
    for v in b.verts:v.co=V((v.co.x*w,v.co.y*d,v.co.z*h))
    if r:bmesh.ops.bevel(b,geom=b.edges[:],offset=min(r,.46*min(w,d,h)),segments=3,profile=.5)
    b.verts.index_update()
    mesh(k,[v.co+V((x,z,y)) for v in b.verts],[[v.index for v in f.verts] for f in b.faces],False)
    b.free()
def loft(k,rings,cap=False):
    n=len(rings[0])
    fs=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(rings)-1) for j in range(n)]
    if cap:fs+=[tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))]
    mesh(k,sum(rings,[]),fs)
def turn(k,x,z,y,p,n=32,ripple=0):
    rings=[]
    for r,h in p:
        pts=[]
        for j in range(n):
            t=tau*j/n
            R=r*(1+ripple*cos(24*t))
            pts.append((x+R*cos(t),z+R*sin(t),y+h))
        rings.append(pts)
    loft(k,rings,True)
def rod(k,a,b,r,n=10,end=None):
    a,b=V(a),V(b)
    w=(b-a).normalized()
    u=w.orthogonal().normalized()
    v=w.cross(u)
    loft(k,[[p+(cos(tau*j/n)*u+sin(tau*j/n)*v)*radius for j in range(n)] for p,radius in [(a,r),(b,end or r)]],True)
def line(k,pts,r):
    for a,b in zip(pts,pts[1:]):rod(k,a,b,r,8)
def ring(k,x,z,y,r,s):
    turn(k,x,z,y,[(r+s*cos(tau*i/8),s*sin(tau*i/8)) for i in range(9)],40)
finish('walnut','754329',.37)
finish('rim','966442',.45)
finish('brass','c29656',.59,.56)
finish('velvet','79704c',.1)
finish('piping','ac946a',.16)
finish('screen','24313a',.88,.28)
finish('bakelite','261e1c',.43)
finish('shade','ffce84',.31,0,1,.85)
finish('velour','515337',.06)
finish('pages','d8c598',.19)
for k in ['rug','boy','mother','photo','damask']:finish(k,'ffffff',.31 if k in ['photo','mother','boy'] else .08)
def signed(t,p=.38):return copysign(abs(t)**p,t)
def oval(x,z,y,a,b,n=40,p=.38):
    return [(x+a*signed(cos(tau*j/n),p),z+b*signed(sin(tau*j/n),p),y) for j in range(n)]
def pad(k,x,z,y,w,d,h,lean=0):
    rings=[]
    for i in range(15):
        t=(i/14-.5)*pi
        r=max(.02,cos(t)**.42)
        v=signed(sin(t),.46)
        pts=oval(x,z+lean*v,y+h*.5*v,w*.5*r,d*.5*r)
        rings.append([(a+2*sin(b*.063+c*.029),b+2*cos(a*.054+c*.022),c+3*sin(a*.027)*cos(b*.035)) for a,b,c in pts])
    loft(k,rings,True)
def hem(k,x,z,y,a,b,r):
    pts=oval(x,z,y,a,b)
    line(k,pts+[pts[0]],r)
def leg(x,z,y,h):
    turn('walnut',x,z,y,[(19,0),(24,.04*h),(24,.09*h),(17,.14*h),(15,.23*h),(23,.61*h),(30,.69*h),(32,.77*h),(27,.85*h),(34,.89*h),(34,h)],16)
    ring('rim',x,z,y+.81*h,29,2)
def panel(k,pts):
    mesh(k,pts,[(0,1,2,3)],False)
def fabric(k,fn,n,m):
    vs=[fn(i/n,j/m) for i in range(n+1) for j in range(m+1)]
    fs=[(a,a+m+1,a+m+2,a+1) for a in range(n*(m+1)) if a%(m+1)<m]
    mesh(k,vs,fs)
part('Martha')
for x in [-315,315]:
    for z in [-296,296]:leg(x,z,0,172)
pad('damask',0,0,236,786,759,190)
pad('damask',0,-73,412,638,621,185)
pad('damask',0,282,745,719,203,867,73)
hem('gold',0,-72,425,319,308,3)
hem('gold',0,0,193,385,376,3)
for s in [-1,1]:
    pad('damask',s*354,-25,428,147,740,430)
    pad('damask',s*375,-19,622,184,793,161)
    loft('damask',[oval(s*x,z,h,r,d,32,.68) for h,x,z,r,d in [(587,356,204,63,117),(760,333,184,64,145),(909,330,155,56,173),(1070,358,165,66,209),(1150,362,199,60,174),(1175,360,245,54,102),(1181,360,248,41,72)]],True)
    for i in range(16):
        t=i*pi/15
        rod('brass',(s*(375+65*cos(t)),-399,620+55*sin(t)),(s*(375+65*cos(t)),-414,620+55*sin(t)),5,8)
    for i in range(16):
        rod('brass',(s*362,-389,200+i*23),(s*362,-398,200+i*23),5,8)
# scalloped cotton throw, over the curve of the high back
path=[(177,909),(182,951),(186,988),(195,1048),(210,1107),(226,1146),(248,1175),(278,1190),(353,1194),(411,1192),(458,1167),(471,1108)]
def lace(u,v):
    z,h=path[round(v*(len(path)-1))]
    return ((u-.5)*366,z+4*cos(36*u),h+(1-v)**4*(abs(u-.5)*137+10*cos(46*u)))
fabric('linen',lace,48,len(path)-1)
line('sand',[lace(i/48,0) for i in range(49)],3)
for i in range(15):
    x,z,h=lace((i+.5)/15,0)
    line('linen',[(x+10*cos(tau*j/10),z-3,h-8+9*sin(tau*j/10)) for j in range(11)],2)
finish('plaid','ffffff',.09)
finish('spines','ffffff',.19)
finish('tuft','88744b',.16)
finish('welting','9a794f',.16)
finish('bezel','ad946c',.57,.48)
finish('grille','645141',.26)
finish('bottle','436158',.61)
finish('inlay','b7824e',.35)
spineUV=[]
throwUV=[]
def closedCord(k,pts,r):
    line(k,pts+[pts[0]],r)
# Cushion face sampled as nested rounded rectangles. The seam follows the fabric.
def cushion(x,index,back):
    w,d=(326,336) if back else (324,337)
    deep=137 if back else 91
    def point(a,b,t):
        if back:
            for u in [-150,150]:
                for v in [-100,95]:
                    r=hypot(a-u,b-v)
                    t-=(24*exp(-(r/54)**2)+4*exp(-r/76)*cos((a-u)*.07+(b-v)*.08))*max(0,t/deep)
            return (x+a,5442+b*.211-t,806+b+index*4)
        t-=(27 if index==1 else 15)*exp(-((a/209)**2+(b/216)**2))*max(0,t/deep)
        return (x+a,5070+b,504+t)
    rings=[]
    # Uniform radial samples on the exposed face avoid pinching at the buttons.
    profile=[(.03,-1),(.66,-.96),(.88,-.84),(.96,-.66),(.99,-.39),(1,0),(.998,.26),(.978,.55),(.95,.68)]
    profile += [(r,(1-r**5.4)**.26) for r in [.917,.874,.825,.77,.71,.655,.605,.56,.52,.48,.44,.4,.35,.29,.22,.14,.065,.015]]
    for r,v in profile:
        ringpts=[]
        for j in range(88):
            ang=tau*j/88
            u,q=cos(ang),sin(ang)
            radius=r/(abs(u)**4.55+abs(q)**4.55)**(1/4.55)
            a,b=w*u*radius,d*q*radius
            wrinkle=sin(a*.082+b*.041+index)*3+sin(a*.16-b*.029)*1.9
            ringpts.append(point(a,b,deep*v+wrinkle*r**7))
        rings.append(ringpts)
    loft('velvet',rings,True)
    closedCord('welting',rings[6],3.6)
    if back:
        for a in [-150,150]:
            for b in [-100,95]:
                p=V(point(a,b,deep))
                rod('tuft',p+V((0,7,0)),p-V((0,14,0)),15,18,13)
part('Sofa')
for x in [-5490,-3550]:
    for z in [4890,5490]:leg(x,z,76,154)
pad('velvet',-4520,5190,304,2330,846,224)
hem('welting',-4520,5190,251,1156,415,4)
block('walnut',-4520,5190,200,2270,787,54,13)
for i,x in enumerate([-5170,-4520,-3870]):
    cushion(x,i,False);cushion(x,i,True)
for x in [-5590,-3450]:
    pad('velvet',x,5190,511,218,874,518)
    # Rolled arm with a shaped cap and three-quarter scroll seam
    rings=[[(x+r*139*cos(j*tau/40),z,744+r*119*sin(j*tau/40)) for j in range(40)]
        for z,r in [(4694,.07),(4696,.62),(4706,.87),(4722,.96),(4756,1),(5260,1),(5490,1),(5578,.92),(5614,.65),(5623,.1)]]
    loft('velvet',rings,True)
    closedCord('welting',rings[3],4)
    line('welting',[(x+(15+76*i/38)*cos(i*.23),4691-3*cos(i*.23),744+(12+65*i/38)*sin(i*.23)) for i in range(39)],3)
    for j in range(13):
        t=j*pi/12
        rod('brass',(x+103*cos(t),4707,744+83*sin(t)),(x+103*cos(t),4697,744+83*sin(t)),5,8)
pad('damask',-3850,5130,778,424,194,391,81)
# Warp the full cloth grid over the arm, around its nose and down to the seat.
def blanket(u,v):
    path=[(5320,900),(5135,909),(4950,902),(4800,894),(4710,872),(4665,811),(4650,733),(4644,605),(4631,460),(4620,355)]
    i=min(8,int(v*9));t=v*9-i
    z,y=(a+(b-a)*t for a,b in zip(path[i],path[i+1]))
    ripple=sin(u*29+v*2)+.34*cos(49*u-v*3)
    fall=max(0,min(1,(u-.534)*3.38))
    # Follow the top of the cushion until the throw passes over its front edge.
    seat=[613,607,601,589,556,513,477,424,358,275]
    edge=seat[i]+(seat[i+1]-seat[i])*t
    y+=(edge-y)*fall*fall*(3-2*fall)
    y-=max(0,.18-u)*465
    return (-5797+523*u+5*sin(8*v),z+14*ripple*min(1,v*2),y+9*ripple+11*sin(v*3+u*6))
n,m=56,36
fabric('plaid',blanket,n,m)
throwUV=[(i/n*1.38,j/m*3.16) for i in range(n+1) for j in range(m+1)]
for i in range(62):
    a=V(blanket(i/61,1))
    rod('sand',a,a+V((4*sin(i),-6,-44+6*cos(i))),2.7,5,1.5)
part('Carpet')
block('berry',-4520,3280,83,2720,2280,12,5)
panel('rug',[(-5880,2140,90),(-3160,2140,90),(-3160,4420,90),(-5880,4420,90)])
for s in [-1,1]:
    for j in range(134):
        x=-5860+20*j
        rod('sand',(x,3280+s*1138,84),(x+random.uniform(-5,5),3280+s*random.uniform(1175,1194),80),3.8,5)
def table(x,z,y,w,d,h):
    for s in [-1,1]:
        for t in [-1,1]:leg(x+s*(w/2-78),z+t*(d/2-78),y,h-45)
        block('walnut',x,z+s*(d/2-77),y+h-89,w-151,29,95,4)
        block('walnut',x+s*(w/2-77),z,y+h-89,29,d-151,95,4)
    block('walnut',x,z,y+h-24,w,d,48,11)
    block('rim',x,z,y+h-32,w+4,d+4,6,3)
part('Coffee')
table(-4550,3540,91,1160,635,424)
for i,k in enumerate(['teal','berry','ink','rust','blue']):
    x,z=-4670+random.uniform(-20,20),3540+random.uniform(-24,24)
    y=515+i*16
    block('pages',x,z,y+7,248,314,13,3)
    block(k,x,z,y+15,253,320,3,1)
    block(k,x-124,z,y+7,8,319,15,3)
block('sand',x,z+110,y+17,215,28,2,0)
block('teal',x,z-20,y+17,182,168,2,0)
part('SideTable')
table(-2860,5110,76,510,532,584)
turn('teal',-2820,5140,660,[(47,0),(62,34),(70,95),(32,170),(26,191),(33,199),(32,208),(26,207),(21,180)])
ring('brass',-2820,5140,852,30,3)
for j in range(7):
    a=j*2.4
    tip=V((-2820+cos(a)*85,5140+sin(a)*85,1030+random.uniform(-50,65)))
    rod('leaf',(-2820,5140,830),tip,2)
    for i in range(6):
        turn('sand',*(tip+V((16*cos(i),16*sin(i),5))),[(3,0),(15,14),(3,24)],7)
part('Lamp')
x,z=-6460,941
turn('walnut',x,z,76,[(182,0),(183,14),(173,29),(140,33),(131,42),(70,50),(65,84),(43,90),(26,142)])
turn('brass',x,z,76,[(27,141),(35,167),(26,195),(14,237),(13,1187),(33,1224),(28,1234),(21,1256),(23,1370)])
for h,r in [(115,139),(283,27),(1253,21),(1310,31)]:ring('brass',x,z,h,r,4)
turn('shade',x,z,0,[(276,1389),(278,1395),(166,1747),(164,1751)],144,.032)
for h,r in [(1391,281),(1747,168)]:ring('brass',x,z,h,r,6)
turn('brass',x,z,1747,[(17,0),(12,12),(21,31),(5,48)])
rod('brass',(x+70,z,1390),(x+70,z,1210),1.8)
turn('wood',x+70,z,1180,[(7,0),(11,13),(6,31)])
def book(edge,start,y,w,h,depth,cover,key,lean=0):
    def at(x,z,t):return (edge+x,start+z+lean*t/h,y+t)
    # Sewn page block, two projecting covers and one curved cloth spine
    def board(x0,x1,b,c,lo,hi,k):
        loft(k,[[at(x,z,t) for x,z in [(x0,b),(x1,b),(x1,c),(x0,c)]] for t in [lo,hi]],True)
    board(-depth+4,-6,3,w-3,4,h-4,'pages')
    for a in [0,w-3]:board(-depth,0,a,a+3,0,h,key)
    pts=[]
    for j in range(9):
        u=j/8
        for t in [0,h]:
            pts.append(at(6*sin(pi*u),w*u,t))
            spineUV.append(((cover%32+.02+.96*u)/32,1-(cover//32+.99-.98*t/h)/3))
    mesh('spines',pts,[(i,i+2,i+3,i+1) for i in range(0,16,2)])
def stack(x,z,y,count,wide=False):
    for i in range(count):
        k=['teal','berry','moss','rust','blue'][i%5]
        h=32+(i%3)*7
        a=x+sin(i*2)*17;b=z+cos(i*4)*15
        w=292-12*i;d=210+i*5
        if wide:w,d=d,w
        block('pages',a,b,y+h/2,w-7,d-9,h-6,2)
        for dy in [2,h-2]:block(k,a,b,y+dy,w,d,4,1)
        block(k,a,b-d/2,y+h/2,w,9,h,4)
        for s in [-1,1]:block('gold',a+s*(w/2-21),b-d/2-5,y+h/2,4,2,h-5,0)
        y+=h
part('Bookcase')
x,z=-6600,2780
block('ink',-6780,z,1140,28,1290,2060)
for sign in [-1,1]:
    b=z+sign*642
    block('walnut',x,b,1140,378,65,2070,6)
    for u in [-22,-10,0,10,22]:rod('rim',(-6413,b+u,198),(-6413,b+u,2128),6,8)
    for h in [232,2092]:
        block('rim',-6401,b,h,34,85,98,8)
        rod('brass',(-6387,b,h),(-6379,b,h),16,14,10)
for y,w in [(104,1363),(174,1345),(2150,1360),(2195,1420),(2223,1435)]:
    block('walnut',x,z,y,416,w,56,9)
for y in [150,196,2140,2175,2220]:
    block('rim',x,z,y,431,1394,13,5)
for i in range(32):block('wood',-6387,z-620+40*i,2176,22,21,35,3)
rng=random.Random(761)
keys=['wood','teal','berry','blue','rust','wood','ink','wood','teal','rust','ink','blue','moss','red','ink','berry']
bookIndex=0
for row in range(6):
    y=214+317*row
    block('walnut',x,z,y-18,395,1280,36,4)
    block('rim',x+198,z,y-22,8,1260,9)
    start,end=[(-587,559),(-230,583),(-580,165),(-579,560),(-584,150),(-570,-65)][row]
    a=z+start
    i=0
    while a<z+end-75:
        w=rng.randrange(29,64);h=rng.randrange(202,287)
        cover=bookIndex
        bookIndex+=1
        assert cover<96
        last=a+w>=z+end-75
        tilt=47 if last and row in [1,3,5] else 0
        book(-6420-rng.randrange(16,48),a,y,w,h,rng.randrange(172,252),cover,keys[cover%16],tilt)
        a+=w+rng.randrange(2,7);i+=1
    if row==5:stack(-6560,z+264,y,6)
    if row==1:stack(-6552,z-421,y,5)
    if row==2:
        turn('milk',-6570,z+382,y,[(45,0),(57,9),(61,39),(94,84),(88,113),(58,147),(48,151),(57,158),(52,166),(43,165),(40,147),(2,142)])
        for h,r in [(39,61),(106,90),(161,56)]:ring('blue',-6570,z+382,y+h,r,3)
        for i in range(15):
            a=tau*i/15
            rod('blue',(-6570+81*cos(a),z+382+81*sin(a),y+66),(-6570+95*cos(a),z+382+95*sin(a),y+88),6,6,2)
    if row==4:
        stack(-6550,z+362,y,2)
        turn('bottle',-6580,z+361,y+71,[(38,0),(55,27),(53,79),(26,120),(22,172),(29,176),(25,185),(18,184),(16,152),(1,100)])
# Trailing houseplant
turn('rust',-6600,3270,2251,[(82,0),(99,139),(111,143),(111,171),(93,173),(92,152),(1,151)])
for j in range(7):
    vine=[]
    for i in range(11):
        t=i/10
        a=V((-6600+min(1,t*3)*246+23*sin(i+j),3270-54*j+39*sin(i*.88+j*4),2404+sin(min(1,t*2)*pi)*89-max(0,t-.36)*(427+95*j)))
        vine.append(a)
        for s in [-1,1]:
            v=V((28,s*(23+17*cos(i)),11 if i<4 else -34))
            b=a+v*.56
            u=V((6,-s*12,-12))
            mesh('leaf',[a,b+u,a+v,b-u,b+V((10,0,0))],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)])
    line('moss',vine,1.8)
part('TV cabinet')
x,z=-2450,3100
for s in [-1,1]:
    for t in [-1,1]:leg(x+s*221,z+t*506,76,149)
block('walnut',x,z,445,542,1240,536,12)
for y,w in [(207,1255),(711,1280),(751,1310)]:
    block('rim',x,z,y,601,w,40,7)
for s in [-1,1]:
    b=z+s*296
    block('wood',-2734,b,456,36,572,446,7)
    block('walnut',-2756,b,456,19,471,361,8)
    for t in [-1,1]:
        block('rim',-2764,b+t*220,456,15,12,351)
        block('rim',-2764,b,456+t*169,15,440,12)
    rod('brass',(-2754,z+s*42,467),(-2793,z+s*42,467),14,18,21)
# Recessed cabinet fronts with carved fan inlays
for s in [-1,1]:
    b=3100+s*296
    for i in range(9):
        t=-1.12+.28*i
        r=129-18*abs(t)
        a=V((-2767,b,403))
        tip=V((-2767,b+sin(t)*r,433+cos(t)*r))
        edge=V((0,9*cos(t),-9*sin(t)))
        c=a.lerp(tip,.67)
        mesh('inlay',[a,c+edge,tip,c-edge,c+V((-6,0,0))],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)])
    rod('brass',(-2766,b,402),(-2774,b,402),15,16,12)
part('Television')
def profile(x,z,y,w,h,p=.46):
    return [(x,z+w*signed(cos(i*tau/64),p),y+h*signed(sin(i*tau/64),p)) for i in range(64)]
def collar(k,z,y,steps,p=.46):
    loft(k,[profile(x,z,y,w,h,p) for x,w,h in steps]+[profile(steps[0][0],z,y,steps[0][1],steps[0][2],p)])
# Taper the wooden shell behind a profiled escutcheon.
loft('walnut',[profile(x,3100,1098,w,h,.16) for x,w,h in [(-2720,419,304),(-2707,432,317),(-2364,432,317),(-2324,420,305),(-2232,339,246),(-2221,325,230)]],True)
collar('rim',3100,1098,[(-2714,433,318),(-2727,433,318),(-2738,422,307),(-2736,402,288),(-2713,402,287)],.14)
block('bakelite',-2722,3100,1098,33,814,580,14)
collar('bezel',3100,1098,[(-2733,409,295),(-2741,409,295),(-2741,405,291),(-2734,405,291)],.14)
# Convex CRT and stepped black rubber surround
collar('rim',3184,1109,[(-2732,312,253),(-2745,312,253),(-2767,300,240),(-2768,285,226),(-2734,285,226)],.40)
collar('bezel',3184,1109,[(-2767,302,243),(-2773,301,242),(-2773,296,237),(-2767,296,237)],.40)
collar('bakelite',3184,1109,[(-2762,297,238),(-2771,295,236),(-2776,281,220),(-2761,278,218)],.40)
loft('screen',[profile(-2769-38*(1-r*r),3184,1109,283*r,221*r,.40) for r in [1,.96,.90,.82,.71,.57,.42,.28,.14,.02]],True)
for y in [1248,1101]:
    for d,r,k in [(0,57,'bezel'),(9,51,'ink'),(28,37,'bakelite'),(42,31,'iron')]:
        rod(k,(-2737-d,2781,y),(-2754-d,2781,y),r,32)
    for j in range(30):
        t=tau*j/30
        rod('grille',(-2766,2781+37*cos(t),y+37*sin(t)),(-2786,2781+37*cos(t),y+37*sin(t)),2,6)
    for j in range(12):
        t=tau*j/12
        rod('milk',(-2740,2781+62*cos(t),y+62*sin(t)),(-2741,2781+69*cos(t),y+69*sin(t)),1.7,6)
    line('bezel',[(-2797,2781+j, y+.55*j) for j in [-24,24]],4)
    rod('brass',(-2797,2781,y),(-2801,2781,y),7,16)
block('grille',-2742,2781,921,9,137,191,4)
for j in range(20):block('ink',-2748,2781,835+9*j,6,132,5,1)
for j in range(8):block('grille',-2751,2725+16*j,921,3,2,175,0)
for j in range(5):block('bezel',-2746,2990+j*37,842,16,28,16,4)
block('grille',-2740,3339,841,9,121,23)
for j in range(5):
    block('bezel',-2747,3315+12*j,841,5,6,8+6*(2-abs(j-2)),1)
for sign in [-1,1]:
    for j in range(13):
        block('ink',-2560+14*j,3100+432*sign,1136,7,3,281,1)
    for j in [-1,1]:block('bakelite',-2470+sign*155,3100+j*295,781,86,114,22,5)
for y in [799,1409]:block('walnut',-2497,3100,y,443,865,22,6)
stack(-2510,3300,1426,3,True)
turn('bakelite',-2450,2950,1426,[(64,0),(61,25),(41,43),(16,48)])
for s in [-1,1]:
    a=V((-2450,2950+s*18,1460));v=V((23,s*221,380+26*s))
    rod('iron',a,a+.46*v,6);rod('steel',a+.46*v,a+v,3)
    rod('bakelite',a+v,a+1.022*v,7)
part('Mirror')
block('walnut',-2142,1610,1520,60,790,1000,27)
def veil(u,v):
    wave=sin(45*u+2*v)+.4*sin(78*u-v)
    return (-2210-41*v+wave*(14+18*v),1610+(u-.5)*(890+128*v),2072-1190*v-92*(2*u-1)**2+wave*13*v)
fabric('linen',veil,84,19)
for j in range(68):
    a=V(veil(j/67,1))
    rod('piping',a,a+V((-2,4,-68)),3,6,1.5)
line('sand',[veil(i/84,1) for i in range(85)],5)
part('Photos')
for k,z,y,w,h in [('photo',938,1860,335,417),('boy',1425,1590,365,365),('mother',1825,2020,288,288)]:
    # South wall, left of the door, facing into the room
    x=-6400+(z-938)*1.36
    block('walnut',x,296,y,w+82,12,h+82,3)
    block('pages',x,302,y,w+40,3,h+40)
    panel(k,[(x+w/2,305,y-h/2),(x-w/2,305,y-h/2),(x-w/2,305,y+h/2),(x+w/2,305,y+h/2)])
    for s in [-1,1]:
        block('brass',x+s*(w/2+26),303,y,5,3,h+53)
        block('brass',x,303,y+s*(h/2+26),w+53,3,5)
part('Drapes')
for wall,centers in [('north',[-5200,-3600]),('west',[1300,4300])]:
    def at(u,v,h):return (u,5650-v,h) if wall=='north' else (-6640+v,u,h)
    for center in centers:
        rod('brass',at(center-791,0,2465),at(center+791,0,2465),14,12)
        for s in [-1,1]:
            end=at(center+791*s,0,2465)
            turn('walnut',*end,[(12,-34),(34,-15),(37,0),(34,15),(11,34)],16)
            def curtain(u,v):
                ripple=sin(10*pi*u+.43*v)+.19*cos(19*pi*u-v)
                b=center+s*(527+(u-.5)*(425+95*v)-27*v)
                h=2428-v*2294+v*11*sin(23*u)
                return at(b,16+41*ripple+v*15,h)
            fabric('velour',curtain,44,12)
            for j in range(10):
                u=(j+.5)/10
                p=V(curtain(u,0));rod('brass',p,at(center+s*(527+(u-.5)*425),0,2478),6)
            for v in [.96,.972]:
                line('piping',[curtain(i/44,v) for i in range(45)],3)
# Plan coordinates in metres. Chair uses a local pivot at the floor.
album=bpy.data.images.load(str(dest/'Album.png'))
family=bpy.data.images.load(str(dest.parent/'DiningFurniture/MotherHouseMarthaAndEvan.png'))
for k in ('photo','rug','damask','mother','boy'):
    tree=palette[k].node_tree
    node=tree.nodes.new('ShaderNodeTexImage');node.image=family if k=='photo' else album
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
for k,filename in [('plaid','Tartan'),('spines','Bindings'),('velvet','Brocade')]:
    tree=palette[k].node_tree
    node=tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(dest/(filename+'.png')))
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
sets={'Room':[],'Chair':[]}
groups={}
for (name,k),(vs,fs,sm) in M.items():
    data=bpy.data.meshes.new(name+' '+k)
    data.from_pydata(vs,[],fs);data.materials.append(palette[k])
    for p,s in zip(data.polygons,sm):p.use_smooth=s
    if k not in ("spines","plaid"):
        bm=bmesh.new();bm.from_mesh(data)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
        if k not in ("rug","photo","boy","mother"):bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bm.to_mesh(data);bm.free()
    data.update()
    uv=data.uv_layers.new()
    for p in data.polygons:
        n=p.normal
        for j,i in enumerate(p.loop_indices):
            x,z,y=data.vertices[data.loops[i].vertex_index].co
            u,v=(x,z) if abs(n.z)>.65 else (z,y) if abs(n.x)>.65 else (x,y)
            if k in ('photo','rug','boy','mother'):
                u,v=[(0,0),(1,0),(1,1),(0,1)][j]
                if k!='photo':u,v=.006+.488*u+.5*(k=='boy'),.006+.488*v+.5*(k=='rug')
            if k=='damask':
                if name!='Martha':u+=3.91;v-=5.17 if abs(n.z)>.65 else .77
                else:v-=0 if abs(n.z)>.65 else .59
                u,v=.75+u*.37,.75+v*.37
            if k=='spines':u,v=spineUV[data.loops[i].vertex_index]
            if k=='plaid':u,v=throwUV[data.loops[i].vertex_index]
            if k=='velvet':u,v=u*1.6,v*1.6
            uv.data[i].uv=(u,v)
    ob=bpy.data.objects.new(name+' '+k,data)
    if name not in groups:
        groups[name]=bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(groups[name])
    groups[name].objects.link(ob)
    sets['Chair' if name=='Martha' else 'Room'].append(ob)
    if k in ('linen','red','velour','plaid','leaf'):
        mod=ob.modifiers.new('Fold thickness','SOLIDIFY');mod.thickness=.003
for key,objects in sets.items():
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(dest/(key+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
for o in sets['Chair']:
    o.location=(-5.87,1.615,.076);o.rotation_euler.z=radians(72)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/LivingRoom/MotherHouseLivingRoom.blend').resolve()))
(dest/'Finishes.json').write_text(json.dumps(dict(finishes=[m for m in finishes if palette[m['name'][6:]].users]),indent=2))
