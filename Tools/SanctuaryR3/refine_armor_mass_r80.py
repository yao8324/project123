"""R80: connected shoulder volume, restrained chest relief, compact hip fan.
A reversible visual candidate; never changes the production prefab automatically.
"""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorMassRound71';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R76_FanWings.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects}
def render(label,quarter=False):
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
 s.cycles.samples=24;s.render.resolution_x=900;s.render.resolution_y=1260;s.render.resolution_percentage=100;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=2.7
 s.camera.location=(3,7,1.17) if quarter else (0,8,1.17);s.camera.rotation_euler=(Vector((0,0,1.17))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
render('Before_Front')
# Replace the horizontally floating top leaves with domed, wraparound caps.
for o in list(s.objects):
 if o.type=='MESH' and (o.name.startswith('R69_Plate_') and '_Top' in o.name or o.name.startswith('R73_')):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
for side,sg in [('L',1),('R',-1)]:
 bone='R69_Top.'+side
 def cap(u,v):
  a=math.tau*u;t=.025+(.67+1.13*(.5+.5*math.cos(a)))*v
  tip=.025*max(0,math.cos(a))**6*v**4
  return Vector((sg*(.265+.120*math.sin(t)*math.cos(a)),.015+.132*math.sin(t)*math.sin(a),1.827+.122*math.cos(t)-tip))
 patch('R80_ShoulderCap_'+side,cap,64,24,ivory,bone,.005,True)
 tube('R80_ShoulderCap_Rim_'+side,[cap(j/96,1) for j in range(97)],.003,gold,bone)
 # Three meridians are structural ridges, not identical leaf stickers.
 for k,a in enumerate([.08,.25,.42]):
  tube('R80_ShoulderRib_'+side+str(k),[cap(a,.12+.85*j/32)+Vector((0,.001,.002)) for j in range(33)],.0018,gold,bone)
# Surface-cast branching relief and double waist rails follow the actual breastplate.
bpy.context.view_layer.update();shell=bpy.data.objects['R55_CurvedCuirass'];ev=shell.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in shell.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces);ev.to_mesh_clear()
def surface(x,z):
 h,n,f,d=tree.ray_cast(Vector((x,1,z)),Vector((0,-1,0)),2)
 if h is None:raise RuntimeError('Relief outside cuirass '+str((x,z)))
 return h+Vector((0,.002,0))
chest=[]
for sg in [-1,1]:
 for k in range(3):
  points=[]
  for j in range(49):
   t=j/48;x=sg*(.016+(.105+.014*k)*t**.65);z=1.48+.055*k+(.31-.025*k)*t
   points.append(surface(x,z))
  o=tube('R80_CuirassFlow_'+str(sg)+str(k),points,.0022 if k==0 else .0013,gold,'spine03');chest.append(o)
 for k in range(3):
  # Small tapered branching leaves kept close to the shoulder/chest perimeter.
  def leaf(u,t):
   q=2*u-1;x=sg*(.071+.020*k+.037*t+q*.0045*math.sin(math.pi*t));z=1.68+.045*k+.046*t
   return surface(x,z)+Vector((0,.0015*(1-q*q)*math.sin(math.pi*t),0))
  o=patch('R80_CuirassLeaf_'+str(sg)+str(k),leaf,8,20,gold,'spine03',.001,True);chest.append(o)
for o in chest:
 o.vertex_groups.clear()
 for v in o.data.vertices:
  h,n,fi,d=tree.find_nearest(v.co);ids=faces[fi];fac=[1/max(.001,(pts[i]-h).length)**2 for i in ids];total=sum(fac);ws={}
  for vi,f in zip(ids,fac):
   for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
# Bring hip fan tips into the thigh silhouette; retain roots and all skin weights.
hip=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R64_HipFan_'):
  for v in o.data.vertices:
   p=v.co;t=max(0,min(1,(1.40-p.z)/.55));p.x*=1-.12*t;p.y+=.009*math.sin(math.pi*t)
  hip.append(o.name)
# The enveloping cap follows the anatomical shoulder instead of the old flat-leaf hinge.
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bp=[v.co.copy() for v in me.vertices];bf=[list(f.vertices) for f in me.polygons];bn={g.index:g.name for g in body.vertex_groups};bw=[{bn[g.group]:g.weight for g in v.groups} for v in me.vertices];bt=BVHTree.FromPolygons(bp,bf);ev.to_mesh_clear()
for name in added:
 if not name.startswith(('R80_ShoulderCap','R80_ShoulderRib')):continue
 o=bpy.data.objects[name];o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,fi,dist=bt.find_nearest(v.co);ids=bf[fi];fac=[1/max(.002,(bp[i]-hit).length)**2 for i in ids];total=sum(fac);ws={}
  for vi,f in zip(ids,fac):
   for key,w in bw[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
# Body remains exactly unchanged: do not keep narrowing an already slim anatomy.
body=bpy.data.objects['R28_ContinuousBlackBody'];bm=bmesh.new();bm.from_mesh(body.data);bad=sum(not e.is_manifold for e in bm.edges);bm.free();assert bad==0
for name in added:
 o=bpy.data.objects[name];assert all(math.isfinite(c) for v in o.data.vertices for c in v.co);assert all(g.name in r.data.bones for g in o.vertex_groups)
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R80_ArmorMass.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R76_FanWings.blend','added':added,'removed':removed,'hip_parts':hip,'body_vertices':len(body.data.vertices),'body_nonmanifold_edges':bad,'body_changed':False,'status':'Visual candidate, not promoted. Motion validation pending; no likeness percentage claimed.'},indent=2))
render('After_Front');render('After_Quarter',True)
print('R80_COMPLETE',len(added),flush=True)
