"""R83: bevelled gold inlay bands, complete physical-scale UVs and dielectric enamel."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/GiltSurfaceRound74';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R82_DrapedArmor.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';gold=bpy.data.materials['R3_Wings_AntiqueGold'];ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];added=[];records=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
# Stable same-camera native previews, without weapon/wing occlusion.
preview=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(preview).body:
 if isinstance(node,ast.FunctionDef) and node.name=='render':exec(ast.get_source_segment(preview,node))
hidden={o.name:o.hide_render for o in s.objects};render('Before_Front');render('Before_Quarter',True)
# Bound the hand plate to the hand itself: older edge rays could miss the wrist and hit the torso.
hand_source=(P/'Tools/SanctuaryR3/refine_drape_limbs_r82.py').read_text()
for node in ast.parse(hand_source).body:
 if isinstance(node,ast.FunctionDef) and node.name=='transfer':exec(ast.get_source_segment(hand_source,node))
for obj in list(s.objects):
 if obj.name.startswith('R82_Backhand'):bpy.data.objects.remove(obj,do_unlink=True)
hand_block=hand_source[hand_source.index('# Replace the jagged'):hand_source.index('for o in s.objects:\n if o.type==',hand_source.index('# Replace the jagged'))]
hand_block=hand_block.replace("removed.append(o.name);","").replace('width=.033+.017*','width=.025+.021*').replace('y=.034+q*width;z=1.265-.075*t-.004*','y=.030+q*width;z=1.258-.064*t-.003*').replace("if hit is None:raise RuntimeError('Hand surface missed '","if hit is None or abs(hit.x)<.30:raise RuntimeError('Hand surface missed '")
exec(hand_block)
bpy.context.view_layer.update();body=bpy.data.objects['R28_ContinuousBlackBody'];ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();bt=BVHTree.FromPolygons([v.co.copy() for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear();cache={}
def shell_data(name):
 if name in cache:return cache[name]
 o=bpy.data.objects[name];ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();pts=[v.co.copy() for v in me.vertices];gn={g.index:g.name for g in o.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices];faces=[]
 for f in me.polygons:
  hit,n,fi,d=bt.find_nearest(f.center)
  if f.normal.dot(n)>.15:faces.append(list(f.vertices))
 ev.to_mesh_clear()
 if not faces:raise RuntimeError('No outward shell surface '+name)
 cache[name]=(pts,faces,weights,BVHTree.FromPolygons(pts,faces));return cache[name]
def target(name):
 # Preserve existing articulated forearm/upper-arm side strips until their shell clearance is corrected.
 if name.startswith("R54_Forearm_") or (name.startswith("R65_UpperArm_") and "_GiltSide" in name):return None
 if name.startswith('R55_CuirassRim') or name.startswith('R55_CuirassSide'):return 'R55_CurvedCuirass',.012
 if name.startswith('R55_AbdominalRim'):return 'R55_AbdominalLame'+name[-1],.010
 if name.startswith(('R54_','R65_')) and ('_GiltSide' in name or '_GiltRim' in name):return name.split('_Gilt')[0]+'_IvoryFront',.012 if name.startswith('R54_Shin') else .010
 if name.startswith('R64_HipFan_') and name.endswith('_GoldEdge'):return name[:-9],.012
 if name.startswith('R69_Plate_') and '_Rim' in name:return name.split('_Rim')[0],.010
 if name.startswith('R80_ShoulderCap_Rim_'):return 'R80_ShoulderCap_'+name[-1],.014
 if name.startswith('R82_BackhandRim_'):return 'R82_BackhandShell_'+name[-1],.008
 if name.startswith('R81_VisorGold'):return 'R81_CheekShell',.008
 if name.startswith('R81_BrowGold') or name=='R81_CenterCrest':return 'R81_CrownShell',.008
 if name.startswith('R63_KneeBorder_'):return 'R63_KneeShell_'+name[-1],.010
 return None
for old in list(s.objects):
 if old.type!='MESH':continue
 spec=target(old.name)
 if not spec:continue
 shell,width=spec;pts,faces,weights,tree=shell_data(shell)
 assert len(old.data.vertices)%8==0,old.name
 centers=[sum((v.co for v in old.data.vertices[i:i+8]),Vector())/8 for i in range(0,len(old.data.vertices),8)]
 if old.name.startswith('R65_UpperArm_') and old.name.endswith('_GiltRim0'):
  sg=1 if '_L_' in old.name else -1;centers=[c for c in centers if c.x*sg>.12]
 closed=(centers[0]-centers[-1]).length<.002
 if closed:centers=centers[:-1]
 count=len(centers);normal=[]
 for c in centers:
  h,n,fi,d=tree.find_nearest(c);normal.append(n.normalized())
 vs=[];profiles=[];distances=[0]
 for i,c in enumerate(centers):
  prev=centers[(i-1)%count] if closed else centers[max(0,i-1)];nxt=centers[(i+1)%count] if closed else centers[min(count-1,i+1)];tangent=(nxt-prev).normalized();n=normal[i]
  # Orthonormal surface frame. The flat width lies on the armor, thickness points outward.
  lateral=tangent.cross(n).normalized();n=lateral.cross(tangent).normalized()
  if n.dot(normal[i])<0:n=-n;lateral=-lateral
  turn=(c-prev).normalized().dot((nxt-c).normalized()) if i not in [0,count-1] or closed else 1
  w=width*max(.45,math.sqrt(max(0,(1+turn)/2)));h=.0022;bevel=.00055
  profile=[(-w/2+bevel,-h/2),(w/2-bevel,-h/2),(w/2,-h/2+bevel),(w/2,h/2-bevel),(w/2-bevel,h/2),(-w/2+bevel,h/2),(-w/2,h/2-bevel),(-w/2,-h/2+bevel)]
  # Keep original center line; widening is symmetric, so major armor proportions stay fixed.
  for u,v in profile:vs.append(c+lateral*u+n*(v+.0005))
  profiles.append(profile)
  if i:distances.append(distances[-1]+(c-centers[i-1]).length)
 fs=[]
 for i in range(count if closed else count-1):
  k=(i+1)%count
  for j in range(8):fs.append((i*8+j,i*8+(j+1)%8,k*8+(j+1)%8,k*8+j))
 if not closed:fs.extend([tuple(reversed(range(8))),tuple((count-1)*8+j for j in range(8))])
 name='R83_Band_'+old.name;bone=old.vertex_groups[0].name;o=mesh(name,vs,fs,gold,bone,0,False);o.vertex_groups.clear()
 for f in o.data.polygons:f.use_smooth=True
 for e in o.data.edges:
  a,b=e.vertices;ri,j=divmod(a,8);rk,k=divmod(b,8);e.use_edge_sharp=(j==k and ri!=rk) or (not closed and ri==rk and ri in [0,count-1])
 for v in o.data.vertices:
  hit,n,fi,d=tree.find_nearest(v.co);ids=faces[fi];fac=[1/max(.0005,(pts[j]-hit).length)**2 for j in ids];total=sum(fac);ws={}
  for j,f in zip(ids,fac):
   for key,wgt in weights[j].items():ws[key]=ws.get(key,0)+wgt*f/total
  for key,wgt in ws.items():(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],wgt,'REPLACE')
 # Distance along the band in metres: one gold tile spans 0.25 m.
 uv=o.data.uv_layers.new(name='UVMap');length=distances[-1]+((centers[-1]-centers[0]).length if closed else 0)
 for f in o.data.polygons:
  ids=list(f.vertices);last_segment=closed and any(i//8==count-1 for i in ids) and any(i//8==0 for i in ids);seam=any(i%8==7 for i in ids) and any(i%8==0 for i in ids)
  for li,vi in zip(f.loop_indices,ids):
   ri,j=divmod(vi,8);profile=profiles[ri]
   if len(ids)==8:
    uv.data[li].uv=(profile[j][0]/.25,profile[j][1]/.25);continue
   u=length if last_segment and ri==0 else distances[ri]
   perimeter=[0]
   for k in range(1,9):perimeter.append(perimeter[-1]+(Vector(profile[k%8])-Vector(profile[k-1])).length)
   v=perimeter[8] if seam and j==0 else perimeter[j];uv.data[li].uv=(u/.25,v/.25)
 records.append({'old':old.name,'new':name,'shell':shell,'nominal_width_m':width,'thickness_m':.0022,'bevel_m':.00055,'closed':closed,'vertices':len(vs)})
 bpy.data.objects.remove(old,do_unlink=True)
# All remaining procedurally generated parts receive finite, metric box UVs.
uv_created=[]
for o in s.objects:
 if o.type!='MESH' or o.parent!=r:continue
 if len(o.data.uv_layers):continue
 uv=o.data.uv_layers.new(name='UVMap');tile=.20 if any('Cloth' in m.name for m in o.data.materials if m) else .25
 for f in o.data.polygons:
  axis=max(range(3),key=lambda i:abs(f.normal[i]));axes=[i for i in range(3) if i!=axis]
  for li in f.loop_indices:
   p=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(p[axes[0]]/tile,p[axes[1]]/tile)
 uv_created.append(o.name)
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];bs=next(n for n in ivory.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=.40
# Native gold preview uses the same existing albedo as Unity.
bs=next(n for n in gold.node_tree.nodes if n.type=='BSDF_PRINCIPLED');tex=gold.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(P/'Assets/Art/Bosses/Knight/SanctuaryR3/Textures/Gold_Albedo.png'),check_existing=True);gold.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
for o in s.objects:
 if o.type=='MESH' and o.parent==r:
  assert len(o.data.uv_layers)>0,o.name
  assert all(math.isfinite(x) for d in o.data.uv_layers.active.data for x in d.uv),o.name
for o in s.objects:o.hide_render=hidden.get(o.name,False)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R83_GiltBands.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R82_DrapedArmor.blend','bands':records,'new_metric_uv_meshes':uv_created,'uv_tile_gold_m':.25,'uv_tile_cloth_m':.20,'ivory_metallic':0,'body_changed':False,'scope':'Native visual candidate; pose and Unity validation required.'},indent=2))
render('After_Front');render('After_Quarter',True);render('Jump_Check',True,'R34_A03_JumpAttack',25)
print('R83_COMPLETE',len(records),'bands',len(uv_created),'UV meshes',flush=True)
