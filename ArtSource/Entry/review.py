import bpy,os,sys
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=os.path.abspath('ArtSource/Entry/MotherHouseEntry.blend'))
s=bpy.context.scene
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.use_denoising=True
s.render.resolution_x=1050;s.render.resolution_y=800;s.render.resolution_percentage=100
s.world=bpy.data.worlds.new('Dusk');s.world.color=(.16,.21,.33)
def block(loc,size,color):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.dimensions=size
    m=bpy.data.materials.new('Backdrop');m.diffuse_color=(*color,1)
    m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs[0].default_value=(*color,1)
    o.data.materials.append(m)
    mod=o.modifiers.new('edge','BEVEL');mod.width=.007;mod.segments=2
def aim(o,pos,target):
    o.location=pos;o.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
def light(pos,target,power,col,size):
    bpy.ops.object.light_add(type='AREA')
    o=bpy.context.object;aim(o,pos,target);o.data.energy=power;o.data.color=col;o.data.size=size
def point(pos,power):
    bpy.ops.object.light_add(type='POINT',location=pos)
    o=bpy.context.object;o.data.energy=power;o.data.color=(1,.55,.24);o.data.shadow_soft_size=.16
for a,b in [(-3.8,-1.44),(-.36,3.4)]:
    for j in range(17):
        block(((a+b)/2,-4.54,.154+j*.164),(b-a,.146,.162),(.115,.17,.14))
    block(((a+b)/2,-4.446,1.45),(b-a,.05,2.76),(.45,.35,.23))
block((-.9,-4.446,2.55),(1.08,.05,.66),(.45,.35,.23))
block((-.9,-4.54,2.55),(1.08,.154,.66),(.115,.17,.14))
for i in range(25):block((.35,-4.5-(i+.5)*.148,.047),(8.4,.146,.054),(.114,.079,.055))
for i in range(36):block((-2+i*.15,-2,.05),(.149,5,.052),(.16,.092,.048))
block((-1.98,-2,1.5),(.13,4.86,2.85),(.4,.33,.26))
block((3,-2,1.5),(.13,4.86,2.85),(.4,.33,.26))
block((.5,-2,2.85),(5,5,.1),(.42,.36,.29))
light((-1.6,-7,3.9),(-1,-4.5,1),132,(.65,.8,1),3)
light((1,-6,1.4),(-.4,-4.5,.8),55,(1,.73,.56),2)
point((.08,-4.98,1.85),36)
light((.6,-2.2,2.25),(-1.65,-3,.9),74,(1,.72,.52),2)
point((-.88,-3.61,2.27),65)
light((1.2,-3,2.25),(2.4,-3,.5),65,(1,.72,.52),1.5)
bpy.ops.object.camera_add()
s.camera=bpy.context.object
for name,pos,target,lens in [('Porch',(.03,-8.6,1.53),(-.86,-4.58,1.12),36),('Hall',(.14,-.74,1.62),(-1.12,-3.48,1.33),25),('Shoes',(-.86,-2.44,1.15),(-1.72,-2.92,.64),51),('Lantern',(.67,-5.58,1.96),(.08,-4.8,1.85),51),('Cartons',(.64,-2.32,1.33),(2.56,-3.04,1.02),26)]:
    if '--' in sys.argv and name not in sys.argv:continue
    aim(s.camera,pos,target);s.camera.data.lens=lens
    s.render.filepath=os.path.abspath('Previews/EntryInterior/Dusk-'+name+'.png')
    bpy.ops.render.render(write_still=True)
