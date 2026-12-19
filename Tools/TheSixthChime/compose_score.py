"""Original Sixth Chime cues. Python 3 + numpy. Render all tails across the loop point."""
from pathlib import Path
import math, wave
import numpy as np
out=Path(__file__).resolve().parents[2]/'Assets/CloudMemoryLibrary/Resources/WorldMerge/Score'
out.mkdir(exist_ok=True)
rate=24000
rng=np.random.default_rng(601)
pi=np.pi

def render(name,tempo,bass,melody,kind):
    beat=60/tempo
    count=round(32*rate*beat)
    buf=np.zeros((count,2))
    def add(start,y,pan):
        a=round(start*beat*rate)%count
        y=y[:,None]*np.sqrt([1-pan,1+pan])
        k=min(count-a,len(y))
        buf[a:a+k]+=y[:k]
        if k<len(y):buf[:len(y)-k]+=y[k:]
    def note(at,key,length,gain,voice,pan=0):
        t=np.arange(round(length*beat*rate))/rate
        f=440*2**((key-69)/12)
        p=2*pi*f*t
        end=t[-1]-t
        if voice=='felt':
            y=(np.sin(p)+.43*np.sin(p*2.001)*np.exp(-t*2)+.18*np.sin(p*3.003)+.09*np.sin(p*4.07)*np.exp(-t*6))
            y*=np.exp(-1.7*t)*(1-np.exp(-340*t))
        elif voice=='glass':
            y=(np.sin(p)+.28*np.sin(p*2.007)+.12*np.sin(p*3.76)*np.exp(-t*4))*np.exp(-1.26*t)*(1-np.exp(-90*t))
        elif voice=='drum':
            y=np.sin(2*pi*(f*t+2.7*(1-np.exp(-t*40))))*np.exp(-8*t)
            y+=rng.normal(size=len(t))*.16*np.exp(-t*60)
            y*=1-np.exp(-t*850)
        else:
            phase=.12*np.sin(t*2*pi*4.7)
            y=np.sin(p+phase)+.48*np.sin(p*.997-phase)+.35*np.sin(p*2.002)+.14*np.sin(p*3.001+phase)
            y*=np.sin(pi*t/t[-1])**(.67 if voice=='bow' else 1.5)
        add(at,y*gain*np.minimum(1,end/.06),pan)
    for bar,low in enumerate(bass):
        q=bar*4
        quality=4 if low%12 in (5,10,0,3,7) else 3
        if low%12==9 and kind>=3:quality=4
        note(q-.62,low,5.8,.175,'bow')
        note(q-.46,low+19,5.35,.063,'pad',-.46)
        note(q-.15,low+12+quality,4.84,.065,'bow',.39)
        if kind<3:
            for j,s in enumerate([0,.5,1.5,2.5,3]):
                if (bar+j)%4==0:continue
                key=low+12+[0,7,12,quality+12,7][j]
                note(q+s,key,3,.085 if kind==2 else .11,'felt',-.36)
        else:
            for i in range(8):
                offsets=[0,7,12,0,quality+12,7,12,7] if kind!=4 else [0,12,7,0,7,12,0,7]
                if i in (3,6) and bar%2:continue
                note(q+i*.5,low+offsets[i],.63,.126 if i%2==0 else .082,'bow',.31*(-1)**i)
            for i in ([0,2,3.5] if kind==3 else [0,1.5,2.75,3,3.5] if kind==4 else [0,.75,1.5,2,3.25]):
                note(q+i,33 if i%1==0 else 40,1,.38 if i==0 else .225,'drum')
            if kind==5:
                note(q+.08,low+24,3.96,.09,'bow',-.3)
                note(q+.11,low+31,3.84,.056,'pad',.6)
        for j,(pos,n) in enumerate(melody[bar]):
            note(q+pos,n,4.3,.155 if j==0 else .112,'glass' if (kind in (0,3,4) or bar%3==2) else 'felt',.23)
            if bar in (3,7) and j==0:note(q+pos+.035,n-12,4,.072,'bow',-.35)
    # Dispersed stereo reflections. Mix on a circular timeline to maintain a continuous decay.
    dry=buf.copy()
    for lag in (.043,.079,.146,.221,.336,.467,.642,.814,1.191,1.497):
        buf+=np.roll(dry[:,::-1],round(lag*rate),axis=0)*.137*math.exp(-lag*1.7)
    if kind in (0,1,2,3):
        for channel in range(2):
            n=np.fft.rfftfreq(count,1/rate)
            wind=np.fft.irfft(np.fft.rfft(rng.normal(size=count))*np.exp(-((n-420)/270)**2),n=count)
            buf[:,channel]+=wind*(.045+.024*np.sin(2*pi*np.arange(count)/count*3))
    save(name,buf,.126)

def save(name,buf,rms):
    buf*=rms/np.sqrt(np.mean(buf**2))
    buf=np.tanh(buf*1.08)*.87
    print(name,round(len(buf)/rate,2),'s peak',round(np.max(np.abs(buf)),3),'rms',round(np.sqrt(np.mean(buf**2)),3),flush=True)
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((2,2,rate,len(buf),'NONE','NONE'))
        f.writeframes((buf*32767).astype('<i2').tobytes())

def tune(text):
    return [[(float(n.split(':')[0]),int(n.split(':')[1])) for n in bar.split()] for bar in text.split('|')]
render('cover',68,[38,34,41,36,38,34,43,33],tune("0:69 1.5:72 2:74|.5:77 3:74|0:72 2:69|1:67|0:69 1:72 2:74|1:81 2.5:77|0:74 2:70|0:69 3:64"),0)
render('paper',72,[41,36,38,34,41,40,38,36],tune("0:69 2:72|1:67|0:65 2.5:69|1:62|0:69 2.5:72|0:71 1:67|1:65 2:64|.5:67"),1)
render('stacks',60,[38,38,34,33,38,41,39,33],tune("1:69|2:65|.5:62|3:61|0:62 2:69|2:72|1:70 3:67|.5:64"),2)
render('chains',96,[38,38,34,33,38,36,34,33],tune("0:62 1:65 2.5:69|1:62|0:65 3:62|1.5:61|0:62 2:69|0:67 2:64|1:65 2:62|0:61 3:64"),3)
render('watch',108,[33,33,41,40,33,36,38,40],tune("0:69 1.5:76|1:72 2.5:71|0:69 2:65|1:64 3:71|0:69 1.5:72|0:76 3:72|0:74 2:69|0:68 3:71"),4)
render('oath',116,[38,34,41,36,38,43,34,33],tune("0:74 1:77 2:81|0:82 2.5:77|0:81 2:77|1:76 2:72|0:74 1.5:81 2:86|0:82 3:79|0:77 1:74 2:70|0:76 2:73 3:69"),5)
render('dawn',64,[41,36,38,34,41,43,36,41],tune("0:72 1.5:74 2:77|1:76 2:72|0:69 2:65|1:70 3:72|0:77 1.5:81 2:84|0:79 2:74|0:76 1:74 2:72|0:69"),1)
# Quiet room tone: air, distant pendulum, soft wood.
n=rate*12
air=np.zeros((n,2))
for i in range(2):
    hz=np.fft.rfftfreq(n,1/rate)
    air[:,i]=np.fft.irfft(np.fft.rfft(rng.normal(size=n))*(np.exp(-((hz-290)/190)**2)+.13*np.exp(-((hz-1600)/540)**2)),n=n)
for j in range(12):
    t=np.arange(rate//6)/rate
    click=(.5*np.sin(2*pi*(1390+j%2*390)*t)+rng.normal(size=len(t))*.5)*np.exp(-t*102)
    air[j*rate:j*rate+len(t)]+=click[:,None]*np.array([1,.82] if j%2==0 else [.82,1])
save('room',air,.072)
for i in range(3):
    t=np.arange(rate//3)/rate
    z=rng.normal(size=len(t))
    s=np.convolve(z,np.ones(23)/23,mode='same')*np.exp(-22*t)
    s+=.13*np.sin(2*pi*(93+11*i)*t)*np.exp(-25*t)
    s*=1-np.exp(-430*t)
    save('step'+str(i),np.stack((s,s),axis=-1),.105)
