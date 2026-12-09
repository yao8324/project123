"""New periodic PBR fields at physical material scale; no alteration of reference images."""
from pathlib import Path
import json
import numpy as np
from PIL import Image
P=Path(__file__).resolve().parents[2];out=P/'Assets/Art/Bosses/Knight/AnatomyReviewR79/Textures';out.mkdir(parents=True,exist_ok=True)
N=2048;rng=np.random.default_rng(79069)
def noise(k):
 a=rng.random((k,k));im=Image.fromarray(np.uint8(np.tile(a,(3,3))*255)).resize((N*3,N*3),Image.Resampling.BICUBIC)
 return np.asarray(im,dtype=np.float32)[N:2*N,N:2*N]/255
coarse=noise(5);cloud=noise(17);fine=noise(230);grain=rng.random((N,N),dtype=np.float32);y,x=np.mgrid[:N,:N].astype(np.float32)/N
u=x+y+.25*(coarse-.5)+.07*(cloud-.5)
vein=np.zeros_like(x);haze=vein.copy()
for center,width in [(.18,.0014),(.62,.0023),(.69,.0006)]:
 d=np.abs((u-center+.5)%1-.5);gate=np.clip((cloud-.22)*2.5,0,1);vein+=np.exp(-(d/width)**2)*gate;haze+=np.exp(-(d/(width*7))**2)*gate
branches=2*x-y+.12*(coarse-.5);bd=np.abs((branches-.31+.5)%1-.5);vein+=.28*np.exp(-(bd/.00075)**2)*np.clip(haze*2,0,1)
rows=[]
for name in ['GateSteel','IvoryMarble','AntiqueGold']:
 if name=='GateSteel':
  scratch=np.exp(-(np.abs((x+.002*np.sin(y*np.pi*4)-.28+.5)%1-.5)/.00035)**2)
  rgb=np.array([.175,.192,.213])+(.008*(coarse-.5)+.006*(fine-.5)+.004*(grain-.5))[...,None]+scratch[...,None]*.004
  gloss=.36+.045*(cloud-.5)+.015*(fine-.5);height=.000035*(fine-.5)+.000012*(grain-.5)-scratch*.000014;metal=1
 elif name=='IvoryMarble':
  rgb=np.array([.80,.77,.70])+(.075*(coarse-.5)+.022*(cloud-.5))[...,None]-vein[...,None]*np.array([.20,.18,.145])-haze[...,None]*.024
  rgb+=.004*(grain-.5)[...,None];gloss=.43+.045*(cloud-.5)-.045*vein;height=.000018*(fine-.5)+.000005*(grain-.5);metal=0
 else:
  patina=np.clip((.38-cloud)*3,0,.4)
  rgb=np.array([.68,.46,.19])+(.018*(coarse-.5)+.006*(fine-.5))[...,None]-patina[...,None]*np.array([.10,.055,.015])
  gloss=.61+.06*(cloud-.5)-.12*patina;height=.000012*(fine-.5)+.000004*(grain-.5);metal=1
 Image.fromarray(np.uint8(np.clip(rgb,0,1)*255)).save(out/(name+'_Albedo.png'))
 # Approximately 3m material tiles: finite differences convert metres to surface slope.
 dx=(np.roll(height,-1,1)-np.roll(height,1,1))*N/6;dy=(np.roll(height,-1,0)-np.roll(height,1,0))*N/6
 normals=np.stack((-dx,-dy,np.ones_like(dx)),2);normals/=np.linalg.norm(normals,axis=2)[...,None]
 Image.fromarray(np.uint8(np.clip(normals*.5+.5,0,1)*255)).save(out/(name+'_Normal.png'))
 mask=np.zeros((N,N,4),np.uint8);mask[...,0]=metal*255;mask[...,1]=255;mask[...,3]=np.uint8(np.clip(gloss,0,1)*255);Image.fromarray(mask).save(out/(name+'_Mask.png'))
 rows.append({'name':name,'resolution':N,'metallic':metal,'smoothness_range':[float(gloss.min()),float(gloss.max())],'albedo_channel_std':[float(rgb[...,i].std()) for i in range(3)]});print('MAP_COMPLETE',name,flush=True)
docs=P/'Docs/KnightFidelity20261108/SurfaceRound70';docs.mkdir(parents=True,exist_ok=True);(docs/'Maps.json').write_text(json.dumps(rows,indent=2))
