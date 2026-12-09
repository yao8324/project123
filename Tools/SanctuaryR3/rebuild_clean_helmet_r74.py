"""Clean enclosed helmet surfaces and connected shoulder cap widths."""
import bpy,bmesh,math,json,ast
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/HelmetRound65';out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R73_ForgedTorso.blend'))
s=bpy.context.scene;r=bpy.data.objects['Paladin_Anatomy_Rig'];r.data.pose_position='REST';added=[];removed=[]
ivory=bpy.data.materials['R3_Armor_IvoryEnamel'];gold=bpy.data.materials['R3_Wings_AntiqueGold'];black=bpy.data.materials['R3_Visor_RecessBlack']
source=(P/'Tools/SanctuaryR3/refine_helmet_boots_r39.py').read_text()
for node in ast.parse(source).body:
 if isinstance(node,ast.FunctionDef) and node.name in ['mesh','patch','tube']:exec(ast.get_source_segment(source,node))
for o in list(s.objects):
 if o.type=='MESH' and o.name.startswith('R63_') and not o.name.startswith('R63_Knee'):
  removed.append(o.name);bpy.data.objects.remove(o,do_unlink=True)
# Smooth ring envelope enclosing ears and nose, without nearest-point vertex pushes.
rows=[(1.935,.074,.205,-.053),(1.98,.080,.224,-.068),(2.04,.103,.235,-.082),(2.10,.104,.229,-.084),(2.16,.096,.213,-.079),(2.21,.079,.174,-.065),(2.25,.049,.116,-.026),(2.285,.0005,.044,.043)]
def profile(z):
 k=next((i for i in range(len(rows)-1) if z<=rows[i+1][0]),len(rows)-2);a=rows[k];b=rows[k+1];t=max(0,min(1,(z-a[0])/(b[0]-a[0])));p=rows[max(0,k-1)];q=rows[min(len(rows)-1,k+2)];vals=[]
 for j in range(1,4):
  m0=(b[j]-p[j])/(b[0]-p[0]);m1=(q[j]-a[j])/(q[0]-a[0]);h=b[0]-a[0]
  vals.append((2*t**3-3*t*t+1)*a[j]+(t**3-2*t*t+t)*h*m0+(-2*t**3+3*t*t)*b[j]+(t**3-t*t)*h*m1)
 return vals
# Central ridge has flatter cheek planes; the rear skull stays rounded.
def hp(a,z,offset=0):
 w,f,b=profile(z);sn=math.sin(a);cs=math.cos(a);cy=.044
 return Vector(((w+offset)*sn, f-(f-cy)*abs(sn)**3.0+offset*cs if cs>=0 else cy+(cy-b)*cs+offset*cs,z))
def brow(a):return 2.103+.032*abs(math.sin(a))+.015*max(0,-math.cos(a))
def bottom(a):return 1.956+.048*abs(math.sin(a))+.016*max(0,-math.cos(a))
patch('R74_InnerRecess',lambda u,v:hp(u*math.tau,1.94+.339*v,-.005),96,48,black,'head',.002,True)
edge=.055
patch('R74_CheekShell',lambda u,v:hp(edge+(math.tau-2*edge)*u,bottom(edge+(math.tau-2*edge)*u)*(1-v)+brow(edge+(math.tau-2*edge)*u)*v),100,36,ivory,'head',.003,True)
patch('R74_CrownShell',lambda u,v:hp(u*math.tau,(brow(u*math.tau)+.010)*(1-v)+2.285*v),100,44,ivory,'head',.003,True)
for sg in [-1,1]:
 tube('R74_VisorGold_'+str(sg),[hp(sg*edge,1.956+(brow(sg*edge)-1.956)*j/36,.001) for j in range(37)],.0024,gold,'head')
 tube('R74_BrowGold_'+str(sg),[hp(sg*(edge+(1.65-edge)*j/48),brow(sg*(edge+(1.65-edge)*j/48))+.011,.001) for j in range(49)],.0024,gold,'head')
 tube('R74_CheekContour_'+str(sg),[hp(sg*(.65+.26*j/32),2.02+.09*j/32,.002) for j in range(33)],.0015,gold,'head')
 for k in range(3):
  def ornament(u,t):
   q=2*u-1;a=sg*(.10+(.55+.06*k)*t+q*.07*math.sin(math.pi*t));z=2.145+.027*k+.029*t
   return hp(a,z,.002+.003*(1-q*q)*math.sin(math.pi*t))
  patch('R74_CrownLeaf_'+str(sg)+'_'+str(k),ornament,8,24,gold,'head',.0012,True)
tube('R74_CenterCrest',[hp(0,2.115+.169*j/48,.0015) for j in range(49)],.0028,gold,'head')
shoulders=[]
for o in s.objects:
 if o.type=='MESH' and o.name.startswith('R69_Plate_') and '_Top' in o.name:
  for v in o.data.vertices:v.co.y=.015+(v.co.y-.015)*1.55
  shoulders.append(o.name)
# All new geometry stays finite and every deform group resolves to the actual rig.
for name in added:
 o=bpy.data.objects[name];assert all(math.isfinite(c) for v in o.data.vertices for c in v.co);assert all(g.name in r.data.bones for g in o.vertex_groups)
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R74_CleanHelmet.blend'))
(out/'Changes.json').write_text(json.dumps({'source':'Paladin_R73_ForgedTorso.blend','added':added,'removed':removed,'shoulder_caps_widened':shoulders,'scope':'Geometry candidate; pose and runtime verification required. No likeness percentage claimed.'},indent=2))
for o in s.objects:
 if o.type=='MESH' and o.name.startswith(('W01_','W02_','R48','R66_','S01_','S02_')):o.hide_render=True
s.cycles.samples=32;s.render.resolution_x=1000;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.camera.data.type='ORTHO'
for label,pos,center,scale in [('Front',(0,8,1.17),(0,0,1.17),2.7),('Helmet',(.9,4,2.14),(0,.04,2.13),.57),('Shoulders',(1.6,6,1.85),(0,.03,1.8),.90)]:
 s.camera.location=pos;s.camera.rotation_euler=(Vector(center)-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=scale;s.render.filepath=str(out/(label+'.png'));bpy.ops.render.render(write_still=True)
print('R74_COMPLETE',len(added),len(removed),flush=True)
