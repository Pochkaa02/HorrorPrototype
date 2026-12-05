"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
dest=Path('Assets/Resources/Laundry').resolve()
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('Wash_'+key)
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
finish('enamel','e1d9ba',.55,.12)
finish('soap','ffffff',.25)
finish('dial','ffffff',.34)
finish('cotton','e6d9bc',.1)
finish('stripe','467478',.1)
finish('reed','a77644',.22)
finish('copper','885935',.45,.37)
finish('porcelain','d8cdb2',.43)
part('Westvale top loader')
x,z=-6490,-1570
for a in [-1,1]:
    for b in [-1,1]:turn('ink',x+a*262,z+b*277,79,[(30,0),(31,42)])
block('iron',x,z,128,583,616,43,9)
block('enamel',x,z,513,636,668,752,19)
block('porcelain',x+315,z,522,12,608,688,6)
block('enamel',x+322,z,520,8,600,681,4)
block('iron',x,z,892,637,668,9,4)
block('enamel',x,z,925,656,682,62,16)
block('ink',x+64,z,956,458,561,9,4)
block('enamel',x+64,z,965,450,551,16,7)
block('steel',x+273,z,974,28,177,10,5)
block('enamel',x-248,z,1025,135,670,186,21)
block('steel',x-181,z,1035,14,650,145,6)
panel('dial',[(x-173,z+i,1035+j) for i,j in [(-312,-65),(312,-65),(312,65),(-312,65)]])
for i,r in [(505,29),(775,29),(1230,44)]:
    Z=z+(i-768)*624/1536
    for a,b,R,k in [(0,9,r,'steel'),(9,36,r-4,'ink'),(36,40,r-9,'metal')]:
        rod(k,(x-172+a,Z,1035),(x-172+b,Z,1035),R,32)
    rod('ink',(x-131,Z,1035),(x-131,Z-9,1035+r*.56),2.6)
for Z in [z-264,z+264]:rod('steel',(x+327,Z,840),(x+331,Z,840),6)
clothData=json.loads(Path('ArtSource/Laundry/Cloth.json').read_text())
def sweep(k,pts,r,n=16):
    # Parallel transport of a circular section along the centreline.
    points=list(map(V,pts))
    rings=[]
    for j,p in enumerate(points):
        tangent=(points[min(len(points)-1,j+1)]-points[max(0,j-1)]).normalized()
        u=tangent.orthogonal().normalized() if j==0 else (u-tangent*u.dot(tangent)).normalized()
        v=tangent.cross(u)
        rings.append([p+r*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)])
    loft(k,rings,True)
clothUV={}
def cloth(key,k,fn,trim=None):
    n,m,points=clothData[key]
    vs=[V(fn(*p,(i//(m+1))/n,(i%(m+1))/m)) for i,p in enumerate(points)]
    fs=[(j,j+1,j+m+2,j+m+1) for j in range(n*(m+1)) if j%(m+1)<m]
    mesh(k,vs,fs)
    if trim:
        # Keep woven borders on the continuous cloth mesh, including both sides.
        code={'stripe':10,'cotton':14,'clay':18}[trim]
        clothUV[group,k]=[(i/n,code+j/m) for i in range(n+1) for j in range(m+1)]
part('Hand towel')
cloth('washer','cotton',lambda x,z,h,u,v:(-6490+x,-1570+z,975+h),'stripe')

part('Utility sink')
x,z=-6500,-582
for a in [-1,1]:
    for b in [-1,1]:
        rod('iron',(x+a*232,z+b*276,79),(x+a*215,z+b*265,683),16)
        turn('steel',x+a*232,z+b*276,79,[(23,0),(21,24)])
loft('porcelain',[oval(x,z,h,w,d,p=.24) for h,w,d in [(555,205,250),(574,224,271),(873,281,341),(886,297,357),(913,297,357),(923,263,317),(887,251,309),(600,204,240),(594,180,218)]],True)
turn('steel',x,z,595,[(47,0),(46,6)])
for j in range(8):turn('ink',x+28*cos(j*pi/4),z+28*sin(j*pi/4),601,[(5,0),(5,2)],10)
line('iron',[(x,z,555),(x,z,330),(x-40,z,290),(x-116,z,290),(x-164,z,352),(x-164,z,409),(-6850,z,409)],26)
for s in [-1,1]:
    Z=z+s*92
    line('copper',[(-6840,Z,118),(-6812,Z,151),(-6812,Z,960),(-6775,Z,960)],10)
    turn('steel',-6775,Z,920,[(22,0),(21,66),(12,76)])
    rod('steel',(-6775,Z-37,999),(-6775,Z+37,999),8)
    turn('red' if s<0 else 'blue',-6775,Z,1000,[(10,0),(10,12)])
rod('steel',(-6775,z-90,959),(-6775,z+90,959),14)
# One uninterrupted sweep with tangent continuity at both shoulders.
sweep('steel',[(-6775,z,951),(-6775,z,1010)]+[(-6665-110*cos(i*pi/48),z,1060+110*sin(i*pi/48)) for i in range(49)]+[(-6555,z,1029)],12.3,28)
turn('steel',-6775,z,953,[(26,0),(26,9),(23,12),(21,39),(18,46),(16,50),(16,65)],32)
ring('iron',-6775,z,1006,17,2)
turn('steel',-6555,z,1014,[(16,0),(20,3),(20,18),(17,24),(17,31),(13,36)])
turn('ink',-6555,z,1013,[(13,0),(13,2)])
for j in range(12):
    a=tau*j/12
    turn('metal',-6555+8*cos(a),z+8*sin(a),1012,[(1.4,0),(1.4,2)],8)

for s in [-1,1]:
    Z=z+s*92
    rod('steel',(-6815,Z,999),(-6735,Z,999),7)
    for a in range(4):
        turn('steel',-6775+36*sin(pi*a/2),Z+36*cos(pi*a/2),991,[(7,0),(10,7),(9,12),(5,15)],12)
    ring('iron',-6775,Z,934,25,3)
    ring('steel',-6775,Z,940,24,4)
for H in [1023,1037,1042]:ring('iron',-6555,z,H,19,1.6)
part('Folding counter')
for x in [-6020,-4520]:
    for z in [-475,-55]:
        block('sage',x,z,475,68,68,790,6)
        block('iron',x,z,103,71,71,46,4)
    block('sage',x,-265,285,54,429,62,4)
block('sage',-5270,-265,827,1530,462,117,6)
block('walnut',-5270,-265,902,1702,582,57,8)
for j in range(4):block('rim',-5270,-478+142*j,934,1692,140,14,4)
for x in [-5640,-4900]:
    block('sage',x,-505,830,702,27,103,5)
    line('brass',[(x-72,-510,832),(x-72,-549,830),(x+72,-549,830),(x+72,-510,832)],7)
part('Shelves')
for h in [1580,2090]:
    block('rim',-5270,-65,h,1730,289,41,5)
    for x in [-5920,-4620]:
        line('iron',[(x,65,h-288),(x,65,h-31),(x,-187,h-31)],11)
        rod('iron',(x,65,h-273),(x,-165,h-32),7)
def powder(x,z,h):
    block('wheat',x,z,h+120,161,105,240,4)
    for side in [-1,1]:
        block('pages',x,z+side*26,h+241,158,51,2,1)
        for j in range(8):
            block('teal',x+side*81,z,h+88+8*j,1,65-j%3*7,3,0)
    panel('soap',[(x+a,z-54,h+b) for a,b in [(-77,6),(77,6),(77,234),(-77,234)]])
def bottle(x,z,h,k,s,label):
    finish(label,'ffffff',.25)
    body=[(50,0),(61,3),(65,9),(66,17),(66,30),(63,35),(63,43),(66,48),(66,146),(65,160),(61,177),(52,191),(35,204),(27,216),(25,229),(28,232)]
    if label=='Bluing':
        body=[(44,0),(49,3),(54,8),(56,25),(54,34),(54,151),(55,155),(51,168),(37,178),(24,182),(18,198),(18,251)]
    if label=='Starch':
        body=[(47,0),(60,5),(66,11),(66,142),(61,163),(44,177),(23,184),(19,210),(19,233)]
    turn(k,x,z,h,[(r*s,a*s) for r,a in body],40)
    if label=='Bluing':
        turn('brass',x,z,h+245*s,[(21*s,0),(21*s,23*s),(15*s,27*s)],36,.03)
        ring('teal',x,z,h+233*s,18*s,2*s)
    else:turn('red' if k=='enamel' else 'ink',x,z,h+228*s,[(r*s,y*s) for r,y in [(31,0),(32,6),(29,8),(31,12),(31,37),(28,40)]],64,.048)
    radius=55 if label=='Bluing' else 67
    for y in [48,149]:ring('milk',x,z,h+y*s,(radius-1)*s,1.75*s)
    for j in range(24):
        pts=[]
        for a,t in [(j,52),(j+1,52),(j+1,145),(j,145)]:
            a=(a/24-.5)*2.16
            pts.append((x+radius*s*sin(a),z-radius*s*cos(a),h+s*t))
        panel(label,pts)
    if label=='Bleach':
        curve=[(43,193),(75,191),(93,179),(99,158),(99,123),(93,111),(64,101)]
        sweep(k,[(x+a*s,z,h+b*s) for a,b in curve],11*s)
    if label=='Starch':
        turn('ink',x,z,h+254*s,[(21*s,0),(21*s,20*s),(14*s,25*s),(14*s,43*s)])
        block('red',x,z,h+299*s,87*s,32*s,26*s,6)
        rod('milk',(x-38*s,z,h+299*s),(x-51*s,z,h+299*s),10*s)
for i,(k,label) in enumerate([('teal','Bluing'),('enamel','Bleach'),('sage','Starch')]):
    bottle(-5910+183*i,-86,1601,k,[.91,1.13,.78][i],label)
for i in range(2):powder(-5260+i*172,-110,1601)
powder(-5770,-154,941)
# Layered terry cloth. Each towel has a rolled fold, open ends and bound hems.
finish('ochre','d69946',.12)
finish('clay','b85832',.12)
finish('olive','808350',.1)
finish('flax','e1cda7',.09)
part('Folded terry')
for stack,(height,X,Z,colors) in enumerate([(1601,-4815,-78,['olive','clay','flax','stripe']),(941,-4775,-274,['olive','ochre','clay','flax']),(2111,-5630,-71,['olive','flax','clay'])]):
    for j,k in enumerate(colors):
        def fold(x,z,y,u,v):
            # Compensate for terry pile on the two compressed layers.
            a=.061*sin(5*j+stack*3)
            b=max(0,min(1,(v-.42)/.16))
            dx=x*(.91+.06*cos(stack*4+j))+12*sin(5*j+stack)
            dz=(z-13)*(-1 if j%3!=1 else 1)*(.83 if stack!=1 else 1.13)
            heightOffset=(y-8)*.57+14*b+3*sin(10*u+stack+j)+3*sin(7*v+j)
            return X+dx*cos(a)-dz*sin(a),Z+dz*cos(a)+dx*sin(a),height+8+j*47+heightOffset
        cloth('fold'+str((stack+j)%4),k,fold)

def basket(x,z,h,s):
    def pt(a,v,r=0):
        return x+s*(246+46*v+r)*signed(cos(a),.69),z+s*(156+36*v+r)*signed(sin(a),.69),h+s*v*362
    for i in range(48):
        a=tau*i/48
        rod('reed',pt(a,0),pt(a,1),6*s,6)
    for j in range(22):
        v=j/21
        pts=[pt(i*tau/96,v,5*cos(i*pi/2+j*pi)) for i in range(97)]
        line('reed' if j%4 else 'sand',pts,7*s)
    for v in [0,1]:line('rim',[pt(i*tau/64,v) for i in range(65)],13*s)
    for i,k in enumerate(['berry','stripe','cotton','olive']):
        cloth('fold'+str(i),k,lambda a,b,c,u,v:(x+s*(a*1.18+26*sin(i)),z+s*(b*1.13-14),h+s*(219+43*i+c+21*sin(7*u+i)+11*cos(12*v))))
    for a in [0,pi]:
        X,Z,Y=pt(a,1)
        line('rim',[(X,Z+83*s*cos(i*pi/14),Y+70*s*sin(i*pi/14)) for i in range(15)],10*s)
part('Willow hampers')
basket(-5560,-298,84,1)
basket(-4800,-62,2116,.66)
part('Folding stool')
for s in [-1,1]:
    for d in [-1,1]:
        X=-4800+d*(150+s*14)
        foot=(X+d*12,-394+s*163,81)
        top=(X-d*5,-394-s*127,535)
        rod('teal',foot,top,15,20)
        rod('ink',foot,V(foot).lerp(V(top),.082),18,16)
        rod('steel',V(foot).lerp(V(top),.082),V(foot).lerp(V(top),.096),17,16)
        block('iron',X-d*5,-394-s*127,527,30,50,52,7)
        rod('metal',(X-d*25,-394-s*127,523),(X+d*15,-394-s*127,523),8,16)
    for h in [194,465]:
        Z=-394+s*(163-290*(h-81)/454)
        rod('teal',(-4800-150-s*14,Z,h),(-4800+150+s*14,Z,h),11,16)
for d in [-1,1]:
    X=-4800+150*d
    for w,r,k in [(37,20,'ink'),(40,17,'steel'),(45,11,'brass')]:
        rod(k,(X-w*d,-394,336),(X+w*d,-394,336),r,20)
    block('walnut',X,-394,546,46,345,38,6)
    rod('steel',(X+16*d,-494,508),(X+22*d,-360,452),6)
    rod('steel',(X+22*d,-360,452),(X+15*d,-305,475),6)
    rod('brass',(X+18*d,-360,452),(X+32*d,-360,452),9)
for i in range(5):
    Z=-534+i*70
    block('rim',-4800,Z,578,405,66,31,8)
    for d in [-1,1]:
        X=-4800+d*150
        turn('iron',X,Z,593,[(5,0),(5,1.2),(3,1.6)],12)
        block('metal',X,Z,595,6,1,.3,0)

part('Laundry rail')
for x in [-5930,-4610]:
    rod('steel',(x,-178,1550),(x,-178,1480),8)
rod('iron',(-5930,-178,1480),(-4610,-178,1480),9)
# Curved wooden shoulders and a bent wire hook.
part('Loose hanger')
cx=-5070
hook=[(cx+21*cos(i*pi/20),-178,1481+21*sin(i*pi/20)) for i in range(25)]
line('metal',hook+[(cx-11,-178,1453),(cx,-178,1447),(cx,-178,1426)],2.5)
for s in [-1,1]:
    section=[]
    for dx,h,t,d in [(0,1424,18,10),(33,1418,15,9),(90,1390,12,10),(142,1371,13,11),(183,1348,14,14),(194,1334,8,10),(196,1331,3,4)]:
        section.append([(cx+s*dx,-178+d*cos(a*pi/6),h+t*sin(a*pi/6)) for a in range(12)])
    loft('oak',section,True)
rod('rim',(cx-185,-178,1331),(cx+185,-178,1331),6,12)
part('Clothes pegs')
for j,(x,angle) in enumerate([(-5862,-.07),(-5829,-.15),(-5790,.09),(-5725,-.22),(-5661,.08),(-5627,.17),(-5496,-.1),(-5463,.09)]):
    def peg(a,b,h):
        return x+a*cos(angle)+h*sin(angle),-178+b,1480+h*cos(angle)-a*sin(angle)
    for s in [-1,1]:
        rings=[]
        for h,b,w in [(-58,13,3),(-55,13,5),(-25,6,4),(-17,6,5),(-10,7,4),(0,13,4),(9,6,4),(12,5,2)]:
            rings.append([peg(a,s*(b+d),h) for a,d in [(-5,-w+1),(-4,-w),(4,-w),(5,-w+1),(5,w-1),(4,w),(-4,w),(-5,w-1)]])
        loft('oak' if j%3 else 'sand',rings,True)
    sweep('iron',[peg(i/4-6,5*cos(i*pi/6),-18+5*sin(i*pi/6)) for i in range(49)],.89,6)
    for s in [-1,1]:sweep('iron',[peg(6*s,0,-18),peg(6*s,12*s,-29),peg(0,13*s,-30)],.85,6)

part('Enamel basin')
finish('basin','39716e',.58,.16)
finish('cream','e8dfc1',.55,.04)
x,z=-5290,-287
profile=[(94,941),(105,941),(106,944),(117,946),(124,949),(131,957),(141,971),(155,1002),(168,1036),(174,1054),(180,1057),(187,1059),(189,1062),(189,1065),(185,1069)]
def lathe(k,profile):
    loft(k,[oval(x,z,h,r,r,72,1) for r,h in profile])
lathe('basin',profile)
lathe('cream',[(185,1069),(180,1069),(174,1066),(171,1062),(169,1054),(163,1037),(150,1003),(136,973),(122,957),(107,953),(1,953)])
ring('ink',x,z,1065,185,4.7)
ring('cream',x,z,1046,172,1.7)
part('Dish cloth')
def basin(a,b,h,u,v):
    # Preserve clearance along the flared inner wall and rolled lip.
    d=hypot(a,b)
    H=max(22,h*.85+36)
    radius=min(d,105+.41*H)
    return -5290+a*radius/max(.01,d),-287+b*radius/max(.01,d),941+H
cloth('basin','flax',basin,'clay')

part('Washstand fittings')
for X in [-5980,-4550]:
    for Z in [-482,-196]:
        turn('iron',X,Z,940,[(6,0),(6,2)],16)
for X in [-5940,-5700,-5450,-4970,-4710,-4570]:
    turn('iron',X,-135,1600,[(4,0),(4,2)],12)
part('Peg rail')
block('walnut',-4146,-746,1870,52,1210,135,5)
for i in range(5):
    z=-1234+i*241
    rod('metal',(-4165,z,1858),(-4248,z,1905),13,14)
    turn('rim',-4248,z,1895,[(13,0),(22,15),(11,30)])
part('Looped towels')
for j,k in enumerate(['stripe','cotton']):
    cloth('peg'+str(j),k,lambda x,z,h,u,v:(-4230+x,-511-j*482+z*.91,1912+h),'cotton' if j==0 else 'stripe')

part('Sconce')
rod('iron',(-5320,95,2435),(-5320,24,2435),98,32)
line('iron',[(-5320,24,2435),(-5320,-460,2435),(-5320,-460,2351)],15)
turn('teal',-5320,-460,2300,[(199,0),(199,10),(151,38),(89,78),(52,86),(36,97)])
turn('lamp',-5320,-460,2273,[(14,0),(68,11),(116,29),(122,41)])
part('Hanging linen')
cloth('hamper','cotton',lambda x,z,h,u,v:(-5620+x,-317+z,480+h*.86),'stripe')

part('Machine trim')
for Z in [-1842,-1298]:
    rod('steel',(-6149,Z,226),(-6161,Z,226),5)
    rod('steel',(-6761,Z,965),(-6684,Z,965),8)
for j in range(5):block('iron',-6162,-1357,267+12*j,3,101,4,1)
block('steel',-6161,-1357,787,4,112,35)
block('teal',-6158,-1357,787,3,103,27)
for j in range(5):block('milk',-6155,-1382+j*11,787,2,5,12,0)
part('Drawer beading')
for x in [-5640,-4900]:
    for s in [-1,1]:
        block('sage',x,-520,830+s*42,677,9,9,3)
        block('sage',x+s*335,-520,830,9,9,89,3)
        rod('brass',(x+s*72,-520,832),(x+s*72,-527,832),13)
        rod('ink',(x+s*321,-519,830),(x+s*321,-522,830),4)
part('Porcelain outlet')
finish('ivory','cbb488',.24)
block('ivory',-6595,-2086,1250,94,24,148,9)
for h in [1219,1281]:
    rod('milk',(-6595,-2076,h),(-6595,-2066,h),27,24)
    for s in [-1,1]:block('ink',-6595+8*s,-2065,h,3,3,13,1)
    rod('ink',(-6595,-2068,h-13),(-6595,-2062,h-13),3)
for h in [1190,1310]:rod('steel',(-6595,-2076,h),(-6595,-2071,h),4)
rod('ink',(-6595,-2069,1219),(-6595,-2031,1219),24,24,17)
for i in range(6):rod('iron',(-6595,-2034+4*i,1219),(-6595,-2031+4*i,1219),12-i*.7)
def cable(k,points,r):
    for j in range(0,len(points)-1,3):
        a,b,c,d=map(V,points[j:j+4])
        line(k,[(1-u)**3*a+3*u*(1-u)**2*b+3*u*u*(1-u)*c+u**3*d for u in (i/20 for i in range(21))],r)
cable('ink',[(-6595,-2014,1219),(-6595,-1947,1219),(-6490,-1930,705),(-6590,-1956,671),(-6830,-2017,590),(-6777,-1943,913),(-6745,-1886,928)],6)
part('Washer hoses')
for i,k in enumerate(['blue','red']):
    x=-6400+i*139
    rod('copper',(x,-2114,1110),(x,-2013,1110),16,20)
    rod('brass',(x,-2096,1110),(x,-2087,1110),36,22)
    turn('brass',x,-2030,1094,[(19,0),(22,22),(10,46)])
    rod(k,(x-30,-2030,1141),(x+30,-2030,1141),7)
    turn('steel',x,-2030,1055,[(22,0),(23,35),(19,43)],8)
    cable('iron',[(x,-2030,1056),(x,-2030,810),(x-130,-2001,782),(x-95,-1890,730)],13)
part('Machine plate')
finish('rating','ffffff',.32)
block('steel',-6161,-1370,663,5,137,82,2)
panel('rating',[(-6157,-1370+a,663+b) for a,b in [(-65,-38),(65,-38),(65,38),(-65,38)]])
part('Striped sock')
def stocking(a,b,h,u,v):
    angle=1.48*max(0,min(1,(v-.32)/.32))
    w=(u-.5)*(51+8*sin(pi*v))*min(1,.24+sqrt(10*(1-v)))
    return (-6270+min(.49,v)*195+19*sin(angle)-w*sin(angle)+.07*a,
            -2013+max(v-.49,0)*160-19*cos(angle)+w*cos(angle)+.04*(b-120),87+.21*(h-40))
cloth('sock','red',stocking)
for v in [.025,.11,.79]:
    sweep('milk',[V(stocking(0,120,65,j/13,v))+V((4,0,3)) for j in range(14)],2)

part('Cross mount')
rod('iron',(-5570,-2115,1640),(-5570,-2066,1640),5)
rod('brass',(-5570,-2067,1640),(-5570,-2062,1640),9)
part('Votive cross')
block('walnut',-5570,-2082,1508,39,32,300,5)
block('walnut',-5570,-2082,1554,183,32,39,5)
block('brass',-5570,-2064,1508,9,4,274,2)
block('brass',-5570,-2064,1554,155,4,10,2)
rod('brass',(-5570,-2064,1554),(-5570,-2057,1554),16,22)
part('Salt threshold')
finish('salt','f4efe2',.16)
def ridge(u,v):
    return -5290+u*932,-1989+11*sin(13*u)+6*sin(57*u)+(v-.5)*(43+15*sin(31*u)),81+(6+3*sin(19*u)+random.random()*4)*sin(v*pi)
fabric('salt',ridge,115,8)
for i in range(1420):
    t=random.random();x,z,h=ridge(t,random.random())
    z+=random.gauss(0,24 if i%6 else 56)
    if z<-2089 or z>-1850:continue
    h=81+random.random()*1.7
    r=random.uniform(1,4)
    mesh('salt',[(x-r,z,h),(x+r,z,h),(x,z+r,h),(x,z-r,h),(x+r*.3,z,h+r)],[(0,3,4),(3,1,4),(1,2,4),(2,0,4)],False)
part('Octagon floor')
finish('octagon','ffffff',.28)
# One millimetre above the collision surface, below cleaning decals.
panel('octagon',[(-6850,-2100,80),(-4100,-2100,80),(-4100,100,80),(-6850,100,80)])
part('Splashback')
block('sage',-5270,90,1214,1700,14,562)
for i in range(12):
    for j in range(4):
        block('porcelain' if (i+j)%5 else 'enamel',-6040+i*140,78,1009+j*139,137,16,136,3)
part('Scrub brush')
block('oak',-5650,-416,978,163,61,27,13)
for i in range(14):
    for j in range(5):rod('reed',(-5720+i*11,-439+j*11,942),(-5720+i*11,-439+j*11,968),4,6)
textures={'rating':'Laundry/Rating.png','octagon':'Laundry/Octagon.jpg','dial':'Laundry/Dial.png','soap':'Laundry/Soap.png','walnut':'Laundry/Ash.png','rim':'Laundry/Ash.png','stripe':'HallMaterials/RugWeave.png','cotton':'HallMaterials/RugWeave.png'}
for k in ['Bluing','Bleach','Starch']:textures[k]='Laundry/'+k+'.png'
for k,path in textures.items():
    tree=palette[k].node_tree
    node=tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(dest.parent/path))
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    mix=tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
    mix.inputs[1].default_value=palette[k].diffuse_color
    tree.links.new(node.outputs['Color'],mix.inputs[2]);tree.links.new(mix.outputs[0],bs.inputs[0])
sets={'Room':[]}
groups={}
for (name,k),(vs,fs,sm) in M.items():
    data=bpy.data.meshes.new(name+' '+k)
    data.from_pydata(vs,[],fs);data.materials.append(palette[k])
    for p,s in zip(data.polygons,sm):p.use_smooth=s
    if (name,k) not in clothUV and k not in ("dial","soap","octagon","rating","Bluing","Starch","Bleach"):
        bm=bmesh.new();bm.from_mesh(data)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
        if name not in ("Hand towel","Peg rail","Folded terry","Hanging linen","Enamel basin"):bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bm.to_mesh(data);bm.free()
    data.update()
    uv=data.uv_layers.new()
    for p in data.polygons:
        n=p.normal
        for j,i in enumerate(p.loop_indices):
            x,z,y=data.vertices[data.loops[i].vertex_index].co
            u,v=(x,z) if abs(n.z)>.65 else (z,y) if abs(n.x)>.65 else (x,y)
            if k in ('dial','soap','octagon','rating'):
                u,v=[(0,0),(1,0),(1,1),(0,1)][j]
            if k in ('Bluing','Bleach','Starch'):
                u=(p.index+int(j in (1,2)))/24
                v=int(j>=2)
            if k in ('stripe','cotton'):u,v=u*3,v*3
            if k in ('rim','walnut'):
                u,v=u*.84,v*1.24+(.35*sin(43*y) if abs(n.z)>.65 else 0)
            if (name,k) in clothUV:u,v=clothUV[name,k][data.loops[i].vertex_index]
            uv.data[i].uv=(u,v)
    ob=bpy.data.objects.new(name+' '+k,data)
    if name not in groups:
        groups[name]=bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(groups[name])
    groups[name].objects.link(ob)
    if (name,k) in clothUV or (name=='Striped sock' and k=='red'):
        if k in ('cotton','stripe','flax') and len(vs)>650:
            smooth=ob.modifiers.new('Relax weave','SMOOTH')
            smooth.factor=.61;smooth.iterations=3
        mod=ob.modifiers.new('Backing','SOLIDIFY');mod.thickness=.005;mod.offset=0
    if name=='Folded terry':
        mod=ob.modifiers.new('Relax folds','SMOOTH');mod.factor=.41;mod.iterations=2
    if name=='Folded terry' or (name=='Willow hampers' and k in ('berry','stripe','cotton','olive')):
        mod=ob.modifiers.new('Terry layers','SOLIDIFY')
        mod.thickness=.019;mod.offset=0
        edge=ob.modifiers.new('Rounded bindings','BEVEL')
        edge.width=.003;edge.segments=2;edge.use_clamp_overlap=False;edge.angle_limit=.93

    sets['Room'].append(ob)
for key,objects in sets.items():
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(dest/(key+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/Laundry/MotherHouseLaundry.blend').resolve()))
(dest/'Finishes.json').write_text(json.dumps(dict(finishes=[m for m in finishes if palette[m['name'][5:]].users]),indent=2))
