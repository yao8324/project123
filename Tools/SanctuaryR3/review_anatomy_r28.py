import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
P=Path(__file__).resolve().parents[2];out=P/'Docs/KnightFidelity20261108/AnatomyRound18';bpy.ops.wm.open_mainfile(filepath=str(P/'Blender/SanctuaryR3/Paladin_R28_Anatomy.blend'))
s=bpy.context.scene;o=bpy.data.objects['R28_ContinuousBlackBody'];me=o.data
# Check the actual saved artifact, including the hand transform regression.
maxedge=max((me.vertices[e.vertices[0]].co-me.vertices[e.vertices[1]].co).length for e in me.edges)
assert maxedge<.15,maxedge
bm=bmesh.new();bm.from_mesh(me);assert all(e.is_manifold for e in bm.edges);bm.free()
report={'saved_file':'Paladin_R28_Anatomy.blend','vertices':len(me.vertices),'longest_base_mesh_edge_m':maxedge,'all_edges_manifold':True,'rigged':False,'unity_replaced':False}
(out/'SavedArtifactCheck.json').write_text(json.dumps(report,indent=2));print('R28_SAVED_ARTIFACT_CHECK',report)
# Source landmarks are reference coordinates, not a fitted runtime skeleton.
col=bpy.data.collections.get('AnatomicalLandmarks')
if col:col.name='SourcePoseLandmarks_NotRuntimeRig';col.hide_viewport=True
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath)
o.location.x=1.6
for x,angle in [(0,math.pi/2),(-1.6,math.pi)]:
 a=o.copy();a.data=o.data;s.collection.objects.link(a);a.location=(x,0,0);a.rotation_euler.z=angle
floor=bpy.data.objects['StudioFloor'];fm=floor.data.materials[0];fm.use_nodes=True;bs=next(n for n in fm.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(.40,.40,.40,1);bs.inputs['Roughness'].default_value=.9
s.camera.location=(0,8,1.1);s.camera.rotation_euler=(Vector((0,0,1.1))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.ortho_scale=5.1
s.render.resolution_x=2100;s.render.resolution_y=1150;s.render.filepath=str(out/'Body_ThreeViews.png');bpy.ops.render.render(write_still=True)
