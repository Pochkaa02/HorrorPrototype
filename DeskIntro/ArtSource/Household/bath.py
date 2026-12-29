"""Blender -b -P ArtSource/Household/bath.py -- Bath or Guest."""
from pathlib import Path
import sys
exec(Path('ArtSource/Household/joinery.py').read_text())
guest=sys.argv[-1]=='Guest'
finish('enamel','e1d9ba',.55,.12)
finish('tile','ded0b5',.54)
finish('sea','38534b',.54)
finish('terry','49657b',.12)
finish('marble','c7ac85',.4)
finish('octagon','ffffff',.3)
finish('saffron','c79250',.34)
def china(x,z,h,profile,k='milk',p=.6):
    loft(k,[oval(x,z+d,h+y,a,b,56,p) for a,b,d,y in profile],True)
def wc(x,z,h):
    part('Vitreous china')
    china(x,z,h,[(145,258,-293,0),(151,263,-293,8),(151,261,-293,18),(141,256,-293,33),(113,212,-263,68),(96,197,-250,156),(110,203,-265,187),(150,233,-321,235),(176,253,-355,287),(186,272,-371,335),(183,270,-370,351),(192,279,-371,355),(194,281,-371,387),(187,273,-371,400)],p=.89)
    china(x,z,h,[(203,92,-105,376),(216,99,-105,388),(229,105,-105,737),(224,101,-105,758)],p=.25)
    china(x,z,h,[(231,109,-105,756),(237,114,-105,763),(235,112,-105,789),(225,102,-105,796)],p=.25)
    rod('brass',(161+x,z-210,h+699),(161+x,z-236,h+699),18,24)
    rod('brass',(161+x,z-228,h+699),(224+x,z-232,h+690),10,16,7)
    for s in [-1,1]:
        turn('milk',x+s*119,z-252,h+27,[(13,0),(13,17),(9,21)])
        rod('metal',(x+84*s,z-239,h+419),(x+128*s,z-239,h+419),16)
        for y in [401,432]:block('ink',x+s*102,z-527,h+y,20,30,9)
    for y,r in [(405,177),(438,182)]:
        china(x,z,h,[(r-10,201,-436,y),(r,212,-436,y+8),(r,213,-436,y+19),(r-7,205,-436,y+26),(r-49,162,-436,y+29)],'enamel',.9)
def tap(x,z,h):
    part('Crosshead brassware')
    turn('brass',x,z,h,[(28,0),(30,6),(23,11),(18,19),(14,63),(20,69),(17,78),(8,83),(8,105),(13,111),(12,120)])
    for a in [.32,1.891]:
        for s in [-1,1]:
            rod('brass',(x,z,h+109),(x+s*38*cos(a),z+s*38*sin(a),h+109),5,12,8)
    turn('milk',x,z,h+118,[(9,0),(9,4),(7,6)])
def vanity(x,z):
    part('Scalloped washbasin')
    china(x,z,900,[(64,64,-241,-190),(146,96,-241,-165),(208,138,-241,-127),(239,165,-241,-71),(250,177,-241,-22),(255,182,-241,0),(253,181,-241,10),(239,168,-241,16),(221,149,-241,6),(209,144,-241,-17),(191,129,-241,-64),(157,98,-241,-103),(118,72,-241,-122),(49,42,-241,-135),(28,28,-241,-139)],p=.83)
    turn('steel',x,z-241,761,[(32,0),(33,5),(27,7)])
    turn('ink',x,z-241,768,[(19,0),(19,1)])
    for a in [0,pi/2]:rod('steel',(x-20*cos(a),z-241-20*sin(a),771),(x+20*cos(a),z-241+20*sin(a),771),2)
    rod('iron',(x,z-100,865),(x,z-104,865),11,20)
    w=303 if guest else 451
    def rim(a,b,y):return oval(x,z-237,y,a,b,56,.21)
    def hole(y):return oval(x,z-241,y,248,174,56,.83)
    loft('milk' if guest else 'oak',[hole(853),rim(w-9,224,853),rim(w,235,867),rim(w,235,888),rim(w-6,229,898),hole(898),hole(853)])
    block('milk' if guest else 'rim',x,z-18,939,2*w-6,34,125,15)
    for s in [-1,1]:tap(x+111*s,z-75,898)
    sweep('brass',[(x,z-65,898),(x,z-65,983)]+[(x,z-120+55*cos(pi*i/16),983+52*sin(pi*i/16)) for i in range(1,17)]+[(x,z-175,968)],12)
    turn('metal',x,z-175,960,[(15,0),(15,21)])
    part('Soap dish')
    china(x+249,z-118,900,[(49,34,0,0),(64,46,0,22),(61,44,0,25),(53,34,0,9)])
    block('wheat',x+249,z-118,924,87,50,32,15)
    if guest:
        part('Exposed trap')
        sweep('brass',[(x,z-241,722),(x,z-241,482)]+[(x,z-186-55*cos(pi*i/16),482-55*sin(pi*i/16)) for i in range(1,17)]+[(x,z-131,553),(x,z-124,573),(x,z-109,581),(x,z,581)],20)
        for a,b in [(-241,662),(-241,517),(-131,517)]:turn('metal',x,z+a,b,[(26,0),(27,21)],8)
        rod('brass',(x,z,581),(x,z-21,581),49,28,36)
        return
    part('Inset panel vanity')
    block('walnut',x,z-203,148,795,373,88,6)
    # Leave room for the ceramic bowl below the worktop.
    for side in [-1,1]:
        block('rim',x+side*417,z-216,516,26,421,674,5)
    block('rim',x,z-19,516,816,25,674,4)
    block('rim',x,z-216,192,814,414,26,4)
    block('rim',x,z-414,515,818,24,675,4)

    for s in [-1,1]:
        a=x+s*202
        block('walnut',a,z-435,455,395,22,495,5)
        block('oak',a,z-449,455,337,11,429,5)
        block('rim',a,z-455,455,298,8,384,4)
        block('walnut',a,z-435,775,395,24,115,6)
        for u,y in [(x+s*56,621),(a,775)]:
            rod('brass',(u,z-445,y),(u,z-472,y),8,16)
            rod('metal',(u,z-470,y),(u,z-485,y),19,20,14)
    turn('milk',x-334,z-164,898,[(32,0),(43,111),(38,111),(29,6)])
    for s,k in [(-1,'teal'),(1,'red')]:
        rod(k,(x-334,z-164,912),(x-334+s*42,z-164,1094),6)
        block('label',x-334+s*42,z-170,1088,13,15,29,4)
drapery=json.loads(Path('ArtSource/Household/Drapery.json').read_text())
def hang(key,x,z):
    n,m,points=drapery[key]
    pts=[(x+a,z+b,y) for a,b,y in points]
    faces=[(i,i+m+1,i+m+2,i+1) for i in range(n*(m+1)) if i%(m+1)<m]
    mesh('cotton',pts,faces)
    clothUV[group,'cotton']=[(j/m,9.1+3.8*i/n if key=='shower' else i/n) for i in range(n+1) for j in range(m+1)]
    part(group+' binding')
    for side in [0,n]:
        sweep('cotton',pts[side*(m+1):(side+1)*(m+1)],2.4,8)
    sweep('cotton',pts[m::m+1],3,8)

def mirror(x,z,w,depth):
    part('Veiled cabinet')
    block('walnut',x,z-depth/2,1510,w,depth,808,12)
    block('rim',x,z-depth,1510,w+15,22,816,10)
    block('oven',x,z-depth-12,1510,w-56,8,742,4)
    part('Linen shroud')
    hang('guest' if guest else 'bath',x,z)
    part('Bell wall light')
    rod('brass',(x,z,2208),(x,z-36,2208),78,40,64)
    sweep('brass',[(x,z-28,2208)]+[(x,z-139+99*cos(i*pi/20),2208+97*sin(i*pi/20)) for i in range(21)],10)
    turn('metal',x,z-238,2170,[(46,0),(46,13),(32,20),(26,42)])
    turn('shade',x,z-238,2064,[(99,0),(99,6),(90,11),(73,62),(63,87),(42,106)])
    ring('brass',x,z-238,2065,99,3)
    turn('lamp',x,z-238,2038,[(8,0),(25,10),(34,27),(26,58)])
def towel(x,z):
    part('Towel rail')
    for d in [-222,222]:
        rod('brass',(x+d,z,1395),(x+d,z-19,1395),38,24,28)
        rod('brass',(x+d,z-16,1395),(x+d,z-95,1395),13,20)
    rod('metal',(x-245,z-88,1395),(x+245,z-88,1395),10,20)
    def fold(u,v):
        t=max(0,min(1,(v-.42)/.1))*pi
        return x+(u-.5)*(335+12*cos(v*9)),z-88+26*cos(t)+8*sin(22*u+v*3),1395+27*sin(t)-max(0,.42-v)*1210-max(0,v-.52)*(1260+28*sin(u*8))
    fabric('terry',fold,48,60)
    for v in [.87,.89,.92,.97]:sweep('cotton',[fold(i/48,v) for i in range(49)],4,8)
    for j in range(55):
        a,b,c=fold(j/54,1)
        rod('cotton',(a,b,c),(a+random.uniform(-4,4),b,c-random.uniform(16,31)),2)
def tub():
    part('Porcelain bath')
    loft('milk',[oval(2544,0,h,a,b,88,p) for a,b,h,p in [(338,764,129,.15),(345,778,166,.15),(346,778,566,.15),(354,780,574,.15),(354,780,605,.15),(348,778,616,.15),(296,706,616,.33),(280,687,599,.34),(265,654,557,.37),(232,540,287,.43),(219,523,255,.45),(193,495,236,.46),(167,456,231,.46)]],True)
    turn('steel',2544,418,231,[(37,0),(37,6),(34,9)])
    turn('ink',2544,418,240,[(22,0),(22,1)])
    part('Shower riser')
    for x in [2460,2628]:
        rod('brass',(x,803,737),(x,677,737),17,20)
        rod('metal',(x,792,737),(x,770,737),47,26,37)
        tap(x,681,737)
    rod('brass',(2460,683,737),(2628,683,737),19,24)
    sweep('metal',[(2544,681,737),(2544,536,737),(2544,518,720),(2544,518,698)],17)
    sweep('brass',[(2544,681,737),(2544,681,1926)]+[(2544,591+90*cos(pi*i/20),1926+90*sin(pi*i/20)) for i in range(1,21)],11)
    turn('brass',2544,501,1849,[(87,0),(87,8),(76,16),(50,47),(23,58),(20,84)])
    for y in [1165,1740]:rod('metal',(2544,681,y),(2544,792,y),8)
    part('Gathered ticking')
    rod('brass',(2141,-816,2140),(2141,816,2140),14,24)
    for side in [-1,1]:
        rod('metal',(2141,side*808,2140),(2141,side*780,2140),44,32,25)
    for i in range(9):
        a=-729+i*414/8
        sweep('metal',[(2141+32*cos(tau*j/24),a,2116+46*sin(tau*j/24)) for j in range(25)],3,8)
    hang('shower',0,0)
def rotate_set(fn):
    old=set(M)
    fn()
    for key in set(M)-old:
        vs,fs,sm=M[key]
        vs[:]=[(z-.096,4.99-x,y) for x,z,y in vs]
def flowers():
    part('Dried hydrangea')
    x,z,y=-1252,5723,925
    turn('milk',x,z,y,[(54,0),(58,7),(75,75),(74,104),(47,125),(41,153),(48,158),(46,162),(36,160),(31,98)])
    for h,r in [(12,60),(81,75),(91,75),(147,42)]:ring('blue',x,z,y+h,r,2.5)
    sweep('milk',[(x+62+49*sin(pi*j/20),z,y+83+49*cos(pi*j/20)) for j in range(21)],8)
    for i in range(6):
        a=tau*i/5
        p=V((x+cos(a)*96,z+sin(a)*68,y+238+random.randrange(51))) if i<5 else V((x,z,y+347))
        rod('leaf',(x,z,y+68),p,3)
        for j in range(46):
            t=j*2.4
            n=V((cos(t),sin(t),j/18-.65)).normalized()
            q=p+n*random.uniform(45,64)
            rod('olive',p,q,1.4,5)
            k=random.choice(['sand','oak','saffron','pages','marble'])
            u=n.orthogonal().normalized()
            v=n.cross(u)
            for b in range(4):
                w=u*cos(b*pi/2)+v*sin(b*pi/2)
                edge=w.cross(n)
                mesh(k,[q,q+w*8+edge*6,q+w*14+n*5,q+w*8-edge*6,q+w*6+n*3],[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(3,2,1,0)])
def bath_accessories():
    part('Amber shampoo')
    for x,z,r,h,k in [(2782,671,42,181,'walnut'),(2698,714,28,149,'sea')]:
        turn(k,x,z,616,[(r-6,0),(r,6),(r,h-33),(r-4,h-22),(13,h-10),(13,h)])
        turn('label',x,z,646,[(r+1,0),(r+1,77)])
        turn('ink',x,z,616+h,[(16,0),(16,16),(6,18),(6,35)])
        block('iron',x-16,z,h+652,51,15,10,4)
    old=set(M)
    towel(0,0)
    for key in set(M)-old:
        vs,fs,sm=M[key]
        vs[:]=[(1.48-x,-.803-z,y) for x,z,y in vs]

if guest:
    part('Beadboard cap')
    for y,d,h in [(907,31,12),(930,21,34),(952,39,15)]:
        for x in [-1906,-94]:
            block('sage',x,5070,y,d,1564,h,4)
        block('sage',-1000,5844,y,1818,d,h,4)
        for x in [-1730,-270]:block('sage',x,4295,y,352,d,h,4)
    part('Porcelain roll bracket')
    finish('tissue','f4e7d6',.04)
    for a in [5373,5540]:
        rod('milk',(-1908,a,777),(-1794,a,777),26,24,18)
        rod('milk',(-1908,a,777),(-1890,a,777),39,24)
    rod('walnut',(-1794,5372,777),(-1794,5541,777),16,22)
    rod('pages',(-1794,5397,777),(-1794,5516,777),61,56)
    for a in [5396,5517]:rod('paper',(-1794,a-1,777),(-1794,a+1,777),21,32)
    fabric('tissue',lambda u,v:(-1735+14*v+2*sin(v*11),5397+119*u,779-v*(151+14*u)),6,16)
    clothUV[group,'tissue']=[(z,y) for x,z,y in M[group,'tissue'][0]]
    flowers()
    rotate_set(lambda:(vanity(0,0),mirror(0,0,520,52)))
    wc(-1170,5835,129)
    # Opposite towel wall faces east.
    old=set(M)
    towel(0,0)
    for key in set(M)-old:
        vs,fs,sm=M[key]
        vs[:]=[(-1.898-z,5.043+x,y) for x,z,y in vs]
else:
    part('Glazed field')
    for i in range(21):
        for j in range(18 if i>=15 else 8):
            block('sea' if j==7 else 'tile',168+132*i,797,196+132*j,130,19,130,3)
    for i in range(12):
        for j in range(18):
            block('sea' if j==7 else 'tile',2897,-726+132*i,196+132*j,19,130,130,3)
    for i in range(5):
        for j in range(18):
            block('sea' if j==7 else 'tile',2292+132*i,-797,196+132*j,130,19,130,3)
    mesh('octagon',[(100,-800,130),(2900,-800,130),(2900,800,130),(100,800,130)],[(0,1,2,3)],False)
    vanity(798,785)
    mirror(798,785,656,123)
    wc(1680,785,129)
    tub()
    bath_accessories()
for (name,k),(vs,fs,sm) in M.items():
    if name=='Towel rail' and k in ['cotton','terry']:
        clothUV[name,k]=[(x+z,y) for x,z,y in vs]
save('Guest' if guest else 'Bath')
