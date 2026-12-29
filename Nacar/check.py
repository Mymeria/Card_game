import bpy as b,numpy as np, os
b.ops.wm.read_factory_settings(use_empty=True)
for f in ['alas','TIJERA']:
 b.ops.import_scene.fbx(filepath='C:/Users/Usuario/Documents/projectos/props/render/'+f+'.fbx')
 for o in b.context.selected_objects:
  if o.type!='MESH':continue
  m=o.data
  v=np.array([o.matrix_world@x.co for x in m.vertices])
  print(o.name,len(v),v.min(0),v.max(0),list(m.uv_layers.keys()),list(m.materials.keys()))
  if f=='alas':
   for p in m.polygons[:8]: print([(v[m.loops[i].vertex_index].round(3).tolist(),list(m.uv_layers.active.data[i].uv)) for i in p.loop_indices])
