from pathlib import Path
exec(Path('ArtSource/Household/joinery.py').read_text())
# Coffee table. A half-finished repair tucked against the stack of books.
part('Reading glasses')
x,z,h=-4330,3670,526
for s in [-1,1]:
    a=x+35*s
    pts=oval(a,z,h,30,21,48,.81)
    sweep('walnut',pts+pts[:1],2.3,10)
    loft('glass',[oval(a,z,h+j,29,20,48,.81) for j in [-1,1]],True)
    sweep('brass',[(a+s*29,z,h),(a+s*34,z-5,h-4),(a+s*31,z-9,h-8),(a+s*25,z-10,h-9),(a-s*58,z-7,h-9)],1.5)
    sweep('walnut',[(a-s*58,z-7,h-9),(a-s*73,z-7,h-9),(a-s*80,z-4,h-8)],2.3)
sweep('metal',[(x+6*cos(i*pi/12),z-4-4*sin(i*pi/12),h+3*sin(i*pi/12)) for i in range(13)],2)
part('Darning tin')
x,z=-4200,3400
turn('teal',x,z,515,[(73,0),(75,4),(75,41),(73,43),(71,40),(71,6)])
for y in [522,554]:ring('metal',x,z,y,75,2)
for i,k in enumerate(['berry','teal','leaf','pages','red','blue']):
    a=x+41*cos(i*tau/6);b=z+41*sin(i*tau/6)
    turn('oak',a,b,521,[(17,0),(17,5),(8,7),(8,38),(17,40),(17,44),(5,44),(5,7)])
    turn(k,a,b,528,[(14,0),(15,3),(15,28),(14,31)])
    for j in range(9):ring(k,a,b,530+3*j,15,.6)
for i in range(7):
    a=x+random.randrange(-93,46)
    b=z-85-random.randrange(36)
    turn('milk' if i%2 else 'metal',a,b,515,[(8,0),(9,1),(9,3),(6,3)])
    for d in [-2,2]:turn('iron',a+d,b,518,[(1,0),(1,1)],8)
sweep('berry',[(x-35,z,562),(x-71,z+2,567),(x-89,z+10,553),(x-95,z+16,516)]+[(x-96-7*i,z+16+10*sin(i*.24),516) for i in range(1,26)],.9,6)
part('Stoneware umbrella crock')
x,z=-1721,-4120
turn('teal',x,z,76,[(112,0),(116,8),(111,21),(117,319),(129,414),(132,436),(128,445),(119,445),(117,413),(101,110),(96,16)])
for y,r in [(92,112),(436,122),(453,125),(508,132)]:ring('metal',x,z,y,r,4)
for i in range(24):
    t=tau*i/24
    rod('sage',(x+111*cos(t),z+111*sin(t),130),(x+117*cos(t),z+117*sin(t),390),3,8)
part('Furled umbrella')
def axis(h):return (x+(h-100)*.14,z+(h-100)*.12,h)
rod('iron',axis(96),axis(922),7)
def canopy(h,r):
    a,b,c=axis(h)
    return [(a+cos(t)*r*(1+.13*sin(t*9+h*.003)),b+sin(t)*r*(1+.13*sin(t*9+h*.003)),h+sin(t*9)*r*.1) for t in [j*tau/108 for j in range(108)]]
loft('blue',[canopy(h,r) for h,r in [(200,14),(218,28),(560,57),(650,61),(670,57),(697,57),(745,66),(803,68),(817,24)]],True)
loft('iron',[canopy(670,62),canopy(698,62)],True)
a,b,c=axis(911)
sweep('walnut',[axis(831),axis(911)]+[(a+58-58*cos(i*pi/24),b,911+63*sin(i*pi/24)) for i in range(1,25)]+[(a+116,b,882)],15,20)
for y in [830,847]:turn('metal',*axis(y),[(17,0),(17,8)])
for j in range(9):
    p,q,r=[canopy(t,u)[12*j] for t,u in [(528,55),(678,57),(804,68)]]
    sweep('steel',[p,q,r],1.4,6)
    turn('metal',*r,[(3,0),(3,11)],10)
part('Sewing journal')
print_stock('HomeStitch','Keepsakes/HomeStitch.png')
x,z=-4675,3548
block('pages',x,z,597,249,316,3,1)
mesh('HomeStitch',[(x+125,z+159,599),(x-125,z+159,599),(x-125,z-159,599),(x+125,z-159,599)],[(0,1,2,3)],False)
printUV[group,'HomeStitch']=[(0,0),(1,0),(1,1),(0,1)]
save('Keepsakes')
