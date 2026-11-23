from pathlib import Path
exec(Path('ArtSource/Household/joinery.py').read_text())
part('Slotted galvanized angle')
for x in [2480,2860]:
    for z in [1080,2610]:
        dx=1 if x==2480 else -1
        dz=1 if z==1080 else -1
        block('ink',x+dx*14,z+dz*14,87,48,48,18,5)
        block('zinc',x,z+dz*17,1160,4,38,2130)
        block('zinc',x+dx*17,z,1160,38,4,2130)
        for h in range(130,2210,48):
            block('ink',x-dx*2,z+dz*17,h,2,9,17,1)
            block('ink',x+dx*17,z-dz*2,h,9,2,17,1)
for h in [192,602,982,1392,1782,2190]:
    block('zinc',2670,1845,h-20,374,1524,40,4)
    block('sage',2670,1845,h-3,366,1514,7)
    for z in [1097,2593]:
        rod('steel',(2477,z,h-19),(2471,z,h-19),8,6)
for a,b in [(1090,2600),(2600,1090)]:rod('iron',(2850,a,200),(2850,b,1780),7)
part('Pine shelf and pegs')
block('rim',1270,1138,1824,2100,298,38,6)
for x in [345,2190]:
    block('walnut',x,1010,1650,47,41,312)
    block('walnut',x,1133,1786,47,288,40)
    rod('rim',(x,1023,1527),(x,1230,1780),26,8)
    for h in [1512,1750]:rod('iron',(x,1031,h),(x,1036,h),7)
block('walnut',1465,1001,1234,814,23,90,6)
for x in [1210,1720]:
    for s in [-1,1]:
        rod("brass",(x+s*26,1012,1234),(x+s*26,1021,1234),14,20,11)
        rod("ink",(x+s*26,1041,1234),(x+s*26,1099,1234),10,16)
        sweep('iron',[(x+s*26,1011,1234),(x+s*26,1101,1234),(x+s*27,1112,1242),(x+s*28,1116,1259)],6)
for x in [1105,1465,1825]:rod('brass',(x,1010,1234),(x,1016,1234),6)
def carton(x,z,h,w,d,t):
    part('Archive cartons')
    block('paper',x,z,h+t/2,w,d,t,7)
    block('ink',x,z,h+t-42,w+3,d+3,4)
    block('paper',x,z,h+t-20,w+10,d+10,42,4)
    block('label',x-w/2-1,z,h+t*.49,2,116,52)
    for j in range(4):block('walnut',x-w/2-2,z-15,h+t*.49+13-9*j,1,random.randint(30,72),2,0)
for z in [1350,1810,2280]:carton(2670,z,1782,334,426,random.randint(230,310))
carton(2660,2250,602,321,536,246)
carton(2660,1440,192,332,592,310)
print_stock('Grocer','Pantry/Grocer.png')
def tin(x,z,h,r,t,k):
    part('Preserves')
    turn('zinc',x,z,h,[(r-2,0),(r,3),(r,t-3),(r-2,t)])
    for j in [3,t-3]:ring('steel',x,z,h+j,r,2.6)
    for j in range(12,35,6):ring('metal',x,z,h+j,r,1.2)
    if k:
        band={'red':2,'olive':1,'teal':0}[k]
        phi=.42*sin(x+z)
        n=48
        uv=printUV.setdefault((group,'Grocer'),[])
        verts=[]
        for i in range(n+1):
            a=tau*i/n+phi
            for j,y in enumerate([39,t-9]):
                verts.append((x+(r+1.5)*cos(a),z+(r+1.5)*sin(a),h+y))
                uv.append((i/n,(band+.012+.976*j)/3))
        mesh('Grocer',verts,[(i,i+2,i+3,i+1) for i in range(0,2*n,2)])
    ring('iron',x,z,h+t,r*.8,1)
for i in range(10):
    for j in range(2 if i!=6 else 1):
        tin(2757-j*148,1190+i*140+random.randint(-10,10),1392,55,145 if i<6 else 118,['red','red','red','olive','olive',None,None,None,'teal','teal'][i])
for i in range(4):tin(945+127*i,1146,1843,55,151-i*14,None)
part('Vacuum flask')
turn('olive',1530,1150,1843,[(62,0),(70,10),(70,289),(68,315),(53,333),(48,336)])
turn('metal',1530,1150,2179,[(51,0),(54,2),(50,80),(44,85)])
for h in [1854,2140,2155]:ring('iron',1530,1150,h,70,3)
def bin(x,z,h,k):
    part('Tapered storage bins')
    loft(k,[oval(x,z,h+y,a,b) for y,a,b in [(0,140,195),(9,145,200),(248,166,222),(258,165,222),(258,159,216),(13,139,194)]],True)
    for y in [223,251]:loft(k,[oval(x,z,h+y+j,173,228) for j in [0,9]],True)
    for s in [-1,1]:
        block('ink',x+s*166,z,h+229,9,111,26,4)
        block('zinc',x+s*173,z,h+242,14,121,13,5)
bin(2670,2190,192,'sage')
bin(2680,1370,982,'teal')
bin(2680,1850,982,'sage')
bin(1980,1160,1843,'sage')
part('Woven shopping basket')
for j in range(23):
    a=216+j*1.25;b=103+j*.85
    pts=oval(588,1143,1851+j*10,a,b,96,.53)
    sweep('rim' if j%4 else 'oak',pts+pts[:1],5.3,6)
for p,q in zip(oval(588,1143,1846,216,103,64,.53),oval(588,1143,2076,245,123,64,.53)):rod('oak',p,q,5,6)
pts=oval(588,1143,2076,245,123,96,.53)
sweep('walnut',pts+pts[:1],10)
part('Stackable milk crates')
for h,k in [(79,'zinc'),(359,'olive')]:
    for y in [10,242,270]:block(k,366,1845,h+y,438,387,20,6)
    for x in [162,570]:
        for z in [1666,2024]:block(k,x,z,h+135,26,26,270)
    for axis,w in [(0,198),(1,174)]:
        for side in [-1,1]:
            def pt(u,v):return (366+u,1845+side*183,h+v) if not axis else (366+side*210,1845+u,h+v)
            for slope in [-1,1]:
                for i in range(-400,401,40):
                    lo=max(-w,i-106);hi=min(w,i+106)
                    if lo<hi:rod(k,pt(lo,126+slope*(lo-i)),pt(hi,126+slope*(hi-i)),4,6)
part('Stoneware bottles')
for h,z,count in [(602,1210,4),(982,2180,2)]:
    for i in range(count):
        a=z+i*190
        turn('milk',2640,a,h,[(64,0),(74,8),(76,186),(73,205),(57,222),(28,241),(27,268)])
        turn('red',2640,a,h+263,[(31,0),(31,23),(27,26)],64,.021)
        turn('teal',2640,a,h+54,[(77,0),(77,89)])
save('Pantry')
