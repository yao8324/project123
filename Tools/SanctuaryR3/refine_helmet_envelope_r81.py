"""Smaller fitted helmet and complete enamel upper-arm shells on the R80 candidate."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HelmetFitRound72';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R80_ArmorMass.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];black=bpy.data.materials['R3_Visor_RecessBlack']
for file,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('rebuild_clean_helmet_r74.py',['profile','hp'])]:
 source=(P/'Tools/SanctuaryR3'/file).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects}
def render(label,action=None,frame=1,close=False):
 if os.environ.get("KNIGHT_SKIP_PREVIEWS"):return
 r.data.pose_position='POSE' if action else 'REST'
 if action:r.animation_data.action=bpy.data.actions[action]
 s.frame_set(frame);bpy.context.view_layer.update()
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
 s.cycles.samples=32;s.render.resolution_x=950;s.render.resolution_y=1300;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
 center=Vector((0,0,1.17));s.camera.data.ortho_scale=2.65
 if action:
  ev=bpy.data.objects['R28_ContinuousBlackBody'].evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[ev.matrix_world@v.co for v in me.vertices];center=Vector(tuple((min(p[i] for p in pts)+max(p[i] for p in pts))/2 for i in range(3)));ev.to_mesh_clear();s.camera.data.ortho_scale=2.8
 if close:center=Vector((0,.05,2.1));s.camera.data.ortho_scale=.58
 s.camera.location=center+Vector((1.4 if action or close else 0,8,0));s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
render('Before_Front')
old=[o for o in s.objects if o.type=='MESH' and o.name.startswith('R74_')];oldpts=[o.matrix_world@v.co for o in old for v in o.data.vertices]
def bounds(ps):return [[min(p[i] for p in ps),max(p[i] for p in ps)] for i in range(3)]
oldbounds=bounds(oldpts)
for o in old:removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
rows=[(1.96,.069,.193,-.043),(2.00,.079,.208,-.054),(2.06,.097,.216,-.063),(2.12,.092,.206,-.069),(2.17,.083,.187,-.058),(2.20,.065,.151,-.034),(2.224,.040,.111,.004),(2.252,.0005,.044,.043)]
def brow(a):return 2.092+.025*abs(math.sin(a))+.012*max(0,-math.cos(a))
def bottom(a):return 1.970+.034*abs(math.sin(a))+.012*max(0,-math.cos(a))
# Inner black liner is a real shell; the outer visor has clear T-shaped separation.
patch('R81_InnerRecess',lambda u,v:hp(u*math.tau,1.967+.280*v,-.003),96,48,black,'head',.0015,True)
edge=.065
patch('R81_CheekShell',lambda u,v:hp(edge+(math.tau-2*edge)*u,bottom(edge+(math.tau-2*edge)*u)*(1-v)+brow(edge+(math.tau-2*edge)*u)*v),100,36,ivory,'head',.003,True)
patch('R81_CrownShell',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+.012)*(1-v)+2.252*v),100,44,ivory,'head',.003,True)
for sg in [-1,1]:
 tube('R81_VisorGold_'+str(sg),[hp(sg*edge,1.970+(brow(sg*edge)-1.970)*j/36,.001) for j in range(37)],.0024,gold,'head')
 tube('R81_BrowGold_'+str(sg),[hp(sg*(edge+(1.65-edge)*j/48),brow(sg*(edge+(1.65-edge)*j/48))+.013,.001) for j in range(49)],.0024,gold,'head')
 # Swept ribs lead toward the crest instead of repeated parallel leaf strips.
 for k in range(2):
  tube('R81_CrownRib_'+str(sg)+str(k),[hp(sg*(.88-.20*k)*(1-j/48),2.125+.018*k+(.117-.018*k)*j/48,.002) for j in range(49)],.0016,gold,'head')
 tube('R81_CheekContour_'+str(sg),[hp(sg*(.62+.27*j/32),2.006+.077*j/32,.002) for j in range(33)],.0014,gold,'head')
tube('R81_CenterCrest',[hp(0,2.107+.142*j/48,.0015) for j in range(49)],.0025,gold,'head')
# Existing rear rerebrace is a complete steel shell, not missing geometry.
# Enamel it to maintain the concept's ivory silhouette from both sides of a raised arm.
arm_changed=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R65_UpperArm_') and o.name.endswith('_SteelBack'):
  o.data.materials.clear();o.data.materials.append(ivory);arm_changed.append(o.name)
# Shorten the rerebrace cuff above the elbow flexion envelope as a whole section.
# The shell and every attached trim receive exactly the same radial field.
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R65_UpperArm_'):continue
 side='L' if o.name.startswith('R65_UpperArm_L_') else 'R'
 a=r.data.bones['upperarm01.'+side].head_local;b=r.data.bones['lowerarm01.'+side].head_local;axis=b-a
 for v in o.data.vertices:
  t=(v.co-a).dot(axis)/axis.length_squared;c=a+axis*t;rad=v.co-c
  q=max(0,min(1,(t-.35)/.40));q=q*q*(3-2*q)
  v.co-=axis*(.21*q)
# Rebind the reshaped sleeve to its new anatomical position, including matching trim.
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bp=[v.co.copy() for v in me.vertices];bf=[list(f.vertices) for f in me.polygons];bn={g.index:g.name for g in body.vertex_groups};bw=[{bn[g.group]:g.weight for g in v.groups} for v in me.vertices];bt=BVHTree.FromPolygons(bp,bf);ev.to_mesh_clear()
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('R65_UpperArm_'):continue
 o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,fi,dist=bt.find_nearest(v.co)
  if (v.co-hit).dot(n)<.008:v.co=hit+n*.008
  ids=bf[fi];fac=[1/max(.002,(bp[i]-hit).length)**2 for i in ids];total=sum(fac);ws={}
  for vi,f in zip(ids,fac):
   for key,w in bw[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
for name in added:
 o=bpy.data.objects[name];assert all(math.isfinite(c) for v in o.data.vertices for c in v.co);assert all(g.name in r.data.bones for g in o.vertex_groups)
newpts=[bpy.data.objects[n].matrix_world@v.co for n in added for v in bpy.data.objects[n].data.vertices];newbounds=bounds(newpts)
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R81_FittedHelmet.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R80_ArmorMass.blend','removed':removed,'added':added,'old_helmet_bounds_m':oldbounds,'new_helmet_bounds_m':newbounds,'upper_arm_rear_enamel':arm_changed,'body_changed':False,'status':'Candidate pending visual/motion check and Unity import; no likeness percentage claimed.'},indent=2))
render('After_Front');render('Helmet_Close',close=True);render('Jump_Check','R34_A03_JumpAttack',25)
print('R81_COMPLETE',json.dumps({'old':oldbounds,'new':newbounds}),flush=True)
