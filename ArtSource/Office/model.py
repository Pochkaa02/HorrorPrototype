"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
dest=Path('Assets/Resources/Office').resolve()
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('Study'+key)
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
finish('hide','78432d',.47)
finish('kilim','ffffff',.08)
finish('inventory','ffffff',.15)
finish('carton','a47b54',.12)
finish('green','155047',.65)
finish('tape','bc976a',.45)
part('Kilim')
block('rust',5090,-3620,80,2140,2870,8)
panel('kilim',[(4020,-5055,85),(6160,-5055,85),(6160,-2185,85),(4020,-2185,85)])
for z in [-5055,-2185]:
    for i in range(168):
        x=4035+i*12.6
        rod('wheat',(x,z,80),(x+random.uniform(-5,5),z+(-1 if z<-4000 else 1)*random.uniform(22,42),79),2,5)
def pull(x,z,y,w):
    for s in [-1,1]:
        rod('brass',(x+s*w,z,y),(x+s*w,z+13,y),13)
    line('brass',[(x-w,z+11,y),(x-w,z+28,y-20),(x-w*.6,z+32,y-29),(x+w*.6,z+32,y-29),(x+w,z+28,y-20),(x+w,z+11,y)],5)
part('Partners desk')
for h,w,d,t,k in [(802,1830,770,42,'walnut'),(828,1855,795,14,'rim'),(850,1880,820,32,'walnut')]:
    block(k,5120,-5340,h,w,d,t,9)
block('hide',5120,-5290,868,935,575,4)
for s in [-1,1]:
    x=5120+654*s
    for i in [-1,1]:
        for j in [-1,1]:leg(x+i*181,-5340+j*275,76,109)
    block('walnut',x,-5350,473,468,680,607,9)
    block('rim',x,-5340,184,493,719,46,10)
    for i in range(3):
        h=312+i*181;z=-4994+(72 if s==1 and i==1 else 0)
        block('walnut',x,z-110,h,400,262,174,5)
        block('rim',x,z+24,h,365,12,130,5)
        block('walnut',x,z+32,h,344,12,110,4)
        pull(x,z+38,h+13,61)
    for a in [-198,198]:rod('rim',(x+a,-5005,217),(x+a,-5005,757),21,16)
block('walnut',5120,-5320,727,834,692,105,6)
pull(5120,-4974,742,51)
part('Swivel chair')
x,z=5070,-4430
for i in range(5):
    a=i*tau/5
    X,Z=x+302*cos(a),z+302*sin(a)
    rod('walnut',(x,z,231),(X,Z,169),34,12,21)
    rod('brass',(X,Z,172),(X,Z,124),16)
    rod('ink',(X-20*sin(a),Z+20*cos(a),123),(X+20*sin(a),Z-20*cos(a),123),38,24)
turn('iron',x,z,151,[(53,0),(63,70),(41,113),(36,260),(112,299)])
ring('brass',x,z,280,41,6)
pad('hide',x,z,490,577,540,146)
hem('rim',x,z,513,289,269,4)
pad('hide',x,z+240,780,567,131,680,57)
for s in [-1,1]:
    X=x+s*292
    rod('walnut',(X,z-163,464),(X,z-156,735),27,16,18)
    rod('rim',(X,z-192,710),(X,z+239,738),31)
    pad('hide',X,z,749,85,396,69)
    for j in range(9):rod('brass',(X+s*40,z-152+j*38,746),(X+s*46,z-152+j*38,746),5)
    line('rim',[(x+s*267,z+203,520),(x+s*283,z+282,985),(x+s*233,z+306,1090)],5)
for i in range(3):
    for j in range(3):
        X=x+(i-1)*138;Y=714+122*j;Z=z+301+(Y-780)*.17
        rod('hide',(X,Z-16,Y),(X,Z+12,Y),13,16)
part('Banker lamp')
x,z=4480,-5430
turn('brass',x,z,866,[(116,0),(116,11),(111,16),(95,19),(78,34),(40,43),(29,62),(13,71),(10,331),(19,349),(12,362)])
ring('ink',x,z,881,108,3)
for s in [-1,1]:
    line('brass',[(x,z,1180),(x+s*118,z,1180),(x+s*167,z+44,1250),(x+s*167,z+104,1250)],9)
rod('brass',(x-180,z+100,1250),(x+180,z+100,1250),8)
loft('green',[oval(x,z+100,1203+h,w,d,p=.58) for h,w,d in [(0,154,93),(9,155,94),(67,142,74),(101,122,46),(111,98,19),(114,85,4)]],True)
hem('brass',x,z+100,1206,154,92,3)
turn('lamp',x,z+100,1190,[(62,0),(92,12),(80,20)])
rod('brass',(x+125,z+97,1210),(x+125,z+97,1060),1.7)
turn('brass',x+125,z+97,1044,[(5,0),(8,7),(3,21)])
part('Closed notebook')
for k,h,t,w,d in [('ink',878,16,376,257),('steel',888,4,371,251),('oven',897,14,376,257)]:
    block(k,5020,-5460,h,w,d,t,6)
block('steel',5020,-5460,905,49,29,2)
part('Inventory')
for i in range(4):block('pages',5480+i*12,-5215+i*12,872+i*4,248,335,4)
panel('inventory',[(5640,-5024,887),(5410,-5024,887),(5410,-5334,887),(5640,-5334,887)])
turn('teal',5835,-5430,866,[(45,0),(51,100),(50,105),(45,105),(41,12)])
for i in range(8):
    a=tau*i/8
    rod(random.choice(['ink','gold','red']),(5835,-5430,883),(5835+57*cos(a),-5430+57*sin(a),random.randint(1020,1070)),5,8)
turn('milk',4550,-5090,866,[(39,0),(46,12),(50,103),(46,105),(41,18)])
turn('ink',4550,-5090,931,[(44,0),(44,2)])
line('milk',[(4594+34*sin(i*pi/16),-5090,921+31*cos(i*pi/16)) for i in range(17)],7)
part('Archive')
block('walnut',6810,-3550,1180,42,1920,2160)
for s in [-1,1]:
    block('walnut',6610,-3550+s*935,1180,410,58,2160,7)
    block('rim',6400,-3550+s*935,1180,29,74,2160,8)
for h in [111,700,1070,1440,1810,2250]:
    block('walnut',6600,-3550,h,430,1910,52,6)
    block('rim',6385,-3550,h,21,1930,26,4)
block('walnut',6590,-3550,2295,508,2030,62,12)
for i in range(4):
    z=-4225+450*i
    block('walnut',6401,z,401,36,438,514,6)
    block('rim',6380,z,401,13,380,454,5)
    block('walnut',6372,z,401,10,357,431,5)
    rod('brass',(6370,z+144,505),(6337,z+144,505),16)
for j,h in enumerate([726,1096,1466,1836]):
    z=-4420
    while z<-2735:
        if (j==1 and z>-3370) or (j==2 and -3940<z<-3390) or (j==0 and z>-3350):z+=60;continue
        w=random.randint(31,74);H=random.randint(188,296)
        k=random.choice(['teal','ink','berry','sage','moss','rust','blue','walnut'])
        x=random.randint(6414,6474)
        block(k,x+104,z+w/2,h+H/2,208,w,H,5)
        block('pages',x+114,z+w/2,h+H-2,182,w-7,4,1)
        for y in (h+25,h+H-35,h+H-42):
            block('gold',x-1,z+w/2,y,3,w-6,3,0)
        if random.random()<.55:block('sand',x-1,z+w/2,h+H*.61,3,w*.62,38,0)
        z+=w+2
part('Family portrait')
block('brass',6470,-3670,1610,42,256,288,5)
block('pages',6446,-3670,1610,7,235,265)
panel('photo',[(6441,-3570,1490),(6441,-3770,1490),(6441,-3770,1730),(6441,-3570,1730)])
def carton(x,z,h,opened=False):
    block('carton',x,z,h+5,460,360,10)
    for s in [-1,1]:
        block('carton',x+225*s,z,h+153,10,360,300)
        block('carton',x,z+175*s,h+153,442,10,300)
    block('pages',x-231,z,h+171,3,146,70)
    for i in range(3):block('ink',x-233,z,h+151+i*17,2,82+i*16,4,0)
    if opened:
        for i in range(12):
            block(random.choice(['sage','wheat','pages','sand']),x-190+i*34,z,h+166,26,302,random.randint(310,365))
    else:
        block('carton',x,z,h+308,474,374,39)
        block('tape',x,z,h+329,53,374,3)
part('Records')
carton(6630,-3050,726)
carton(6530,-2020,76);carton(6530,-2020,407);carton(6000,-1940,76,True)
carton(6540,-4850,76,True)
for i in range(6):
    x=5640+random.randint(-240,240);z=-1730+random.randint(-305,220)
    a=random.random()*2
    panel(['pages','wheat'][i%2],[(x+u*cos(a)-v*sin(a),z+v*cos(a)+u*sin(a),79+i*2) for u,v in [(-115,-154),(115,-154),(115,154),(-115,154)]])
part('File drawers')
for x in [3410,3910]:
    block('sage',x,-5350,677,488,598,1202,10)
    for j in range(4):
        h=240+j*291
        block('sage',x,-5042,h,461,29,277,7)
        block('brass',x,-5025,h+62,147,8,60,3)
        block('pages',x,-5019,h+62,133,5,46)
        pull(x,-5025,h,66)
carton(3420,-5350,1278)
part('Pinboard')
block('walnut',3130,-3370,1590,54,1460,905,12)
block('carton',3161,-3370,1590,14,1400,845)
for i in range(4):
    for j in range(2):
        z=-3850+i*318+random.randrange(-32,32);h=1390+j*350+random.randrange(-33,33)
        block('pages' if i!=j else 'sand',3171,z,h,4,235,296)
        rod('berry',(3172,z,h+128),(3185,z,h+128),9)
        for n in range(9):block('ink',3174,z-10,h+79-n*15,2,random.randrange(63,166),3,0)
        if i==1 and j==0:
            panel('boy',[(3177,z-97,h-96),(3177,z+97,h-96),(3177,z+97,h+96),(3177,z-97,h+96)])
line('berry',[(3183,-3860,1518),(3183,-3210,1850),(3183,-3520,1515),(3183,-2900,1520)],2)
part('Throw')
finish('plaid','ffffff',.1)
def throw(u,v):
    x=4920+205*u+17*sin(v*5)
    fold=12*sin(u*20+v*3)+6*cos(u*38-v*4)
    if v<.28:
        t=v/.28
        z=-4285+73*t;h=884+228*t
    elif v<.50:
        a=(v-.28)*pi/.22
        z=-4137-75*cos(a);h=1112+51*sin(a)
    else:
        t=(v-.50)*2
        z=-4062-68*t+21*sin(pi*t);h=1112-397*t+t*(30*u+fold)
    return x,z+fold,h+fold*.46
fabric('plaid',throw,30,50)
for i in range(45):
    x,z,h=throw(i/44,1)
    rod('wheat',(x,z,h),(x+random.randrange(-4,5),z+3,h-random.randint(24,48)),1.8,5)
part('Pothos')
turn('rust',6545,-4135,2326,[(79,0),(99,122),(112,126),(112,149),(89,149),(82,68)])
turn('ink',6545,-4135,2464,[(95,0),(95,3)])
for j in range(6):
    length=[4,7,13,18,9,6][j]
    pts=[]
    for i in range(length):
        t=i/length
        x=6545-244*min(1,i/4)+27*sin(i+j)
        z=-4135+94*sin(j*2)+i*(j-2)*9
        h=2470+113*sin(min(1,i/5)*pi)-max(0,i-4)*52
        pts.append((x,z,h))
        for s in (-1,1):
            def leaf(u,v):
                w=sin(pi*u)**.7
                return x-48*u+35*w*(v-.5),z+s*(91*u+34*(v-.5)*w),h+31*w-74*u-51*w*abs(v-.5)
            fabric(random.choice(['moss','leaf','velour']),leaf,7,4)
    line('moss',pts,3)
part('Waste basket')
turn('iron',3400,-3760,76,[(133,0),(141,22),(176,368),(165,368),(127,23)],28)
ring('brass',3400,-3760,441,174,5)
for i in range(8):
    pad('pages',3400+80*cos(i*2),-3760+80*sin(i*2),random.randint(355,441),124,85,96)
part('Journals')
for i,k in enumerate(['teal','rust','sage']):
    x=5790+random.randint(-27,27)
    z=-5140+random.randint(-17,10)
    for h in [0,27]:block(k,x,z,868+i*31+h,206,268,4)
    block('pages',x,z,881+i*31,196,259,25)
    block(k,x-98,z,881+i*31,10,268,30,4)
block('gold',x,z,960,91,42,2)
rod('ink',(4970,-5075,878),(5140,-5122,878),7)
rod('brass',(5140,-5122,878),(5163,-5128,878),7,12,1)
part('Atlas stack')
for i in range(6):
    z=-3135+random.randrange(-29,29)
    block(random.choice(['teal','berry','ink','sage']),6575,z,1112+i*34,233,335,32,4)
    block('gold',6456,z,1112+i*34,6,75,6)
textures={'plaid':'LivingRoom/Tartan.png','walnut':'HouseFinish/DoorWalnutGrain.png','rim':'HouseFinish/DoorWalnutGrain.png','inventory':'Office/Inventory.png','kilim':'Office/Kilim.jpg','hide':'Office/Hide.jpg','photo':'DiningFurniture/MotherHouseMarthaAndEvan.png','boy':'LivingRoom/Album.png'}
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
    if k not in ("spines","plaid"):
        bm=bmesh.new();bm.from_mesh(data)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000001)
        if k not in ("kilim","inventory","photo","boy","pages","wheat"):bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bm.to_mesh(data);bm.free()
    data.update()
    uv=data.uv_layers.new()
    for p in data.polygons:
        n=p.normal
        for j,i in enumerate(p.loop_indices):
            x,z,y=data.vertices[data.loops[i].vertex_index].co
            u,v=(x,z) if abs(n.z)>.65 else (z,y) if abs(n.x)>.65 else (x,y)
            if k in ('photo','kilim','inventory','boy'):
                u,v=[(0,0),(1,0),(1,1),(0,1)][j]
                if k=='boy':u,v=.006+.488*u+.5*(k=='boy'),.006+.488*v+.5*(k=='rug')
            if k=='plaid':
                u,v=divmod(data.loops[i].vertex_index,51)
                u,v=u/30,v/20
            uv.data[i].uv=(u,v)
    ob=bpy.data.objects.new(name+' '+k,data)
    if name not in groups:
        groups[name]=bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(groups[name])
    groups[name].objects.link(ob)
    if k=='plaid' or name=='Pothos' and k in ['leaf','velour','moss']:
        ob.modifiers.new('Backing','SOLIDIFY').thickness=.0018
    sets['Room'].append(ob)
for key,objects in sets.items():
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(dest/(key+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/Office/MotherHouseOffice.blend').resolve()))
(dest/'Finishes.json').write_text(json.dumps(dict(finishes=[m for m in finishes if palette[m['name'][5:]].users]),indent=2))
