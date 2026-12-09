"""Smooth abrupt skin influence changes at shoulder/hip, without editing rest-body geometry."""
import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path(__file__).resolve().parents[2];bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R29_AnatomyRig.blend'))
s=bpy.context.scene;o=bpy.data.objects['R28_ContinuousBlackBody'];r=bpy.data.objects['Paladin_Anatomy_Rig'];sub=next(m for m in o.modifiers if m.type=='SUBSURF');out=P/'Docs/KnightFidelity20261108/AnatomyRound20';out.mkdir(parents=True,exist_ok=True)
samples=[('RaisedArms',[('upperarm01.L',(1,0,0),70),('lowerarm01.L',(1,0,0),95),('upperarm01.R',(1,0,0),70),('lowerarm01.R',(1,0,0),95)]),('RaisedKnee',[('upperleg01.L',(1,0,0),65),('lowerleg01.L',(1,0,0),-100)]),('TorsoTurn',[('spine03',(0,0,1),18),('spine02',(0,0,1),12),('upperarm01.R',(1,0,0),40),('lowerarm01.R',(1,0,0),70)])]
base=[v.co.copy() for v in o.data.vertices];edges=[tuple(e.vertices) for e in o.data.edges];lengths=[(base[a]-base[b]).length for a,b in edges]
def pose(rotations):
 for b in r.pose.bones:b.matrix_basis.identity()
 for name,axis,d in rotations:
  b=r.pose.bones[name];b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion(b.bone.matrix_local.to_3x3().inverted()@Vector(axis),math.radians(d))
 bpy.context.view_layer.update()
def measure():
 rows=[];sub.show_viewport=False
 for label,rotations in samples:
  pose(rotations);ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();ratios=sorted((me.vertices[a].co-me.vertices[b].co).length/max(l,1e-8) for (a,b),l in zip(edges,lengths));bm=bmesh.new();bm.from_mesh(me);bad=sum(not e.is_manifold for e in bm.edges);bm.free()
  rows.append({'pose':label,'p99':ratios[int(len(ratios)*.99)],'max':max(ratios),'nonmanifold_edges':bad});ev.to_mesh_clear()
 pose([]);sub.show_viewport=True;return rows
# Match Unity's ordinary linear blend skinning; do not rely on Blender-only dual quaternion deformation.
next(m for m in o.modifiers if m.type=='ARMATURE').use_deform_preserve_volume=False
before=measure();weights=[{g.group:g.weight for g in v.groups} for v in o.data.vertices];neighbors=[[] for _ in base]
for a,b in edges:neighbors[a].append(b);neighbors[b].append(a)
def bump(value,center,halfwidth):
 t=max(0,1-abs(value-center)/halfwidth);return t*t*(3-2*t)
factors=[]
for p in base:
 hip=bump(p.z,1.18,.22)
 shoulder=bump(p.z,1.75,.20)*bump(abs(p.x),.245,.16)
 elbow=bump(p.z,1.48,.13)*bump(abs(p.x),.355,.10)
 factors.append(.55*max(hip,shoulder,elbow))
for iteration in range(12):
 new=[]
 for i,w in enumerate(weights):
  f=factors[i]
  if f<1e-6:new.append(w);continue
  avg={};total=0
  for j in neighbors[i]:
   # Weight nearby topology neighbors more strongly; never cross disconnected surfaces.
   q=1/max((base[j]-base[i]).length,.003);total+=q
   for g,v in weights[j].items():avg[g]=avg.get(g,0)+q*v
  merged={g:w.get(g,0)*(1-f)+avg.get(g,0)/total*f for g in w.keys()|avg.keys()};merged={g:v for g,v in merged.items() if v>1e-6};norm=sum(merged.values());new.append({g:v/norm for g,v in merged.items()})
 weights=new
for group in o.vertex_groups:group.remove(list(range(len(base))))
for i,w in enumerate(weights):
 for g,v in w.items():o.vertex_groups[g].add([i],v,'REPLACE')
after=measure();assert max((v.co-p).length for v,p in zip(o.data.vertices,base))==0
for a,b in zip(before,after):assert b['nonmanifold_edges']==0 and b['max']<a['max'],(a,b)
pose([]);sub.show_viewport=False;bpy.context.view_layer.update();ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();rest=max((v.co-p).length for v,p in zip(me.vertices,base));ev.to_mesh_clear();sub.show_viewport=True;assert rest<1e-5
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R30_AnatomyRig.blend'))
report={'skinning':'linear blend (Blender preserve-volume disabled)','before':before,'after':after,'rest_error_m':rest,'edited_vertices':sum(f>1e-6 for f in factors),'iterations':12,'scope':'Authored skin weights only; no rest geometry edits, no corrective modifier dependency, not Unity gameplay acceptance'}
(out/'WeightCorrection.json').write_text(json.dumps(report,indent=2));print('R30_WEIGHT_CORRECTION',report)
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1300;s.camera.data.ortho_scale=2.65
for label,rotations in samples:
 pose(rotations);s.camera.location=(3,6,1.35);s.camera.rotation_euler=(Vector((0,0,1.1))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
