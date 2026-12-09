"""Independent distance mesh; preserve R88 near geometry and the exact rest rig."""
import bpy,math,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/PortraitLightingRound79';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R88_Runtime.blend'))
r=bpy.data.objects['Paladin_R38_Rig'];r.data.pose_position='REST';meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.parent==r];rows=[]
for o in meshes:
 before=len(o.data.vertices);bpy.context.view_layer.objects.active=o
 m=o.modifiers.new('Distance simplification','DECIMATE');m.ratio=.40 if o.name.startswith(('R28_Continuous','S01_Diamond')) else .22;m.use_collapse_triangulate=True
 while o.modifiers.find(m.name)>0:bpy.ops.object.modifier_move_up(modifier=m.name)
 bpy.ops.object.modifier_apply(modifier=m.name)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),o.name
 assert all(v.groups for v in o.data.vertices),o.name
 rows.append({'mesh':o.name,'before_vertices':before,'after_vertices':len(o.data.vertices),'triangles':sum(len(f.vertices)-2 for f in o.data.polygons)})
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R88_Distance.blend'))
bpy.ops.object.select_all(action='DESELECT');r.select_set(True)
for o in meshes:o.select_set(True)
asset=P/'Assets/Art/Bosses/Knight/AnatomyReviewR88/Paladin_R88_LOD1.fbx';asset.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(asset),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=True)
report={'source':'Paladin_R88_Runtime.blend','meshes':rows,'bones':len(r.data.bones),'scope':'Distance geometry only; near source unchanged. Skinning and silhouette comparison required in Unity.'};(out/'LODExport.json').write_text(json.dumps(report,indent=2));print('R88_LOD_COMPLETE',sum(x['before_vertices'] for x in rows),sum(x['after_vertices'] for x in rows),flush=True)
