"""R84 torso forging and swept shoulder overlays; reversible native candidate."""
import bpy, bmesh, math, json, ast, os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ChestShoulderRound75';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R83_GiltBands.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold']
for filename,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('refine_drape_limbs_r82.py',['render'])]:
 source=(P/'Tools/SanctuaryR3'/filename).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects};render('Before_Front');render('Before_Quarter',True)
# Change the breastplate volume, moving existing edging with the same field.
warped=[]
for o in s.objects:
 if o.type!='MESH' or not (o.name.startswith(('R55_CurvedCuirass','R55_Cuirass','R55_CenterKeel','R83_Band_R55_Cuirass','R80_Cuirass'))):continue
 for v in o.data.vertices:
  p=v.co;front=max(0,min(1,(p.y-.015)/.065))
  chest=.026*math.exp(-((abs(p.x)-.080)/.065)**2-((p.z-1.745)/.085)**2)
  keel=.012*math.exp(-(p.x/.025)**2-((p.z-1.64)/.18)**2)
  p.y+=front*(chest+keel)
 warped.append(o.name)
# Remove sparse wire ornaments before building surface-bound forged leaf panels.
removed=[]
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith(('R80_CuirassFlow','R80_CuirassLeaf','R80_ShoulderRib')):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
bpy.context.view_layer.update();cache={}
def shell(name):
 if name not in cache:
  o=bpy.data.objects[name];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
  pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.polygons];gn={g.index:g.name for g in o.vertex_groups}
  weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices]
  cache[name]=(pts,faces,weights,BVHTree.FromPolygons(pts,faces));ev.to_mesh_clear()
 return cache[name]
def bind(o,name):
 pts,faces,weights,tree=shell(name);o.vertex_groups.clear()
 if o.name.endswith(('_Gold','_Ivory')):
  score=sum(f.normal.dot(Vector((0,1,0)) if 'ChestLeaf' in o.name else f.center-Vector((.265 if '_L' in o.name else -.265,.015,1.827))) for f in o.data.polygons)
  if score<0:
   bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
 for v in o.data.vertices:
  h,n,fi,d=tree.find_nearest(v.co);ids=faces[fi];fac=[1/max(.001,(pts[i]-h).length)**2 for i in ids];total=sum(fac);ws={}
  for vi,f in zip(ids,fac):
   for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*f/total
  for key,w in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
def chest(x,z):
 h,n,fi,d=shell('R55_CurvedCuirass')[3].ray_cast(Vector((x,1,z)),Vector((0,-1,0)),2)
 if h is None:raise RuntimeError('Chest relief missed '+str((x,z)))
 return h
# Each gold frame contains a smaller ivory crest, creating an actual recessed border.
for sg in [-1,1]:
 for k in range(4):
  def leaf(u,t,inset=0):
   q=(2*u-1)*(1-inset);tt=.025*inset+t*(1-.05*inset)
   x=sg*(.020+.011*k+(.066+.008*k)*tt+q*(.014-.0015*k)*math.sin(math.pi*tt)**.8)
   z=1.50+.085*k+(.10-.005*k)*tt
   p=chest(x,z);p.y+=.003+(.006+.001*k)*(1-q*q)*math.sin(math.pi*tt)+(.002 if inset else 0)
   return p
  name='R84_ChestLeaf_'+str(sg)+'_'+str(k)
  o=patch(name+'_Gold',lambda u,t:leaf(u,t),12,28,gold,'spine03',.0015,True);bind(o,'R55_CurvedCuirass')
  o=patch(name+'_Ivory',lambda u,t:leaf(u,t,.32),12,28,ivory,'spine03',.001,True);bind(o,'R55_CurvedCuirass')
  o=tube(name+'_Midrib',[leaf(.5,t/32,.32)+Vector((0,.001,0)) for t in range(2,31)],.0012,gold,'spine03');bind(o,'R55_CurvedCuirass')
# Swept, overlapping shoulder lames sit on the existing dome, not a floating hinge.
for side,sg in [('L',1),('R',-1)]:
 base='R80_ShoulderCap_'+side
 def cap(a,v):
  t=.025+(.67+1.13*(.5+.5*math.cos(a)))*v
  tip=.025*max(0,math.cos(a))**6*v**4
  return Vector((sg*(.265+.120*math.sin(t)*math.cos(a)),.015+.132*math.sin(t)*math.sin(a),1.827+.122*math.cos(t)-tip))
 for k in range(3):
  def lame(u,t,inset=0):
   q=(2*u-1)*(1-inset);tt=.025*inset+t*(1-.05*inset)
   a=.35+.45*k+.18*tt+q*.40*math.sin(math.pi*tt)**.65
   v=.12+.10*k+.62*tt
   p=cap(a,v);n=(p-Vector((sg*.265,.015,1.827))).normalized()
   return p+n*(.005+.005*math.sin(math.pi*tt)*(1-q*q)+(.002 if inset else 0))
  name='R84_ShoulderLame_'+side+str(k)
  o=patch(name+'_Gold',lambda u,t:lame(u,t),12,28,gold,'upperarm01.'+side,.002,True);bind(o,base)
  o=patch(name+'_Ivory',lambda u,t:lame(u,t,.22),12,28,ivory,'upperarm01.'+side,.0015,True);bind(o,base)
  o=tube(name+'_Keel',[lame(.5,t/32,.22) for t in range(2,31)],.0013,gold,'upperarm01.'+side);bind(o,base)
# New surfaces use a continuous parametric primary UV; no per-face box seams.
for name in added:
 o=bpy.data.objects[name];uv=o.data.uv_layers.new(name='UVMap')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p.x/.25,p.z/.25)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),name
 assert all(v.groups for v in o.data.vertices),name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R84_ForgedChest.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R83_GiltBands.blend','warped':warped,'added':added,'removed':removed,'body_changed':False,'scope':'Native candidate, pose and Unity checks required; no likeness percentage claimed'},indent=2))
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
print('R84_COMPLETE',len(added),flush=True)
