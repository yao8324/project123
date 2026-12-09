"""Export anatomical review asset independently from the playable knight."""
import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R30_AnatomyRig.blend'))
o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST'
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
sub=next(m for m in o.modifiers if m.type=='SUBSURF');sub.levels=1;sub.render_levels=1;bpy.ops.object.modifier_apply(modifier=sub.name)
weights=[sum(g.weight for g in v.groups) for v in o.data.vertices];assert min(weights)>.999 and max(weights)<1.001
r.select_set(True);bpy.context.view_layer.objects.active=r
out=P/'Assets/Art/Bosses/Knight/AnatomyReview';out.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(out/'Paladin_Anatomy_R31.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=True)
doc=P/'Docs/KnightFidelity20261108/AnatomyRound21';doc.mkdir(parents=True,exist_ok=True)
report={'vertices':len(o.data.vertices),'bones':len(r.data.bones),'max_influences':max(len(v.groups) for v in o.data.vertices),'weight_sum_min':min(weights),'weight_sum_max':max(weights),'source':'Paladin_R30_AnatomyRig.blend','scope':'Separate review FBX, not a replacement of the playable character'}
(doc/'BlenderExport.json').write_text(json.dumps(report,indent=2));print('ANATOMY_EXPORT_COMPLETE',report)
