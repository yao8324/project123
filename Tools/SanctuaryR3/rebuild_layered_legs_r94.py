"""Replace legacy tubular cuisses with articulated leaf tassets over the continuous dark body."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/LayeredLegsRound85';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R92_GiltRelief.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
for filename,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('refine_drape_limbs_r82.py',['render'])]:
 source=(P/'Tools/SanctuaryR3'/filename).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects}
for o in s.objects:
 if o.name.startswith('R91_Grip'):o.hide_render=True
render('Before_Front');render('Before_Quarter',True)
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R05_ThighArmor','R90_Tasset_')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
body=bpy.data.objects['R28_ContinuousBlackBody'];body.data.calc_loop_triangles();bp=[v.co.copy() for v in body.data.vertices];bf=[list(f.vertices) for f in body.data.loop_triangles];bn={g.index:g.name for g in body.vertex_groups};bw=[{bn[g.group]:g.weight for g in v.groups} for v in body.data.vertices];bt=BVHTree.FromPolygons(bp,bf,all_triangles=True)
def bind(o,anchors=None):
 o.vertex_groups.clear()
 for v in o.data.vertices:
  h,n,fi,d=anchors[v.index] if anchors is not None else bt.find_nearest(v.co);a,b,c=bf[fi];bc=barycentric_transform(h,bp[a],bp[b],bp[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));bc=[max(0,x) for x in bc];ws={}
  for vi,factor in zip((a,b,c),bc):
   for key,w in bw[vi].items():ws[key]=ws.get(key,0)+w*factor/sum(bc)
  for key,w in ws.items():
   if w>1e-8:(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
for side,sg in [('L',1),('R',-1)]:
 # Thin side cuisse copies the body's own topology and exact skin weights.
 selected=[]
 for f in body.data.polygons:
  c=f.center
  if .85<c.z<1.285 and  .065<sg*c.x<.245 and (c.y>.005 or sg*f.normal.x>.2):selected.append(tuple(f.vertices))
 ids=sorted({i for f in selected for i in f});index={vi:i for i,vi in enumerate(ids)}
 vs=[bp[i]+body.data.vertices[i].normal*.010 for i in ids]
 o=mesh('R94_AnatomicalSideCuisse_'+side,vs,[tuple(index[i] for i in f) for f in selected],ivory,'upperleg01.'+side,.003,True)
 o.vertex_groups.clear()
 for j,vi in enumerate(ids):
  for key,w in bw[vi].items():
   if w>1e-8:(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([j],w,'REPLACE')
 # Four diagonal leaf-shaped lamellae, each fitted to the actual body surface.
 for k in range(4):
  def leaf(u,t):
   q=2*u-1;w=(.044-.003*k)*max(.025,math.sin(math.pi*t))**.65
   x=sg*(.080+.012*k+(.128-.015*k)*t+q*w)
   z=1.405-.108*k-(.240+.012*k)*t+.018*q*math.sin(math.pi*t)
   y=.211-.009*k+.035*t+.018*(1-q*q)*math.sin(math.pi*t)
   return Vector((x,y,z))
  o=patch('R94_LeafTasset_'+side+str(k),leaf,24,40,ivory,'upperleg01.'+side,.003,True);o.data.materials.append(gold)
  for f in o.data.polygons:
   j=f.index//24;i=f.index%24
   f.material_index=1 if i in (0,23) or j in (0,39) else 0
  bind(o)
  path=[leaf(.5,j/48)+Vector((0,.001,0)) for j in range(2,48)]
  o=tube('R94_LeafKeel_'+side+str(k),path,.0018,gold,'upperleg01.'+side);bind(o)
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
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R94_LayeredLegs.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R92_GiltRelief.blend','removed':removed,'added':added,'body_actions_changed':False,'status':'Candidate pending visual and motion verification'},indent=2))
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
print('R94_COMPLETE',len(added),len(removed),flush=True)
