"""R92 connected gilded relief and cloth-matched embroidery skinning."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ReliefClothRound83';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R91_ForgedShield.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];cache={};gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel']
for filename,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('sculpt_chest_shoulders_r84.py',['shell','bind','chest']),('refine_drape_limbs_r82.py',['render'])]:
 source=(P/'Tools/SanctuaryR3'/filename).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects};render('Before_Front');render('Before_Quarter',True)
# Existing raised leaf insets become gold; retain their fitted shape and skin weights.
recolored=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R84_ChestLeaf_') and o.name.endswith('_Ivory'):
  o.data.materials.clear();o.data.materials.append(gold);recolored.append(o.name)
# Connect the staggered leaf array into a single upward branch composition.
for sg in [-1,1]:
 path=[]
 for j in range(81):
  t=j/80;z=1.485+.365*t;x=sg*(.018+.055*t);p=chest(x,z);p.y+=.004;path.append(p)
 o=tube('R92_ChestBranch_'+str(sg),path,.0032,gold,'spine03');bind(o,'R55_CurvedCuirass')
 # Curved collar rail follows the top chest instead of floating across the neck.
 path=[]
 for j in range(49):
  t=j/48;x=sg*(.025+.125*t);z=1.841-.018*math.sin(math.pi*t);p=chest(x,z);p.y+=.0038;path.append(p)
 o=tube('R92_ChestCollar_'+str(sg),path,.0027,gold,'spine03');bind(o,'R55_CurvedCuirass')
# Three small forged crests follow each shoulder dome and its R90 silhouette warp.
for side,sg in [('L',1),('R',-1)]:
 def cap(a,v):
  t=.025+(.67+1.13*(.5+.5*math.cos(a)))*v;tip=.025*max(0,math.cos(a))**6*v**4;p=Vector((sg*(.265+.120*math.sin(t)*math.cos(a)),.015+.132*math.sin(t)*math.sin(a),1.827+.122*math.cos(t)-tip));w=max(0,min(1,(abs(p.x)-.275)/.11));q=w*w*(3-2*w);p.x+=sg*.028*q;p.z-=.018*q;p.y=.015+(p.y-.015)*(.94+.10*q);return p
 for k in range(3):
  def crest(u,t):
   q=2*u-1;a=.43+.44*k+.15*t+q*.10*math.sin(math.pi*t);v=.23+.56*t;p=cap(a,v);h,n,fi,d=shell('R80_ShoulderCap_'+side)[3].find_nearest(p);return h+n*(.003+.005*(1-q*q)*math.sin(math.pi*t))
  o=patch('R92_ShoulderCrest_'+side+str(k)+'_Gold',crest,10,32,gold,'upperarm01.'+side,.0015,True);bind(o,'R80_ShoulderCap_'+side)
# Reattach central embroidery to the actual evaluated cloth, not an older coarse cage.
bpy.context.view_layer.update();cloth=bpy.data.objects['R43_CentralTabard'];ev=cloth.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();me.calc_loop_triangles();pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.loop_triangles];gn={g.index:g.name for g in cloth.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];tree=BVHTree.FromPolygons(pts,faces,all_triangles=True);ev.to_mesh_clear();emb=bpy.data.objects['R61_TabardEmbroidery'];old=[v.co.copy() for v in emb.data.vertices];emb.vertex_groups.clear();maxmove=0
for v in emb.data.vertices:
 h,n,fi,d=tree.ray_cast(Vector((v.co.x,1,v.co.z)),Vector((0,-1,0)),2)
 if h is None:raise RuntimeError('Embroidery outside cloth '+str(v.index))
 # Preserve tube depth while placing its front over the cloth; millimetre relief only.
 depth=max(.0012,min(.0032,v.co.y-h.y));v.co.y=h.y+depth;maxmove=max(maxmove,(v.co-old[v.index]).length)
 a,b,c=faces[fi];bc=barycentric_transform(h,pts[a],pts[b],pts[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));bc=[max(0,x) for x in bc];ws={}
 for vi,factor in zip((a,b,c),bc):
  for key,w in weights[vi].items():ws[key]=ws.get(key,0)+w*factor/sum(bc)
 for key,w in ws.items():
  if w>1e-8:(emb.vertex_groups.get(key) or emb.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
for name in added:
 o=bpy.data.objects[name];uv=o.data.uv_layers.new(name='UVMap')
 for f in o.data.polygons:
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p.x/.25,p.z/.25)
 bpy.context.view_layer.objects.active=o
 for m in list(o.modifiers):
  if m.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=m.name)
 assert all(math.isfinite(c) for v in o.data.vertices for c in v.co),name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R92_GiltRelief.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R91_ForgedShield.blend','added':added,'gold_leaf_insets':recolored,'embroidery_max_vertex_move_mm':maxmove*1000,'body_and_actions_changed':False,'status':'Candidate pending visual and motion verification'},indent=2));render('After_Front');render('After_Quarter',True);print('R92_COMPLETE',len(added),maxmove,flush=True)
