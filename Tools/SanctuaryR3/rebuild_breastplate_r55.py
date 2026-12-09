"""Replace overlapping torso plates with a coherent curved breastplate and fitted gilt seams."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound46';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R54_ContouredLimbs.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[];removed=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith(('R02_CurvedBreastShell','R02_R16_FittedGiltRelief','R23_Breastplate','R23_Abdominal','R02_R10_TaperedWaistLame','R02_R10_FlatWaistGilt')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(points,faces);ev.to_mesh_clear();misses=[]
def bodypoint(angle,z,offset=0):
 c=Vector((0,.015,z));d=Vector((math.sin(angle),math.cos(angle),0));hit,n,i,dist=tree.ray_cast(c,d,.45)
 if hit is None:misses.append((angle,z));hit=c+d*.16
 # Raised central keel and shallow forged volume over the ribs.
 ridge=.024*max(0,math.cos(angle))**10*math.sin(math.pi*max(0,min(1,(z-1.39)/.49)))
 return hit+d*(.015+offset+ridge)
def chest(u,v,offset=0):
 a=(2*u-1)*1.49;low=1.39+.055*abs(math.sin(a));high=1.895+.015*abs(math.sin(a))**1.6
 return bodypoint(a,low+(high-low)*v,offset)
patch('R55_CurvedCuirass',chest,64,64,ivory,'spine03',.004,True)
for v in [0,1]:tube('R55_CuirassRim'+str(v),[chest(i/64,v,.003) for i in range(65)],.0035,gold,'spine03')
for u in [0,1]:tube('R55_CuirassSide'+str(u),[chest(u,j/48,.002) for j in range(49)],.003,gold,'spine03')
# Continuous spear-like keel with paired flowing rib borders, all mapped to the real shell.
tube('R55_CenterKeel',[chest(.5,.04+.91*j/48,.003) for j in range(49)],.0032,gold,'spine03')
for sg in [-1,1]:
 for idx in range(2):
  pts=[]
  for j in range(49):
   t=j/48;v=.10+.79*t;spread=(.08+.22*math.sin(math.pi*t*.83))*(1-.24*idx);u=.5+sg*spread
   pts.append(chest(u,v,.003))
  tube('R55_RibFlow'+str(sg)+str(idx),pts,.0028 if idx==0 else .0017,gold,'spine03')
 for leaf in range(4):
  v=.26+leaf*.135
  tube('R55_GiltSprig'+str(sg)+str(leaf),[chest(.5+sg*(.035+.11*j/24),v+.08*j/24,.003) for j in range(25)],.0016,gold,'spine03')
# Two short abdominal overlaps replace the duplicate old waist systems.
for k in range(2):
 z0=1.30+k*.065
 def lame(u,v):
  a=(u*2-1)*1.57;z=z0+.08*v+.025*abs(math.sin(a));return bodypoint(a,z,.004*(1-v))
 patch('R55_AbdominalLame'+str(k),lame,48,16,ivory,'spine03',.0035,True)
 tube('R55_AbdominalRim'+str(k),[lame(i/48,0) for i in range(49)],.0028,gold,'spine03')
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 # Radial fitting alone can undercut the curved clavicle; enforce nearest-normal clearance.
 clearance=.011 if gold in list(o.data.materials) else .007
 for v in o.data.vertices:
  for iteration in range(5):
   hit,n,face,d=tree.find_nearest(v.co)
   if (v.co-hit).dot(n)>=clearance:break
   v.co=hit+n*(clearance+.0001)
 o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,face,d=tree.find_nearest(v.co);ids=faces[face];factors=[1/max(.001,(points[i]-hit).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,val in weights[vi].items():ws[key]=ws.get(key,0)+w/total*val
  for key,w in ws.items():
   group=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);group.add([v.index],w,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R55_CurvedCuirass.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R54_ContouredLimbs.blend','removed':removed,'added':added,'raycast_misses':len(misses),'scope':'Torso shape candidate; pose verification and Unity integration pending'},indent=2));print('TORSO_BUILD',len(added),'misses',len(misses),flush=True)
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
for label,pos,center,scale in [('Front',(0,8,1.2),(0,0,1.17),2.7),('Torso',(1.8,6,1.8),(0,.03,1.65),1.05)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
