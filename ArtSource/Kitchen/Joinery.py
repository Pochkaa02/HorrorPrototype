"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
dest=Path('Assets/Resources/KitchenSet').resolve()
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('CedarPlus'+key)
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
    a.extend([(-x*.001,-z*.001,y*.001) for x,z,y in vs])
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
def jar(x,z,y,r,h,k,lid):
    neck=h-18
    turn('glass',x,z,y,[(r-5,0),(r,6),(r,neck-8),(r-2,neck),(r*.82,h-10),(r*.82,h)],32)
    turn(k,x,z,y,[(r-6,4),(r-3,8),(r-3,h-35),(r-6,h-31)],24)
    turn(lid,x,z,y,[(r*.82,h-10),(r*.91,h-9),(r*.91,h),(r*.85,h+2)])
    ring('metal',x,z,y+h-8,r*.91,1)
    ring('glint',x,z,y+5,r-1,2)
    block('milk',x,z+r-1,y+h*.46,r*1.03,2,h*.21,1)
    for i in range(3):block('wood',x,z+r+1,y+h*.46+4*i-4,r*(.42+.08*i),1,1,0)
    for i in range(10):
        t=random.uniform(0,pi)
        a,b=x+(r-4)*cos(t),z+(r-4)*sin(t)
        c=y+random.uniform(12,h-40)
        rod('sand' if k=='oak' else 'rust' if k=='berry' else 'leaf',(a,b,c),(a+1,b,c+4),3,6)
def cup(x,z,y,k):
    turn(k,x,z,y,[(28,0),(30,4),(32,12),(41,74),(40,79),(37,79),(36,75),(27,10),(1,9)])
    ring('gold',x,z,y+76,40,1.8)
    line(k,[(x-35-23*sin(pi*i/12),z,y+43+22*cos(pi*i/12)) for i in range(13)],4)
    for i in range(12):
        t=i*tau/12
        rod('sand',(x+36*cos(t),z+36*sin(t),y+42),(x+37*cos(t),z+37*sin(t),y+46),2,6)
part('Preserve shelf')
block('wood',5610,-678,1522,773,238,32,6)
block('oak',5610,-559,1522,773,8,12)
for x in [5310,5910]:
    block('wood',x,-775,1420,38,40,185,5)
    block('wood',x,-681,1488,38,212,36,4)
    rod('wood',(x,-766,1355),(x,-604,1484),16,12)
    for y in [1350,1450]:rod('metal',(x,-755,y),(x,-751,y),5)
for i,k in enumerate(['berry','moss','rust']):jar(5940-116*i,-680,1538,49,[170,192,140][i],k,['gold','red','metal'][i])
for i in range(5):
    turn('milk',5340,-680,1538+10*i,[(56,0),(68,4),(99,18),(99,22),(95,23),(65,8),(1,7)])
    ring('blue',5340,-680,1557+10*i,98,1.5)
for i in range(2):
    y=1538+42*i
    turn('milk',5530,-670,y,[(37,0),(44,4),(68,30),(78,63),(78,68),(74,68),(63,31),(42,10),(1,9)])
    ring('blue',5530,-670,y+65,77,2)
    for j in range(16):
        t=j*tau/16
        rod('blue',(5530+71*cos(t),-670+71*sin(t),y+39),(5530+75*cos(t),-670+75*sin(t),y+52),4)
part('Corner pantry')
for y in [1450,1750]:
    # Quarter-round shelves with a rolled front lip
    for mat,r,low,high in [('sage',535,-33,0),('edge',537,-25,-20)]:
        arc=[(6840-r*cos(i*pi/64),-790+r*sin(i*pi/64)) for i in range(33)]
        loft(mat,[[(6840,-790,h)]+[(x,z,h) for x,z in arc[::-1]] for h in [y+low,y+high]],True)
for x,z in [(6806,-326),(6380,-759),(6806,-759)]:
    block('sage',x,z,1580,47,47,494,6)
    for y in [1418,1718]:
        turn('edge',x,z,y-60,[(15,0),(29,28),(29,58)])
for i,k in enumerate(['oak','moss','berry','oak']):
    a=.26+i*.35
    jar(6840-413*cos(a),-790+413*sin(a),1750,59,222-22*i,k,'wood')
cup(6730,-410,1450,'blue')
cup(6585,-485,1450,'milk')
turn('milk',6490,-615,1450,[(44,0),(66,20),(72,65),(57,96),(43,99),(41,105),(51,106),(51,111),(20,125),(14,138)])
for h,r in [(20,66),(108,51),(113,47)]:ring('teal',6490,-615,1450+h,r,2)
for i in range(3):jar(6430+85*i,-720,1450,33,100,'rust','gold')
part('Range')
for x,z,r in [(6375,214,89),(6374,-75,70),(6605,215,72),(6606,-76,87)]:
    turn('iron',x,z,1028,[(r-2,0),(r,3),(r-7,6)])
    ring('steel',x,z,1032,r,2)
    for f in [.34,.53,.72,.89]:ring('ink',x,z,1034,r*f,3.4)
    for i in range(4):
        t=pi*.25+pi*.5*i
        rod('iron',(x+cos(t)*r*.37,z+sin(t)*r*.37,1043),(x+cos(t)*r,z+sin(t)*r,1043),5.6)
for z in [-151,-59,75,209,301]:
    for k,a,b,r in [('metal',6710,6702,27),('ink',6702,6670,22),('iron',6670,6667,19)]:
        rod(k,(a,z,1149),(b,z,1149),r,24)
    block('milk',6666,z,1161,3,3,13)
    for i in range(-4,5):
        t=i*.55
        rod('milk',(6715,z+34*sin(t),1149+34*cos(t)),(6710,z+34*sin(t),1149+34*cos(t)),1.6)
block('oven',6219,75,622,8,435,311,4)
for y in [465,779]:block('steel',6212,75,y,9,448,10)
for z in [-145,295]:block('steel',6212,z,622,9,10,314)
for i in range(9):block('iron',6214,75,510+5*i,2,409,1,0)
part('Enamel kettle')
ring('metal',6635,-34,1181,64,2.4)
turn('ink',6635,-34,1201,[(11,0),(14,8),(22,11),(20,18),(11,21)])
for s in [-1,1]:
    a=(6635+21*s,-34+91*s,1151)
    b=(6635+26*s,-34+111*s,1151)
    rod('metal',a,b,12,20)
    rod('ink',b,(b[0]+s,b[1]+s*3,1151),5)
rod('metal',(6606,-207,1175),(6599,-235,1209),20,26,15)
rod('ink',(6599,-235,1209),(6598,-237,1211),12,26)
part('Fridge')
for y in [1300,1304]:
    block('ink',3672,-290,y,65,582,4)
    for z in [-607,27]:block('iron',3673,z,y,67,7,5)
for z,y,c in [(-304,1128,'teal'),(-136,1499,'red'),(-397,1532,'wheat'),(-194,943,'blue')]:
    rod('iron',(3713,z,y),(3724,z,y),18,24)
    rod(c,(3724,z,y),(3731,z,y),19,24,16)
    rod('milk',(3731,z+5,y+7),(3732,z+5,y+7),3)
for y in [1019,1221,1339,1477]:
    rod('metal',(3734,-496,y),(3757,-496,y),11,18)
    rod('steel',(3757,-496,y),(3761,-496,y),7,16)
part('Sink')
ring('steel',6535,1300,854,47,2)
turn('iron',6535,1300,850,[(33,0),(33,4)])
for i in range(12):
    a=i*tau/12
    rod('steel',(6535+6*cos(a),1300+6*sin(a),855),(6535+35*cos(a),1300+35*sin(a),855),1.7)
ring('steel',6570,1300,1206,14,2)
for z in [1200,1400]:ring('metal',6793,z,1130,12,1.5)
for i in range(42):
    x=random.uniform(6223,6285);z=random.uniform(1020,1590)
    turn('glint',x,z,1029,[(random.uniform(2,6),0),(2,1),(1,1.6)],8)
part('Clock')
rod('glass',(5730,-749,2020),(5730,-745,2020),123,56)
for i in range(12):
    a=tau*i/12
    rod('metal',(5730+111*sin(a),-754,2020+111*cos(a)),(5730+111*sin(a),-751,2020+111*cos(a)),3)
rod('metal',(5730,-754,2020),(5730,-749,2020),7)
part('Joinery')
def trim(x,z,y,w,h,face):
    def detail(k,u,v,d,a,b,c):
        if face==0:block(k,x-d,z+u,y+v,c,a,b)
        if face==1:block(k,x+u,z+d,y+v,a,c,b)
        if face==2:block(k,x+d,z+u,y+v,c,a,b)
    for s in [-1,1]:
        detail('sage',0,s*h/2,1,w+9,11,9)
        detail('sage',s*w/2,0,1,11,h,9)
        detail('edge',0,s*(h/2-5),4,w,2,2)
        detail('edge',s*(w/2-5),0,4,2,h,2)
        for j in range(3):detail('oak',random.uniform(-w*.45,w*.45),s*h/2,5.6,random.uniform(4,18),1.3,1)
for x,z,f in [(6234,700,0),(5240,-189,1),(3721,1210,2)]:
    trim(x,z,607,498,601,f)
for x,z,f in [(6235,1900,0),(5840,-190,1),(3720,1810,2)]:
    for y,h in [(836,223),(554,177),(341,100)]:trim(x,z,y,510,h,f)
for z in [1151,1449]:trim(6234,z,607,198,599,0)
for z in [400,2135,2505]:trim(6245,z,1790 if z==400 else 1850,345 if z==400 else 276,500 if z==400 else 618,0)
for z in [422,1017,1583,1959,2681]:
    for y in ([1600,2000] if z>1900 else [350,862]):
        rod('metal',(6230,z,y-29),(6230,z,y+29),6)
        for dy in [-20,20]:rod('iron',(6224,z,y+dy),(6249,z,y+dy),3)
for y in [997,1023]:
    block('oak',6204,1300,y,4,1798,5)
    block('oak',5540,-159,y,1197,4,5)
    block('oak',3751,1510,y,4,1198,5)
for i in range(58):
    z=random.uniform(420,2180);x=random.uniform(6210,6270)
    rod('edge',(x,z,1029.3),(x+random.uniform(4,24),z+random.uniform(-15,15),1029.3),.45,5)
part('Pleated glass pendant')
x,z=5035,4870
turn('iron',x,z,0,[(18,2330),(16,2360),(5,2370),(5,2738),(29,2752),(39,2770),(103,2782),(103,2792)])
for y in range(2370,2730,38):
    a=y%76
    line('metal',[(x+10*cos(i*pi/8)*cos(a),z+10*cos(i*pi/8)*sin(a),y+23*sin(i*pi/8)) for i in range(17)],2)
turn('metal',x,z,0,[(60,2305),(63,2310),(48,2320),(34,2348),(26,2355),(19,2372)])
turn('lamp',x,z,0,[(200,2142),(201,2150),(183,2160),(172,2200),(143,2257),(96,2298),(49,2313),(2,2313)],144,.029)
ring('metal',x,z,2144,206,4)
for i in range(24):
    t=tau*i/24
    line('gold',[(x+204*cos(t+j*tau/192),z+204*sin(t+j*tau/192),2144-14*sin(j*pi/8)) for j in range(9)],2)
part('Yarrow')
x,z=4760,5040
turn('teal',x,z,838,[(39,0),(48,6),(53,47),(51,78),(25,121),(20,150),(26,156),(26,163),(18,164),(17,151),(12,124)])
ring('metal',x,z,997,26,2)
for i in range(13):
    t=tau*i/13
    a,b,c=x+random.uniform(45,120)*cos(t),z+random.uniform(45,120)*sin(t),random.uniform(1135,1245)
    rod('leaf',(x,z,940),(x+8*cos(t),z+8*sin(t),990),2)
    rod('leaf',(x+8*cos(t),z+8*sin(t),990),(a,b,c),1.6,6)
    for j in range(6):
        u=tau*j/6
        tip=(a+21*cos(u),b+21*sin(u),c+random.uniform(17,35))
        rod('leaf',(a,b,c-10),tip,1,5)
        turn(random.choice(['wheat','sand','rust']),*tip,[(2,-4),(10,1),(8,6),(2,9)],7,.17)
part('Blind control')
block('metal',6751,1784,2292,21,57,36)
rod('metal',(6740,1784,2287),(6727,1784,2262),5)
rod('oak',(6727,1784,2262),(6694,1780,1730),5)
rod('wood',(6694,1780,1730),(6690,1780,1670),9,14,6)
for z in [799,815]:
    line('linen',[(6753,z,2291),(6740,z,2250),(6738,z+7,1580)],1.6)
    turn('wood',6738,z+7,1555,[(7,0),(6,23),(4,28)],12)
part('Tea towel')
def cloth(i,j):
    t=i/48
    u=j/38
    q=max(0,(u-.39)/.61)
    wave=sin(t*9*pi+u*.9)+.46*sin(t*23*pi+q)
    return (max(6192,6425-u*586)-q*(9+wave*10),1745+t*342+q*7*sin(8*t),1034-302*q+wave*(1.4+q*3)+q*8*cos(t*7))
for i in range(48):
    for j in range(38):
        k='red' if i in (2,4,43,45) or j in (34,36) else 'linen'
        pts=[cloth(i,j),cloth(i+1,j),cloth(i+1,j+1),cloth(i,j+1)]
        mesh(k,pts,[(0,1,2,3)])
part('Kilim')
finish('Weave','ffffff',.09,texture='Detail0b92124997')
def carpet(u,v):
    x=5180+940*v
    z=95+2080*u
    lift=23*max(0,1-12*(1-u)-7*v)**2+10*max(0,1-9*u-6*(1-v))**2
    return (x,z,138+lift+1.1*sin(21*v+u*18)*cos(u*14))
# Keep the same motif; leave room for loose tassels at the ends.
for i in range(60):
    for j in range(32):
        u,v=i/60,j/32
        mesh('Weave',[carpet(u,v),carpet(u,v+1/32),carpet(u+1/60,v+1/32),carpet(u+1/60,v)],[(0,1,2,3)])
for s in [0,1]:
    for j in range(126):
        x,z,y=carpet(s,(j+.5)/126)
        d=2*s-1
        rod('linen',(x,z,y-2),(x,z+d*14,y-2),3.5,6)
        for j in range(2):
            rod('linen',(x,z+d*14,y-2),(x+random.uniform(-7,7),z+d*random.uniform(49,77),133),1.9,5,1)
    for i in range(60):
        a,b=carpet(i/60,s),carpet((i+1)/60,s)
        rod('sand',(a[0],a[1],a[2]-3),(b[0],b[1],b[2]-3),4)
for (group,k),(vs,fs,sm) in M.items():
    data=bpy.data.meshes.new(group+k)
    data.from_pydata(vs,[],fs)
    data.materials.append(palette[k])
    obj=bpy.data.objects.new('CedarPlus '+group+' '+k,data)
    bpy.context.collection.objects.link(obj)
    if vs:
        bm=bmesh.new();bm.from_mesh(data)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000002)
        bm.to_mesh(data);bm.free()
    uv=data.uv_layers.new()
    for p in data.polygons:
        p.use_smooth=sm[min(p.index,len(sm)-1)]
        for l in p.loop_indices:
            x,z,y=data.vertices[data.loops[l].vertex_index].co
            uv.data[l].uv=((-z-.095)/2.08,(-x-5.18)/.94) if k=='Weave' else (x+z,y+z)
    data.update()
for f in finishes:
    key=f['name'][9:]
    if key in ('linen','Weave','red'):
        f.update(normalMap='Normal142',normalScale=.68)
    if key in ('wood','oak','sage'):
        f.update(normalMap='Normal057',normalScale=.32)
    if key in ('milk','teal','blue'):
        f.update(normalMap='Normal092',normalScale=.23)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/Kitchen/Joinery.blend').resolve()))
bpy.ops.export_scene.fbx(filepath=str(dest/'Joinery.fbx'),add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=True)
(dest/'Joinery.json').write_text(json.dumps(dict(finishes=finishes),indent=2))
