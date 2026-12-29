from pathlib import Path
exec(Path('ArtSource/Household/joinery.py').read_text())
finish('plaster','786d5d',.09)
finish('marble','c7ac85',.4)
finish('carpet','ffffff',.09)
finish('amber','ffb86a',.32,0,1,1.9)
part('Return soffit')
block('plaster',543,3685,-34,964,2620,81)
block('plaster',543,2919,-636,1034,130,1154,6)
part('Bulkhead')
x,z,y=207,5445,-465
rod('iron',(79,z,y),(113,z,y),94,32,86)
for h in [-155,155]:rod('iron',(87,z,y+h),(207,z,y+h),12,20)
turn('amber',x,z,y,[(22,-154),(49,-140),(68,-110),(68,110),(49,140),(22,154)])
for s in [-1,1]:
    turn('brass',x,z,y,[(78,s*104),(78,s*119),(71,s*125),(61,s*147),(36,s*163),(13,s*168)])
for i in range(8):
    a=tau*i/8
    sweep('iron',[(x+r*cos(a),z+r*sin(a),y+h) for r,h in [(18,-170),(62,-150),(81,-115),(81,115),(62,150),(18,170)]],4)
for h in [-100,-36,36,100]:ring('iron',x,z,y+h,82,4)
part('Hall lining')
for x,s,start,end in [(-1909,1,105,4110),(-91,-1,393,2706)]:
    count=round((end-start)/95)
    step=(end-start)/count
    for i in range(count):block('sage',x+s*7,start+step*(i+.5),551,16,step-.8,813,3)
    for y,d,h,k in [(151,30,50,'walnut'),(918,23,55,'walnut'),(947,30,11,'metal'),(965,38,25,'rim')]:
        block(k,x+s*d/2,(start+end)/2,y,d,end-start,h,5)
part('Runner')
mesh('carpet',[(-1470,95,80),(-530,95,80),(-530,2975,80),(-1470,2975,80)],[(0,1,2,3)],False)
clothUV['Runner','carpet']=[(0,0),(1,0),(1,1),(0,1)]
for z,s in [(95,-1),(2975,1)]:
    for x in range(-1466,-535,7):rod('sand',(x,z,80),(x+random.uniform(-4,4),z+s*random.uniform(22,42),77),2.7,6)
part('Regulator')
x,z,y=-104,1760,1680
for d,e,r,q,k in [(0,44,211,218,'walnut'),(43,57,222,223,'rim'),(57,72,222,212,'walnut'),(72,78,198,194,'metal'),(78,81,187,187,'pages')]:
    rod(k,(x-d,z,y),(x-e,z,y),r,80,q)
def hand(a,r,d=84):return (x-d,z+r*sin(a),y+r*cos(a))
for i in range(60):
    a=tau*i/60
    rod('ink',hand(a,170),hand(a,151 if i%5==0 else 163),3 if i%5==0 else 1,8)
for a,r,w,d in [(4.482,95,8,90),(3.56,143,5,99)]:
    part('Hour hand' if r==95 else 'Minute hand')
    rod('iron',hand(a,-19,d),hand(a,r,d),w,10,2)
part('Regulator')
rod('brass',hand(0,0),hand(0,0,109),11,20)
# Longcase movement, dial and pendulum on the west wall.
for key in list(M):
    if key[0] not in ('Regulator','Minute hand','Hour hand'):continue
    vs,fs,sm=M[key]
    vs[:]=[(-1.653-a,4.728-b,c+.14) for a,b,c in vs]
for i,number in enumerate('XII I II III IV V VI VII VIII IX X XI'.split()):
    a=tau*i/12
    def mark(q,h):
        return (-1466,2968+(129+h)*sin(a)+q*cos(a),1820+(129+h)*cos(a)-q*sin(a))
    for j,ch in enumerate(number):
        u=13*(j-(len(number)-1)/2)
        if ch=='I':
            rod('ink',mark(u,-12),mark(u,12),1.65,8)
            for h in [-12,12]:rod('ink',mark(u-4,h),mark(u+4,h),1,6)
        else:
            for b in [-1,1]:
                rod('ink',mark(u+5*b,12),mark(u-(5*b if ch=='X' else 0),-12),1.5 if b<0 else 1.1,8)
part('Longcase')
x,z=-1701,2968
for y,w,d,h,k in [(113,616,370,74,'walnut'),(157,628,385,22,'rim'),(322,551,320,310,'walnut'),(491,593,355,28,'rim'),(519,563,334,29,'walnut'),(1463,525,321,44,'rim'),(1505,592,375,42,'walnut'),(1815,555,326,580,'walnut'),(2126,601,370,42,'rim'),(2157,627,387,23,'walnut')]:
    block(k,x,z,y,d,w,h,7)
block('rim',-1536,z,322,14,468,255,7)
block('walnut',-1527,z,322,14,431,211,8)
block('ink',-1834,z,990,24,427,920)
for s in [-1,1]:
    block('walnut',x,z+s*217,990,303,35,920,6)
    for bottom,top,u in [(527,1441,210),(1526,2106,251)]:
        a,b=-1528,z+s*u
        turn('rim',a,b,bottom,[(26,0),(28,10),(24,28),(21,41),(22,top-bottom-40),(28,top-bottom-20),(29,top-bottom)])
        for h in [bottom+12,bottom+32,top-25,top-13]:ring('brass',a,b,h,26,3)
    turn('brass',x,z+218*s,2168,[(32,0),(28,9),(17,21),(21,32),(24,49),(14,66),(4,88)])
    for dx in [-1639,-1667]:
        rod('metal',(dx,z+103*s,1442),(dx,z+103*s,1102+104*s),2,8)
    turn('brass',-1653,z+103*s,894+104*s,[(14,0),(28,6),(30,13),(30,186),(32,189),(30,196),(15,208)])
part('Clock pendulum')
rod('metal',(-1754,z,1440),(-1754,z,726),11)
rod('brass',(-1779,z,735),(-1730,z,735),133,64)
for i in range(4):rod('metal',(-1730+5*i,z,735),(-1725+5*i,z,735),124-10*i,64,114-10*i)
part('Longcase')
block('glass',-1545,z,987,4,383,903,1)
for h in [566,1409]:block('walnut',-1537,z,h,18,399,67,4)
rod('brass',(-1542,z-177,1013),(-1501,z-177,1013),11,16)
for a in [-1,1]:
    sweep('rim',[(-1543,z+a*(296-265*i/36),2164+108*sin(i*pi/72)) for i in range(37)],21)
turn('brass',-1542,z,2250,[(28,0),(23,25),(15,36),(4,64)])
part('Entry console')
x,z=2640,-3332
for a in [-175,175]:
    for b in [-643,643]:
        turn('walnut',x+a,z+b,76,[(20,0),(26,10),(25,28),(17,48),(19,95),(28,375),(30,395),(21,418),(34,445),(33,459),(26,480),(31,517),(36,554),(35,633)])
        for y in [125,478,535,608]:ring('rim',x+a,z+b,y,26,3)
for y,w,d,h,k in [(655,437,1372,24,'rim'),(728,410,1350,125,'walnut'),(795,453,1394,16,'rim'),(821,476,1413,38,'walnut')]:
    block(k,x,z,y,w,d,h,8)
block('rim',2424,z,726,28,1210,112,7)
block('walnut',2407,z,726,12,1165,86,6)
for s in [-1,1]:
    b=z+s*365
    for a in [-52,52]:
        rod('brass',(2402,b+a,739),(2378,b+a,739),16,24,10)
    sweep('metal',[(2377,b+52*cos(pi*i/24),739-34*sin(pi*i/24)) for i in range(25)],5)
rod('brass',(2404,z,728),(2396,z,728),19,24)
rod('ink',(2395,z,728),(2394,z,728),5,12)
part('Catchall')
turn('teal',2536,-3400,840,[(61,0),(68,5),(102,26),(109,40),(106,42),(95,29),(56,9)])
ring('gold',2536,-3400,881,108,2.5)
for i in range(6):
    a,b=2536+random.randint(-32,32),-3400+random.randint(-43,43)
    turn('metal' if i%2 else 'steel',a,b,850+i*.6,[(12,0),(12,2)])
part('Bud vase')
a,b=2652,-3888
turn('milk',a,b,840,[(52,0),(56,9),(76,62),(80,101),(71,135),(25,178),(19,220),(30,239),(26,243),(16,220),(15,174)])
for h,r in [(862,62),(922,79),(930,80),(1078,29)]:ring('blue',a,b,h,r,2)
for j in range(7):
    t=j*tau/7
    stalk=V((a+111*cos(t),b+124*sin(t),random.uniform(1290,1460)))
    foot=V((a,b,1050))
    sweep('piping',[(a,b,935),foot,stalk],2.2,7)
    for i in range(9):
        mid=foot.lerp(stalk,.58+.05*i)
        v=V((sin(t),cos(t),0))*(-1)**i
        tip=mid+v*17+V((0,0,29))
        rod('sand',mid,tip,4.5,8,1)
        rod('piping',tip,tip+V((0,0,20)),.8,6)

# Flat reproductions of the original landscape reliefs.
for i,(z,y,w,h) in enumerate([(1240,1590,681,781),(1930,1820,503,355),(1930,1377,503,380)]):
    part('Creek print '+str(i))
    framed_print('Gallery',i,-1910,1,z,y,w,h,w-111,h-117)
save('Gallery')
