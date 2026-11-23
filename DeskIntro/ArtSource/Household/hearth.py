"""Additional domestic details, including the dining room plate rail."""
from pathlib import Path
exec(Path('ArtSource/Household/joinery.py').read_text())
finish('denim','48677a',.2)
finish('porcelain','fff0d3',.61)
part('Plate rail')
x,z=6835,3130
for y in [1430,1785]:
    block('rim',x,z,y,158,858,23,6)
    block('walnut',x-78,z,y,12,870,28,4)
for side in [-1,1]:
    a=z+side*407
    block('rim',x,a,1580,148,28,453,10)
    rod('walnut',(6890,a,1344),(6778,a,1417),17,12)
    if side==1:rod('brass',(6790,a,1494),(6790,z-side*407,1494),7,16)
    for y in [1391,1768]:rod('brass',(6759,a,y),(6755,a,y),6,12)
for i in range(3):
    part('Transferware '+str(i))
    a=z+255*(i-1)
    h=1563
    def dish(r,d,t):return (6875-d+(r*sin(t))*.12,a+r*cos(t),h+r*sin(t))
    def circle(k,r,d,s):
        sweep(k,[dish(r,d,tau*j/80) for j in range(81)],s,8)
    loft('porcelain',[[dish(r,d,tau*j/72) for j in range(72)] for r,d in [(55,0),(58,4),(83,8),(103,21),(117,30),(121,35),(118,39),(111,38),(95,30),(76,18),(62,15)]],True)
    color=['denim','teal','denim'][i]
    for r,d in [(114,38),(107,37),(68,17),(64,16)]:circle(color,r,d,1.7)
    for j in range(16):
        t=tau*j/16
        sweep(color,[dish(91+9*cos(b*pi/9),29+5*cos(b*pi/9),t+.067*sin(b*pi/9)) for b in range(19)],2,6)
    for j in range(7):
        t=tau*j/7
        sweep(color,[dish(29+21*cos(b*pi/10),16,t+.31*sin(b*pi/10)) for b in range(21)],3.5,6)
    circle('metal',9,16,5)
part('Cup hooks')
for i,k in enumerate(['porcelain','denim','porcelain','teal']):
    a=z-304+i*202
    sweep('brass',[(6814,a,1420),(6814,a,1378),(6803,a,1369),(6790,a,1373),(6787,a,1385)],4)
    sweep(k,[(6802,a-6+28*cos(j*pi/20),1343+44*sin(j*pi/20)) for j in range(21)],6)
    loft(k,[oval(6802,a,y,r,r,40,1) for y,r in [(1354,27),(1348,31),(1291,43),(1283,42),(1283,38),(1345,25)]],True)
    ring('gold',6802,a,1291,42,2)
part('Kitchen task strip')
block('iron',5610,-621,1492,432,65,24,4)
block('lamp',5610,-621,1475,396,47,18,8)
for x in [5410,5810]:block('sage',x,-621,1480,17,62,31,4)
part('Window valance')
rod('walnut',(6778,3665,2288),(6778,4935,2288),13,20)
for s in [-1,1]:
    a=4300+s*598
    rod('brass',(6778,a,2288),(6912,a,2288),11,18)
    rod('brass',(6778,a+s*35,2288),(6778,a+s*63,2288),24,20,16)
def fall(u,v):
    f=2*pi*u*14
    return 6775+29*cos(f+.33*sin(6*v+8*u))+6*sin(2*f),3710+1180*u,2315-v*(177+99*(abs(2*u-1)**3)+9*cos(f))
fabric('cotton',fall,196,18)
for v in [.88,.95]:sweep('denim',[fall(j/196,v) for j in range(197)],4,8)
for i in range(15):
    a=3710+1180*i/14
    sweep('brass',[(6778+27*cos(j*pi/12),a,2288+31*sin(j*pi/12)) for j in range(25)],3)
vs=M['Window valance','cotton'][0]
clothUV['Window valance','cotton']=[(z,y) for x,z,y in vs]
save('Hearth')
