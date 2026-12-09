import bpy,numpy as np,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GripRound37';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R47_SwordGrip.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();body=bpy.data.objects['R28_ContinuousBlackBody'];hilt=bpy.data.objects['S01_LeatherGrip']
def pts(o):
 ev=o.evaluated_get(dg);me=ev.to_mesh();ps=[o.matrix_world@v.co for v in me.vertices];ev.to_mesh_clear();return ps
def center(o):
 p=pts(o);return sum(p,Vector())/len(p)
c=center(hilt);axis=(center(bpy.data.objects['S01_GoldCrossguard'])-center(bpy.data.objects['S01_Pommel'])).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u).normalized();groups={g.index for g in body.vertex_groups if g.name.endswith('.L') and g.name.startswith(('finger','wrist'))};ev=body.evaluated_get(dg);me=ev.to_mesh();hand=[body.matrix_world@x.co for x in me.vertices if sum(g.weight for g in x.groups if g.group in groups)>.5];ev.to_mesh_clear();coords=np.array([[(p-c).dot(u),(p-c).dot(v)] for p in hand]);rad=.014;best=None
for x in np.linspace(-.025,.025,41):
 for y in np.linspace(-.025,.025,41):
  if x*x+y*y>.025**2:continue
  distances=np.sqrt(((coords-np.array([x,y]))**2).sum(axis=1));penetration=np.maximum(0,rad+.001-distances);cost=float((penetration**2).sum())+0.02*(x*x+y*y)
  if best is None or cost<best[0]:best=(cost,float(x),float(y),float(penetration.max()))
delta=u*best[1]+v*best[2];wrist=r.pose.bones['wrist.L'].matrix@r.data.bones['wrist.L'].matrix_local.inverted();rest_delta=wrist.to_3x3().inverted()@delta
# Hilt radii in rest coordinates; all sword parts receive same rigid translation.
r.data.pose_position='REST';bpy.context.view_layer.update();oldcenter=sum((hilt.matrix_world@x.co for x in hilt.data.vertices),Vector())/len(hilt.data.vertices);oldaxis=(sum((bpy.data.objects['S01_GoldCrossguard'].matrix_world@x.co for x in bpy.data.objects['S01_GoldCrossguard'].data.vertices),Vector())/len(bpy.data.objects['S01_GoldCrossguard'].data.vertices)-oldcenter).normalized()
maxrad=max(((hilt.matrix_world@x.co-oldcenter)-oldaxis*(hilt.matrix_world@x.co-oldcenter).dot(oldaxis)).length for x in hilt.data.vertices)
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith('S01_'):continue
 inv=o.matrix_world.inverted()
 for x in o.data.vertices:
  p=o.matrix_world@x.co
  if o==hilt:
   d=p-oldcenter;ax=oldaxis*d.dot(oldaxis);p=oldcenter+ax+(d-ax)*(rad/maxrad)
  x.co=inv@(p+rest_delta)
r.data.pose_position='POSE';s.frame_set(1);bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R47_SwordGrip.blend'));(out/'HiltAdjustment.json').write_text(json.dumps({'hilt_target_radius_m':rad,'translation_rest_m':list(rest_delta),'search_cost':best[0],'analytic_max_penetration_m':best[3],'scope':'Bounded contact fit; verify evaluated mesh separately'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','S02_','C01_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=1200;s.render.resolution_percentage=100;dg=bpy.context.evaluated_depsgraph_get();target=center(hilt)
for label,offset in [('Palm',Vector((1,1,.45))),('Back',Vector((-1,1,.45)))]:
 s.camera.location=target+offset;s.camera.rotation_euler=(target-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=.42;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
