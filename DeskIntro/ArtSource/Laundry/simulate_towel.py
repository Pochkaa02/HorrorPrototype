"""Settle a terry towel against a rounded proxy lid. Export only the final shape."""
import bpy,json
from math import sin,cos
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.mesh.primitive_cube_add(size=1,location=(-6.49,-1.57,.528))
lid=bpy.context.object
lid.dimensions=(.66,.682,.895)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
m=lid.modifiers.new('Lid radius','BEVEL')
m.width=.019;m.segments=5
bpy.ops.object.modifier_add(type='COLLISION')
lid.collision.thickness_outer=.006
lid.collision.cloth_friction=40
n,m=30,54
pts=[]
for i in range(n+1):
    u=i/n
    for j in range(m+1):
        v=j/m
        a=.009*sin(u*20+v*2.3)+.007*sin(u*9+v*3)
        pts.append((-6.593+.78*v+.026*u,-1.81+.38*u+.029*v,1.002+a))
mesh=bpy.data.meshes.new('Towel')
mesh.from_pydata(pts,[],[(i,i+1,i+m+2,i+m+1) for i in range(n*(m+1)) if i%(m+1)<m])
cloth=bpy.data.objects.new('Terry',mesh)
bpy.context.collection.objects.link(cloth)
pin=cloth.vertex_groups.new(name='Hold')
pin.add([i*(m+1) for i in range(n+1)],1,'REPLACE')
mod=cloth.modifiers.new('Cotton','CLOTH')
mod.settings.vertex_group_mass='Hold'
mod.settings.quality=7
mod.settings.mass=.26
mod.settings.bending_stiffness=.32
mod.settings.air_damping=3
mod.collision_settings.distance_min=.006
mod.collision_settings.collision_quality=5
for i in range(1,43):
    bpy.context.scene.frame_set(i)
    ev=cloth.evaluated_get(bpy.context.evaluated_depsgraph_get())
    verts=[tuple(round(x*1000,2) for x in v.co) for v in ev.data.vertices]
print(verts[15*(m+1)::6][:10],min(p[2] for p in verts))
assert all(p[0]>-6158 for p in verts if p[2]<948)
Path('ArtSource/Laundry/Towel.json').write_text(json.dumps(verts))
