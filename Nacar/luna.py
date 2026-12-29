import bpy as b,os,math
from mathutils import Matrix as M
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
root=os.path.abspath('Nacar')+'/'
for f in ['alas','TIJERA']:
 b.ops.import_scene.fbx(filepath='C:/Users/Usuario/Documents/projectos/props/render/'+f+'.fbx')
 o=b.context.selected_objects[0]
 m=b.data.materials.new(f);m.use_nodes=True;o.data.materials[0]=m
 nt=m.node_tree;p=nt.nodes.get('Principled BSDF')
 def tex(name,y):
  a=nt.nodes.new('ShaderNodeTexImage');a.location=(-600,y);a.image=b.data.images.load(root+name+'.png');a.image.pack();a.extension='EXTEND';return a
 a=tex('Alas_RGBA' if f=='alas' else 'Obsidiana',300)
 def link(node,socket,target):nt.links.new(node.outputs[socket],p.inputs[target])
 link(a,'Color','Base Color')
 if f=='alas':
  link(a,'Alpha','Alpha');p.inputs['Metallic'].default_value=.23
  o.matrix_world=M.Translation((-1.12,-.55,-.23))@M.Diagonal((.74,-.74,.74,1))@o.matrix_world
  import bmesh
  bm=bmesh.new();bm.from_mesh(o.data)
  bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index>=6],context='VERTS')
  bm.to_mesh(o.data);bm.free()
  other=o.copy();s.collection.objects.link(other);other.matrix_world=M.Rotation(-.094,4,'Z')@M.Diagonal((-.965,1,1,1))@o.matrix_world
  other.location.z-=.015
  m=m.copy();m.name='Colas';nt=m.node_tree;p=nt.nodes.get('Principled BSDF')
  for node in list(nt.nodes):
   if node.type=='TEX_IMAGE':nt.nodes.remove(node)
  a=tex('Colas',300);link(a,'Alpha','Alpha');link(a,'Color','Base Color')
  for lo,hi,kx,ky,side in [(0,568,.00375,.00357,'Izquierda'),(568,1024,.0043,.00412,'Derecha')]:
   mesh=b.data.meshes.new(side)
   verts=[];faces=[];uvs=[]
   for j in range(65):
    y=1536*(1-j/64)
    h=(y-232)*ky
    for i in range(17):
     x=lo+(hi-lo)*i/16
     d=abs(x-568)*kx
     w=d+(.15 if lo else .185)*h
     if lo:w+=.36*(1-math.exp(-max(0,h)*2))-.04*h
     else:w-=.11*(1-math.exp(-max(0,h)*2))
     z=-.36-.12*math.sin(1.6*h+.6*d)+.055*d
     verts.append((w if lo else -w,-.16-h,z))
     uvs.append((x/1024,1-y/1536))
     if j*i:
      k=len(verts)-1
      faces.append((k-18,k-17,k,k-1))
   mesh.from_pydata(verts,[],faces)
   uv=mesh.uv_layers.new()
   for loop in mesh.loops:uv.data[loop.index].uv=uvs[loop.vertex_index]
   mesh.materials.append(m);s.collection.objects.link(b.data.objects.new(side,mesh))
 else:
  o.matrix_world=M.Rotation(.291,4,'Z')@M.Translation((.235,1.05,0))@o.matrix_world
  p.inputs['Metallic'].default_value=.64;p.inputs['Roughness'].default_value=.32
  a=tex('Carmesi',-70);a.image.colorspace_settings.name='Non-Color'
  link(a,'Color','Emission Strength');p.inputs['Emission Color'].default_value=(2.4,.001,.015,1)
b.ops.object.camera_add(location=(0,-.58,14));s.camera=b.context.object;s.camera.data.type='ORTHO';s.camera.data.ortho_scale=10.1
s.world=b.data.worlds.new('Petroleo');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.004,.016,.014,1)
for x,y,power,col in [(-4,4,640,(.8,.93,1)),(4,-1,350,(1,.64,.49))]:
 b.ops.object.light_add(type='AREA',location=(x,y,5));a=b.context.object;a.data.energy=power;a.data.size=5;a.data.color=col
s.view_settings.view_transform='Standard';s.render.engine='CYCLES';s.cycles.samples=8;s.render.resolution_x=1600;s.render.resolution_y=2000;s.render.resolution_percentage=55
s.render.filepath=root+'Luna.png'
b.ops.render.render(write_still=True)
s.render.resolution_percentage=100;s.cycles.samples=64;s.render.filepath='//Render.png'
b.context.preferences.filepaths.save_version=0;b.ops.wm.save_as_mainfile(filepath=root+'Luna.blend')





