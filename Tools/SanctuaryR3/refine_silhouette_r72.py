"""Reference silhouette round. Static review only; animation must be revalidated."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/SilhouetteRound63';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R71_BisectorElbows.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST'
meshes=[o for o in s.objects if o.type=='MESH' and (o.parent==r or any(m.type=='ARMATURE' and m.object==r for m in o.modifiers))]
s.cycles.samples=20;s.render.resolution_x=800;s.render.resolution_y=1200;s.render.resolution_percentage=100
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.65
original_hidden={o.name:o.hide_render for o in s.objects}
def render(label,body_only=False,side=False):
 for o in meshes:o.hide_render=(o!=body) if body_only else o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_'))
 s.camera.location=(8,0,1.15) if side else (0,8,1.15);s.camera.rotation_euler=(Vector((0,0,1.15))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
measurement_bands={}
def measures():
 pts=[body.matrix_world@v.co for v in body.data.vertices];d={}
 for name,z in [('shoulders',1.815),('chest',1.72),('waist',1.48),('hips',1.30),('knees',.75),('ankles',.15),('head',2.13)]:
  if name not in measurement_bands:measurement_bands[name]=[i for i,v in enumerate(pts) if abs(v.z-z)<.012 and (abs(v.x)<.23 if name in ['chest','waist','hips'] else True)]
  band=[pts[i] for i in measurement_bands[name]]
  d[name+'_span_m']=round(max(v.x for v in band)-min(v.x for v in band),4)
 d['height_m']=round(max(v.z for v in pts)-min(v.z for v in pts),4);return d
before=measures();render('Before_Body',True);render('Before_Armor')
# A continuous width field changes the body, fitted armor and rest joints together.
# No leg length increase: the existing pelvis is already high. Bring the stance in instead.
knots=[(0,.83),(.80,.83),(1.28,.91),(1.48,.94),(1.76,.86),(1.88,.88),(1.96,.96),(2.04,.92),(2.5,.92)]
def scale(z):
 for (a,u),(b,v) in zip(knots,knots[1:]):
  if z<=b:
   t=max(0,min(1,(z-a)/(b-a)));t=t*t*(3-2*t);return u+(v-u)*t
 return knots[-1][1]
def warp(p):
 x,y,z=p;return Vector((x*scale(z),y,z))
for o in meshes:
 inv=o.matrix_world.inverted()
 for v in o.data.vertices:v.co=inv@warp(o.matrix_world@v.co)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT')
for b in r.data.edit_bones:b.head=warp(b.head);b.tail=warp(b.tail)
bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
bm=bmesh.new();bm.from_mesh(body.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
assert all(math.isfinite(c) for o in meshes for v in o.data.vertices for c in v.co)
report={'source':'Paladin_R71_BisectorElbows.blend','before_body':before,'after_body':measures(),'body_nonmanifold_edges':bad,'body_vertices':len(body.data.vertices),'bones':len(r.data.bones),'status':'Static silhouette candidate. Existing animation curves retained but NOT revalidated against changed rest skeleton. NOT promoted or packaged.','deformation':'Continuous lateral scale: ankles/knees .83, hips .91, waist .94, chest .86, shoulders .88, head .92; original height preserved.','remaining':['flat cuirass and line-like ornament','separated thin shoulder petals','helmet surface quality','animation clearance after new rest shape']}
for o in s.objects:o.hide_render=original_hidden[o.name]
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R72_Silhouette.blend'))
(out/'Measurements.json').write_text(json.dumps(report,indent=2));render('After_Body',True);render('After_Armor');render('After_Body_Side',True,True)
print('R72_COMPLETE',json.dumps(report),flush=True)
