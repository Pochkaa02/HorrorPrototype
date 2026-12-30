import sys
from PIL import Image,ImageDraw,ImageFont,ImageChops
from pathlib import Path
out=Path("Assets/Resources/Office")
def worn(im,amount):
    grain=Image.effect_noise(im.size,amount)
    return ImageChops.add(im,grain.convert('RGB'),offset=-128)
im=Image.new('RGB',(1000,1400),'#834439')
d=ImageDraw.Draw(im)
gold='#bd9164';navy='#283a40';dust='#b6a58a';rust='#803c31'
def diamond(x,y,w,h,c):
    d.polygon([(x-w,y),(x,y-h),(x+w,y),(x,y+h)],c)
def flower(x,y,r):
    diamond(x,y,r,r,gold);diamond(x,y,r*.72,r*.72,navy)
    d.ellipse((x-r*.3,y-r*.3,x+r*.3,y+r*.3),dust)
for i,c in [(5,gold),(11,navy),(24,dust),(28,rust),(36,navy),(98,gold),(105,rust),(112,navy),(124,gold),(129,rust)]:
    d.rectangle((i,i,999-i,1399-i),c)
for x in range(68,950,48):
    for y in (67,1332):flower(x,y,24)
for y in range(115,1300,48):
    for x in (67,932):flower(x,y,24)
for i in range(9):
    for j in range(14):
        flower(180+i*80,180+j*80,19)
        if i<8 and j<13:diamond(220+i*80,220+j*80,7,12,dust)
for r,c in [(343,gold),(337,navy),(300,rust),(287,dust),(277,navy),(190,gold),(181,rust),(107,navy)]:
    diamond(500,700,r,r*1.54,c)
for i in range(12):
    import math
    a=math.pi*i/6
    flower(500+136*math.cos(a),700+209*math.sin(a),28)
flower(500,700,66)
worn(im,22).save(out/'Kilim.jpg',quality=91)
im=Image.new('RGB',(768,1024),'#decda9');d=ImageDraw.Draw(im)
serif=Path('/usr/share/fonts/liberation-serif-fonts/LiberationSerif-Regular.ttf')
if not serif.is_file():
    serif=Path('times.ttf') if sys.platform=='win32' else Path('LiberationSerif-Regular.ttf')
def label(x,y,s,size,c='#372b26'):
    d.text((x,y),s,font=ImageFont.truetype(str(serif),size),fill=c)
label(64,58,'MOTHER HOUSE',51);label(561,77,'№  07',30)
d.line((64,132,701,132),'#604336',4)
label(65,179,'Опись вещей',53)
for i,t in enumerate(['Зеркало в прихожей','Зеркало в ванной','Зеркало над полкой в подвале','Музыкальная шкатулка']):
    y=315+87*i;label(64,y,str(i+1)+'.    '+t,32)
    d.line((64,y+51,704,y+51),'#8b715c',2)
label(97,753,'Не снимай ткань с зеркал.',42,'#833027')
d.line((92,812,589,804),'#833027',3)
worn(im,7).save(out/'Inventory.png')
im=Image.effect_noise((512,512),21).convert('RGB')
ImageChops.add(im,Image.new('RGB',im.size,'#625749')).save(out/'Hide.jpg',quality=88)
