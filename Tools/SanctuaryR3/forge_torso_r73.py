"""Curved sternum and fitted broad gilt relief, on the R72 silhouette."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ForgingRound64';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R72_Silhouette.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';added=[];removed=[]
gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith(('R55_GiltSprig','R55_RibFlow')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Carry the shell and all surviving rims together, keeping the inner suit unchanged.
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R55_'):
  for v in o.data.vertices:
   p=v.co
   if p.y>0:p.y+=.033*math.exp(-((p.z-1.69)/.19)**2)*max(0,1-abs(p.x)/.20)**1.3
# Bring the upper petals into the shoulder cap silhouette instead of floating above it.
shoulders=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R69_Plate_') and '_Top' in o.name:
  for v in o.data.vertices:
   t=max(0,min(1,(abs(v.co.x)-.19)/.19));v.co.z-=.034*t;v.co.y+=.018*t
  shoulders.append(o.name)
bpy.context.view_layer.update();shell=bpy.data.objects['R55_CurvedCuirass'];ev=shell.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];tree=BVHTree.FromPolygons(points,faces);gn={g.index:g.name for g in shell.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];ev.to_mesh_clear();misses=[]
def surface(x,z,lift=.002):
 hit,n,face,dist=tree.ray_cast(Vector((x,1,z)),Vector((0,-1,0)),2)
 if hit is None:raise RuntimeError('Relief misses shell at '+str((x,z)))
 return hit+Vector((0,lift,0))
# Raised, curved lanceolate leaves form the ornament itself; each has a convex face and edge thickness.
for sg in [-1,1]:
 for k in range(5):
  a=Vector((sg*(.012+.004*k),0,1.48+.067*k));b=Vector((sg*(.068+.012*k),0,1.58+.061*k));d=b-a;cross=Vector((-d.z,0,d.x)).normalized();width=.010+.0015*k
  def leaf(u,t):
   q=2*u-1;c=a.lerp(b,t);c.x+=sg*.010*math.sin(math.pi*t);p=c+cross*q*width*math.sin(math.pi*t)**.8
   return surface(p.x,p.z,.0025+.004*(1-q*q)*math.sin(math.pi*t))
  name='R73_GiltAcanthus_'+str(sg)+'_'+str(k);patch(name,leaf,10,28,gold,'spine03',.0015,True)
  tube(name+'_Vein',[leaf(.5,j/28)+Vector((0,.0015,0)) for j in range(29)],.0012,gold,'spine03')
 # Upper collar motif, sweeping from the central sternum toward each clavicle.
 for k in range(2):
  a=Vector((sg*.012,0,1.81+k*.023));b=Vector((sg*(.095+.025*k),0,1.86+k*.018));d=b-a;cross=Vector((-d.z,0,d.x)).normalized()
  def collar(u,t):
   q=2*u-1;p=a.lerp(b,t)+cross*q*.008*math.sin(math.pi*t)
   return surface(p.x,p.z,.003+.003*(1-q*q)*math.sin(math.pi*t))
  patch('R73_ClavicleLeaf_'+str(sg)+'_'+str(k),collar,8,24,gold,'spine03',.0015,True)
# Fit each ornament's skinning to the underlying cuirass, not a single rigid spine bone.
for name in added:
 o=bpy.data.objects[name];o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,fi,dist=tree.find_nearest(v.co);ids=faces[fi];ws={};fac=[1/max(.001,(points[i]-hit).length)**2 for i in ids];total=sum(fac)
  for vi,f in zip(ids,fac):
   for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():
   g=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);g.add([v.index],w,'REPLACE')
# Surface finish: retain material names so later Unity parity is explicit.
bs=ivory.node_tree.nodes.get('Principled BSDF')
if bs:bs.inputs['Metallic'].default_value=.45;bs.inputs['Roughness'].default_value=.29
report={'source':'Paladin_R72_Silhouette.blend','added':added,'removed':removed,'shoulder_parts_reshaped':shoulders,'sternum_projection_max_m':.033,'scope':'Actual geometry, static candidate. Full motion and Unity material parity still require verification.'}
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R73_ForgedTorso.blend'));(out/'Changes.json').write_text(json.dumps(report,indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
s.cycles.samples=32;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,pos,center,scale in [('Front',(0,8,1.17),(0,0,1.17),2.7),('Torso',(1.6,6,1.85),(0,.03,1.72),.85),('ThreeQuarter',(3,7,1.3),(0,0,1.17),2.7)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R73_COMPLETE',len(added),len(removed),flush=True)
