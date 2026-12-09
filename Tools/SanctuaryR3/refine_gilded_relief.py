"""R20 surface-fitted gilded chest relief; preserves R17 body, cloth, rig and actions.
Idempotent replacement of chest ornament only. Dimensions are native Blender metres.
"""
import bpy, math, json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2]
current=P/'Blender/SanctuaryR3/Paladin_R3_Animated.blend'
bpy.ops.wm.open_mainfile(filepath=str(current))
s=bpy.context.scene;rig=bpy.data.objects['Paladin_R3_Rig'];rig.data.pose_position='REST'
gold=bpy.data.materials['R3_Wings_AntiqueGold'];created=[]
original_bones=len(rig.data.bones);original_actions=sorted(a.name for a in bpy.data.actions)
for o in list(s.objects):
 if o.name in ['R02_R16_FittedGiltRelief','R02_R20_FittedGiltRelief']:
  bpy.data.objects.remove(o,do_unlink=True)
def mesh(name,v,f,mat,bone,solid=.001):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update()
 o=bpy.data.objects.new(name,me);s.collection.objects.link(o);me.materials.append(mat);o.parent=rig
 for face in me.polygons:face.use_smooth=True
 if solid:o.modifiers.new('Forged thickness','SOLIDIFY').thickness=solid
 be=o.modifiers.new('Crafted edge','BEVEL');be.width=.0005;be.segments=2
 g=o.vertex_groups.new(name=bone);g.add(list(range(len(v))),1,'REPLACE');o.modifiers.new('Existing armor attachment','ARMATURE').object=rig;created.append(o)
 return o
# Build surface-fitted relief in one mesh, rather than one renderer per ornament.
shell=bpy.data.objects['R02_CurvedBreastShell']
tree=BVHTree.FromPolygons([shell.matrix_world@v.co for v in shell.data.vertices],[tuple(f.vertices) for f in shell.data.polygons])
def fit(x,z,lift=.003):
 hit=tree.ray_cast(Vector((x,1,z)),Vector((0,-1,0)))[0]
 assert hit is not None,(x,z)
 return (x,hit.y+lift,z)
vv=[];ff=[]
def append(v,f):
 offset=len(vv);vv.extend(v);ff.extend(tuple(offset+i for i in face) for face in f)
def ribbon(points,width):
 v=[]
 for i,(x,z) in enumerate(points):
  d=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)]);n=Vector((-d.y,d.x)).normalized()*width/2
  v.extend([fit(x-n.x,z-n.y),fit(x+n.x,z+n.y)])
 append(v,[(2*j,2*j+1,2*j+3,2*j+2) for j in range(len(points)-1)])
def bezier(a,b,c,d,N=36):
 a,b,c,d=map(Vector,(a,b,c,d))
 return [tuple((1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d) for t in [i/(N-1) for i in range(N)]]
def leaf(a,b,width):
 a,b=Vector(a),Vector(b);n=Vector((-(b-a).y,(b-a).x)).normalized();v=[]
 for j in range(13):
  t=j/12;c=a.lerp(b,t);w=width*math.sin(math.pi*t)**.8
  for u in [-1,0,1]:
   q=c+n*u*w;v.append(fit(q.x,q.y,.003+(.003 if u==0 else 0)*math.sin(math.pi*t)))
 append(v,[(j*3+k,j*3+k+1,(j+1)*3+k+1,(j+1)*3+k) for j in range(12) for k in range(2)])
ribbon([(0,1.34+i*.48/48) for i in range(49)],.008)
for sg in [-1,1]:
 ribbon(bezier((sg*.018,1.34),(sg*.022,1.55),(sg*.16,1.68),(sg*.21,1.79)),.006)
 ribbon(bezier((sg*.025,1.82),(sg*.055,1.75),(sg*.10,1.70),(sg*.16,1.72)),.004)
 ribbon(bezier((sg*.025,1.67),(sg*.05,1.70),(sg*.065,1.735),(sg*.06,1.78)),.004)
 for j in range(7):
  z=1.39+j*.052;x=.028+.006*j+.0015*j*j
  leaf((sg*x,z),(sg*(x+.026),z+.043),.008)
  if j>2:leaf((sg*(x-.007),z+.015),(sg*(x-.025),z+.046),.006)
 for j in range(3):
  leaf((sg*(.025+j*.019),1.755+j*.012),(sg*(.020+j*.026),1.79+j*.012),.008)


# Secondary curls sit between the broad laurel and breastplate edge.
for sg in [-1,1]:
 ribbon(bezier((sg*.058,1.44),(sg*.17,1.49),(sg*.21,1.59),(sg*.16,1.66)),.004)
 ribbon(bezier((sg*.16,1.66),(sg*.10,1.70),(sg*.10,1.60),(sg*.15,1.61)),.003)
 ribbon(bezier((sg*.025,1.80),(sg*.09,1.85),(sg*.15,1.84),(sg*.20,1.80)),.005)
 for j in range(4):
  x=.076+j*.021;z=1.49+j*.037
  leaf((sg*x,z),(sg*(x+.026),z+.012),.007)
# Central pointed seal; open negative space keeps the ivory readable.
ribbon(bezier((0,1.68),(-.038,1.72),(-.030,1.77),(0,1.80)),.006)
ribbon(bezier((0,1.68),(.038,1.72),(.030,1.77),(0,1.80)),.006)
# Stable object name retains Unity prefab material overrides.
mesh('R02_R16_FittedGiltRelief',vv,ff,gold,'Spine',.0015)
assert len(rig.data.bones)==original_bones
assert sorted(a.name for a in bpy.data.actions)==original_actions
rig.data.pose_position='POSE'
bpy.ops.wm.save_as_mainfile(filepath=str(current))
out=P/'Docs/KnightFidelity20261108/ArmorRound9';out.mkdir(parents=True,exist_ok=True)
(out/'Geometry.json').write_text(json.dumps({'bones':original_bones,'actions':original_actions,'relief_vertices':len(vv),'relief_faces':len(ff),'primary_width_m':.008,'secondary_width_m':.003,'surface_lift_m':.003,'scope':'Chest only; shoulders and greaves remain pending'},indent=2))
rig.data.pose_position='REST'
for o in s.objects:
 if o.name.startswith(('W01_','W02_','S01_','S02_','R01_R8_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.55
for label,pos in [('Front',(0,6,1.2)),('ThreeQuarter',(3,6,1.6))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.18))-s.camera.location).to_track_quat('-Z','Y').to_euler()
 s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R20_CHEST_RELIEF_COMPLETE')
