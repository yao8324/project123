"""Reference-led body proportion pass with matched rest skeleton and armor."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/BodyRound43';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R49_CompactWings.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
def bump(z,c,w):
 t=max(0,1-abs(z-c)/w);return t*t*(3-2*t)
def warp(p):
 x,y,z=p;torso=max(0,min(1,(.38-abs(x))/.12))
 # Keep total height and feet fixed; raise pelvis gently to lengthen the leg line.
 zz=z+.034*bump(z,1.15,.75)
 x*=1-torso*(.045*bump(z,1.68,.24)+.025*bump(z,1.18,.21))
 y*=1-torso*.045*bump(z,1.62,.31)
 # Head contraction about crown, smoothly blended into the neck.
 h=max(0,min(1,(z-1.88)/.12))*max(0,min(1,(.28-abs(x))/.09))
 x*=1-.055*h;y*=1-.055*h;zz+=(2.24-z)*.055*h
 return Vector((x,y,zz))
before=[body.matrix_world@v.co for v in body.data.vertices]
# Capture original neutral evaluated skin for a same-camera comparison.
dg=bpy.context.evaluated_depsgraph_get();oldmesh=bpy.data.meshes.new_from_object(body.evaluated_get(dg))
changed=[]
for o in list(s.objects):
 if o.type!='MESH' or not(o.parent==r or any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)):continue
 inv=o.matrix_world.inverted()
 for v in o.data.vertices:v.co=inv@warp(o.matrix_world@v.co)
 changed.append(o.name)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
bm=bmesh.new();bm.from_mesh(body.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
assert all(math.isfinite(c) for v in body.data.vertices for c in v.co)
missing=[(o.name,g.name) for o in s.objects if o.type=='MESH' and o.name in changed for g in o.vertex_groups if g.name not in r.data.bones];assert not missing,missing
after=[body.matrix_world@v.co for v in body.data.vertices]
def section(points,z):
 ids=[i for i,p in enumerate(before) if abs(p.z-z)<.015 and abs(p.x)<.24];pts=[points[i] for i in ids];return {'width':max(p.x for p in pts)-min(p.x for p in pts),'depth':max(p.y for p in pts)-min(p.y for p in pts)}
report={'source':'Paladin_R49_CompactWings.blend','nonmanifold_body_edges':bad,'vertices':len(after),'changed_meshes':len(changed),'bones':len(r.data.bones),'height_m':max(p.z for p in after)-min(p.z for p in after),'sections':{n:{'before':section(before,z),'after':section(after,z)} for n,z in [('chest',1.67),('waist',1.43),('pelvis',1.19)]},'scope':'Local candidate; relative shape edit, no numerical similarity claim; Unity integration and armor collision pending'}
# Verify evaluated body remains finite at three sampled action poses.
report['pose_samples']=[]
for action,frame in [('R34_A01_SlowWalk',18),('R34_A02_Dash',24),('R34_A03_JumpAttack',48)]:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions[action];s.frame_set(frame);bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();assert all(math.isfinite(c) for v in me.vertices for c in v.co);report['pose_samples'].append({'action':action,'frame':frame,'finite':True,'vertices':len(me.vertices)});ev.to_mesh_clear()
r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R52_Silhouette.blend'));(out/'Proportions.json').write_text(json.dumps(report,indent=2));print('R52_REPORT',json.dumps(report),flush=True)
newmesh=bpy.data.meshes.new_from_object(body.evaluated_get(bpy.context.evaluated_depsgraph_get()))
for o in s.objects:
 if o.type=='MESH':o.hide_render=True
reviews=[]
for mesh,x,ang in [(oldmesh,1.65,0),(newmesh,.55,0),(oldmesh,-.55,math.pi/2),(newmesh,-1.65,math.pi/2)]:
 o=bpy.data.objects.new('R52_Comparison',mesh);s.collection.objects.link(o);o.location.x=x;o.rotation_euler.z=ang;reviews.append(o)
s.cycles.samples=24;s.render.resolution_x=1800;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=4.7;s.camera.location=(0,8,1.12);s.camera.rotation_euler=(Vector((0,0,1.12))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/'Body_BeforeAfter.png');bpy.ops.render.render(write_still=True)
for o in reviews:bpy.data.objects.remove(o,do_unlink=True)
for o in s.objects:
 if o.name in changed:o.hide_render=o.name.startswith(('W01_','W02_','R48','S01_','S02_'))
s.render.resolution_x=1000;s.render.resolution_y=1200;s.camera.data.ortho_scale=2.65;s.render.filepath=str(out/'Armor_Front.png');bpy.ops.render.render(write_still=True)
