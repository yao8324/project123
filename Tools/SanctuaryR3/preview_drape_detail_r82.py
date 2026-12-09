import bpy,sys
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/DrapeLimbRound73'
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R82_DrapedArmor.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST'
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
s.cycles.samples=32;s.render.resolution_x=1000;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for name,center,offset,scale in [('Hand_Detail',(.39,.035,1.20),(1.2,.5,.10),.26),('Cloth_Detail',(0,0,.80),(2,6,.1),1.60),('Greave_Detail',(.15,0,.40),(1,4,.1),.85)]:
 if "--hand-only" in sys.argv and name!="Hand_Detail":continue
 c=Vector(center);s.camera.location=c+Vector(offset);s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
