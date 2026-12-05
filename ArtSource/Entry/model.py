"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
dest=Path('ArtSource/Entry').resolve()
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('CedarEntry'+key)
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
finish('bronze','604331',.57,.69)
finish('patina','413d32',.45,.61)
finish('old brass','b58950',.59,.68)
finish('walnut','643922',.39)
finish('moulding','815334',.43)
finish('leather','563425',.31)
finish('wax','ae8353',.13)
finish('sole','271e18',.18)
finish('clay','b05f3a',.19)
finish('peat','38271c',.02)
finish('dry','b78245',.1)
finish('bark','674626',.08)
finish('frost','6b8193',.55)
finish('reed','bc8c54',.04)
finish('coir','896140',.08)
finish('kraft','a47a4f',.13)
finish('tape','c59966',.39)
finish('unlit','5e5a47',.61)
finish('opal','ffda9a',.58,0,1,.62)
def ellipse(k,x,z,y,levels,n=36):
    loft(k,[[(x+dx+rx*cos(i*tau/n),z+dz+rz*sin(i*tau/n),y+h) for i in range(n)] for h,rx,rz,dx,dz in levels],True)
def spindle(k,x,z,y,profile,n=32):
    loft(k,[[(x+radius*cos(tau*j/n),z+d,y-radius*sin(tau*j/n)) for j in range(n)] for d,radius in profile],True)
def bolt(x,z,y):
    spindle('old brass',x,z,y,[(-3,2),(-2,4),(1,4)],12)
    rod('ink',(x-2,z-3,y-1),(x+2,z-3,y+1),.55,5)
def frame(k,x,z,y,w,h,section):
    loft(k,[[(x+i*(w/2+u),z+depth,y+j*(h/2+u)) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for u,depth in section])
# The leaf keeps its own centre pivot and both locking faces.
part('Door | walnut and misted panes')
for x in (-392,392):block('walnut',x,0,0,116,50,2020,3)
for y,h in [(-922,176),(199,156),(895,230)]:block('walnut',0,0,y,668,49,h,2)
block('walnut',0,0,-356.5,56,49,955)
for x in [-181,181]:
    block('walnut',x,0,-356.5,306,25,955)
    for side in [-1,1]:
        frame('moulding',x,0,-356.5,262,911,[(u,d*side) for u,d in [(0,12),(5,18),(11,19),(14,23),(18,25),(21,24),(25,20),(27,20),(27,11)]])
        frame('walnut',x,0,-356.5,205,854,[(u,d*side) for u,d in [(0,12),(0,19),(4,20),(9,18),(22,12)]])
for x in [-112,112]:block('walnut',x,0,528.5,25,48,503)
for x,w in [(-223,210),(0,199),(223,210)]:
    block('frost',x,0,528.5,w+3,9,504)
    for s in [-1,1]:
        frame('moulding',x,0,528.5,w-26,475,[(u,d*s) for u,d in [(0,4),(1,11),(9,20),(12,22),(16,22),(17,4)]])
for s in [-1,1]:
    for y in [-45,105]:
        spindle('bronze',380,0,y,[(s*d,r) for d,r in [(24,38),(30,38),(34,34),(36,30)]])
        spindle('old brass',380,0,y,[(s*d,r) for d,r in [(35,28),(39,27),(40,22)]])
    spindle('old brass',380,0,-45,[(s*d,r) for d,r in [(38,19),(43,20),(48,13),(59,14),(64,23),(71,29),(80,32),(87,29),(93,20),(96,6)]])
    spindle('bronze',380,0,105,[(s*39,15),(s*45,14)])
    block('ink',380,s*46,105,4,2,18,1)
    for h in [-760,0,760]:
        rod('patina',(-450,22*s,h-57),(-450,22*s,h+57),7)
part('Porch | fluted casing')
for x in [-1508,-292]:
    block('walnut',x,-4654,1157,107,65,2164,4)
    for u in [-38,-26,24,37]:rod('moulding',(x+u,-4686,92),(x+u,-4686,2239),6)
    block('moulding',x,-4659,182,126,80,214,3)
for y,w,h,d in [(2270,1350,91,84),(2329,1390,27,107),(2354,1426,26,124)]:
    block('walnut',-900,-4656,y,w,d,h,4)
part('Porch | doorbell')
block('bronze',-153,-4652,1175,65,25,144,12)
for y in [1120,1230]:bolt(-153,-4666,y)
spindle('old brass',-153,-4662,1175,[(-15,17),(-13,22),(-6,24),(0,24)])
spindle('milk',-153,-4675,1175,[(-8,10),(-5,14),(0,14)])
for x,on in [(-1850,False),(80,True)]:
    part('Porch | '+('burning lantern' if on else 'cold lantern'))
    z=-4815
    block('patina',x,-4660,1850,102,35,287,14)
    for y in [1752,1948]:rod('bronze',(x,z,y),(x,-4658,y),13)
    turn('bronze',x,z,1850,[(11,-211),(24,-197),(21,-185),(39,-177),(83,-158),(99,-155),(102,-146),(92,-136),(83,-132)],8)
    turn('lamp' if on else 'unlit',x,z,1850,[(78,-135),(78,127)],96,.026)
    for i in range(8):
        t=tau*i/8
        rod('patina',(x+82*cos(t),z+82*sin(t),1716),(x+82*cos(t),z+82*sin(t),1980),5,8)
    for h in [-130,-112,108,126]:
        turn('bronze',x,z,1850+h,[(89,-4),(90,0),(89,4)],8)
    turn('patina',x,z,1850,[(109,124),(112,132),(104,140),(86,141),(57,161),(28,187),(20,191)],8)
    turn('old brass',x,z,1850,[(21,189),(24,193),(21,197),(12,200),(15,211),(11,221),(2,230)])
    for h in [1701,1985]:ring('old brass',x,z,h,99 if h==1701 else 107,2)
part('Porch | bound coir')
block('sole',-900,-5030,80,934,586,12,5)
block('coir',-900,-5030,90,926,580,13,6)
for i in range(73):
    z=-5313+i*7.85
    rod('reed' if i%2 else 'coir',(-1357,z,96),(-443,z,96),3.6,6)
for s in [-1,1]:
    for i in [0,10,25]:
        block('bark',-900+s*(449-i),-5030,100,6,557,2,1)
        block('bark',-900,-5030+s*(274-i),100,900,6,2,1)
for i in range(360):
    x=random.uniform(-1340,-460);z=random.uniform(-5300,-4760)
    rod(random.choice(['reed','dry','bark']),(x,z,99),(x+random.uniform(-6,6),z+2,random.uniform(100,103)),.9,4)
part('Porch | earthenware planter')
x,z=-1730,-5100
turn('clay',x,z,74,[(95,0),(110,4),(111,15),(157,224),(164,229),(170,232),(171,272),(169,279),(159,284),(150,280),(147,267),(142,230),(100,30),(2,30)],52)
for y,r in [(304,165),(340,171),(350,167)]:ring('dry',x,z,y,r,2)
turn('peat',x,z,74,[(142,230),(146,247),(100,258),(10,252)])
def leaf(a,b,width,k):
    u=V(b)-V(a)
    v=u.cross(V((0,0,1))).normalized()*width
    rows=[]
    for i in range(9):
        t=i/8
        c=V(a)+u*t+V((0,0,sin(t*pi)*width*.57))
        edge=v*sin(pi*t)**.75*(1+.14*(i%2))
        rows.extend([c-edge,c+V((0,0,width*.19*sin(pi*t))),c+edge])
    faces=[(j,j+1,j+4,j+3) for j in range(24) if j%3!=2]
    mesh(k,rows,faces)
for j in range(17):
    t=j*2.4
    u=V((cos(t),sin(t),0))
    a=V((x,z,320))+u*random.uniform(20,85)
    b=a+u*random.uniform(50,165)+V((0,0,random.uniform(230,490)))
    mid=a.lerp(b,.62)+V((0,0,35))
    line('bark',[a,mid,b],2.6)
    for i in range(4):
        c=a.lerp(mid,.32+.21*i)
        leaf(c,c+u*(78*(-1)**i)+V((25,14,-48)),18,'dry' if i%2 else 'leaf')
    for i in range(8):
        tip=b+V((31*cos(i*2.4),31*sin(i*2.4),random.uniform(16,47)))
        rod('bark',b,tip,1.1,5)
        turn(random.choice(['dry','bark','rust']),*tip,[(3,-4),(13,4),(10,10),(3,12)],7,.15)
part('Porch | windblown leaves')
for j in range(38):
    x=random.choice([random.uniform(-1940,-1440),random.uniform(-340,1280)])
    z=random.uniform(-6400,-4910)
    a=V((x,z,76));t=random.random()*tau
    u=V((cos(t),sin(t),0))
    leaf(a,a+u*random.uniform(60,120),random.uniform(17,33),random.choice(['rust','dry','bark']))
    rod('bark',a-u*20,a,1.6,5)
part('Hall | opal pendant')
x,z=-880,-3610
turn('bronze',x,z,2790,[(10,-58),(25,-44),(35,-26),(77,-17),(85,-9),(84,0)])
rod('patina',(x,z,2738),(x,z,2545),5)
for j in range(6):
    t=j*pi/2
    line('old brass',[(x+13*cos(t)*cos(i*pi/8),z+13*sin(t)*cos(i*pi/8),2720-j*30+21*sin(i*pi/8)) for i in range(17)],2.6)
turn('bronze',x,z,2530,[(54,-16),(59,-8),(36,8),(24,21),(21,37)])
turn('opal',x,z,2517,[(6,-163),(38,-153),(78,-136),(136,-84),(164,-38),(165,-23),(151,-12),(104,-4),(59,0),(34,2)],128,.036)
turn('old brass',x,z,2353,[(4,-17),(14,-10),(18,2),(33,8),(35,14)])
part('Hall | taped cartons')
for x,z,y,w,d,h in [(2480,-2390,76,560,412,351),(2460,-2380,427,440,366,295)]:
    block('kraft',x,z,y+h/2,w,d,h,5)
    for s in [-1,1]:
        block('kraft',x,z+s*d/4,y+h-2,w-3,d/2-3,5,1)
        block('tape',x+s*w/2,z,y+h-52,3,60,108,1)
    block('tape',x,z,y+h+1,w,60,2,.7)
    block('wax',x-w/2-1,z+91,y+h*.52,2,97,66,1)
    for i in range(7):block('bark',x-w/2-2.4,z+91,y+h*.52+18-i*6,1,random.uniform(25,68),2,0)
    for u in [-1,1]:
        block('bark',x,z+d/2+1,y+h*.58+u*6,102,2,8)
for s in [-1,1]:
    part('Hall | '+('left' if s<0 else 'right')+' boot')
    x,z,y=-1735,-2920+s*79,567
    # Heel, welt, shaped forefoot, instep and padded shaft
    ellipse('sole',x,z,y,[(0,51,54,-96,0),(19,54,57,-95,0)])
    ellipse('sole',x,z,y,[(3,91,60,62,0),(18,99,65,57,0)])
    ellipse('sole',x,z,y,[(16,149,59,0,0),(24,154,65,0,0),(36,151,63,0,0)])
    ellipse('coir',x,z,y,[(34,152,65,0,0),(40,151,64,0,0)])
    ellipse('leather',x,z,y,[(38,148,62,0,0),(57,149,61,0,0),(74,137,58,-7,0),(88,115,56,-22,0),(112,85,57,-53,0),(139,74,59,-62,0),(155,72,57,-65,0),(170,73,59,-64,0),(203,71,61,-69,0),(218,75,63,-71,0),(221,67,55,-71,0),(177,60,49,-71,0)])
    ellipse('sole',x,z,y,[(175,60,50,-71,0),(202,65,53,-71,0)])
    for h in [207,212,217]:
        ellipse('bark',x,z,y,[(h,76,64,-71,0),(h+4,76,64,-71,0),(h+4,68,56,-71,0),(h,68,56,-71,0)])
    for i in range(11):
        u=x+42+i*10
        block('ink',u,z,y+7,6,92,10)
    for i in range(48):
        t=tau*i/48
        rod('wax',(x+152*cos(t),z+65*sin(t),y+38),(x+152*cos(t+.072),z+65*sin(t+.072),y+38),1.1,5)
    laces=[(88,91),(58,106),(32,123),(15,143),(10,165),(7,186)]
    for sign in [-1,1]:
        for i,(u,h) in enumerate(laces):
            a=V((x+u,z+sign*22,y+h))
            rod('old brass',a-V((13,0,9)),a,6,12)
            if i+1<len(laces):
                v,j=laces[i+1]
                b=V((x+v,z-sign*22,y+j))
                line('wax',[a,a.lerp(b,.5)+V((7,0,6+sign*2)),b],2.4)
        line('wax',[(x+8,z+sign*22,y+186),(x+22,z,y+196),(x+26,z+sign*42,y+198),(x+28,z+sign*54,y+182),(x+23,z,y+190),(x+26,z+sign*60,y+133)],2.4)
        line('coir',[(x-130,z+sign*30,y+48),(x-106,z+sign*51,y+94),(x-90,z+sign*57,y+151),(x-106,z+sign*54,y+207)],1.5)
part('Hall | jamb and interior casing')
for x in [-1460,-340]:
    block('walnut',x,-4530,1154,38,269,2158,3)
for x in [-1502,-298]:
    block('walnut',x,-4395,1154,112,65,2158,5)
    for u in [-42,-30,30,42]:rod('moulding',(x+u,-4364,88),(x+u,-4364,2230),6)
    block('moulding',x,-4390,170,122,84,186,4)
block('walnut',-900,-4530,2250,1160,258,49)
for y,w,h,d in [(2270,1340,89,71),(2325,1370,24,89),(2347,1416,24,119)]:block('walnut',-900,-4394,y,w,d,h,3)
block('patina',-900,-4540,79,1080,214,9,2)
finish('twill','415362',.12)
finish('binding','697780',.14)
finish('cotton','afa48c',.12)
finish('wool','803d31',.09)
finish('stripe','c29a6e',.1)
part('Hall | indigo chore jacket')
# The back faces into the hall. Weight pulls one shoulder lower than the other.
Z=-3025
def body(v,t,extra=0):
    s=sin(t)
    spread=1-exp(-v*9)
    w=25+110*spread+19*v
    thick=21+28*spread
    folds=(7*sin(7*t+2*v)+11*sin(11*t-1.35*v)+5*cos(16*t+v*5))*(.36+spread*.7)
    wrinkle=4*sin(41*v+6*s)*exp(-((v-.39)/.16)**2)
    x=-1821+37*spread+(thick+folds+wrinkle+extra)*cos(t)
    z=Z+12*sin(5*v)+(w+extra)*s-24*v
    h=1669-727*v-49*s*s*exp(-v*6)+s*(28*cos(5*v)+9)+v*v*(13*cos(5*t)+7*sin(8*t))
    return (x,z,h)
def section(fn,v,n=80):return [fn(v,i*tau/n) for i in range(n)]
loft('twill',[section(body,i/54) for i in range(55)],True)

for v in [.267,.974,.996]:
    line('binding',[body(v+.041*cos(2*t)*(v<.5),t,1.4) for t in [-1.45+i*2.9/60 for i in range(61)]],1.25)
for side in [-1,1]:
    line('binding',[body(i/54,side*(.73+.13*sin(i*.09)),1.3) for i in range(15,55)],1.1)
    def sleeve(v,t):
        elbow=exp(-((v-.54)/.17)**2)
        gather=exp(-((v-.89)/.12)**2)
        r=50-19*v+4*sin(4*t+v*5)+2*cos(7*t+2*v)+(elbow+gather)*5*sin(51*v+4*cos(t)+side)
        r*=.25+.75*(1-exp(-v*13))
        x=-1807+69*sin(v*pi*.7)+side*9+cos(t)*r+elbow*17
        z=Z+side*(29+132*(1-exp(-v*9))-(45+side*23)*v**2)+r*.77*sin(t)-14*v
        h=1588-621*v+side*(19-51*v)+16*sin(t*side+v*3)*(1-v)+8*sin(3*t)*gather
        return (x,z,h)
    loft('twill',[section(sleeve,i/56,36) for i in range(57)],True)
    loft('binding',[section(sleeve,v,36) for v in [.922,.944,.98,1.002]],True)
    for v in [.931,.987]:
        row=section(sleeve,v,36)
        line('twill',row+[row[0]],1.7)
    p=V(sleeve(.962,0))
    rod('old brass',p-V((5,0,0)),p+V((4,0,0)),7,16)
# Turned-down collar and hanging tab.
loft('twill',[section(lambda v,t:body(v,t,13-40*v),v) for v in [.008,.034,.094,.128]],True)
line('binding',[body(.128,t,9) for t in [-1.62+i*.054 for i in range(61)]],2)
for a in [-4,4]:
    line('twill',[(-1837+a,Z-18,1652),(-1842+a,Z-8,1701),(-1833+a,Z,1709),(-1820+a,Z+9,1702),(-1807+a,Z+17,1649)],4.6)
# Off-centre hood, collapsed under its own weight along the central seam.
def hood(v,t):
    a=sin(t)
    span=sin(pi*v)**.71
    width=17+106*span+9*v
    depth=13+22*span
    pinch=29*exp(-((a-.17*sin(v*4))/.25)**2)*span
    wrinkles=span*(9*sin(t*9+v*6)+5*cos(t*13-v*5))
    return (-1816+113*(1-exp(-v*4))+(depth+wrinkles)*cos(t)-pinch,
            Z-38*v+width*a,1650-264*v+24*a*a+10*sin(t*3+v)*v-36*a*span)
loft('twill',[section(hood,i/36,64) for i in range(37)],True)
for s in [-1,1]:
    line('binding',[hood(i/36,s*(.82+.27*sin(i*.13))) for i in range(2,35)],1.25)
line('binding',[hood(i/36,.17*sin(i/9)) for i in range(1,36)],1.1)
part('Hall | wool muffler')
def scarf(u,v,front):
    bend=1-exp(-v*13)
    x=-1822+front*(14+28*bend)+9*sin(8*u+6*v)+6*sin(17*u-v)+5*sin(7*v)
    z=-2725+u*(16+45*bend)+front*17*bend+10*sin(v*6)
    h=1706-v*(654+front*91)+v*(14*sin(4*u+v)+u*18)
    return x,z,h
for front in [-1,1]:
    rows=[[scarf(j/12-1,i/90,front) for j in range(25)] for i in range(91)]
    for i in range(90):
        k='stripe' if i in (74,77,78,82,84) else 'wool'
        mesh(k,rows[i]+rows[i+1],[(j,j+1,j+26,j+25) for j in range(24)])
    for j,p in enumerate(rows[-1]):
        x,z,y=p
        line('wool',[(x,z,y),(x+2*sin(j),z,y-13),(x+6*cos(j),z+4*sin(j),y-34-6*sin(j))],1.8)
for j in range(24):
    mesh('wool',[scarf(a/12-1,0,b) for a,b in [(j,1),(j+1,1),(j+1,-1),(j,-1)]],[(0,1,2,3)])
part('Hall | shrouded oval mirror')
rows=[]
for i in range(33):
    v=i/32
    row=[]
    for j in range(49):
        t=j/48
        side=2*t-1
        folds=cos(39*t+v*2)+.32*sin(88*t-3*v)
        y=1942-938*v-107*side**2+v*(17*folds+28*sin(11*t))
        row.append((2820-47*v+folds*(4+v*17)+70*abs(side)**6,-3250+(326+v*53)*side,y))
    rows.append(row)
fs=[(q,q+49,q+50,q+1) for q in range(49*32) if q%49!=48]
mesh('cotton',sum(rows,[]),[f[::-1] for f in fs])
for row in [rows[0],rows[-1]]:line('wax',row,3)
for j in [0,48]:line('cotton',[row[j] for row in rows],3)

# Replace plain imported colour swatches with grain and uneven roughness.
def surface(m,key):
    m.use_nodes=True
    tree=m.node_tree
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    if key in ('lamp','opal'):
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=3 if key=='lamp' else 1.6
        return
    wood=key in ('walnut','moulding','Dark walnut','Exposed grain')
    coarse=key in ('clay','coir','reed','leather','kraft','cotton','twill') or 'canvas' in key.lower() or 'weave' in key.lower()
    if not (wood or coarse or key in ('patina','old brass','bronze','frost')):return
    def node(kind,x,y):
        n=tree.nodes.new('ShaderNode'+kind);n.location=x,y;return n
    uv=node('TexCoord',-1050,80)
    scale=node('VectorMath',-850,80);scale.operation='MULTIPLY'
    scale.inputs[1].default_value=(7,7,.7) if wood else (1,1,1)
    noise=node('TexNoise',-620,80)
    noise.inputs['Scale'].default_value=9 if wood else 95 if coarse else 32
    noise.inputs['Detail'].default_value=5
    tree.links.new(uv.outputs['Generated'],scale.inputs[0]);tree.links.new(scale.outputs[0],noise.inputs[0])
    color=node('ValToRGB',-370,180)
    for t,el,k in zip([.22,.78],color.color_ramp.elements,[.38,1.52]):
        el.position=t;el.color=(*[a*k for a in m.diffuse_color[:3]],1)
    tree.links.new(noise.outputs[0],color.inputs[0]);tree.links.new(color.outputs[0],bs.inputs[0])
    bump=node('Bump',-320,-150)
    bump.inputs['Strength'].default_value=.32
    bump.inputs['Distance'].default_value=.002 if coarse else .00055
    tree.links.new(noise.outputs[0],bump.inputs['Height']);tree.links.new(bump.outputs[0],bs.inputs['Normal'])
for k,m in palette.items():surface(m,k)
scene=bpy.context.scene
groups={}
def collection(name):
    if name not in groups:
        c=bpy.data.collections.new(name);scene.collection.children.link(c);groups[name]=c
    return groups[name]
for (name,k),(vs,fs,sm) in M.items():
    data=bpy.data.meshes.new(name+' '+k)
    data.from_pydata(vs,[],fs);data.materials.append(palette[k])
    for p,s in zip(data.polygons,sm):p.use_smooth=s
    bm=bmesh.new();bm.from_mesh(data)
    if k not in ('dry','rust','bark','leaf','cotton','binding'):
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(data);bm.free()
    uv=data.uv_layers.new()
    for p in data.polygons:
        n=p.normal
        for i in p.loop_indices:
            a,b,c=data.vertices[data.loops[i].vertex_index].co
            uv.data[i].uv=(a,b) if abs(n.z)>.65 else (b,c) if abs(n.x)>.65 else (a,c)
    data.update()
    ob=bpy.data.objects.new(name+' '+k,data);collection(name).objects.link(ob)
    if k=='cotton' or 'muffler' in name or 'leaves' in name or ('earthenware' in name and k in ('leaf','dry')):
        hem=ob.modifiers.new('Fabric and leaf thickness','SOLIDIFY')
        hem.thickness=.0018 if k in ('cotton','wool','stripe') else .0004
# Reuse the original fittings in their original plan coordinates.
bpy.ops.import_scene.fbx(filepath=str(Path('Assets/Resources/HouseFinish/MotherHouseEntryProps.fbx').resolve()))
for ob in list(bpy.context.selected_objects):
    if ob.name in ['Entry worn shoes','Entry opal ceiling light','Entry olive coat'] or ob.type!='MESH':
        bpy.data.objects.remove(ob,do_unlink=True);continue
    for c in list(ob.users_collection):c.objects.unlink(ob)
    collection('Hall | existing '+ob.name).objects.link(ob)
    for m in ob.data.materials:
        if m.get('done'):continue
        m['done']=1
        if m.name=='Olive coat canvas':m.diffuse_color=(.145,.068,.035,1)
        surface(m,m.name)
# Assemble editable sets and export at the door pivot used by the game.
for family in ['Door','Hall','Porch']:
    bpy.ops.object.select_all(action='DESELECT')
    for label,c in groups.items():
        if label.startswith(family):
            for ob in c.objects:ob.select_set(True)
    print(family,sum(len(o.data.polygons) for o in bpy.context.selected_objects))
    bpy.ops.export_scene.fbx(filepath=str(dest/(family+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False)
    if family=='Door':
        for ob in bpy.context.selected_objects:
            ob.scale=(1.2,1,1.06);ob.location=(-.9,-4.5,1.154)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'MotherHouseEntry.blend'))
