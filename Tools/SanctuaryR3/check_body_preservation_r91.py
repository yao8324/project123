import bpy,json
from pathlib import Path
P=Path(__file__).resolve().parents[2]
def snapshot(file):
 bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/file))
 o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];names={g.index:g.name for g in o.vertex_groups}
 actions={a.name:[[fc.data_path,fc.array_index,[tuple(k.co) for k in fc.keyframe_points]] for layer in a.layers for strip in layer.strips for bag in strip.channelbags for fc in bag.fcurves if not any(fc.data_path=='pose.bones["'+n+'"].rotation_quaternion' for n in ['upperarm01.R','upperarm02.R','lowerarm01.R','lowerarm02.R','wrist.R'])] for a in bpy.data.actions if a.name.startswith('R34_')}
 grips={o.name:[tuple(v.co) for v in o.data.vertices] for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith(('S02_R12_','S02_BackArmStrap'))}
 return {'actions_except_shield_guard_rotations':actions,'grips_and_straps':grips,'vertices':[tuple(v.co) for v in o.data.vertices],'faces':[tuple(f.vertices) for f in o.data.polygons],'weights':[sorted((names[g.group],g.weight) for g in v.groups) for v in o.data.vertices],'bones':{b.name:[tuple(row) for row in b.matrix_local] for b in r.data.bones}}
a=snapshot('Paladin_R90_Silhouette.blend');b=snapshot('Paladin_R91_ForgedShield.blend');result={key:a[key]==b[key] for key in a};assert all(result.values()),result
(P/'Docs/KnightFidelity20261108/ShieldWingRound82/BodyPreservation.json').write_text(json.dumps(result,indent=2));print('BODY_PRESERVED',result)
