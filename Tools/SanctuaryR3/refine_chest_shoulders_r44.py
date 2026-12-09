import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound34';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R43_HipHands.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];body=bpy.data.objects['R28_ContinuousBlackBody'];r.data.pose_position='REST';ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[];removed=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith(('R27_Shoulder','R40_PointedPauldron')):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Shape full curved caps; layered surfaces extend from front around the upper arm to the back.
for side,sg in [('L',1),('R',-1)]:
 bone='upperarm01.'+side
 for layer in range(3):
  def cap(u,v):
   a=(u-.5)*math.pi*1.35
   top=.18+.20*abs(math.sin(a));bottom=1.12+.13*math.cos(a)
   theta=top+(bottom-top)*v
   flare=.032*math.sin(math.pi*v)*max(0,math.cos(a))**4
   return Vector((sg*(.245+(.157+flare)*math.sin(theta)*math.cos(a)),.012+.158*math.sin(theta)*math.sin(a),1.785-layer*.058+.166*math.cos(theta)+.045*max(0,math.cos(a))**6*(1-v)**2))
  name='R44_CurvedPauldron_'+side+str(layer)
  patch(name,cap,44,22,ivory,bone,.004,True)
  for label,pts in [('Lower',[cap(i/44,1) for i in range(45)]),('Front',[cap(1,j/22) for j in range(23)]),('Back',[cap(0,j/22) for j in range(23)])]:tube(name+'_Gilt'+label,pts,.003,gold,bone)
  # Raised ribs radiate across curved forged surfaces rather than floating flat decorations.
  for u in [.22,.50,.78]:tube(name+'_Rib'+str(u),[cap(u,.12+.84*j/24)+Vector((sg*.002,0,.002)) for j in range(25)],.0018,gold,bone)
# Reshape breastplate and existing matching relief together, concentrating projection along sternum.
chest=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith(('R02_CurvedBreastShell','R02_R16_FittedGiltRelief','R23_Breastplate')):continue
 inv=o.matrix_world.inverted()
 for v in o.data.vertices:
  p=o.matrix_world@v.co
  if p.y>0:p.y+=.027*math.exp(-((p.z-1.66)/.21)**2)*max(0,1-abs(p.x)/.22)**1.5
  v.co=inv@p
 chest.append(o.name)
# Match newly built shoulders to body envelope and share anatomical skinning at shoulder transition.
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();points=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(points,faces);ev.to_mesh_clear()
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 for v in o.data.vertices:
  for step in range(4):
   hit,n,idx,d=tree.find_nearest(v.co)
   if (v.co-hit).dot(n)>=.008:break
   v.co=hit+n*.0081
 o.vertex_groups.clear()
 for v in o.data.vertices:
  hit,n,idx,d=tree.find_nearest(v.co);ids=faces[idx];factors=[1/max(.001,(points[i]-hit).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,value in weights[vi].items():ws[key]=ws.get(key,0)+value*w/total
  # Shoulder plates must travel with the upper arm, not latch onto nearby neck/back vertices.
  side='L' if '_L' in name else 'R'
  arm={key:w for key,w in ws.items() if key.startswith('upperarm') and key.endswith('.'+side)}
  if not arm:arm={'upperarm01.'+side:1.0}
  norm=sum(arm.values());ws={key:w/norm for key,w in arm.items()}
  for key,w in ws.items():
   g=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);g.add([v.index],w,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R44_ChestShoulders.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R43_HipHands.blend','removed':removed,'added':added,'reshaped_chest':chest,'scope':'Actual geometry candidate, visual and contact checks pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.ortho_scale=2.7
for label,pos in [('Front',(0,8,1.2)),('ThreeQuarter',(3,7,1.2))]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector((0,0,1.17))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
