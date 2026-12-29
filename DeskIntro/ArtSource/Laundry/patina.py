from PIL import Image, ImageDraw, ImageFilter, ImageChops
import random
r=random.Random(182)
size=1024
def field(scales):
    result=Image.new('L',(size,size),128)
    for w,h,amp in scales:
        src=Image.frombytes('L',(w,h),bytes(max(0,min(255,int(r.gauss(128,amp)))) for _ in range(w*h)))
        result=ImageChops.add(result,src.resize(result.size,Image.Resampling.BICUBIC),offset=-128)
    return result
cloud=field([(9,9,22),(34,34,16),(136,136,14),(563,563,11),(1024,1024,11)])
streak=field([(113,8,18),(511,61,24),(1024,1024,13)])
grain=field([(14,87,14),(41,430,23),(124,953,18),(1024,1024,16)])
draw=ImageDraw.Draw(grain)
for _ in range(840):
    x,y=r.randrange(size),r.randrange(size)
    draw.line((x,y,x+r.randrange(2,70),y+r.randrange(-2,3)),r.choice([29,80,211]),r.choice([1,1,2]))
Image.merge('RGB',(cloud,streak,grain)).save('Assets/Resources/Laundry/Patina.png')
rain=Image.new('L',(size,size),0)
d=ImageDraw.Draw(rain)
for j in range(5800):
    x,y=r.randrange(size),r.randrange(size);w=r.choices([1,2,3,4],[68,21,9,2])[0]
    if w>2 and r.random()<.31:
        d.line([(x+r.randint(-1,1),y-6*i) for i in range(r.randrange(5,23))],52,2)
    d.ellipse((x-w,y-1.4*w,x+w,y+w),100)
    d.ellipse((x-w*.6,y,x+w*.6,y+w),240)
rain.filter(ImageFilter.GaussianBlur(.63)).save('Assets/Resources/Laundry/Rain.png')
