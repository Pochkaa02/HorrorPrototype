import bpy as b, math
from pathlib import Path
source = Path(__file__).resolve().parent
b.ops.wm.open_mainfile(filepath=str(source / 'MarthaBedroom.blend'))
roots=[o for o in b.context.scene.objects if o.type=='EMPTY' and o.name!='Studio']
b.ops.object.select_all(action='DESELECT')
for parent in roots:
 if parent.name.startswith('Curtains'):parent.location.y=1.145
 if parent.name=='Curtains -1':parent.location.x=-.89
 if parent.name.startswith('08'):
  parent.location.xy=(-1.61,-1.86)
  parent.rotation_euler.z=math.pi
  parent.scale.x=.94
 if parent.name.startswith('14'):
  parent.location.xy=(-1.96,-.38)
  parent.rotation_euler.z=1.46
 if parent.name.startswith('15'):parent.location.xy=(.11,-1.61)
 if parent.name.startswith(('09','10','11','12','13')):parent.location.x+=.025
 if parent.name.startswith(('01','02','03','Pillow')):
  parent.location.x=parent.location.x*.9-.48
  parent.location.y=parent.location.y*.92+.18
  parent.scale.x*=.90
  parent.scale.y*=.92
 if parent.name.startswith(('Nightstand','04','05','06','07')):
  parent.location.x+=(-.4 if parent.location.x<0 else -.56)
  parent.location.y+=.15
 for ob in parent.children:ob.select_set(True)
b.context.view_layer.objects.active=b.context.selected_objects[0]
b.ops.object.convert(target='MESH')
for parent in roots:
 pieces=list(parent.children)
 b.ops.object.select_all(action='DESELECT')
 for o in pieces:o.select_set(True)
 b.context.view_layer.objects.active=pieces[0]
 if len(pieces)>1:b.ops.object.join()
 o=b.context.view_layer.objects.active
 o.name='Bedroom '+parent.name
 matrix=o.matrix_world.copy()
 o.parent=None
 o.matrix_world=matrix
 b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 mesh=o.data
 if not mesh.uv_layers:mesh.uv_layers.new()
 uv=mesh.uv_layers.active.data
 for face in mesh.polygons:
  axis=max(range(3),key=lambda i:abs(face.normal[i]))
  for i in face.loop_indices:
   x,y,z=mesh.vertices[mesh.loops[i].vertex_index].co
   if 'Photograph' in o.name:
    uv[i].uv=((x+1.74)/.112+.5,(z-.625-.013)/.16)
   else:uv[i].uv=((y if axis==0 else x),y if axis==2 else z)
 for vert in mesh.vertices:vert.co.x *= -1
 mesh.flip_normals()
 mesh.update()
b.ops.object.select_all(action='DESELECT')
for o in b.context.scene.objects:
 if o.name.startswith('Bedroom '):o.select_set(True)
print('EXPORT',len(b.context.selected_objects))
b.ops.export_scene.fbx(filepath=str(source.parents[1] / 'Assets/Resources/MarthaBedroom.fbx'),use_selection=True,object_types={'MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False)
