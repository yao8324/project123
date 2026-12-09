"""R82 whole-character pass: fabric drape, formed greaves and forged backhand ridges."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/DrapeLimbRound73';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R81_FittedHelmet.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];changed=[];removed=[]
gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects}
def render(label,quarter=False,action=None,frame=1):
 if os.environ.get('KNIGHT_SKIP_PREVIEWS'):return
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update()
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
 s.cycles.samples=24;s.render.resolution_x=950;s.render.resolution_y=1300;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.7;center=Vector((0,0,1.17))
 if action:
  ev=bpy.data.objects['R28_ContinuousBlackBody'].evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[ev.matrix_world@v.co for v in me.vertices];center=Vector(tuple((min(p[i] for p in pts)+max(p[i] for p in pts))/2 for i in range(3)));ev.to_mesh_clear();s.camera.data.ortho_scale=2.9
 s.camera.location=center+Vector((3 if quarter or action else 0,8,0));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
render('Before_Quarter',True)
# Fold field is shared by each cloth panel and its geometric embroidery.
def clothwarp(p,rear=False):
 p=p.copy()
 if rear:
  sg=1 if p.x>=0 else -1;t=max(0,min(1,(1.477-p.z)/1.477));u=(abs(p.x)-.085)/.157
  p.y-=.022*math.sin(math.pi*t)+.018*(.25+.75*t)*(1-math.cos(math.tau*(1.35*u+.18*t)))
  p.x+=sg*.022*t**1.5;p.z+=.070*t**8+.012*math.sin(math.pi*u)*t**5-.080*(1-t)**3;p.y+=.040*(1-t)**4
 else:
  t=max(0,min(1,(1.408-p.z)/.922));u=p.x/.060
  p.y+=.009*(.2+.8*t)*(1-math.cos(math.pi*1.55*u))+.012*math.sin(math.pi*t)
 return p
for o in s.objects:
 if o.type!='MESH':continue
 rear=o.name.startswith('C01_') and 'Rear.' in o.name
 front=o.name.startswith(('R43_CentralTabard','R43_TabardEdge_','R61_TabardEmbroidery'))
 if not(rear or front):continue
 # More interpolation rows before shaping; no smoothing or loss of skin groups.
 if o.name.startswith(('C01_FoldedPanel_','R43_CentralTabard')):
  bpy.context.view_layer.objects.active=o;m=o.modifiers.new('Drape subdivisions','SUBSURF');m.subdivision_type='SIMPLE';m.levels=2;m.render_levels=2
  while o.modifiers.find(m.name)>0:bpy.ops.object.modifier_move_up(modifier=m.name)
  bpy.ops.object.modifier_apply(modifier=m.name)
 for v in o.data.vertices:v.co=clothwarp(v.co,rear)
 for f in o.data.polygons:f.use_smooth=True
 changed.append(o.name)
# Ornament is visible from both sides of the rear skirts, not hidden behind opaque fabric.
for src in list(s.objects):
 if src.type!='MESH' or not src.name.startswith(('C01_R17_WovenLaurel_','C01_EmbroideredHem_')):continue
 o=src.copy();o.data=src.data.copy();o.name='R82_Facing_'+src.name;s.collection.objects.link(o)
 for v in o.data.vertices:v.co.y+=.007
 added.append(o.name)
# Forge a broad longitudinal ridge into the greave; carry rims and veins with it.
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R54_Shin_'):continue
 side='L' if o.name.startswith('R54_Shin_L_') else 'R';a=r.data.bones['lowerleg01.'+side].head_local;b=r.data.bones['foot.'+side].head_local;axis=b-a
 for v in o.data.vertices:
  p=v.co;t=max(0,min(1,(p-a).dot(axis)/axis.length_squared));c=a.lerp(b,t)
  if p.y>c.y:
   lateral=abs(p.x-c.x);p.y+=.016*math.exp(-(lateral/.038)**2)*math.sin(math.pi*t)**.75
 changed.append(o.name)
# Preserve existing finger plates and grip; new finger overlap introduced extra contact.
finger_changed=[]
def transfer(o,pts,faces,weights,tree,clearance=0):
 o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,fi,d=tree.find_nearest(v.co)
  if clearance and (v.co-hit).dot(n)<clearance:v.co=hit+n*clearance
  ids=faces[fi];fac=[1/max(.0005,(pts[i]-hit).length)**2 for i in ids];total=sum(fac);ws={}
  for vi,f in zip(ids,fac):
   for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
# Replace the jagged body-face selection with a continuous, bounded dorsal plate.
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bp=[v.co.copy() for v in me.vertices];bf=[list(f.vertices) for f in me.polygons];bn={g.index:g.name for g in body.vertex_groups};bw=[{bn[g.group]:g.weight for g in v.groups} for v in me.vertices];bt=BVHTree.FromPolygons(bp,bf);ev.to_mesh_clear()
for o in list(s.objects):
 if o.name.startswith(('R56_Gauntlet_Backhand.','R56_Border_Backhand.')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
for side,sg in [('L',1),('R',-1)]:
 def hand(u,t,lift=0):
  q=2*u-1;width=.033+.017*math.sin(math.pi*t/2);y=.034+q*width;z=1.265-.075*t-.004*abs(q)**4*(1-2*t)
  hit,n,fi,d=bt.ray_cast(Vector((sg*.8,y,z)),Vector((-sg,0,0)),1)
  if hit is None:raise RuntimeError('Hand surface missed '+str((side,u,t)))
  return hit+Vector((sg*(.0075+lift+.002*(1-q*q)*math.sin(math.pi*t)),0,0))
 o=patch('R82_BackhandShell_'+side,lambda u,t:hand(u,t),32,28,ivory,'wrist.'+side,.002,True);transfer(o,bp,bf,bw,bt)
 outline=[hand(0,j/40,.0005) for j in range(41)]+[hand(j/40,1,.0005) for j in range(1,41)]+[hand(1,1-j/40,.0005) for j in range(1,41)]+[hand(1-j/40,0,.0005) for j in range(1,41)]
 o=tube('R82_BackhandRim_'+side,outline,.0012,gold,'wrist.'+side);transfer(o,bp,bf,bw,bt)
 for k in [-1,0,1]:
  path=[hand(.5+k*.27*(1-j/32),.88-.72*j/32,.0012) for j in range(33)]
  o=tube('R82_BackhandRidge_'+side+str(k),path,.0011,gold,'wrist.'+side);transfer(o,bp,bf,bw,bt)
for o in s.objects:
 if o.type=='MESH' and (o.name in changed+finger_changed+added):
  assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),o.name
  assert all(g.name in r.data.bones for g in o.vertex_groups),o.name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R82_DrapedArmor.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R81_FittedHelmet.blend','cloth_and_greaves':changed,'finger_plates':finger_changed,'added':added,'removed':removed,'body_changed':False,'scope':'Fabric geometry, greave ridge and backhand treatment. Original finger plates/weights retained after overlap trial increased body contact. Candidate requires pose, grip and runtime verification.'},indent=2))
render('After_Quarter',True);render('After_Front');render('Jump_Check',True,'R34_A03_JumpAttack',25)
print('R82_COMPLETE',len(changed),len(finger_changed),len(added),flush=True)
