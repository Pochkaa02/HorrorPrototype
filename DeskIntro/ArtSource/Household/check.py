"""Run after export. Validate room material links, geometry, and visible sanitary fittings."""
from pathlib import Path
import bpy
import json
from mathutils import Vector
from math import isfinite

for room in ['Bath','Guest','Gallery','Pantry','Hearth','Keepsakes','Restoration']:
    bpy.ops.wm.open_mainfile(filepath=str(Path('ArtSource/Household',room+'.blend').resolve()))
    scene=bpy.context.scene
    dg=bpy.context.evaluated_depsgraph_get()
    finishes=json.loads(Path('Assets/Resources',room,'Finishes.json').read_text())['finishes']
    expected={entry['name'] for entry in finishes}
    actual=set()
    for ob in scene.objects:
        if ob.type!='MESH':continue
        assert len(ob.data.materials)==1,ob.name
        actual.add(ob.data.materials[0].name)
        assert len(ob.data.polygons)>0 and ob.data.uv_layers.active,ob.name
        assert all(isfinite(t) for point in ob.bound_box for t in point),ob.name
    assert actual==expected,(room,actual^expected)
    def visible(origin,axis,name):
        hit,point,normal,face,obj,matrix=scene.ray_cast(dg,Vector(origin),Vector(axis),distance=3)
        assert hit and obj.name.startswith(name),(room,name,obj and obj.name,point)
    if room in ('Bath','Guest'):
        x,z=(.798,.544) if room=='Bath' else (-.337,4.99)
        visible((x+.007,z+.007,1.03),(0,0,-1),'Scalloped washbasin ink')
        for a,b in ((.09,0),(-.09,0),(0,.07),(0,-.07)):
            visible((x+a,z+b,.93),(0,0,-1),'Scalloped washbasin milk')
        for h in (1.18,1.54,1.84):
            for offset in (-.21,0,.21):
                if room=='Bath':visible((.798+offset,0,h),(0,1,0),'Linen shroud')
                else:visible((-1,4.99+offset,h),(1,0,0),'Linen shroud')
    if room=='Gallery':
        visible((.53,4.46,-.56),(0,-1,0),'Return soffit')
    print(room,'checked',len(scene.objects),'meshes',len(actual),'finishes',flush=True)
