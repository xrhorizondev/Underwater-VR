import bpy,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
P=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin');bpy.ops.wm.open_mainfile(filepath=str(P/'Bottlenose_Optimized.blend'));s=bpy.context.scene;obj=next(o for o in s.objects if o.type=='MESH');reduced=obj.data
with bpy.data.libraries.load(str(P/'source/dolphin_006_johnson_animation.blend'),link=False) as (data,loaded):loaded.objects=['Mesh']
original=loaded.objects[0].data
# Vertex group indices are preserved by the reducer; the extra group is never a skin influence.
def topology(m):
 edges={tuple(sorted(e.vertices)):0 for e in m.edges}
 for p in m.polygons:
  for edge in p.edge_keys:edges[tuple(sorted(edge))]+=1
 return {'boundaryEdges':sum(n==1 for n in edges.values()),'nonmanifoldEdges':sum(n>2 for n in edges.values()),'degenerateFaces':sum(p.area<1e-12 for p in m.polygons)}
report={'originalTopology':topology(original),'reducedTopology':topology(reduced),'frames':[]}
for frame in range(1,32):
 meshes=[]
 for data in [original,reduced]:
  obj.data=data;s.frame_set(frame);bpy.context.view_layer.update();ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();verts=[v.co.copy() for v in m.vertices];polys=[list(p.vertices) for p in m.polygons];meshes.append((verts,BVHTree.FromPolygons(verts,polys)));ev.to_mesh_clear()
 a,b=meshes;da=[b[1].find_nearest(v)[3] for v in a[0]];db=[a[1].find_nearest(v)[3] for v in b[0]];report['frames'].append({'frame':frame,'sourceToReducedMax':max(da),'reducedToSourceMax':max(db),'meanSourceToReduced':sum(da)/len(da)})
assert report['reducedTopology']['nonmanifoldEdges']<=report['originalTopology']['nonmanifoldEdges']
assert report['reducedTopology']['boundaryEdges']<=report['originalTopology']['boundaryEdges']
assert report['reducedTopology']['degenerateFaces']==0
report['maxBidirectionalError']=max(max(f['sourceToReducedMax'],f['reducedToSourceMax']) for f in report['frames']);assert report['maxBidirectionalError']<.006
(P/'FullCycleValidation.json').write_text(json.dumps(report,indent=2));print('FULL_CYCLE_PASSED',report['maxBidirectionalError'],report['originalTopology'],report['reducedTopology'])
