"""Run in background Blender. Simulations in metres, stored in plan millimetres."""
import bpy,json,math
from math import pi,cos,sin
from pathlib import Path
save=Path('ArtSource/Laundry/Cloth.json')
cache={}
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def obstacle(center,dims,r=.01):
    bpy.ops.mesh.primitive_cube_add(size=1,location=center)
    ob=bpy.context.object
    ob.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    m=ob.modifiers.new('Rounded proxy','BEVEL');m.width=r;m.segments=4
    bpy.ops.object.modifier_add(type='COLLISION')
    ob.collision.thickness_outer=.004;ob.collision.cloth_friction=55
def simulate(key,n,m,fn,pinned,frames,stiff=.12):
    pts=[fn(i/n,j/m) for i in range(n+1) for j in range(m+1)]
    data=bpy.data.meshes.new(key)
    data.from_pydata(pts,[],[(i,i+1,i+m+2,i+m+1) for i in range(n*(m+1)) if i%(m+1)<m])
    cloth=bpy.data.objects.new(key,data)
    bpy.context.collection.objects.link(cloth)
    pins=cloth.vertex_groups.new(name='Hold')
    pins.add([i*(m+1)+j for i in range(n+1) for j in range(m+1) if pinned(i/n,j/m)],1,'REPLACE')
    mod=cloth.modifiers.new('Cotton','CLOTH')
    mod.settings.vertex_group_mass=pins.name
    mod.settings.quality=7;mod.settings.air_damping=5;mod.settings.mass=.23
    mod.settings.bending_stiffness=stiff
    mod.collision_settings.distance_min=.005
    mod.collision_settings.collision_quality=5
    mod.collision_settings.use_self_collision=True
    mod.collision_settings.self_distance_min=.005
    for f in range(1,frames+1):
        bpy.context.scene.frame_set(f)
        ev=cloth.evaluated_get(bpy.context.evaluated_depsgraph_get())
        vs=[tuple(round(x*1000,2) for x in v.co) for v in ev.data.vertices]
    print(key,[(min(p[j] for p in vs),max(p[j] for p in vs)) for j in range(3)],flush=True)
    cache[key]=[n,m,vs]
    save.write_text(json.dumps(cache,separators=(',',':')))
reset()
# Watertight collision proxy follows the rolled edge of the enamel basin.
obstacle((0,0,-.05),(.65,.66,.1))
rings=[(.001,.012),(.10,.012),(.123,.021),(.144,.053),(.167,.115),(.171,.128),(.183,.131),(.19,.123),(.178,.111),(.137,.023),(.101,.005),(.001,.005)]
verts=[(r*cos(i*pi/32),r*sin(i*pi/32),h) for r,h in rings for i in range(64)]
mesh=bpy.data.meshes.new('Washbowl')
mesh.from_pydata(verts,[],[(j*64+i,(j+1)*64+i,(j+1)*64+(i+1)%64,j*64+(i+1)%64) for j in range(len(rings)-1) for i in range(64)])
bowl=bpy.data.objects.new('Washbowl',mesh)
bpy.context.collection.objects.link(bowl)
bpy.context.view_layer.objects.active=bowl
bowl.select_set(True)
bpy.ops.object.modifier_add(type='COLLISION')
bowl.collision.thickness_outer=.004
bowl.collision.cloth_friction=65
simulate('basin',26,34,lambda u,v:((u-.5)*.214+.017*sin(5*v),.157-.356*v+.012*sin(7*u),.174+.022*sin(15*u+3*v)+.012*cos(18*v+8*u)),lambda u,v:False,26,.21)
for j in range(2):
    reset()
    obstacle((.114,0,-.42),(.037,1,1.4))
    def hanging(u,v):
        t=(u-.5);w=.084+.27*min(1,v*3)
        return (-.018+.027*sin(19*u+j+v*4)+.01*cos(10*u+v*3)-.048*v,t*w,-v*(.86+.133*j)-.135*abs(t)+.064*sin(4*u+j)*v)
    simulate('peg'+str(j),28,46,hanging,lambda u,v:v==0 and abs(u-.5)<.065,42,.18)
reset()
obstacle((0,0,-.22),(.66,.68,.44),.019)
def lid(u,v):
    return (-.071+.705*v+.027*u,-.218+.383*u+.014*sin(v*5),.026+.009*cos(15*u+v*3)+.004*sin(32*u+v*4))
simulate('washer',36,58,lid,lambda u,v:v==0,51,.27)
reset()
obstacle((0,0,-.16),(.464,.37,.32),.046)
simulate('hamper',24,38,lambda u,v:((u-.5)*.218+.019*sin(6*v),.071-.49*v,.054+.019*sin(16*u+5*v)+.01*cos(v*23)),lambda u,v:v==0,36,.11)
for j in range(4):
    reset()
    obstacle((0,0,-.035),(.53,.45,.07))
    def folded(u,v):
        t=v*pi*2
        if v<.43:y=-.119+.24*v/.43;z=.023
        elif v<.57:
            a=(v-.43)*pi/.14
            y=.121+.016*sin(a);z=.039-.016*cos(a)
        else:y=.121-.231*(v-.57)/.43;z=.055
        return (.357*(u-.5)+.009*sin(v*4+j),y+.005*sin(12*u+j)+.018*u*cos(j),z+.006*sin(13*u+2*v+j)+.004*sin(t*3+j))
    simulate('fold'+str(j),16,34,folded,lambda u,v:.42<=v<=.58,18,.35)
reset()
obstacle((0,0,-.025),(.6,.6,.05))
simulate('sock',10,22,lambda u,v:(.088*min(1,v*2)+.042*(u-.5)*v,.095*max(0,2*v-1)+.045*(u-.5)*(1-v),.033+.006*sin(u*8+v*7)),lambda u,v:False,16,.06)
