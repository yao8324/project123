"""R87 restores arm shell thickness from their preserved outer surfaces."""
import bpy,bmesh,json,math,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ShellThicknessRound78';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R86_FingerShells.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';body=bpy.data.objects['R28_ContinuousBlackBody'];hidden={o.name:o.hide_render for o in s.objects}
def preview(label,frame=1):
 if os.environ.get('KNIGHT_SKIP_PREVIEWS'):return
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk' if frame==1 else 'R34_A03_JumpAttack'];s.frame_set(frame);bpy.context.view_layer.update()
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_','C01_')):o.hide_render=True
 o=bpy.data.objects['R54_Forearm_L_IvoryFront'];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[o.matrix_world@v.co for v in me.vertices];c=Vector(tuple((min(p[i] for p in pts)+max(p[i] for p in pts))/2 for i in range(3)));ev.to_mesh_clear();s.camera.data.type='ORTHO';s.camera.data.ortho_scale=.65;s.camera.location=c+Vector((1,1,.15));s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.cycles.samples=32;s.render.resolution_x=1100;s.render.resolution_y=1100;s.render.resolution_percentage=100;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
preview('Before_Close');preview('Before_Raised',13);r.data.pose_position='REST';s.frame_set(1);bpy.context.view_layer.update()
ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();records=[]
for o in list(s.objects):
 if o.type!='MESH' or not o.name.startswith(('R54_Forearm_','R65_UpperArm_')) or not o.name.endswith(('IvoryFront','SteelBack')):continue
 assert len(o.data.vertices)==4018,(o.name,len(o.data.vertices))
 assert all(m.type=='ARMATURE' for m in o.modifiers),o.name
 count=len(o.data.vertices)//2;original=[v.co.copy() for v in o.data.vertices[:count]];before=[(o.data.vertices[i].co-o.data.vertices[i+count].co).length for i in range(count)]
 bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=list(bm.verts)[count:],context='VERTS');bm.normal_update()
 score=0
 for f in bm.faces:
  c=f.calc_center_median();h,n,fi,d=tree.find_nearest(c);score+=f.normal.dot(n)*f.calc_area()
 if score<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
 bm.to_mesh(o.data);bm.free();o.data.update();assert len(o.data.vertices)==count,o.name
 assert all((v.co-original[v.index]).length<1e-8 for v in o.data.vertices),o.name
 for f in o.data.polygons:f.use_smooth=True
 bpy.context.view_layer.objects.active=o;m=o.modifiers.new('Restored forged shell 2mm','SOLIDIFY');m.thickness=.002;m.offset=0 if o.name.endswith('_SteelBack') else -1;m.use_even_offset=False
 while o.modifiers.find(m.name)>0:bpy.ops.object.modifier_move_up(modifier=m.name)
 bpy.ops.object.modifier_apply(modifier=m.name);bm=bmesh.new();bm.from_mesh(o.data);bad=sum(not e.is_manifold for e in bm.edges);degenerate=sum(f.calc_area()<1e-12 for f in bm.faces);bm.free();assert bad==0,(o.name,bad)
 # Solidify duplicates corresponding outer/inner vertices with identical weights.
 n=len(o.data.vertices)//2;after=[(o.data.vertices[i].co-o.data.vertices[i+n].co).length for i in range(n)]
 assert max(after)<.004,(o.name,max(after))
 records.append({'part':o.name,'old_min_mm':min(before)*1000,'old_below_0_5mm':sum(d<.0005 for d in before),'new_min_mm':min(after)*1000,'new_max_mm':max(after)*1000,'new_below_0_5mm':sum(d<.0005 for d in after),'nonmanifold_edges':bad,'degenerate_faces':degenerate,'outer_positions_preserved':not o.name.endswith('_SteelBack'),'max_outer_displacement_mm':max((o.data.vertices[i].co-original[i]).length for i in range(count))*1000})
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R87_SolidArms.blend'));(out/'ShellRebuild.json').write_text(json.dumps({'source':'Paladin_R86_FingerShells.blend','body_changed':False,'records':records,'scope':'Front outer shape and UV preserved; rear shell centered +/-1mm. Collapsed inner layer rebuilt. Motion and Unity checks pending.'},indent=2));preview('After_Close');preview('After_Raised',13);print('R87_COMPLETE',records,flush=True)
