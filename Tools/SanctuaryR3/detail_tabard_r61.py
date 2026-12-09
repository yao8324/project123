"""Gold embroidery sampled directly from the current tabard surface and cloth weights."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/DetailRound52';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R60_CuirassCloth.blend'));s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';cloth=bpy.data.objects['R43_CentralTabard'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];added=[]
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
assert len(cloth.data.vertices)==225,len(cloth.data.vertices)
verts=[v.co.copy() for v in cloth.data.vertices];polys=[list(f.vertices) for f in cloth.data.polygons];tree=BVHTree.FromPolygons(verts,polys);gn={g.index:g.name for g in cloth.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in cloth.data.vertices]
def sample(u,v):
 xx=max(0,min(8,(u+1)*4));yy=max(0,min(24,v*24));i=min(7,int(xx));j=min(23,int(yy));tx=xx-i;ty=yy-j
 a=verts[j*9+i].lerp(verts[j*9+i+1],tx);b=verts[(j+1)*9+i].lerp(verts[(j+1)*9+i+1],tx);return a.lerp(b,ty)+Vector((0,.0023,0))
bone=next(g.name for g in cloth.vertex_groups if 'Cloth' in g.name)
for sg in [-1,1]:
 tube('R61_TabardBorder'+str(sg),[sample(sg*.86,.025+.92*j/80) for j in range(81)],.0015,gold,bone)
 tube('R61_TabardInnerBorder'+str(sg),[sample(sg*.75,.045+.87*j/80) for j in range(81)],.0007,gold,bone)
tube('R61_TabardTop',[sample(-.86+1.72*j/32,.025) for j in range(33)],.0015,gold,bone)
tube('R61_TabardStem',[sample(0,.09+.78*j/70) for j in range(71)],.0011,gold,bone)
for row in range(7):
 v=.20+row*.09
 for sg in [-1,1]:
  tube(f'R61_StemBranch{row}_{sg}',[sample(sg*.43*j/20,v-.038*j/20) for j in range(21)],.0009,gold,bone)
  # Two tapered curves form a pointed gilded leaf on each branch.
  for edge in [-1,1]:
   pts=[]
   for j in range(25):
    t=j/24;u=sg*(.16+.38*t+edge*.07*math.sin(math.pi*t));vv=v-.016-.057*t+edge*.004*math.sin(math.pi*t);pts.append(sample(u,vv))
   tube(f'R61_Leaf{row}_{sg}_{edge}',pts,.0008,gold,bone)
# Narrow lozenge above the vine.
tube('R61_TabardSeal',[sample(u,v) for u,v in [(0,.065),(.24,.10),(0,.135),(-.24,.10),(0,.065)]],.0014,gold,bone)
for name in added:
 o=bpy.data.objects[name];o.vertex_groups.clear()
 for vert in o.data.vertices:
  hit,n,face,d=tree.find_nearest(vert.co);ids=polys[face];factors=[1/max(.0001,(verts[i]-hit).length)**2 for i in ids];total=sum(factors);ws={}
  for vi,w in zip(ids,factors):
   for key,val in weights[vi].items():ws[key]=ws.get(key,0)+w/total*val
  for key,w in ws.items():
   g=o.vertex_groups.get(key) or o.vertex_groups.new(name=key);g.add([vert.index],w,'REPLACE')
bpy.ops.object.select_all(action='DESELECT')
for name in added:bpy.data.objects[name].select_set(True)
bpy.context.view_layer.objects.active=bpy.data.objects[added[0]];bpy.ops.object.join();bpy.context.object.name='R61_TabardEmbroidery'
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R61_EmbroideredTabard.blend'));(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R60_CuirassCloth.blend','added':'R61_TabardEmbroidery','parts_before_merge':len(added),'pattern':'double narrow border, central stem, seven mirrored leaf pairs, top lozenge','scope':'Embroidery is real geometry driven by original cloth chain; pose clearance verification pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1100;s.render.resolution_y=1400;s.render.resolution_percentage=100
for label,pos,center,scale in [('Front',(0,8,1.2),(0,0,1.17),2.7),('Tabard',(.25,5,.95),(0,.15,.95),1.15)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
