"""Generate a worn octagon and dot ceramic floor. Run in MotherHouse."""
from PIL import Image,ImageDraw,ImageChops,ImageFilter
from random import Random
from math import sin,cos
rng=Random(403)
W,H=1920,1536
im=Image.new('RGB',(W,H),'#544f43')
d=ImageDraw.Draw(im)
def tone(col,v):
    return tuple(c+v for c in col)
for i in range(10):
    for j in range(8):
        x,y=i*192,j*192
        c=tone((184,176,151),rng.randint(-18,14))
        for a,t in [(2,-60),(3,-29),(5,16),(6,0)]:
            b=192-a;l=36+a//2;r=192-l
            d.polygon([(x+u,y+v) for u,v in [(l,a),(r,a),(b,l),(b,r),(r,b),(l,b),(a,r),(a,l)]],tone(c,t))
        for k in range(rng.randint(0,8)):
            u=x+rng.randint(40,148);v=y+rng.choice([4,187])
            d.ellipse((u-2,v-2,u+rng.randint(1,6),v+3),tone(c,-rng.randint(24,95)))
        if rng.random()<.16:
            u=x+3;v=y+rng.randint(54,134)
            for k in range(rng.randint(7,16)):
                a=u+rng.randint(3,12);b=v+rng.randint(-10,10)
                d.line((u,v,a,b),tone(c,-84),rng.choice([1,2]))
                u,v=a,b
for x in range(0,W+1,192):
    for y in range(0,H+1,192):
        c=tone((52,86,81),rng.randint(-13,13))
        for r,t in [(33,-26),(31,32),(29,0)]:
            d.polygon([(x+r,y),(x,y+r),(x-r,y),(x,y-r)],tone(c,t))
for _ in range(390):
    x,y=rng.randrange(W),rng.randrange(H)
    a=rng.random()*6.28
    d.line((x,y,x+cos(a)*rng.randrange(8,51),y+sin(a)*rng.randrange(6,43)),rng.choice(['#afa78f','#837969','#cec4ae']),1)
for size,depth in [(10,11),(47,9),(240,7),(W,9)]:
    noise=Image.frombytes('L',(size,size*4//5),bytes(max(0,min(255,int(rng.gauss(128,depth)))) for _ in range(size*(size*4//5)))).resize(im.size,Image.Resampling.BICUBIC)
    im=ImageChops.add(im,noise.convert('RGB'),offset=-128)
mask=Image.new('L',im.size,0)
d=ImageDraw.Draw(mask)
d.rectangle((10,10,W-10,H-10),outline=145,width=58)
d.ellipse((-320,50,480,690),fill=110)
d.ellipse((200,-350,1780,280),fill=98)
im=Image.composite(ImageChops.multiply(im,Image.new('RGB',im.size,'#736549')),im,mask.filter(ImageFilter.GaussianBlur(65)))

# Contact shadows in the floor UVs, in millimetres from the plan.
for blur,opacity in [(55,116),(9,158)]:
    mask=Image.new('L',im.size,0)
    d=ImageDraw.Draw(mask)
    def contact(x,z,w,l):
        u=(x+6850)*W/2750;v=(100-z)*H/2200
        d.ellipse((u-w*.35,v-l*.35,u+w*.35,v+l*.35),opacity)
    contact(-6490,-1570,772,783)
    contact(-5560,-298,590,411)
    for x in [-6020,-4520]:
        for z in [-475,-55]:contact(x,z,155,155)
    for x in [-6732,-6268]:
        for z in [-858,-306]:contact(x,z,103,95)
    for x in [-4960,-4640]:
        for z in [-556,-232]:contact(x,z,82,82)
    if blur>10:
        contact(-5270,-185,1962,783);contact(-6500,-582,563,673)
    im=Image.composite(Image.new('RGB',im.size,(28,21,17)),im,mask.filter(ImageFilter.GaussianBlur(blur)))
im.save('Assets/Resources/Laundry/Octagon.jpg',quality=95)
