"""Curved overlapping hip petals following the concept's downward fan."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound55';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R63_FacetedArmor.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';body=bpy.data.objects['R28_ContinuousBlackBody'];added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.name.startswith('R43_HipPetal_'):removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in body.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces);ev.to_mesh_clear()
for sg,side in [(1,'L'),(-1,'R')]:
 for k in range(3):
  def surface(u,t):
   a=2*u-1;w=.062*max(.012,math.sin(math.pi*t))**.68*(1-.10*k)
   x=.080+.025*k+(.170-.034*k)*t+.020*math.sin(math.pi*t)+a*w
   z=1.415-.115*k-.305*t+a*.025*math.sin(math.pi*t)
   y=.218+.055*t+.010*k+.025*(1-a*a)*math.sin(math.pi*t)-.018*abs(a)
   return Vector((sg*x,y,z))
  stem='R64_HipFan_'+side+str(k);bone='upperleg01.'+side
  patch(stem,surface,20,40,ivory,bone,.004,True)
  contour=[surface(0,i/40) for i in range(41)]+[surface(1,i/40) for i in range(40,-1,-1)]
  tube(stem+'_GoldEdge',contour+[contour[0]],.0023,gold,bone)
  tube(stem+'_ForgedKeel',[surface(.5,.04+.92*i/40)+Vector((0,.0018,0)) for i in range(41)],.0018,gold,bone)
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 for v in o.data.vertices:
  for _ in range(5):
   h,n,f,d=tree.find_nearest(v.co)
   if (v.co-h).dot(n)>=.008:break
   v.co=h+n*.0082
 o.vertex_groups.clear()
 for v in o.data.vertices:
  h,n,f,d=tree.find_nearest(v.co);ids=faces[f];factors=[1/max(.001,(pts[i]-h).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,val in weights[vi].items():ws[key]=ws.get(key,0)+w/total*val
  for key,w in ws.items():
   g=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);g.add([v.index],w,'REPLACE')
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R64_CurvedHipFan.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R63_FacetedArmor.blend','removed':removed,'added':added,'scope':'Six convex overlapping hip petals; original body and animation retained. Candidate only.'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,pos,center,scale in [('Front',(0,8,1.17),(0,0,1.17),2.7),('Hip',(.9,5,1.4),(0,.08,1.18),1.0)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R64_COMPLETE',len(added))
