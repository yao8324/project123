"""R95 broader crown, faceted cheek profile and articulated elbow lames."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HelmetJointRound86';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R94_LayeredLegs.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
for filename,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('rebuild_clean_helmet_r74.py',['profile']),('refine_drape_limbs_r82.py',['render'])]:
 source=(P/'Tools/SanctuaryR3'/filename).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects}
for o in s.objects:
 if o.name.startswith('R91_Grip'):o.hide_render=True
render('Before_Front');render('Before_Quarter',True)
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R90_Helmet','R90_Visor','R90_Brow','R90_Crown','R90_Cheek','R81_InnerRecess')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
rows=[(1.965,.055,.197,-.045),(2.00,.074,.218,-.054),(2.055,.098,.227,-.065),(2.115,.099,.215,-.073),(2.17,.093,.199,-.071),(2.21,.079,.170,-.048),(2.24,.059,.122,-.012),(2.26,.031,.077,.026),(2.275,.0005,.044,.043)]
def hp(a,z,lift=0):
 w,f,b=profile(z);sn=math.sin(a);cs=math.cos(a);cy=.044
 # Linear interpolation between deliberate front cross-section planes.
 k=abs(sn);knots=[0,.25,.60,.88,1];ys=[f,f-(f-cy)*.14,f-(f-cy)*.48,f-(f-cy)*.83,cy]
 i=next((i for i in range(4) if k<=knots[i+1]),3);t=(k-knots[i])/(knots[i+1]-knots[i]);y=ys[i]*(1-t)+ys[i+1]*t if cs>=0 else cy+(cy-b)*cs
 return Vector(((w+.004+lift)*sn,y+lift*cs+.024*max(0,cs),z))
def brow(a):return 2.101+.033*abs(math.sin(a))
def bottom(a):return 1.970+.050*abs(math.sin(a))+.013*max(0,-math.cos(a))
edge=.155
patch('R95_HelmetCheeks',lambda u,v:hp(edge+(math.tau-2*edge)*u,bottom(edge+(math.tau-2*edge)*u)*(1-v)+(brow(edge+(math.tau-2*edge)*u)+.015*max(0,-math.cos(edge+(math.tau-2*edge)*u)))*v),112,36,ivory,'head',.004,True)
patch('R95_HelmetCrown',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+.012*max(0,math.cos(u*math.tau)))*(1-v)+2.275*v),112,48,ivory,'head',.004,True)
for sg in [-1,1]:
 tube('R95_VisorFrame_'+str(sg),[hp(sg*edge,1.974+(brow(edge)-1.974)*j/40,.003) for j in range(41)],.003,gold,'head')
 def eyebrow(u,t):
  a=sg*(edge+(1.7-edge)*t);z=brow(a)+.014+(u-.5)*(.012-.005*t)
  return hp(a,z,.003+.002*math.sin(math.pi*u))
 patch('R95_BrowPlate_'+str(sg),eyebrow,6,56,gold,'head',.0015,True)
 # Diagonal cheek flange and shaped jaw edge reinforce the narrow chin.
 tube('R95_CheekFold_'+str(sg),[hp(sg*(.83-.48*j/40),2.120-.118*j/40,.003) for j in range(41)],.0023,gold,'head')
 tube('R95_JawRim_'+str(sg),[hp(sg*(edge+1.45*j/48),bottom(sg*(edge+1.45*j/48))+.003,.002) for j in range(49)],.0024,gold,'head')
 for k in range(2):
  def flute(u,t):
   q=2*u-1;a=sg*(.12+(.54+.20*k)*t+q*.10*math.sin(math.pi*t));z=2.245-.105*t+.020*k
   return hp(a,z,.003+.004*(1-q*q)*math.sin(math.pi*t))
  patch('R95_CrownFlute_'+str(sg)+str(k),flute,10,36,gold,'head',.0013,True)
tube('R95_CrownKeel',[hp(0,2.115+.158*j/56,.004) for j in range(57)],.0035,gold,'head')
# Thin elbow-front lames use the body's original mesh and weights, with a flexion gap behind.
body=bpy.data.objects['R28_ContinuousBlackBody'];bn={g.index:g.name for g in body.vertex_groups}
for side,sg in [('L',1),('R',-1)]:
 for k,(lo,hi) in enumerate([(1.58,1.645),(1.515,1.585),(1.45,1.52)]):
  faces=[tuple(f.vertices) for f in body.data.polygons if lo<f.center.z<hi and .235<sg*f.center.x<.40 and sg*f.normal.x>.25 and f.normal.y>-.25]
  ids=sorted({i for f in faces for i in f});index={vi:i for i,vi in enumerate(ids)}
  o=mesh('R95_ElbowLame_'+side+str(k),[body.data.vertices[i].co+body.data.vertices[i].normal*(.009+.001*(2-k)) for i in ids],[tuple(index[i] for i in f) for f in faces],ivory,'lowerarm01.'+side,.002,True);o.vertex_groups.clear();o.data.materials.append(gold)
  # One band of faces at each lower edge forms a flush gilded lip.
  for f in o.data.polygons:
   if f.center.z<lo+.018:f.material_index=1
  for j,vi in enumerate(ids):
   for g in body.data.vertices[vi].groups:(o.vertex_groups.get(bn[g.group]) or o.vertex_groups.new(name=bn[g.group])).add([j],g.weight,'REPLACE')
for name in added:
 o=bpy.data.objects[name];uv=o.data.uv_layers.new(name='UVMap')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p.x/.25,p.z/.25)
 bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type=='SOLIDIFY':m.use_even_offset=False
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R95_HelmetJoints.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R94_LayeredLegs.blend','added':added,'removed':removed,'body_actions_changed':False,'status':'Candidate pending checks'},indent=2))
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
print('R95_COMPLETE',len(added),len(removed),flush=True)
