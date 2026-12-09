"""Whole-body proportion pass from R30; keep continuous topology and fitted rest skeleton."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2]
out=P/'Docs/KnightFidelity20261108/AnatomyRound23';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R30_AnatomyRig.blend'))
s=bpy.context.scene;o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig']
def bump(z,c,w):
 t=max(0,1-abs(z-c)/w);return t*t*(3-2*t)
def warp(p):
 x,y,z=p;ax=abs(x);sgn=1 if x>=0 else -1
 # Smooth axial changes: longer lower leg, slightly higher pelvic/shoulder landmarks.
 zz=z+.055*bump(z,.654,.51)+.035*bump(z,1.12,.30)+.018*bump(z,1.786,.17)
 # Waist taper without flattening the rib cage; keep limbs outside this mask.
 torso=max(0,min(1,(.36-ax)/.10))
 x*=1-torso*(.055*bump(z,1.40,.23)+.025*bump(z,1.18,.17))
 y*=1-torso*.025*bump(z,1.40,.22)
 # Refine calf silhouette around each leg axis, preserving stance width.
 calf=.055*bump(z,.39,.27)
 if z<.8:x=sgn*.18+(x-sgn*.18)*(1-calf)
 # Contract hand around wrist, blending through forearm. Same map for bones and skin.
 hand=max(0,min(1,(ax-.35)/.075))*bump(z,.99,.26)
 anchor=Vector((sgn*.441413,.041086,1.145213))
 q=Vector((x,y,zz));q=anchor+(q-anchor)*(1-.10*hand)
 return q
before=[v.co.copy() for v in o.data.vertices]
for v in o.data.vertices:v.co=warp(v.co)
bpy.context.view_layer.objects.active=r;r.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:
 b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT')
for b in r.pose.bones:b.matrix_basis.identity()
bpy.context.view_layer.update()
bm=bmesh.new();bm.from_mesh(o.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
sub=next(m for m in o.modifiers if m.type=='SUBSURF');sub.show_viewport=False
bpy.context.view_layer.update();ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();err=max((a.co-b.co).length for a,b in zip(me.vertices,o.data.vertices));ev.to_mesh_clear();sub.show_viewport=True;assert err<1e-5
report={'source':'Paladin_R30_AnatomyRig.blend','height_m':max(v.co.z for v in o.data.vertices)-min(v.co.z for v in o.data.vertices),'vertices':len(o.data.vertices),'nonmanifold_edges':bad,'rest_binding_error_m':err,'knee_before_m':.653819,'knee_after_m':warp(Vector((.14045,.0348,.653819))).z,'sections':{},'scope':'Reference-guided proportion candidate; not a measured similarity score or gameplay acceptance'}
for label,z in [('chest',1.70),('waist',1.40),('pelvis',1.20)]:
 def section(points):
  pts=[p for p in points if abs(p.z-z)<.02 and abs(p.x)<.30];return max(p.x for p in pts)-min(p.x for p in pts)
 report['sections'][label]={'before_width_m':section(before),'after_width_m':section([v.co for v in o.data.vertices])}
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R33_Proportions.blend'))
(out/'ProportionCheck.json').write_text(json.dumps(report,indent=2));print('R33_CHECK',report)
# Render actual geometry, same material/camera scale for all orthographic views.
s.cycles.samples=24;s.render.resolution_x=1800;s.render.resolution_y=1100;s.render.resolution_percentage=100
# Freeze evaluated neutral geometry in presentation duplicates; saved native stays editable.
dg=bpy.context.evaluated_depsgraph_get();mesh=bpy.data.meshes.new_from_object(o.evaluated_get(dg));o.hide_render=True
for x,ang in [(1.55,0),(0,math.pi/2),(-1.55,math.pi)]:
 a=bpy.data.objects.new('R33_Review',mesh);s.collection.objects.link(a);a.location.x=x;a.rotation_euler.z=ang
floor=bpy.data.objects.get('StudioFloor')
if floor:
 bs=next(n for n in floor.data.materials[0].node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.52,.52,.52,1)
s.camera.location=(0,8,1.12);s.camera.rotation_euler=(Vector((0,0,1.12))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=4.95
s.render.filepath=str(out/'Body_ThreeViews.png');bpy.ops.render.render(write_still=True)
