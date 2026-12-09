"""R86: smooth, fitted phalanx shells in place of extracted jagged finger patches."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/FingerArmorRound77';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R85_WristClearance.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';body=bpy.data.objects['R28_ContinuousBlackBody'];added=[];removed=[];misses=[];ranges={};ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
def preview(label,grip=False):
 if os.environ.get('KNIGHT_SKIP_PREVIEWS'):return
 r.data.pose_position='POSE' if grip else 'REST'
 if grip:r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk']
 s.frame_set(1);bpy.context.view_layer.update()
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S02_','C01_')):o.hide_render=True
  if o.type=='MESH' and o.name.startswith('S01_'):o.hide_render=not grip
 if grip:
  o=bpy.data.objects['S01_LeatherGrip'];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();center=sum((o.matrix_world@v.co for v in me.vertices),Vector())/len(me.vertices);ev.to_mesh_clear();offset=Vector((1,1,.35))
 else:
  b=r.data.bones['finger3-1.L'];center=b.head_local.lerp(r.data.bones['finger3-3.L'].tail_local,.45);offset=Vector((1,.3,.1))
 s.camera.data.type='ORTHO';s.camera.data.ortho_scale=.27;s.camera.location=center+offset;s.camera.rotation_euler=(center-s.camera.location).to_track_quat('-Z','Y').to_euler();s.cycles.samples=32;s.render.resolution_x=1100;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
hidden={o.name:o.hide_render for o in s.objects};preview('Before_Open');preview('Before_Grip',True);r.data.pose_position='REST';bpy.context.view_layer.update()
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R56_Gauntlet_finger','R56_Border_finger')):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
for side,sg in [('L',1),('R',-1)]:
 for digit in range(2,6):
  for segment in range(1,4):
   bone=f'finger{digit}-{segment}.{side}';b=r.data.bones[bone];a=b.head_local.copy();end=b.tail_local.copy();axis=(end-a).normalized();dorsal=Vector((sg,0,0));dorsal=(dorsal-axis*dorsal.dot(axis)).normalized();cross=axis.cross(dorsal).normalized()
   valid=[]
   for j in range(41):
    t=.04+.92*j/40;c=a.lerp(end,t)
    hits=[tree.ray_cast(c,dorsal*math.cos(ang)+cross*math.sin(ang),.025)[0] for ang in [-1.06+2.12*k/16 for k in range(17)]]
    if all(h is not None for h in hits):valid.append(t)
   if not valid or max(valid)-min(valid)<.25:raise RuntimeError('Finger has insufficient surface '+bone)
   lo=min(valid)+.025;hi=max(valid)-.025;ranges[bone]=[lo,hi]
   def surface(u,v,extra=0):
    q=2*u-1;angle=q*1.06;t=lo+(hi-lo)*v+.025*abs(q)**6*(1-2*v);c=a.lerp(end,t);direction=dorsal*math.cos(angle)+cross*math.sin(angle);h,n,fi,d=tree.ray_cast(c,direction,.035)
    if h is None:misses.append((bone,u,v));raise RuntimeError('Finger surface ray missed '+str((bone,u,v)))
    return h+direction*(.003+extra+.0007*(1-q*q)*math.sin(math.pi*v))
   name=f'R86_Finger_{side}{digit}_{segment}'
   o=patch(name+'_Ivory',lambda u,v:surface(u,v),20,16,ivory,bone,.001,True)
   score=sum(f.normal.dot(dorsal) for f in o.data.polygons)
   if score<0:
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
   pts=[surface(i/24,0,.0004) for i in range(25)]+[surface(1,i/20,.0004) for i in range(1,21)]+[surface(1-i/24,1,.0004) for i in range(1,25)]+[surface(0,1-i/20,.0004) for i in range(1,21)]
   tube(name+'_GoldEdge',pts,.00055,gold,bone)
   tube(name+'_Keel',[surface(.5,.10+.80*i/20,.0008) for i in range(21)],.00045,gold,bone)
for name in added:
 o=bpy.data.objects[name];uv=o.data.uv_layers.new(name='UVMap')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p.y/.25,p.z/.25)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R86_FingerShells.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R85_WristClearance.blend','added':added,'removed':removed,'ray_misses':misses,'anatomical_intervals':ranges,'body_changed':False,'scope':'24 anatomical phalanx shells, matching gold rims; thumb and palm retained. Candidate awaiting motion/grip and Unity checks.'},indent=2));preview('After_Open');preview('After_Grip',True);print('R86_COMPLETE',len(added),flush=True)
