"""Anatomical skeleton and body-only deformation review; production knight untouched."""
import bpy,bmesh,math,json,runpy
from mathutils import Vector,Quaternion
from pathlib import Path
P=Path(__file__).resolve().parents[2];source=P/'Blender/SanctuaryR3/ReferenceHuman';out=P/'Docs/KnightFidelity20261108/AnatomyRound19';out.mkdir(parents=True,exist_ok=True)
# Reuse the exact authored morph/repose recipe, without executing scene creation or rendering.
recipe_path=P/'Tools/SanctuaryR3/rebuild_anatomy_r28.py';code=recipe_path.read_text().split('# Eight-head reference:')[0]
ns={'__file__':str(recipe_path)};exec(compile(code,str(recipe_path),'exec'),ns)
verts=ns['verts'];convert=ns['convert'];transforms=ns['transforms'];skel=ns['skel'];weights=ns['weights'];used=ns['used'];posed=ns['vs'];mapid={old:new for new,old in enumerate(used)}
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R28_Anatomy.blend'));s=bpy.context.scene;body=bpy.data.objects['R28_ContinuousBlackBody']
assert len(body.data.vertices)==len(used)
assert max((body.data.vertices[j].co-posed[i]).length for i,j in mapid.items())<1e-6,'Mesh vertex order differs from the source weight mapping'
def rawjoint(key):
 ids=skel['joints'][key];return sum((convert(verts[i]) for i in ids),Vector())/len(ids)
bpy.ops.object.select_all(action='DESELECT');data=bpy.data.armatures.new('R29_AnatomicalSkeleton');rig=bpy.data.objects.new('Paladin_Anatomy_Rig',data);s.collection.objects.link(rig);rig.select_set(True);bpy.context.view_layer.objects.active=rig;bpy.ops.object.mode_set(mode='EDIT')
for name,desc in skel['bones'].items():
 fn=transforms.get(name,lambda p:p);b=data.edit_bones.new(name);b.head=fn(rawjoint(desc['head']));b.tail=fn(rawjoint(desc['tail']))
 if b.length<1e-5:b.tail=b.head+Vector((0,0,.01))
 b.align_roll(Vector((0,1,0)))
for name,desc in skel['bones'].items():
 if desc['parent']:data.edit_bones[name].parent=data.edit_bones[desc['parent']]
bpy.ops.object.mode_set(mode='OBJECT');rig.show_in_front=True;rig.data.display_type='OCTAHEDRAL'
body.vertex_groups.clear();per_vertex=[{} for _ in used]
for name,items in weights.items():
 for old,w in items:
  if old in mapid:per_vertex[mapid[old]][name]=w
for name in weights:body.vertex_groups.new(name=name)
for i,w in enumerate(per_vertex):
 total=sum(w.values());assert total>0,(i,total)
 for name,value in w.items():body.vertex_groups[name].add([i],value/total,'REPLACE')
body.parent=rig;mod=body.modifiers.new('R29_AnatomicalSkin','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
bpy.context.view_layer.objects.active=body;bpy.ops.object.modifier_move_up(modifier=mod.name)
# Rest geometry must remain exactly unchanged by attaching the fitted rig.
sub=next(m for m in body.modifiers if m.type=='SUBSURF');sub.show_viewport=False;sub.show_render=False
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();rest_error=max((a.co-b.co).length for a,b in zip(me.vertices,body.data.vertices));ev.to_mesh_clear();assert rest_error<1e-5,rest_error
baseedges=[(body.data.vertices[e.vertices[0]].co-body.data.vertices[e.vertices[1]].co).length for e in body.data.edges]
sub.show_viewport=True;sub.show_render=True
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R29_AnatomyRig.blend'))
report={'bones':len(data.bones),'vertices':len(body.data.vertices),'rest_attachment_error_m':rest_error,'poses':[],'scope':'Anatomical body-only articulation samples. Not gameplay attack animation or Unity integration.'}
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1300;s.camera.data.ortho_scale=2.65
samples=[('RaisedArms',[('upperarm01.L',(1,0,0),70),('lowerarm01.L',(1,0,0),95),('upperarm01.R',(1,0,0),70),('lowerarm01.R',(1,0,0),95)]),('RaisedKnee',[('upperleg01.L',(1,0,0),65),('lowerleg01.L',(1,0,0),-100)]),('TorsoTurn',[('spine03',(0,0,1),18),('spine02',(0,0,1),12),('upperarm01.R',(1,0,0),40),('lowerarm01.R',(1,0,0),70)])]
for label,rotations in samples:
 for b in rig.pose.bones:b.matrix_basis.identity()
 for name,axis,angle in rotations:
  b=rig.pose.bones[name];b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion(b.bone.matrix_local.to_3x3().inverted()@Vector(axis),math.radians(angle))
 sub.show_viewport=False;bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
 assert all(math.isfinite(c) for v in me.vertices for c in v.co)
 bm=bmesh.new();bm.from_mesh(me);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
 ratios=sorted((me.vertices[e.vertices[0]].co-me.vertices[e.vertices[1]].co).length/max(baseedges[e.index],1e-8) for e in me.edges)
 report['poses'].append({'name':label,'nonmanifold_edges':bad,'edge_stretch_p99':ratios[int(len(ratios)*.99)],'edge_stretch_max':max(ratios),'rotations':rotations});ev.to_mesh_clear();sub.show_viewport=True
 s.camera.location=(3,6,1.35);s.camera.rotation_euler=(Vector((0,0,1.1))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
(out/'BodyRigCheck.json').write_text(json.dumps(report,indent=2));print('R29_BODY_RIG_COMPLETE',report)
