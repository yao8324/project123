"""Whole silhouette correction; local visual candidate, not promoted."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ProportionRound53';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R61_EmbroideredTabard.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
def bump(z,c,w):
 t=max(0,1-abs(z-c)/w);return t*t*(3-2*t)
def warp(p):
 x,y,z=p
 # One continuous deformation shared by skin, armor and rest skeleton.
 zz=z+.065*bump(z,1.18,.85)
 x*=1-.115*bump(z,1.45,.55)-.045*bump(z,1.18,.27)
 y*=1-.07*bump(z,1.53,.43)
 return Vector((x,y,zz))
changed=[]
for o in list(s.objects):
 if o.type!='MESH' or not(o.parent==r or any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)):continue
 inv=o.matrix_world.inverted()
 for v in o.data.vertices:
  q=warp(o.matrix_world@v.co)
  # Petal silhouette: retain overlap at the shoulder, taper outermost tips.
  if o.name.startswith('R53_'):
   a=abs(q.x);q.x=math.copysign(.24+(a-.24)*.72,q.x) if a>.24 else q.x
  if o.name.startswith('R01_R8_'):
   q=Vector((q.x*.79,q.y,2.075+(q.z-2.075)*.79))
  v.co=inv@q
 changed.append(o.name)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
bm=bmesh.new();bm.from_mesh(body.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
report={'source':'Paladin_R61_EmbroideredTabard.blend','changed_meshes':len(changed),'body_nonmanifold_edges':bad,'body_vertices':len(body.data.vertices),'bones':len(r.data.bones),'changes':['pelvis raised by up to 65mm with continuous falloff','torso narrowed up to 11.5%, pelvis additional 4.5%','torso depth reduced up to 7%','outer shoulder petals shortened 28% beyond x=240mm','halo scaled 79% around its center'],'scope':'Visual candidate; no similarity percentage claim. Existing battle entry unchanged. Armor contact and Unity playback require revalidation.'}
report['poses']=[]
for action,frame in [('R34_A01_SlowWalk',18),('R34_A02_Dash',24),('R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();assert all(math.isfinite(c) for v in me.vertices for c in v.co);report['poses'].append({'action':action,'frame':frame,'body_finite':True});ev.to_mesh_clear()
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R62_ReferenceProportions.blend'));(out/'Proportions.json').write_text(json.dumps(report,indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.7;s.camera.location=(0,8,1.17);s.camera.rotation_euler=(Vector((0,0,1.17))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/'Armor_Front.png');bpy.ops.render.render(write_still=True)
for o in s.objects:
 if o.type=='MESH':o.hide_render=(o!=body)
s.render.filepath=str(out/'Body_Front.png');bpy.ops.render.render(write_still=True)
print('R62_COMPLETE',json.dumps(report),flush=True)
