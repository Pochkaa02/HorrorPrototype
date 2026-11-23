"""Procedural, seamless mono ambience. No stock recordings."""
from pathlib import Path
from math import sin,pi,exp,tau
import wave,random,array
R=random.Random(387)
rate=24000
def save(name,data):
    with wave.open(str(Path("Assets/Resources/Laundry")/(name+".wav")),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','NONE'))
        f.writeframes(array.array('h',(int(max(-.98,min(.98,s))*32767) for s in data)).tobytes())
rain=[]
slow=fast=0
for i in range(rate*13):
    x=R.uniform(-1,1)
    slow+=.073*(x-slow)
    fast+=.39*(x-fast)
    rain.append((.6*slow+.145*fast)*(.72+.13*sin(tau*i/(13*rate))+.06*sin(3*tau*i/(13*rate))))
for i in range(1450):
    p=R.randrange(len(rain));f=R.uniform(700,3450);gain=R.uniform(.02,.15)
    for j in range(350):
        rain[(p+j)%len(rain)]+=gain*exp(-j/62)*(.44*sin(tau*j*f/rate)+.56*R.uniform(-1,1))
save('RainOnPane',rain)
drip=[0.]*(rate*17)
for start in [.7,3.23,3.51,7.67,10.87,13.07,16.15]:
    f=R.uniform(660,920);a=R.uniform(.39,.74)
    for i in range(int(rate*.55)):
        t=i/rate
        v=a*(1-exp(-1300*t))*(sin(tau*(f*t+1750*t*t))*exp(-53*t)+.29*sin(tau*1722*t)*exp(-29*t)+.19*R.uniform(-1,1)*exp(-171*t)+.11*sin(tau*389*t)*exp(-10*t))
        drip[int(start*rate)+i]+=v
save('TapDrip',drip)
