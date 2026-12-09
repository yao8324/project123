"""Review actual R27 candidate mesh under isolated articulation poses, not gameplay screenshots."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R27_ArmorCandidate.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.animation_data_clear();r.data.pose_position='POSE'
body=bpy.data.objects['R26_ContinuousHumanUnderbody'];out=P/'Docs/KnightFidelity20261108/ArmorRound17'
weights=[sum(g.weight for g in v.groups) for v in body.data.vertices];assert min(weights)>.999 and max(weights)<1.001
report={'body_vertices':len(body.data.vertices),'weight_sum_range':[min(weights),max(weights)],'poses':[],'scope':'Isolated rig articulation; not real attack timing, foot IK, collision or game acceptance'}
s.view_layers[0].material_override=None;s.cycles.samples=20;s.render.resolution_x=1000;s.render.resolution_y=1200;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.9
for o in s.objects:
 if o.type=='MESH' and o.parent==r:o.hide_render=o.name.startswith(('W01_','W02_','C01_','S01_','S02_','R01_R8_'))
def rotate(n,axis,degrees):
 b=r.pose.bones[n];local=b.bone.matrix_local.to_3x3().inverted()@Vector(axis);b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion(local,math.radians(degrees))
for label,rotations in [('Elbows',[('UpperArm.R',(1,0,0),65),('Forearm.R',(1,0,0),90),('UpperArm.L',(1,0,0),45),('Forearm.L',(1,0,0),100)]),('RaisedKnee',[('Thigh.R',(1,0,0),65),('Shin.R',(1,0,0),-105),('UpperArm.L',(1,0,0),25)])]:
 for b in r.pose.bones:b.matrix_basis.identity()
 for n,a,d in rotations:rotate(n,a,d)
 bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
 assert all(math.isfinite(c) for v in me.vertices for c in v.co)
 bm=bmesh.new();bm.from_mesh(me);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
 report['poses'].append({'name':label,'nonmanifold_edges':bad,'finite_vertices':len(me.vertices),'rotations':rotations});ev.to_mesh_clear()
 s.camera.location=(3,6,1.8);s.camera.rotation_euler=(Vector((0,0,1.15))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/('Pose_'+label+'.png'));bpy.ops.render.render(write_still=True)
(out/'PoseReview.json').write_text(json.dumps(report,indent=2));print('POSE_REVIEW_COMPLETE',report)
