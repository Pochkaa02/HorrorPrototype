"""Blender 5, from MotherHouse. Metres. Local axes: across view, away from house, height."""
import bpy, random, math
from math import sin,cos,pi,tau
from mathutils import Vector as V
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(841)
R=random.uniform
pick=random.choice
out=Path('Assets/Resources/Yard').resolve()
def start():
    global vs,fs,colors
    vs=[];fs=[];colors=[]
def finish(name):
    data=bpy.data.meshes.new(name)
    data.from_pydata(vs,[],fs);data.update()
    attr=data.color_attributes.new(name='Tint',type='BYTE_COLOR',domain='POINT')
    for v,c in zip(attr.data,colors):v.color_srgb=(*c,1)
    ob=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(ob)
    ob.rotation_euler.z=side*pi/2
    ob.data.materials.append(mat)
def geo(c,pts,polys):
    base=len(vs)
    vs.extend(pts)
    rgb=tuple(v/255 for v in bytes.fromhex(c))
    colors.extend([rgb]*len(pts))
    fs.extend([tuple(base+i for i in p) for p in polys])
def face(c,*pts):geo(c,pts,[tuple(range(len(pts)))])
def box(c,x,z,y,w,d,h):
    geo(c,[(x+i*w/2,z+j*d/2,y+k*h/2) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
def pole(c,a,b,r,end=None,n=5):
    a,b=V(a),V(b)
    w=(b-a).normalized();u=w.orthogonal().normalized();v=w.cross(u)
    geo(c,[p+rr*(cos(i*tau/n)*u+sin(i*tau/n)*v) for p,rr in [(a,r),(b,end or r)] for i in range(n)],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)])
def opening(x,z,h,w,t,lit):
    box('202831',x,z-.045,h,w+.23,.08,t+.23)
    box('9d9b8a',x,z-.097,h,w+.136,.05,t+.143)
    box('242830',x,z-.136,h,w,.05,t)
    tone=pick(['ffb55c','ffcf80','fa9941']) if lit else pick(['253748','445364','324255'])
    for i in [-1,1]:
        for j in [-1,1]:
            a=x+i*w*.248;b=h+j*t*.246
            face(tone,*[(a+l*(w*.24-.019),z-.164,b+q*(t*.24-.019)) for l,q in [(-1,-1),(1,-1),(1,1),(-1,1)]])
    box('c2b9a1',x,z-.125,h-t/2-.10,w+.31,.26,.095)
def house(x,z,w,height,tint):
    d=6.6
    box(tint,x,z+d/2,height/2,w,d,height)
    box('4c5154',x,z+d/2,.26,w+.12,d+.12,.52)
    peak=height+w*.41
    for a in [z,z+d]:face(tint,(x-w/2,a,height),(x+w/2,a,height),(x,a,peak))
    for s in [-1,1]:
        e=x+s*(w/2+.35)
        face('252d3a',(x,z-.36,peak+.06),(e,z-.36,height-.24),(e,z+d+.36,height-.24),(x,z+d+.36,peak+.06))
        pole('867f72',(x,z-.36,peak),(e,z-.36,height-.29),.115,None,4)
        box('9d998a',x+s*(w/2-.065),z-.04,height/2,.13,.11,height)
        opening(x+s*w*.318,z,1.61,1.18,1.38,pick([True,False]))
        if height>4:opening(x+s*w*.318,z,4.24,1.21,1.28,False)
    opening(x,z,height+1.03,.89,1.14,True)
    for s in [-1,1]:
        # Recessed side casements and attic shutters.
        for offset in [1.74,4.65]:
            X=x+s*(w/2+.05)
            box('868779',X,z+offset,1.62,.13,1.22,1.62)
            box('293b4d',X+.08*s,z+offset,1.62,.07,1.06,1.46)
            box('847a65',X+.126*s,z+offset,1.62,.03,.048,1.46)
            box('847a65',X+.126*s,z+offset,1.62,.03,1.06,.053)
        box('384347',x+s*.69,z-.07,height+1.03,.28,.08,1.36)
        for j in range(9):box('525853',x+s*.69,z-.12,height+.47+j*.14,.27,.037,.045)
    box('573b35',x+w*.25,z+4.8,peak-.22,.69,.81,2.3)
    box('3b3736',x+w*.25,z+4.8,peak+.95,.82,.92,.18)
    box('292c32',x,z-.09,1.23,1.27,.18,2.45)
    box('6a4735',x,z-.2,1.18,1.04,.07,2.32)
    opening(x,z-.24,1.73,.56,.62,False)
    box('373e48',x,z-.86,2.71,w*.83,1.92,.21)
    box('968c77',x,z-1.8,2.57,w*.83,.14,.15)
    box('605856',x,z-.82,.19,w*.82,1.83,.38)
    for s in [-1,1]:
        for a in [.15,.367]:box('9c957e',x+s*w*a,z-1.57,1.46,.117,.117,2.27)
        box('897d68',x+s*w*.26,z-1.58,1.09,w*.22,.086,.082)
        for i in range(9):box('716756',x+s*w*(.16+i*.024),z-1.58,.737,.045,.046,.68)
    for i in range(3):box('524d48',x,z-1.9-i*.25,.15-.055*i,1.8,.3,.30-.11*i)
def tree(x,z,H,near=False):
    bark=pick(['292829','39352e','292c2b','48403a'])
    def twig(a,angle,tilt,length,r,depth):
        b=a+V((cos(angle)*sin(tilt),sin(angle)*sin(tilt),cos(tilt)))*length
        pole(bark,a,b,r,r*.61,3 if r<.05 else 6)
        if depth:
            twig(b,angle+R(-.68,.68),tilt+R(-.4,.26),length*R(.65,.94),r*.67,depth-1)
            twig(b,angle+R(.72,2.5),tilt+R(-.32,.62),length*R(.46,.88),r*.49,depth-1)
        elif near and R(0,1)<.48:
            for i in range(3):
                p=b+V((R(-.09,.09),R(-.1,.1),R(-.05,.07)))
                face(pick(['b16825','7c4321','aa732e']),p,p+V((.055,.02,.048)),p+V((.02,.01,.107)),p+V((-.03,-.02,.065)))
    p=V((x,z,0))
    for j in range(7):
        q=p+V((R(-.2,.2),R(-.15,.15),H*.137))
        r=H*(.021-.0027*j)
        pole(bark,p,q,r,r*.83,8 if near else 5)
        if j>0:
            for k in range(2 if near else 1):
                twig(q,j*2.38+k*pi,R(.69,1.47),H*R(.096,.19),r*.39,4 if near else 1)
        p=q
def spruce(x,z,h):
    pole('282b28',(x,z,0),(x,z,h),h*.011,.03)
    for j in range(6):
        a=h*(.15+j*.14);r=h*(.18-.024*j)
        pts=[(x,z,a+h*.22)]+[(x+r*cos(t),z+r*sin(t),a+R(-.052,.052)*h) for t in [i*tau/9 for i in range(9)]]
        tint=pick(['172c30','273637','253436','1c3032'])
        # Irregular skirts keep the conifers from reading as stacked cones.
        for k in range(1,10):
            t=k*tau/9+j*1.21
            rad=r*(.71+.31*sin(k*11+j*9.7+x))
            pts[k]=(x+rad*cos(t),z+rad*sin(t),pts[k][2])
        geo(tint,pts,[(0,i+1,(i+1)%9+1) for i in range(9)])
def fence():
    for a in [-.01,.68]:
        box('453e32',0,8.83,.37+a,17.6,.072,.09)
    for j in range(105):
        x=-8.7+j*.167;h=R(1.16,1.27)
        c=pick(['635645','51463c','706152','615643','50483b'])
        box(c,x,8.87,h/2,.157,.048,h)
        face(c,(x-.078,8.844,h),(x+.078,8.844,h),(x+.051,8.844,h+.045),(x-.052,8.844,h+.045))
    for i in range(9):
        x=-8.7+i*2.175
        box('514238',x,8.74,.67,.146,.143,1.34)
        box('635747',x,8.74,1.355,.18,.18,.055)
def weeds(x,z,h):
    for i in range(11):
        a=R(0,tau);k=R(.25,.86)*h
        p=V((x+R(-.07,.07),z+R(-.07,.07),.009))
        b=p+V((cos(a)*k,sin(a)*k,h*R(.46,1.18)))
        c=(p+b)*.5+V((0,0,h*.13));v=V((sin(a)*.035,-cos(a)*.035,0))
        face(pick(['3f4829','626035','4a4c2d','6b5231']),p,c+v,b,c-v)
mat=bpy.data.materials.new('Blue hour')
mat.use_nodes=True
attr=mat.node_tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Tint'
mat.node_tree.links.new(attr.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])
for side,label in enumerate(['North','West','South','East']):
    start()
    # Trapezoids meet on diagonals, leaving the interior and cellar stairs clear.
    near=7.15 if side%2 else 6.15
    x0=6.15 if side%2 else 7.15
    face('393e30',(-x0,near,.005),(x0,near,.005),(72,72,.005),(-72,72,.005))
    if side==2:
        face('31343b',(-11,10,.014),(11,10,.014),(16,15,.014),(-16,15,.014))
        for a in [10,15]:box('72716b',0,a,.04,20,.17,.08)
        for x in [-8,7]:
            pole('554334',(x,9.82,0),(x,9.82,7.4),.14,.088,9)
            box('57483b',x,9.82,6.88,1.86,.12,.12)
        for i in range(3):
            for j in range(14):
                def wire(t):return (-8+i*.62+15*t,9.82,7.06-.81*sin(pi*t))
                pole('28292a',wire(j/14),wire((j+1)/14),.017)
    if side%2:fence()
    for i in range(95):
        x=R(-8.55,8.55)
        if side==2 and abs(x-.9)<1:continue
        weeds(x,R(8.14,8.71),R(.09,.46))
    for i in range(410):
        x=R(-7.5,7.5);z=R(near+.18,8.61)
        if side==2 and abs(x-.9)<1:continue
        p=V((x,z,.012));a=R(0,tau)
        v=V((cos(a),sin(a),0))*R(.034,.077);u=V((v.y,-v.x,0))*.55
        face(pick(['734627','59422c','6a502b','894e20']),p-v,p+u,p+v,p-u)
    finish(label+' verge')
    start()
    dist=[17.9,16.8,22.7,18.8][side]
    center=[-3,2.8,-4,-1.8][side]
    house(center,dist,7.4,3.45 if side in [1,2] else 5.45,['69504a','677582','65604e','4a6261'][side])
    house(center+(11 if center<0 else -11),dist+R(2,6),7.8,5.32,'545461')
    finish(label+' porches')
    start()
    for a in [-1,1]:
        tree(a*R(4.2,6.7),R(10,11.45),R(7,10),True)
    tree([-1.1,-3.46,2.16,1.88][side],10.28,R(6.5,8.5),True)
    for i in range(13):
        tree(R(-11,11),R(10.1,13),R(1.2,3.1))
    finish(label+' orchard')
    start()
    for j in range(25):
        z=R(26,48);x=R(-z,z)
        if j%4==0:tree(x,z,R(10,18))
        else:spruce(x,z,R(12,24))
    for a in [-1,1]:
        for j in range(7):spruce(a*R(12,18),R(13,26),R(8,15))
    finish(label+' ridge')
    start()
    for j in range(335):
        a=R(-8.8,8.8);b=R(9.2,15);h=R(0,6);l=R(.062,.16)
        face('01ff01',(a,b,h),(a+.009,b,h),(a+.016,b,h+l))
    for j in range(165*4):random.random()
    finish(label+' rainfall')
# Sky enclosure, dispatched in one draw.
side=0
start()
box('010101',0,0,0,145,145,138)
finish('Clouds')
bpy.ops.export_scene.fbx(filepath=str(out/'MotherHouseYard.fbx'),bake_anim=False,add_leaf_bones=False,colors_type='SRGB',use_tspace=False)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path('ArtSource/Yard/MotherHouseYard.blend').resolve()))
print('Triangles',sum(len(m.loop_triangles) for m in bpy.data.meshes))
