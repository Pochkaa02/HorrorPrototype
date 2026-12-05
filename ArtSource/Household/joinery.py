"""Run in factory-startup background Blender from MotherHouse. Millimetres in plan, then elevation."""
import bpy,bmesh,json,os,random
from math import *
from mathutils import Vector as V
from pathlib import Path
random.seed(72)
bpy.ops.wm.read_factory_settings(use_empty=True)
palette={}
finishes=[]
def finish(key,color,gloss=.35,metal=0,alpha=1,light=0,texture=None):
    rgb=[(v/255)**2.2 for v in bytes.fromhex(color)]
    m=bpy.data.materials.new('Home_'+key)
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
finish('zinc','787976',.41,.45)
finish('paper','af8255',.15)
finish('label','e7d5ae',.19)
finish('olive','666636',.24)
finish('cotton','e6d9bc',.1)
printUV={}
def print_stock(k,path):
    finish(k,'ffffff',.18)
    tree=palette[k].node_tree
    tex=tree.nodes.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(Path('Assets/Resources',path).resolve()))
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    tree.links.new(tex.outputs['Color'],bs.inputs[0])
def save(room):
    dest=Path('Assets/Resources',room).resolve()
    dest.mkdir(exist_ok=True)
    sets={'Room':[]}
    groups={}
    for key,path in {"walnut":"Laundry/Ash.png","rim":"Laundry/Ash.png","oak":"Laundry/Ash.png","carpet":"Gallery/Runner.jpg","octagon":"Laundry/Octagon.jpg"}.items():
        if not any(mat==key for _,mat in M):continue
        tree=palette[key].node_tree
        tex=tree.nodes.new("ShaderNodeTexImage")
        tex.image=bpy.data.images.load(str(Path("Assets/Resources",path).resolve()),check_existing=True)
        bs=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
        mix=tree.nodes.new("ShaderNodeMixRGB");mix.blend_type="MULTIPLY";mix.inputs[0].default_value=1
        mix.inputs[1].default_value=palette[key].diffuse_color
        tree.links.new(tex.outputs["Color"],mix.inputs[2]);tree.links.new(mix.outputs[0],bs.inputs[0])
    for (name,k),(vs,fs,sm) in M.items():
        data=bpy.data.meshes.new(name+' '+k)
        data.from_pydata(vs,[],fs);data.materials.append(palette[k])
        for p,s in zip(data.polygons,sm):p.use_smooth=s
        if (name,k) not in clothUV and (name,k) not in printUV and k!="octagon":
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
                if k=='octagon':
                    u,v=[(0,0),(1,0),(1,1),(0,1)][j]
                if (name,k) in printUV:u,v=printUV[name,k][data.loops[i].vertex_index]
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
        if (name,k) in clothUV:
            if k in ('cotton','stripe','flax') and len(vs)>650:
                smooth=ob.modifiers.new('Relax weave','SMOOTH')
                smooth.factor=.61;smooth.iterations=3
            mod=ob.modifiers.new('Backing','SOLIDIFY');mod.thickness=.005;mod.offset=0
    
        sets['Room'].append(ob)
    for key,objects in sets.items():
        bpy.ops.object.select_all(action='DESELECT')
        for ob in objects:ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(dest/(key+'.fbx')),use_selection=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/Household/'+room+'.blend').resolve()))
    (dest/'Finishes.json').write_text(json.dumps(dict(finishes=[m for m in finishes if palette[m['name'][5:]].users]),indent=2))

def framed_print(folder,index,wall,side,z,y,w,h,inner_w,inner_h):
    """Single paper print under a narrow, raised rim. Total projection 15 mm."""
    k='Plate'+str(index)
    print_stock(k,folder+'/'+k+'.png')
    block('walnut',wall+side*6,z,y,12,w,h,2)
    block('metal',wall+side*12,z,y,3,w-21,h-21,1)
    block('pages',wall+side*13.5,z,y,2,w-29,h-29,.6)
    # Atlas orientation follows the observer on each side of the corridor.
    vs=[(wall+side*15,z+side*u*inner_w*.5,y+v*inner_h*.5) for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    mesh(k,vs,[(0,1,2,3)],False)
    printUV[group,k]=[(0,0),(1,0),(1,1),(0,1)]
