"""Prepare the fitted anatomical knight for the existing Unity combat visual adapter."""
import bpy,bmesh,json,math,sys,argparse
from pathlib import Path
from mathutils import Vector
parser=argparse.ArgumentParser();parser.add_argument('--source',default='Paladin_R37_Articulated.blend');parser.add_argument('--doc',default='IntegrationRound28');parser.add_argument('--native',default='Paladin_R38_Runtime.blend');parser.add_argument('--fbx',default='Assets/Art/Bosses/Knight/AnatomyCombat/Paladin_Anatomy_R38.fbx')
parser.add_argument('--normalize-primary-uv',action='store_true')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108'/args.doc;out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/args.source))
r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';s=bpy.context.scene
mapping={'root':'Pelvis','spine03':'Spine','head':'Head'}
for src,dst in [('L','R'),('R','L')]:
 for n,v in [('upperarm01','UpperArm'),('lowerarm01','Forearm'),('wrist','Hand'),('upperleg01','Thigh'),('lowerleg01','Shin'),('foot','Foot')]:mapping[n+'.'+src]=v+'.'+dst
for a,b in mapping.items():r.data.bones[a].name=b
for action in bpy.data.actions:
 if not action.name.startswith('R34_'):continue
 for layer in action.layers:
  for strip in layer.strips:
   for bag in strip.channelbags:
    for curve in bag.fcurves:
     for old,new in mapping.items():curve.data_path=curve.data_path.replace('pose.bones[\"'+old+'\"]','pose.bones[\"'+new+'\"]')
     r.path_resolve(curve.data_path)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT');root=r.data.edit_bones.new('Root');root.head=(0,0,0);root.tail=(0,0,.2);r.data.edit_bones['Pelvis'].parent=root;bpy.ops.object.mode_set(mode='OBJECT')
for a in list(bpy.data.actions):
 if not a.name.startswith('R34_'):bpy.data.actions.remove(a)
meshes=[o for o in s.objects if o.type=='MESH' and o.parent==r];invalid=[]
for o in meshes:
 bpy.context.view_layer.objects.active=o
 for mod in list(o.modifiers):
  if mod.type=='ARMATURE':continue
  if mod.type=='SUBSURF':mod.levels=1;mod.render_levels=1
  backup=o.data.copy();name=mod.name;bpy.ops.object.modifier_apply(modifier=mod.name)
  if any(not math.isfinite(c) for v in o.data.vertices for c in v.co):o.data=backup;invalid.append((o.name,name))
  else:bpy.data.meshes.remove(backup)
# Opt-in normalization prevents Blender join from creating separate UV channels for
# differently named primary maps (e.g. UV贴图 and UVMap). Native source is untouched.
if args.normalize_primary_uv:
 for o in meshes:
  layers=o.data.uv_layers
  assert len(layers),('Missing primary UV',o.name)
  primary=next((u for u in layers if u.active_render),layers.active)
  values=[tuple(d.uv) for d in primary.data]
  while len(layers):layers.remove(layers[0])
  uv=layers.new(name='UVMap');uv.active_render=True
  for d,value in zip(uv.data,values):d.uv=value
# Merge plates/ornaments by material while retaining a separate blade for gameplay sockets.
batches={}
for o in meshes:
 if o.name.startswith(('R28_Continuous','S01_DiamondSectionBlade')):continue
 key=tuple(m.name for m in o.data.materials if m);batches.setdefault(key,[]).append(o)
for idx,(key,items) in enumerate(batches.items()):
 bpy.ops.object.select_all(action='DESELECT')
 for o in items:o.select_set(True)
 bpy.context.view_layer.objects.active=items[0];bpy.ops.object.join();items[0].name='R38_Surface_'+str(idx)+'_'+key[0]
meshes=[o for o in s.objects if o.type=='MESH' and o.parent==r]
for o in meshes:
 assert all(g.name in r.data.bones for g in o.vertex_groups),(o.name,[g.name for g in o.vertex_groups if g.name not in r.data.bones])
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),o.name
for o in meshes:
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bad=[f for f in bm.faces if f.calc_area()<1e-12]
 if bad:bmesh.ops.delete(bm,geom=bad,context='FACES')
 bm.to_mesh(o.data);bm.free();o.data.update()
r.name='Paladin_R38_Rig';r.data.pose_position='POSE';s.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3'/args.native))
bpy.ops.object.select_all(action='DESELECT');r.select_set(True)
for o in meshes:o.select_set(True)
bpy.context.view_layer.objects.active=r
asset=P/args.fbx;asset.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(asset),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=True)
report={'bones':len(r.data.bones),'meshes':len(meshes),'vertices':sum(len(o.data.vertices) for o in meshes),'actions':[a.name for a in bpy.data.actions],'mapping':mapping,'invalid_modifier_results_reverted':invalid,'source':args.source,'fbx':str(asset.relative_to(P))}
(out/'Export.json').write_text(json.dumps(report,indent=2));print('R38_EXPORT',report)
