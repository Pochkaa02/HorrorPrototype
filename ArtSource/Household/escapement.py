"""Synthesize two distinct mechanical impulses. One loop equals one full pendulum cycle."""
import math
import random
import struct
import wave

rate=44100
period=2*math.pi*math.sqrt(.705/9.81)
length=round(rate*period/2)
noise=random.Random(172)
with wave.open('Assets/Resources/Gallery/Escapement.wav','wb') as out:
    out.setparams((1,2,rate,0,'NONE','not compressed'))
    for pitch in (1,.87):
        for i in range(length):
            # Anchor hits just before the bob reaches the extremity.
            t=i/rate-.146
            value=0
            if 0<=t<.23:
                for delay,strength in ((0,1),(.011,.53),(.024,.16)):
                    u=t-delay
                    if u<0:continue
                    strike=noise.uniform(-1,1)*math.exp(-500*u)
                    for hz,vol,damp in [(612,.38,66),(1176,.25,113),(2973,.44,260),(333,.17,42)]:
                        strike+=vol*math.sin(2*math.pi*u*hz*pitch)*math.exp(-damp*u)
                    value+=strike*strength*min(1,3000*u)
            out.writeframesraw(struct.pack('<h',round(13500*value)))
