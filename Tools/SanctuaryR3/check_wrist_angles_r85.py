import bpy,math,json
from pathlib import Path
P=Path(__file__).resolve().parents[2];result={}
for file in ['Paladin_R84_ForgedChest.blend','Paladin_R85_WristClearance.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3'/file));r=bpy.data.objects['Paladin_Anatomy_Rig'];a=bpy.data.actions['R34_A03_JumpAttack'];r.animation_data.action=a;r.data.pose_position='POSE';last=None;rows=[]
 for f in range(int(a.frame_range[0]),int(a.frame_range[1])+1):
  bpy.context.scene.frame_set(f);bpy.context.view_layer.update();q=r.pose.bones['wrist.L'].matrix_basis.to_quaternion();sw,tw=q.to_swing_twist('Y');step=0 if last is None else math.degrees(2*math.acos(min(1,abs(last.dot(q)))));rows.append({'frame':f,'swing_deg':math.degrees(sw.angle),'twist_deg':math.degrees(tw),'step_deg':step});last=q.copy()
 result[file]={'max_swing':max(x['swing_deg'] for x in rows),'max_abs_twist':max(abs(x['twist_deg']) for x in rows),'max_step':max(x['step_deg'] for x in rows),'rows':rows}
(P/'Docs/KnightFidelity20261108/WristForearmRound76/WristAngles.json').write_text(json.dumps(result,indent=2));print('WRIST_ANGLES',{k:{kk:vv for kk,vv in v.items() if kk!='rows'} for k,v in result.items()})
