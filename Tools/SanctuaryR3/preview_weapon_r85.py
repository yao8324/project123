import bpy,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/WristForearmRound76';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R85_WristClearance.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':
  text=ast.get_source_segment(source,node).replace("o.hide_render=True","o.hide_render=False").replace('s.camera.data.ortho_scale=2.9','center.z+=.45;s.camera.data.ortho_scale=5.6').replace('resolution_x=950','resolution_x=1600').replace('resolution_y=1300','resolution_y=1100');exec(text)
for label,frame in [('Weapon_Windup',25),('Weapon_Strike',48)]:
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A03_JumpAttack'];s.frame_set(frame);bpy.context.view_layer.update();ev=bpy.data.objects['R28_ContinuousBlackBody'].evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[ev.matrix_world@v.co for v in me.vertices];center=Vector(tuple((min(p[i] for p in pts)+max(p[i] for p in pts))/2 for i in range(3)));ev.to_mesh_clear();shift=center-Vector((0,0,1.17));lights=[(o,o.location.copy()) for o in s.objects if o.type=='LIGHT']
 for o,loc in lights:o.location=loc+shift
 render(label,True,'R34_A03_JumpAttack',frame)
 for o,loc in lights:o.location=loc
