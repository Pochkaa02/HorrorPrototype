"""Extract the downloaded CC0 GLB assemblies into Unity-ready mesh data and PBR maps.
Original GLBs and source/license records remain beside the conversion output.
No geometry is generated: all vertices, normals, UVs and triangles come from the GLBs.
"""
from pathlib import Path
import json,struct,re,math
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]/'Assets/Art/SingleDoors'
SOURCES={
 'Entry':('solid-panel-door.glb','https://www.innerscene.com/tools/library/3d-parts/panel-panel-entry-door-c7a6a51c'),
 'Interior':('flush-interior-door.glb','https://www.innerscene.com/tools/library/3d-parts/flush-flush-interior-door-9f1bd691')}
for kind,(filename,url) in SOURCES.items():
 root=ROOT/kind;binary=(root/filename).read_bytes();chunks=[];offset=12
 while offset<len(binary):
  length,typ=struct.unpack_from('<II',binary,offset);chunks.append((typ,binary[offset+8:offset+8+length]));offset+=8+length
 gltf=json.loads(next(b for t,b in chunks if t==0x4E4F534A));buf=next(b for t,b in chunks if t==0x004E4942)
 (root/'LICENSE.txt').write_text('Original model: Innerscene\nSource: '+url+'\nLicense: CC0 1.0 https://creativecommons.org/publicdomain/zero/1.0/\nOriginal geometry and PBR maps retained. Coordinate conversion: glTF right-handed to Unity left-handed (Z reflection and winding reversal).\n')
 images=[]
 for i,im in enumerate(gltf.get('images',[])):
  view=gltf['bufferViews'][im['bufferView']];data=buf[view.get('byteOffset',0):view.get('byteOffset',0)+view['byteLength']]
  ext='png' if im.get('mimeType')=='image/png' else 'jpg';p=root/f'image-{i}.{ext}';p.write_bytes(data);images.append(p)
 def texture(info):return images[gltf['textures'][info['index']]['source']] if info else None
 def accessor(index):
  a=gltf['accessors'][index];v=gltf['bufferViews'][a['bufferView']];typ={5126:'f',5125:'I',5123:'H',5121:'B',5122:'h',5120:'b'}[a['componentType']];n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']];fmt='<'+typ*n
  stride=v.get('byteStride',struct.calcsize(fmt));offset=v.get('byteOffset',0)+a.get('byteOffset',0)
  return [list(struct.unpack_from(fmt,buf,offset+i*stride)) for i in range(a['count'])]
 def identity():return [[float(r==c) for c in range(4)] for r in range(4)]
 def multiply(a,b):return [[sum(a[r][k]*b[k][c] for k in range(4)) for c in range(4)] for r in range(4)]
 def transform(node):
  if 'matrix' in node:return [[node['matrix'][r+c*4] for c in range(4)] for r in range(4)]
  x,y,z,w=node.get('rotation',[0,0,0,1]);r=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]
  m=identity();scale=node.get('scale',[1,1,1]);translation=node.get('translation',[0,0,0])
  for i in range(3):
   for j in range(3):m[i][j]=r[i][j]*scale[j]
   m[i][3]=translation[i]
  return m
 def inverse3(m):
  a,b,c=m[0][:3];d,e,f=m[1][:3];g,h,i=m[2][:3];det=a*(e*i-f*h)-b*(d*i-f*g)+c*(d*h-e*g)
  return [[x/det for x in row] for row in [[e*i-f*h,c*h-b*i,b*f-c*e],[f*g-d*i,a*i-c*g,c*d-a*f],[d*h-e*g,b*g-a*h,a*e-b*d]]]
 def flatten(values):return [float(x) for v in values for x in v]
 materials=[]
 for i,m in enumerate(gltf['materials']):
  p=m.get('pbrMetallicRoughness',{});mr=texture(p.get('metallicRoughnessTexture'));normal=texture(m.get('normalTexture'));occ=texture(m.get('occlusionTexture'))
  packed=''
  if mr:
   a=Image.open(mr).convert('RGB');metal=a.getchannel('B').point(lambda v:int(v*p.get('metallicFactor',1)));smooth=a.getchannel('G').point(lambda v:255-int(v*p.get('roughnessFactor',1)));zero=Image.new('L',a.size,0);packed=f'material-{i}-metal-smooth.png';Image.merge('RGBA',(metal,zero,zero,smooth)).save(root/packed)
  occlusion=''
  if occ:
   a=Image.open(occ).convert('RGB').getchannel('R');occlusion=f'material-{i}-ao.png';Image.merge('RGB',(a,a,a)).save(root/occlusion)
  albedo=texture(p.get('baseColorTexture'))
  materials.append(dict(name=m.get('name',f'Material {i}'),color=p.get('baseColorFactor',[1,1,1,1]),albedo=albedo.name if albedo else '',normal=normal.name if normal else '',packed=packed,ao=occlusion,metal=p.get('metallicFactor',1),smooth=1-p.get('roughnessFactor',1),bump=m.get('normalTexture',{}).get('scale',1)))
 parts=[];pivots=[]
 def visit(index,parent):
  node=gltf['nodes'][index];world=multiply(parent,transform(node));name=node.get('name',str(index));frame=name.lower().startswith('frame')
  if 'hinge knuckle' in name.lower() or 'hinge barrel' in name.lower():pivots.append([world[0][3],world[1][3],-world[2][3]])
  if 'mesh' in node:
   inv=inverse3(world)
   for prim in gltf['meshes'][node['mesh']]['primitives']:
    if prim.get('mode',4)!=4:raise ValueError('Only triangle primitives are expected')
    a=prim['attributes'];positions=[];normals=[]
    for v in accessor(a['POSITION']):
     v=v+[1];point=[sum(world[r][k]*v[k] for k in range(4)) for r in range(3)];point[2]*=-1;positions.append(point)
    for v in accessor(a['NORMAL']):
     n=[sum(v[j]*inv[j][i] for j in range(3)) for i in range(3)];n[2]*=-1;length=math.sqrt(sum(x*x for x in n));normals.append([x/length for x in n])
    uv=accessor(a['TEXCOORD_0']) if 'TEXCOORD_0' in a else [[0,0] for _ in positions]
    for v in uv:v[1]=1-v[1]
    raw=[v[0] for v in accessor(prim['indices'])];indices=[]
    for i in range(0,len(raw),3):indices.extend([raw[i],raw[i+2],raw[i+1]])
    parts.append(dict(name=name,frame=frame,material=prim.get('material',0),vertices=flatten(positions),normals=flatten(normals),uv=flatten(uv),triangles=indices))
  for child in node.get('children',[]):visit(child,world)
 for n in gltf['scenes'][gltf.get('scene',0)]['nodes']:visit(n,identity())
 if not pivots:raise ValueError('No original hinge axis found in '+kind)
 pivot=[sum(p[i] for p in pivots)/len(pivots) for i in range(3)];pivot[1]=0
 data=dict(kind=kind,hinge=pivot,materials=materials,parts=parts)
 (root/'unity-door-data.json').write_text(json.dumps(data,separators=(',',':')))
 print(kind,len(parts),'parts;',sum(len(p['triangles'])//3 for p in parts),'triangles; hinge',pivot)
