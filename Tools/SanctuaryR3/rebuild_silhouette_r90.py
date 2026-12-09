"""R90 coordinated helmet, shoulder and hip silhouette candidate from production R88."""
import bpy,bmesh,math,json,ast,os
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/SilhouetteRound81';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R88_SolidTorso.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];black=bpy.data.materials['R3_Visor_RecessBlack']
for filename,names in [('refine_helmet_boots_r39.py',['mesh','patch','tube']),('rebuild_clean_helmet_r74.py',['profile','hp']),('refine_drape_limbs_r82.py',['render'])]:
 source=(P/'Tools/SanctuaryR3'/filename).read_text()
 for node in ast.parse(source).body:
  if isinstance(node,ast.FunctionDef) and node.name in names:exec(ast.get_source_segment(source,node))
hidden={o.name:o.hide_render for o in s.objects};render('Before_Front');render('Before_Quarter',True)
for o in list(s.objects):
 if o.type=='MESH' and o.name!='R81_InnerRecess' and o.name.startswith(('R27_HipPetal_','R81_','R83_Band_R81_','R64_HipFan_','R83_Band_R64_','R84_ShoulderLame_')):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Closed rear skull, open frontal T visor, tapered chin and pronounced crown apex.
rows=[(1.965,.061,.195,-.045),(2.00,.077,.213,-.054),(2.055,.095,.225,-.063),(2.115,.094,.211,-.069),(2.17,.081,.190,-.058),(2.21,.057,.149,-.025),(2.25,.020,.080,.025),(2.275,.0005,.044,.043)]
def brow(a):return 2.102+.021*abs(math.sin(a))
def bottom(a):return 1.970+.034*abs(math.sin(a))+.018*max(0,-math.cos(a))
edge=.17
# Retain the previously fitted black liner; only exterior helmet geometry is replaced.
patch('R90_HelmetCheeks',lambda u,v:hp(edge+(math.tau-2*edge)*u,bottom(edge+(math.tau-2*edge)*u)*(1-v)+(brow(edge+(math.tau-2*edge)*u)+.018*max(0,-math.cos(edge+(math.tau-2*edge)*u)))*v),96,32,ivory,'head',.004,True)
patch('R90_HelmetCrown',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+.012*max(0,math.cos(u*math.tau)))*(1-v)+2.275*v),96,42,ivory,'head',.004,True)
for sg in [-1,1]:
 tube('R90_VisorEdge_'+str(sg),[hp(sg*edge,1.974+(brow(edge)-1.974)*j/40,.002) for j in range(41)],.0033,gold,'head')
 tube('R90_Brow_'+str(sg),[hp(sg*(edge+(1.55-edge)*j/48),brow(sg*(edge+(1.55-edge)*j/48))+.012,.002) for j in range(49)],.0032,gold,'head')
 for k in range(2):
  tube('R90_CrownRib_'+str(sg)+str(k),[hp(sg*(.80-.28*k)*(1-j/48),2.122+.022*k+(.147-.022*k)*j/48,.0035) for j in range(49)],.0028,gold,'head')
 tube('R90_CheekFlute_'+str(sg),[hp(sg*(.45+.35*j/32),1.994+.095*j/32,.0025) for j in range(33)],.0025,gold,'head')
tube('R90_CrownKeel',[hp(0,2.116+.155*j/48,.004) for j in range(49)],.0042,gold,'head')
# Stretch the whole shoulder cap and its rim together into a pointed lateral silhouette.
warped=[]
for o in s.objects:
 if o.type!='MESH' or not o.name.startswith(('R80_ShoulderCap_','R83_Band_R80_ShoulderCap_')):continue
 sg=1 if '_L' in o.name else -1
 for v in o.data.vertices:
  p=v.co;t=max(0,min(1,(abs(p.x)-.275)/.11));q=t*t*(3-2*t);p.x+=sg*.028*q;p.z-=.018*q;p.y=.015+(p.y-.015)*(.94+.10*q)
 warped.append(o.name)
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
body=bpy.data.objects['R28_ContinuousBlackBody'];body.data.calc_loop_triangles();bp=[v.co.copy() for v in body.data.vertices];bf=[list(f.vertices) for f in body.data.loop_triangles];bn={g.index:g.name for g in body.vertex_groups};bw=[{bn[g.group]:g.weight for g in v.groups} for v in body.data.vertices];bt=BVHTree.FromPolygons(bp,bf,all_triangles=True)
# Six distinct tassets. Curved ivory fields have an integrated gold perimeter,
# with body-interpolated weights shared by ivory and its integrated gold border.
for side,sg in [('L',1),('R',-1)]:
 for k in range(3):
  nu=20;nv=36;vs=[];fs=[];mats=[]
  for j in range(nv+1):
   t=j/nv
   for i in range(nu+1):
    u=2*i/nu-1;width=(.045-.003*k)*max(.04,math.sin(math.pi*t))**.65
    x=.080+.018*k+(.145-.020*k)*t+u*width
    z=1.405-.125*k-.245*t+u*.018*math.sin(math.pi*t)
    y=.235-.015*k+.055*t+.024*(1-u*u)*math.sin(math.pi*t)
    vs.append(Vector((sg*x,y,z)))
  for j in range(nv):
   for i in range(nu):
    a=j*(nu+1)+i;fs.extend([(a,a+1,a+nu+2),(a,a+nu+2,a+nu+1)]);mats.extend([1 if i in (0,nu-1) or j in (0,nv-1) else 0]*2)
  name=f'R90_Tasset_{side}{k}';o=mesh(name,vs,fs,ivory,'upperleg01.'+side,.004,True);o.data.materials.append(gold)
  for f,mi in zip(o.data.polygons,mats):f.material_index=mi
  # Orient outer front toward positive Y before constructing inward thickness.
  if sum(f.normal.y for f in o.data.polygons)<0:
   bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.reverse_faces(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
  o.vertex_groups.clear()
  for v in o.data.vertices:
   h,n,fi,d=bt.find_nearest(v.co)
   if (v.co-h).dot(n)<.012:v.co=h+n*.012
   a,b,c=bf[fi];bc=barycentric_transform(h,bp[a],bp[b],bp[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));bc=[max(0,x) for x in bc];ws={}
   for vi,factor in zip((a,b,c),bc):
    for key,w in bw[vi].items():ws[key]=ws.get(key,0)+w*factor/sum(bc)
   for key,w in ws.items():
    if w>1e-8:(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
  o.modifiers[0].use_even_offset=False
# Primary UV and non-overlapping solidification before the armature.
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
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R90_Silhouette.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R88_SolidTorso.blend','added':added,'removed':removed,'warped':warped,'body_changed':False,'status':'Native candidate, motion and Unity checks pending.'},indent=2));render('After_Front');render('After_Quarter',True);print('R90_COMPLETE',len(added),len(removed),flush=True)
