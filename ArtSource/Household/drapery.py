"""Run in background Blender. Simulations in metres, stored in plan millimetres."""
import bpy,json,math
from math import pi,cos,sin
from pathlib import Path
save=Path('ArtSource/Household/Drapery.json')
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
    mod.settings.quality=11;mod.settings.air_damping=12;mod.settings.mass=.23
    mod.settings.bending_stiffness=stiff
    mod.collision_settings.distance_min=.005
    mod.collision_settings.collision_quality=5
    mod.collision_settings.use_self_collision=True
    mod.collision_settings.self_distance_min=.0019
    for f in range(1,frames+1):
        bpy.context.scene.frame_set(f)
        ev=cloth.evaluated_get(bpy.context.evaluated_depsgraph_get())
        vs=[tuple(round(x*1000,2) for x in v.co) for v in ev.data.vertices]
    print(key,[(min(p[j] for p in vs),max(p[j] for p in vs)) for j in range(3)],flush=True)
    cache[key]=[n,m,vs]
    save.write_text(json.dumps(cache,separators=(',',':')))
# Nine brass rings draw a heavy linen curtain into a short section of the rail.
reset()
obstacle((2.535,0,.363),(.69,1.56,.49),.031)
obstacle((2.34,-.836,1.35),(1,.092,2.70))
def ticking(u,v):
    t=16*pi*u+v*(2.2*sin(14*u+2*v)+1.1*cos(7*u+3*v))
    x=2.141+(.034+.007*sin(7*u))*sin(t)-.021*v+.009*sin(12*v)*v
    z=-.729+.414*u+.105*u*v+.014*sin(8*u)*v
    y=2.086-(1.658+.023*cos(7*u)+.014*sin(u*23))*v
    return (x,z,y)
simulate('shower',80,64,ticking,lambda u,v:v==0 and abs(8*u-round(8*u))<.01,48,.15)
# Keep the top edge over the mirror casing, allowing the sides and hem to settle.
for key,w,d in [('guest',.520,.052),('bath',.656,.123)]:
    reset()
    obstacle((0,-d*.5,1.51),(w+.012,d+.024,.821),.013)
    def cloth(u,v):
        a=2*u-1
        fall=max(0,(v-.13)/.87)
        t=29*u+2.4*v+1.45*sin(7*u+3*v)
        ripple=.013*sin(t)+.008*sin(t*1.82+3*v)+.004*cos(t*3.1+8*v)
        return (a*(w*.5+.05+fall*.022),-(d+.044+ripple+fall*.034)*min(1,v/.13),1.952-.014*a**2-.012*sin(5*u)-fall*(.86+.029*sin(u*8)+.019*a)+ripple*.54)
    simulate(key,48,56,cloth,lambda u,v:v<.14,28,.13)
