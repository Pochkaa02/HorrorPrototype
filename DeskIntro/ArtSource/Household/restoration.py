"""Hall millwork, fluted wall light and below-ground utilities. Coordinates in mm."""
from pathlib import Path
exec(Path('ArtSource/Household/joinery.py').read_text())
finish('ember','ffce8d',.42,0,1,1.47)
finish('copper','8b5236',.48,.52)
finish('oxidized','43665a',.31,.24)
finish('beam','58402c',.12)
finish('ivory','cbbfa3',.18)
finish('crystal','f8f3df',.38)
finish('ash','ccbfab',.14)
finish('silt','57412e',.12)
# Extrude a continuous milled cross section, including both end caps.
def mill(k,a,b,section,at):
    n=len(section)
    mesh(k,[at(t,d,h) for t in (a,b) for d,h in section],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n)),tuple(reversed(range(n,n*2)))],False)
crown=[(-3,2797),(117,2797),(117,2779),(110,2773),(91,2772),(91,2759),(82,2757),(73,2752),(65,2745),(59,2737),(54,2728),(51,2716),(50,2704),(41,2701),(40,2692),(22,2691),(19,2682),(-3,2682)]
foot=[(-2,74),(43,74),(43,87),(39,94),(31,98),(31,181),(36,187),(36,196),(29,201),(25,202),(21,208),(20,219),(-2,219)]
rail=[(-1,918),(23,918),(27,927),(36,931),(33,941),(30,943),(30,968),(43,971),(46,983),(41,989),(-1,989)]
def wall(x,z,dx,dz,length,side,lining=True,wood=True):
    def at(t,d,h):return (x+dx*t-side*dz*d,z+dz*t+side*dx*d,h)
    mill('ivory',0,length,crown,at)
    mill('walnut',0,length,foot,at)
    if wood:
        mill('rim',0,length,rail,at)
        mill('metal',0,length,[(31,951),(32,951),(32,955),(31,955)],at)
    if lining:
        count=round(length/101)
        for j in range(count):
            u=j*length/count
            v=(j+1)*length/count
            mill('sage',212,933,[(u,-1),(u,9),(u+3,14),(v-7,14),(v-4,11),(v-2,14),(v,11),(v,-1)],lambda h,t,d:at(t,d,h))
part('Foyer panelling')
wall(-1910,-4360,1,0,297,1)
wall(-184,-4360,1,0,3094,1)
wall(-1910,-4360,0,1,2160,-1)
wall(2910,-4360,0,1,3370,1)
wall(-90,-2900,0,1,2130,1)
wall(90,-2900,0,1,1910,-1)
wall(90,-990,1,0,2820,-1)
wall(-90,-2900,1,0,180,-1)
part('Hall crown returns')
for x,z,end,side in [(-1910,200,4110,-1),(-90,370,2700,1)]:
    wall(x,z,0,1,end-z,side,False,False)
for a,b in [(-1910,-1560),(-440,490),(1810,3200)]:wall(a,4110,1,0,b-a,-1)
for a,b in [(0,1140),(2310,3000)]:wall(a,2890,1,0,b-a,1)
for x,z,l,s in [(-1560,4110,1120,-1),(490,4110,1320,-1),(1140,2890,1170,1),(-1613,-4360,1429,1)]:
    mill('ivory',x,x+l,crown,lambda t,d,h:(t,z+s*d,h))
# Plinth blocks, routed architraves and a cap over the lintel. Only on the hall side.
part('Door surrounds')
def frame(x,z,w,dx,dz,side):
    def pos(t,d,h):return (x+dx*t-dz*side*d,z+dz*t+dx*side*d,h)
    for s in [-1,1]:
        def at(h,d,u):return pos(s*(w/2+u),d,h)
        mill('walnut',75,256,[(0,-13),(0,48),(107,48),(107,-13)],at)
        mill('rim',256,2278,[(0,-13),(0,37),(8,39),(13,36),(14,28),(23,25),(37,23),(64,23),(68,29),(73,30),(76,34),(80,39),(91,39),(94,32),(94,-13)],at)
        for u in (36,52):rod('walnut',at(264,24,u),at(2270,24,u),2.6)
    mill('walnut',-w/2-97,w/2+97,[(-9,2260),(36,2260),(36,2275),(28,2281),(28,2352),(42,2356),(50,2367),(62,2372),(62,2388),(-9,2388)],pos)
    mill('rim',-w/2-112,w/2+112,[(-8,2388),(66,2388),(67,2401),(-8,2401)],pos)
    for sign in [-1,1]:
        for radius,d in [(31,37),(21,41),(9,46)]:
            rod('rim' if radius>10 else 'brass',pos(sign*(w/2+42),25,2316),pos(sign*(w/2+42),d,2316),radius,32)
frame(-1000,4110,900,1,0,-1)
frame(1150,4110,1100,1,0,-1)
frame(1725,2890,950,1,0,1)
frame(-90,-200,900,0,1,1)
frame(-2900,110,1000,1,0,-1)
frame(-4825,-2110,950,1,0,1)
frame(4050,-810,1000,1,0,1)
part('Foyer sconce')
z=-2620
for x,r in [(2911,98),(2896,91),(2884,73),(2871,54),(2856,25)]:
    rod('brass',(x,z,1795),(x-16,z,1795),r,48,r*.92)
sweep('brass',[(2840-121*sin(t*pi/2),z,1795+109*sin(pi*t)+33*t) for t in [i/32 for i in range(33)]],9)
turn('brass',2719,z,1828,[(13,10),(26,1),(25,-9),(23,-13),(41,-22),(41,-28)])
rings=[]
for r,h in [(30,1803),(47,1792),(58,1771),(63,1737),(73,1712),(96,1683),(99,1676),(95,1673),(89,1681),(70,1709),(60,1735),(55,1771),(45,1789),(28,1800)]:
    rings.append([(2719+(r+3*cos(t*16))*cos(t),z+(r+3*cos(t*16))*sin(t),h+6*sin(t*8)*max(0,(1720-h)/45)) for t in [tau*i/128 for i in range(128)]])
loft('ember',rings+[rings[0]])
sweep('brass',rings[6]+[rings[6][0]],2,8)
# Bobbin lace under the bud vase.
part('Lace mat')
for i in range(3):
    ring('linen',2652,-3888,841,94+6*i,1.3)
for i in range(26):
    a=i*tau/26
    sweep('linen',[(2652+cos(a)*r-sin(a)*q,-3888+sin(a)*r+cos(a)*q,841.5) for r,q in [(96+24*cos(j*pi/8),11*sin(j*pi/8)) for j in range(17)]],1.4,6)
part('Ceiling medallions')
for x,z in [(-880,-3610),(-1000,1500),(1500,3500)]:
    turn('ivory',x,z,2796,[(81,-12),(135,-24),(160,-24),(164,-15),(211,-9),(239,-15),(258,-25),(270,-29),(280,-24),(289,-13),(313,-12),(320,0),(81,0)],96)
    for r in [167,237,301]:ring('edge',x,z,2783,r,4)
# Recessed warm air return below the front window.
part('Cast register')
block('ink',-1410,-3700,81,171,440,6,3)
for s in [-1,1]:
    block('iron',-1410+s*82,-3700,84,13,440,5)
    block('iron',-1410,-3700+s*214,84,166,12,5)
    for t in [-1,1]:
        turn('brass',-1410+72*s,-3700+199*t,87,[(5,0),(4,2)],12)
for i in range(-13,14):
    for s in [-1,1]:
        rod('zinc',(-1410,-3700+14*i,85),(-1410+75*s,-3710+14*i,85),2.4,6)
block('iron',-1410,-3700,85,10,420,7)
part('Switch plates')
for x,z,sign in [(25,-4360,1),(-286,4110,-1),(927,2890,1)]:
    block('bakelite',x,z+sign*14,1320,83,22,131,8)
    block('brass',x,z+sign*25,1320,67,4,117,2)
    block('ink',x,z+sign*28,1320,34,9,52,3)
    rod('ivory',(x,z+sign*28,1320),(x,z+sign*48,1336),9,10,7)
    for s in [-1,1]:rod('iron',(x,z+sign*26,1320+46*s),(x,z+sign*29,1320+46*s),4)
# Floor joists below the existing cellar ceiling, eased corners and iron wall shoes.
part('Cellar timber')
for z in [-2470,-1670,-870,510,1310,2110]:
    low=random.randint(-1386,-1372)
    mill('beam',-2910,2910,[(-62,-1206),(62,-1206),(62,low+8),(53,low),(-53,low),(-62,low+11)],lambda x,d,y:(x,z+d,y))
    for s in [-1,1]:
        block('iron',s*2862,z,low-5,98,143,12)
        for t in [-1,1]:
            block('iron',s*2862,z+t*67,low+79,98,9,169)
            for h in [38,117]: rod('zinc',(s*2841,z+t*68,low+h),(s*2841,z+t*76,low+h),9,6)
part('Cellar pipework')
for y,r in [(-1550,29),(-1660,17)]:
    sweep('copper',[(2800,2900,y),(2800,-2650,y)]+[(2660+140*cos(t*pi/20),-2650-140*sin(t*pi/20),y) for t in range(1,11)]+[(-2180,-2790,y)],r,24)
    for x in [-1910,-570,550,2260]:
        for d,w,k in [(-36,72,'oxidized'),(-21,42,'brass')]:
            rod(k,(x+d,-2790,y),(x+d+w,-2790,y),r+6,12 if k=='brass' else 24)
        rod('iron',(x,-2790,y),(x,-2911,y),10)
    for z in range(-2100,2750,1130):
        rod('oxidized',(2800,z-31,y),(2800,z+31,y),r+6,24)
        rod('iron',(2800,z,y),(2911,z,y),10)
        block('iron',2903,z,y,14,72,96)
for j,x in enumerate([-2180,-2020]):
    y=-1550-110*j
    if j:rod('copper',(x,-2790,y),(-2180,-2790,y),17)
    r=29 if not j else 17
    rod('copper',(x,-2790,-4000),(x,-2790,y),r,24)
    for h in [-3920,-3200,-2490,y]:
        turn('oxidized',x,-2790,h,[(r+3,-40),(r+9,-36),(r+9,34),(r+2,41)])
        rod('iron',(x,-2790,h),(x,-2910,h),10)
# Worn valve on the riser.
x,y=-2180,-2620
turn('brass',x,-2790,y,[(36,-78),(34,-44),(59,-29),(61,28),(33,41),(38,77)],16)
rod('iron',(x,-2790,y),(x,-2655,y),15,16)
sweep('red',[(x+88*cos(t*pi/36),-2670,y+88*sin(t*pi/36)) for t in range(73)],9)
for i in range(5):
    a=i*tau/5
    rod('red',(x,-2670,y),(x+88*cos(a),-2670,y+88*sin(a)),7)
rod('brass',(x,-2660,y),(x,-2645,y),19,6)
# Granular fans of halite. Scatter in groups along the existing ring.
part('Loose halite')
for j in range(92):
    theta=tau*j/92+random.uniform(-.024,.024)
    offset=random.gauss(0,25)
    for i in range(random.randint(6,35)):
        t=theta+random.gauss(0,.025)
        radius=1060+offset+random.gauss(0,29)
        x,z=radius*cos(t),650+radius*sin(t)
        r=random.uniform(1.6,5.4)
        base=[(x+cos(t+a*pi/2)*r,z+sin(t+a*pi/2)*r,-3999) for a in range(4)]
        mesh(random.choice(['ash','crystal','crystal']),base+[(x+.3*r,z,-3999+r*1.1)],[(0,1,2,3),(0,4,1),(1,4,2),(2,4,3),(3,4,0)],False)
part('Cornice closures')
mill('ivory',-770,370,crown,lambda t,d,h:(-90-d,t,h))
mill('ivory',-2200,200,crown,lambda t,d,h:(-1910+d,t,h))
# Botanical prints on the east face of the hall.
for idx,z in enumerate([831,1322]):
    part('Pressed ferns '+str(idx))
    framed_print('Restoration',idx,-90,-1,z,1604,364,511,230,363)
# Small fallen chips at the foot of the exposed brick, away from the stairs.
part('Plaster spalls')
for j in range(185):
    x=random.choice([-1590,1180,1550])+random.gauss(0,275)
    z=-2880+abs(random.gauss(0,140))
    r=random.uniform(4,25)
    sides=random.randint(4,7)
    vs=[(x+r*random.uniform(.55,1.2)*cos(i*tau/sides),z+.67*r*sin(i*tau/sides),-3999) for i in range(sides)]
    loft(random.choice(['silt','silt','iron','edge']),[vs,[(a*.78+x*.22,b*.78+z*.22,c+r*.39+1.3*sin(i)) for i,(a,b,c) in enumerate(vs)]],True)
save('Restoration')
