import bpy as b,numpy as np, os
b.ops.wm.read_factory_settings(use_empty=True)
for f in ['alas','TIJERA']:
 b.ops.import_scene.fbx(filepath='C:/Users/Usuario/Documents/projectos/props/render/'+f+'.fbx')
 for o in b.context.selected_objects:
  if o.type!='MESH':continue
  m=o.data
  v=np.array([o.matrix_world@x.co for x in m.vertices])
  print(o.name,len(v),v.min(0),v.max(0),list(m.uv_layers.keys()),list(m.materials.keys()))
  t=np.array([p.loops[:] for p in m.loop_triangles])
  l=np.array([x.vertex_index for x in m.loops])
  u=np.array([x.uv[:] for x in m.uv_layers.active.data])
  print(u.min(0),u.max(0))
  np.savez('Nacar/'+f,v=v,l=l,t=t,u=u,n=np.array([o.matrix_world.to_3x3()@x.normal for x in m.vertices]))
  if f=='alas':print(v[:,:2].round(2),l)
