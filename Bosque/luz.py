import bpy as b,os
from mathutils import Vector
s=b.context.scene;c=s.camera;root=os.path.abspath('Bosque')+'/'
for o in s.objects:
 if o.type=='LIGHT':o.hide_render=True
def add(name,x,y,z,w,col,size):
 d=b.data.lights.new(name,'AREA');d.energy=w;d.color=col;d.shape='DISK';d.size=size
 a=b.data.objects.new(name,d);s.collection.objects.link(a)
 a.location=Vector((0,-.5,4))+c.matrix_world.to_quaternion()@Vector((x,y,z))
 a.rotation_euler=(Vector((0,-.5,4))-a.location).to_track_quat('-Z','Y').to_euler()
add('Luna',-3,4,3,335,(.56,.85,1),3)
add('Niebla',-2,2,-2,215,(.22,.9,1),2)
add('Rebote',3,0,3,95,(1,.58,.36),3)
add('Carmesi',.4,.1,1,2,(1,.014,.025),.8)
s.world=b.data.worlds.new('Noche');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.018,.045,.069,1)
frame=c.data.view_frame(scene=s)
b.ops.mesh.primitive_plane_add();o=b.context.object;o.name='Bosque';o.parent=c;o.location=(0,0,-22);o.scale=(abs(frame[0].x/frame[0].z)*22.02,abs(frame[0].y/frame[0].z)*22.02,1)
for key in ['diffuse','shadow','glossy','transmission','volume_scatter']:setattr(o,'visible_'+key,False)
m=b.data.materials.new('Bruma');o.data.materials.append(m);m.use_nodes=True;n=m.node_tree
a=n.nodes.new('ShaderNodeTexImage');a.image=b.data.images.load(root+'Fondo.png');a.location=(-600,200)
e=n.nodes.new('ShaderNodeEmission');e.inputs[1].default_value=.53;e.location=(-200,300)
n.links.new(a.outputs[0],e.inputs[0]);n.links.new(e.outputs[0],n.nodes.get('Material Output').inputs[0])
s.cycles.device='CPU';s.cycles.samples=18;s.cycles.use_denoising=True;s.render.resolution_percentage=100;s.render.filepath=root+'Final.png';s.render.image_settings.file_format='PNG'
s.view_settings.look='AgX - Medium High Contrast'
b.ops.file.pack_all()
b.ops.render.render(write_still=True)
s.render.resolution_percentage=100;s.cycles.samples=64;s.render.filepath='//Final.png'
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=root+'Bosque.blend')

