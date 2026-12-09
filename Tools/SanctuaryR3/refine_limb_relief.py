"""R21 shoulder and greave gilt relief, ray fitted to current R17 armor.
Replaces only R21 objects. Existing armor, rig, weights and actions are retained.
"""
import bpy, math, json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2]
current=P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'
bpy.ops.wm.open_mainfile(filepath=str(current))
s=bpy.context.scene;r=bpy.data.objects['Paladin_R3_Rig'];r.data.pose_position='REST'
gold=bpy.data.materials['R3_Wings_AntiqueGold']
for o in list(s.objects):
 if o.name.startswith('R21_'):bpy.data.objects.remove(o,do_unlink=True)
report=[]
for shell in [o for o in s.objects if o.type=='MESH' and o.name.startswith(('R03_R11_ShoulderShell','R05_TaperedGreave'))]:
 shoulder='Shoulder' in shell.name
 verts=[shell.matrix_world@v.co for v in shell.data.vertices]
 tree=BVHTree.FromPolygons(verts,[tuple(f.vertices) for f in shell.data.polygons])
 xmin,xmax=min(p.x for p in verts),max(p.x for p in verts)
 zmin,zmax=min(p.z for p in verts),max(p.z for p in verts)
 cx=(xmin+xmax)/2;w=xmax-xmin;h=zmax-zmin
 bone=shell.vertex_groups[0].name
 vv=[];ff=[]
 def fit(x,z,lift=.0025):
  hit=tree.ray_cast(Vector((x,1,z)),Vector((0,-1,0)))[0]
  assert hit is not None,(shell.name,x,z)
  return (x,hit.y+lift,z)
 def world(u,t):return Vector((cx+u*w,zmin+t*h))
 def ribbon(points,width):
  start=len(vv)
  for j,p in enumerate(points):
   d=points[min(j+1,len(points)-1)]-points[max(0,j-1)];n=Vector((-d.y,d.x)).normalized()*width/2
   for k in [-1,0,1]:
    q=p+n*k;vv.append(fit(q.x,q.y,.0025+(.0015 if k==0 else 0)))
  ff.extend((start+3*j+k,start+3*j+k+1,start+3*(j+1)+k+1,start+3*(j+1)+k) for j in range(len(points)-1) for k in range(2))
 def curve(a,b,c,d,width):
  a,b,c,d=[world(*q) for q in [a,b,c,d]]
  ribbon([(1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d for t in [i/32 for i in range(33)]],width)
 def leaf(a,b,width):
  a,b=world(*a),world(*b);n=Vector((-(b-a).y,(b-a).x)).normalized();start=len(vv)
  for j in range(13):
   t=j/12;p=a.lerp(b,t)
   for k in [-1,0,1]:
    q=p+n*k*width*math.sin(math.pi*t);vv.append(fit(q.x,q.y,.0025+(.002 if k==0 else 0)*math.sin(math.pi*t)))
  ff.extend((start+3*j+k,start+3*j+k+1,start+3*(j+1)+k+1,start+3*(j+1)+k) for j in range(12) for k in range(2))
 if shoulder:
  # Small vertical laurel fans across the curved front pauldron; no seam crossing.
  for sg in [-1,1]:
   curve((0,.23),(sg*.02,.48),(sg*.20,.62),(sg*.26,.74),.0035)
   curve((0,.72),(sg*.10,.88),(sg*.22,.84),(sg*.29,.73),.003)
   for j in range(3):
    leaf((sg*(.025+j*.037),.36+j*.09),(sg*(.11+j*.045),.45+j*.09),.0032)
 else:
  # Long, tapered spear/leaf motif follows the shin cylinder without filling its ivory field.
  for sg in [-1,1]:
   curve((0,.15),(sg*.22,.36),(sg*.27,.68),(sg*.17,.85),.0035)
   curve((0,.73),(sg*.05,.80),(sg*.12,.83),(sg*.17,.85),.0025)
   for j in range(5):
    leaf((sg*.025,.25+j*.095),(sg*(.12+.015*j),.31+j*.095),.0035)
 name='R21_'+('Shoulder' if shoulder else 'Greave')+'Laurel_'+bone
 me=bpy.data.meshes.new(name);me.from_pydata(vv,[],ff);me.update()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o.parent=r;me.materials.append(gold)
 for f in me.polygons:f.use_smooth=True
 o.modifiers.new('Gilt relief thickness','SOLIDIFY').thickness=.001
 bevel=o.modifiers.new('Rounded engraving edge','BEVEL');bevel.width=.0004;bevel.segments=2
 group=o.vertex_groups.new(name=bone);group.add(list(range(len(vv))),1,'REPLACE')
 o.modifiers.new('Original armor bone','ARMATURE').object=r
 report.append({'object':name,'surface':shell.name,'bone':bone,'vertices':len(vv),'faces':len(ff)})
assert len(report)==4,report
r.data.pose_position='POSE';bpy.ops.wm.save_as_mainfile(filepath=str(current))
out=P/'Docs/KnightFidelity20261108/ArmorRound10';out.mkdir(parents=True,exist_ok=True)
(out/'Geometry.json').write_text(json.dumps({'parts':report,'bones':len(r.data.bones),'actions':[a.name for a in bpy.data.actions]},indent=2))
r.data.pose_position='REST'
for o in s.objects:
 if o.name.startswith(('W01_','W02_','S01_','S02_','R01_R8_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
for label,pos in [('Front',(0,6,1.2)),('ThreeQuarter',(3,6,1.6))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler()
 s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R21_LIMB_RELIEF_COMPLETE')
