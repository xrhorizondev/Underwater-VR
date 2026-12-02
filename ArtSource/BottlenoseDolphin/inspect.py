import bpy,json
from pathlib import Path
p=Path('D:/GIT Project/Underwater-VR/ArtSource/BottlenoseDolphin')
bpy.ops.wm.open_mainfile(filepath=str(p/'source/dolphin_006_johnson_animation.blend'))
s=bpy.context.scene
r={'frames':[s.frame_start,s.frame_end],'fps':s.render.fps,'objects':[],'actions':[(a.name,list(a.frame_range)) for a in bpy.data.actions]}
for o in s.objects:
 d={'name':o.name,'type':o.type,'dimensions':list(o.dimensions),'rotation':list(o.rotation_euler),'scale':list(o.scale)}
 if o.type=='MESH':
  o.data.calc_loop_triangles();d.update(vertices=len(o.data.vertices),triangles=len(o.data.loop_triangles),modifiers=[(m.name,m.type,getattr(m,'levels',None)) for m in o.modifiers],materials=[m.name for m in o.data.materials],shapes=bool(o.data.shape_keys))
 if o.type=='ARMATURE':d['bones']=[b.name for b in o.data.bones]
 r['objects'].append(d)
(p/'Inspection.json').write_text(json.dumps(r,indent=2));print(json.dumps(r))
