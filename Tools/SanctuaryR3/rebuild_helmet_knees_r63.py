"""Faceted visor and articulated poleyn pass, based on R62 proportions."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/ArmorRound54';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R62_ReferenceProportions.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];black=bpy.data.materials['R3_Visor_RecessBlack']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.type=='MESH' and ((o.name.startswith('R39_') and not o.name.startswith(('R39_Sabaton','R39_ClosedSole'))) or o.name.startswith(('R05_PointKnee','R05_KneeGold','R05_KneeCenter'))):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
rows=[(1.955,.036,.226,-.045),(1.99,.072,.244,-.075),(2.105,.102,.242,-.115),(2.17,.100,.212,-.12),(2.225,.073,.145,-.09),(2.28,.002,.040,.036)]
def profile(z):
 for a,b in zip(rows,rows[1:]):
  if z<=b[0]:
   t=max(0,min(1,(z-a[0])/(b[0]-a[0])));return [u+(v-u)*t for u,v in zip(a[1:],b[1:])]
 return rows[-1][1:]
def hp(a,z,inset=0):
 w,f,b=profile(z);sn=math.sin(a);cs=math.cos(a)
 # Planar front cheek planes run towards a central beak; rounded rear encloses skull.
 x=(w-inset)*sn
 y=f-(f-.045)*abs(sn)**1.65 if cs>=0 else .045+(.045-b)*cs
 return Vector((x,y-inset if cs>=0 else y+inset,z))
def brow(a):return 2.105+.031*abs(math.sin(a))+.009*max(0,-math.cos(a))
patch('R63_HeadRecess',lambda u,v:hp(u*math.tau,1.958+.318*v,.005),64,32,black,'head',.002,True)
edge=.075
patch('R63_CheekShell',lambda u,v:hp(edge+u*(math.tau-2*edge),(1.955+.067*abs(math.sin(edge+u*(math.tau-2*edge))))*(1-v)+brow(edge+u*(math.tau-2*edge))*v),64,28,ivory,'head',.003,False)
patch('R63_Crown',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+.012)*(1-v)+2.28*v),64,28,ivory,'head',.003,False)
for sg in [-1,1]:
 tube('R63_VisorEdge'+str(sg),[hp(sg*edge,1.958+(brow(sg*edge)-1.958)*i/30)+Vector((0,.001,0)) for i in range(31)],.0018,gold,'head')
 tube('R63_Brow'+str(sg),[hp(sg*(edge+(1.45-edge)*i/40),brow(sg*(edge+(1.45-edge)*i/40))+.012)+Vector((0,.001,0)) for i in range(41)],.002,gold,'head')
 tube('R63_CrownRib'+str(sg),[hp(sg*.9*(1-i/40),2.145+.13*i/40)+Vector((0,.002,0)) for i in range(41)],.002,gold,'head')
tube('R63_Crest',[hp(0,2.122+.155*i/40)+Vector((0,.002,0)) for i in range(41)],.0025,gold,'head')
# Distinct raised knee shell, with tapered top/bottom and a bevel around the border.
for side in ['L','R']:
 bone='lowerleg01.'+side;c=r.data.bones[bone].head_local.copy();cx=c.x;cz=c.z+.015
 outline=[(0,.102),(.047,.047),(.058,-.012),(.032,-.067),(0,-.101),(-.032,-.067),(-.058,-.012),(-.047,.047)]
 vs=[(cx,.226,cz)]+[(cx+x,.193,cz+z) for x,z in outline]+[(cx+x*.86,.202,cz+z*.88) for x,z in outline]
 fs=[]
 for i in range(8):
  j=(i+1)%8;fs.append((0,9+i,9+j));fs.append((1+i,1+j,9+j,9+i))
 mesh('R63_KneeShell_'+side,vs,fs,ivory,bone,.003,False)
 tube('R63_KneeBorder_'+side,[(cx+x,.194,cz+z) for x,z in outline+[outline[0]]],.0024,gold,bone)
 tube('R63_KneeKeel_'+side,[(cx,.195,cz+.102),(cx,.229,cz),(cx,.195,cz-.101)],.0022,gold,bone)
# Fit shell inside surfaces to the continuous skin in rest pose.
body=bpy.data.objects['R28_ContinuousBlackBody'];bpy.context.view_layer.update();ev=body.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh();tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in me.vertices],[list(f.vertices) for f in me.polygons]);ev.to_mesh_clear()
for name in added:
 o=bpy.data.objects[name];bpy.context.view_layer.objects.active=o
 for mod in list(o.modifiers):
  if mod.type!='ARMATURE':bpy.ops.object.modifier_apply(modifier=mod.name)
 clearance=.002 if 'Recess' in name else .016 if o.data.materials[0]==gold else .012
 for v in o.data.vertices:
  p=o.matrix_world@v.co
  for _ in range(4):
   h,n,f,d=tree.find_nearest(p)
   if (p-h).dot(n)>=clearance:break
   p=h+n*(clearance+.0002)
  v.co=o.matrix_world.inverted()@p
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R63_FacetedArmor.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R62_ReferenceProportions.blend','removed':removed,'added':added,'scope':'Local geometry candidate, not promoted; movement clearance pending'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','S01_','S02_')):o.hide_render=True
s.cycles.samples=24;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,pos,center,scale in [('Front',(0,8,1.17),(0,0,1.17),2.7),('Helmet',(.65,4,2.16),(0,.06,2.12),.53),('Knees',(.7,5,.8),(0,.06,.77),.65)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R63_COMPLETE',len(added),len(removed))
