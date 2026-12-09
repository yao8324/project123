"""Fit hip gilt to the actual armor surface, sharing interpolated shell skinning."""
import bpy, json, math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HipGiltRound80';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R88_SolidTorso.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';hidden={o.name:o.hide_render for o in s.objects}
def preview(label):
 r.data.pose_position='POSE';r.animation_data.action=bpy.data.actions['R34_A01_SlowWalk'];s.frame_set(1);bpy.context.view_layer.update()
 for o in s.objects:
  if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
 s.camera.data.type='ORTHO';s.camera.data.ortho_scale=1.15;c=Vector((0,.05,1.15));s.camera.location=c+Vector((1.7,7,.15));s.camera.rotation_euler=(c-s.camera.location).to_track_quat('-Z','Y').to_euler();s.cycles.samples=24;s.render.resolution_x=1050;s.render.resolution_y=1050;s.render.resolution_percentage=100;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
preview('Before');r.data.pose_position='REST';bpy.context.view_layer.update();records=[]
for side in ['L','R']:
 for k in range(3):
  name=f'R64_HipFan_{side}{k}';shell=bpy.data.objects[name];me=shell.data;me.calc_loop_triangles();count=len(me.vertices)//2;pts=[v.co.copy() for v in me.vertices];faces=[list(f.vertices) for f in me.loop_triangles if all(i<count for i in f.vertices)];tree=BVHTree.FromPolygons(pts,faces,all_triangles=True);gn={g.index:g.name for g in shell.vertex_groups};weights=[{gn[g.group]:g.weight for g in v.groups} for v in me.vertices]
  for part in ['R83_Band_'+name+'_GoldEdge',name+'_ForgedKeel']:
   o=bpy.data.objects[part];original=[v.co.copy() for v in o.data.vertices];assert len(original)%8==0,(part,len(original));new=[];gaps=[]
   for start in range(0,len(original),8):
    ring=original[start:start+8];c=sum(ring,Vector())/8;h,n,fi,d=tree.find_nearest(c);heights=[(p-c).dot(n) for p in ring];lo=min(heights);hi=max(heights)
    for p,height in zip(ring,heights):
     q,normal,idx,dist=tree.find_nearest(p);offset=.0012+.0022*(height-lo)/max(hi-lo,1e-8);new.append(q+normal*offset);gaps.append(offset)
   o.vertex_groups.clear()
   for v,p in zip(o.data.vertices,new):
    v.co=p;h,n,fi,d=tree.find_nearest(p);a,b,c=faces[fi];bc=barycentric_transform(h,pts[a],pts[b],pts[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));bc=[max(0,x) for x in bc];total=sum(bc);ws={}
    for i,factor in zip((a,b,c),bc):
     for key,w in weights[i].items():ws[key]=ws.get(key,0)+w*factor/total
    for key,w in ws.items():
     if w>1e-8:(o.vertex_groups.get(key) or o.vertex_groups.new(name=key)).add([v.index],w,'REPLACE')
   o.data.update();records.append({'part':part,'shell':name,'vertices':len(new),'min_surface_clearance_mm':min(gaps)*1000,'max_surface_clearance_mm':max(gaps)*1000,'max_move_mm':max((a-b).length for a,b in zip(original,new))*1000})
# Preserve the same triangle diagonals on corresponding outer/inner shell surfaces.
# Independent triangulation of warped quads can cut through a 2 mm shell.
import bmesh
paired=[]
for side in ['L','R']:
 for k in range(3):
  o=bpy.data.objects[f'R64_HipFan_{side}{k}'];me=o.data;n=len(me.vertices)//2;bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table();outer=[f for f in bm.faces if all(v.index<n for v in f.verts)];bmesh.ops.triangulate(bm,faces=outer,quad_method='FIXED',ngon_method='EAR_CLIP');bm.verts.index_update()
  edges={tuple(sorted((e.verts[0].index,e.verts[1].index))) for e in bm.edges if all(v.index<n for v in e.verts)}
  for f in list(bm.faces):
   if len(f.verts)!=4 or not all(v.index>=n for v in f.verts):continue
   vs=list(f.verts);choices=[(vs[0],vs[2]),(vs[1],vs[3])];pair=next(((a,b) for a,b in choices if tuple(sorted((a.index-n,b.index-n))) in edges),None)
   if pair:bmesh.ops.connect_verts(bm,verts=list(pair),check_degenerate=True)
  bm.to_mesh(me);bm.free();me.update();paired.append(o.name)
(out/'PairedTriangulation.json').write_text(json.dumps(paired,indent=2))
for o in s.objects:o.hide_render=hidden[o.name]
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R89_FittedHipGilt.blend'));(out/'Changes.json').write_text(json.dumps(records,indent=2));preview('After');print('R89_COMPLETE',records,flush=True)
