"""Run with Blender Python. A continuous tile of aged ash with knots and raised fibres."""
import bpy,numpy as np
from pathlib import Path
rng=np.random.default_rng(3687)
N=1536
y,x=np.mgrid[0:N,0:N]/N
def noise(u,v):
    field=rng.standard_normal((v,u))
    a,b=x*u,y*v
    i=a.astype(int);j=b.astype(int);s=a-i;t=b-j
    return (field[j,i]*(1-s)+field[j,(i+1)%u]*s)*(1-t)+(field[(j+1)%v,i]*(1-s)+field[(j+1)%v,(i+1)%u]*s)*t
broad=noise(8,16);small=noise(54,138)
w=y+.007*noise(5,8)+.0015*noise(15,38)+.0004*small
knot=np.zeros_like(w)
for a,b,scale in [(.14,.18,.95),(.69,.37,.5),(.44,.74,.69),(.91,.91,.55),(.33,.45,.48)]:
    r=np.sqrt(((x-a)*.41)**2+(y-b)**2)/scale
    w-=(y-b)*np.exp(-(r/.039)**2)*1.35
    knot+=np.exp(-(r/.011)**2)*.61+np.exp(-(r/.036)**2)*.15*np.sin(r*560)
rings=np.sin(2*np.pi*w*86+np.sin(2*np.pi*w*11)*5+broad)
fibres=noise(61,1220)*.081+noise(13,694)*.067
light=.81+.068*broad+.033*small-.114*np.maximum(rings,0)**6+fibres-knot+.042*rng.standard_normal(x.shape)
rgba=np.stack((light*1.03,light*.94,light*.81,np.ones_like(x)),axis=-1)
a=bpy.data.images.new('Sawn ash',width=N,height=N)
a.pixels.foreach_set(np.clip(rgba,0,1).astype('f').flatten())
a.filepath_raw=str(Path('Assets/Resources/Laundry/Ash.png').resolve());a.file_format='PNG';a.save()
