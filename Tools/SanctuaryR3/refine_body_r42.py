"""Whole silhouette proportion candidate; preserve continuous body and warp matching skeleton/armor."""
import bpy,bmesh,math,json
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/BodyRound32';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R39_HeadFeet.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
def bump(z,c,w):
 t=max(0,1-abs(z-c)/w);return t*t*(3-2*t)
def warp(p):
 x,y,z=p;ax=abs(x);mask=max(0,min(1,(.39-ax)/.12))
 # Blend upper body taper; keep height, wrists, head, feet and wing anchors intact.
 taper=.10*bump(z,1.43,.27)+.055*bump(z,1.70,.23)+.05*bump(z,1.19,.20)
 x*=1-mask*taper;y*=1-mask*(.045*bump(z,1.46,.30))
 if z<1.18:
  sg=1 if x>=0 else -1;center=sg*(.15 if z>.70 else .18)
  x=center+(x-center)*(1-.05*bump(z,.97,.28))
 return Vector((x,y,z))
before=[body.matrix_world@v.co for v in body.data.vertices];changed=[]
for o in s.objects:
 if o.type!='MESH' or not (o.parent==r or any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)):continue
 inv=o.matrix_world.inverted()
 for v in o.data.vertices:v.co=inv@warp(o.matrix_world@v.co)
 changed.append(o.name)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
bm=bmesh.new();bm.from_mesh(body.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
after=[body.matrix_world@v.co for v in body.data.vertices]
def widths(pts,z,limit):
 q=[p for p in pts if abs(p.z-z)<.015 and abs(p.x)<limit]
 return {'width_m':max(p.x for p in q)-min(p.x for p in q),'depth_m':max(p.y for p in q)-min(p.y for p in q)}
report={'source':'Paladin_R39_HeadFeet.blend','height_before_m':max(p.z for p in before)-min(p.z for p in before),'height_after_m':max(p.z for p in after)-min(p.z for p in after),'vertices':len(after),'nonmanifold_edges':bad,'changed_meshes':len(changed),'sections':{},'scope':'Reference-led proportion candidate; not imported into Unity, animation retarget/contact validation still required'}
for label,z,lim in [('chest',1.67,.24),('waist',1.43,.25),('pelvis',1.19,.27)]:report['sections'][label]={'before':widths(before,z,lim),'after':widths(after,z,lim)}
(out/'Proportions.json').write_text(json.dumps(report,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R42_ProportionCandidate.blend'));print('R42_CHECK',json.dumps(report),flush=True)
s.cycles.samples=24;s.render.resolution_x=1800;s.render.resolution_y=1100;s.render.resolution_percentage=100
for o in s.objects:
 if o.type=='MESH' and o!=body:o.hide_render=True
mesh=bpy.data.meshes.new_from_object(body.evaluated_get(bpy.context.evaluated_depsgraph_get()));body.hide_render=True
reviews=[]
for x,ang in [(1.55,0),(0,math.pi/2),(-1.55,math.pi)]:
 o=bpy.data.objects.new('R42_BodyReview',mesh);s.collection.objects.link(o);o.location.x=x;o.rotation_euler.z=ang;reviews.append(o)
s.camera.location=(0,8,1.12);s.camera.rotation_euler=(Vector((0,0,1.12))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=4.95;s.render.filepath=str(out/'Body_ThreeViews.png');bpy.ops.render.render(write_still=True)
for o in reviews:bpy.data.objects.remove(o,do_unlink=True)
for o in s.objects:
 if o.name in changed:o.hide_render=o.name.startswith(('W01_','W02_','S01_','S02_'))
s.camera.data.ortho_scale=2.65;s.render.resolution_x=1000;s.render.resolution_y=1200;s.render.filepath=str(out/'Armor_Front.png');bpy.ops.render.render(write_still=True)
