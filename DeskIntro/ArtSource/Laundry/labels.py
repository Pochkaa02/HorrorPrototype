from PIL import Image,ImageDraw,ImageFont,ImageChops
from pathlib import Path
from math import sin,cos,pi
out=Path('Assets/Resources/Laundry')
def label(x,y,text,h,c):
    font=ImageFont.truetype('/usr/share/fonts/liberation-serif-fonts/LiberationSerif-Regular.ttf',h)
    d.text((x,y),text,font=font,anchor='mm',fill=c)
def save(name):
    grain=Image.effect_noise(im.size,9).convert('RGB')
    ImageChops.add(im,grain,offset=-128).save(out/(name+'.png'))
cream='#efe6ce';dark='#243430';red='#a84329';blue='#32696c'
im=Image.new('RGB',(1536,320),dark);d=ImageDraw.Draw(im)
d.rounded_rectangle((10,10,1525,309),20,outline=cream,width=4)
label(205,128,'Westvale',79,cream);label(205,195,'D E L U X E   •   7 2',26,cream)
for x,t,r in [(505,'LOAD',78),(775,'TEMP',78),(1230,'CYCLE',118)]:
    for j in range(29):
        a=(j-14)*pi/18
        d.line([(x+sin(a)*v,162-cos(a)*v) for v in (r,r+(19 if j%4==0 else 9))],cream,4)
    label(x,275,t,27,cream)
label(1011,152,'RINSE',25,cream);label(1426,152,'SPIN',25,cream)
save('Dial')
im=Image.new('RGB',(512,704),cream);d=ImageDraw.Draw(im)
for i in range(12):
    for j in range(6):
        d.arc((i*80-120,j*24+406,i*80+60,j*24+546),185,350,blue,9)
d.ellipse((135,45,377,287),red);label(256,162,'72',152,cream)
label(256,343,'FOAM',141,dark);label(256,615,'PURE SOAP   /   2 LB',34,blue)
save('Soap')
for name,title,sub,c in [('Bluing','LAKE','BLUING',blue),('Bleach','PEARL','BLEACH',red),('Starch','LINEN','STARCH',dark)]:
    im=Image.new('RGB',(512,384),cream);d=ImageDraw.Draw(im)
    d.rectangle((9,10,503,373),outline=c,width=8)
    d.rectangle((23,24,488,360),outline=c,width=2)
    label(256,71,'C E D A R   M I L L',34,dark)
    d.polygon([(105,130),(407,130),(477,190),(407,249),(105,249),(35,190)],c)
    label(256,184,title,83,cream)
    label(256,296,sub,49,c)
    save(name)
im=Image.new('RGB',(584,336),cream);d=ImageDraw.Draw(im)
d.rectangle((6,6,578,330),outline=dark,width=6)
label(292,55,'WESTVALE   •   MODEL 72',39,dark)
d.line((24,92,560,92),fill=dark,width=3)
label(292,130,'120 V    60 Hz    10 A    TYPE W',27,dark)
label(292,190,'SERIAL    04 – 781 962',33,dark)
label(292,261,'DISCONNECT BEFORE SERVICE',26,red)
save('Rating')
