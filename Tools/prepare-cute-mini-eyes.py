"""Prepare an isolated Blender eye-colour prototype from the shipped Cute Mini FBXs.
Run from the Unity project root. Originals and Unity runtime assets are read-only inputs.
"""
import bpy, math, json, hashlib
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'ArtSource/Characters/CuteMini/EyeColorPrototype'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
texture=bpy.data.images.load(str(ROOT/'Assets/Resources/CuteMini/Textures/Textures_4.png'),check_existing=True)
texture.pack()
def material(name,color):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1)
 m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*color,1)
 m.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.65
 return m
blue=material('EDIT_EyeColor_Blue',(.035,.36,.78));green=material('EDIT_EyeColor_Green',(.08,.47,.21))
pupil=material('Eye_Pupil_Black',(.007,.012,.02));glint=material('Eye_Glint_White',(.96,.98,1))
def import_model(relative):
 previous=set(bpy.data.objects)
 bpy.ops.import_scene.fbx(filepath=str(ROOT/'Assets/Resources/CuteMini/Meshes'/relative))
 return [o for o in bpy.data.objects if o not in previous and o.type=='MESH'][0]
def bind_texture(obj):
 for slot in obj.material_slots:
  m=slot.material
  if not m:continue
  m.use_nodes=True;nodes=m.node_tree.nodes
  for n in nodes:
   if n.type=='TEX_IMAGE':n.image=texture
  bsdf=nodes.get('Principled BSDF')
  if bsdf:bsdf.inputs['Roughness'].default_value=.8

def components(mesh):
 adjacency={v.index:set() for v in mesh.vertices}
 for e in mesh.edges:
  a,b=e.vertices;adjacency[a].add(b);adjacency[b].add(a)
 remaining=set(adjacency);result=[]
 while remaining:
  seed=remaining.pop();comp={seed};stack=[seed]
  while stack:
   for neighbor in adjacency[stack.pop()]:
    if neighbor in remaining:remaining.remove(neighbor);comp.add(neighbor);stack.append(neighbor)
  points=[mesh.vertices[i].co for i in comp]
  lo=Vector(tuple(min(v[a] for v in points) for a in range(3)))
  hi=Vector(tuple(max(v[a] for v in points) for a in range(3)))
  # This prototype supports only the two inspected Usual_01 expressions.
  if .78 < (lo.y+hi.y)/2 < .85 and abs((lo.x+hi.x)/2) > .02:result.append((lo,hi))
 return sorted(result,key=lambda p:p[0].x)

def disc(name,face,center,rx,ry,mat,collection):
 n=40;verts=[tuple(center)]+[(center.x+math.cos(i*math.tau/n)*rx,center.y+math.sin(i*math.tau/n)*ry,center.z) for i in range(n)]
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],[(0,1+i,1+(i+1)%n) for i in range(n)]);mesh.update()
 obj=bpy.data.objects.new(name,mesh);collection.objects.link(obj)
 obj.parent=face;obj.matrix_parent_inverse.identity();obj.data.materials.append(mat)
 obj['Purpose']='Prototype overlay; edit iris material Base Color. Do not edit pupil/glint for iris colour.'
 return obj
report=[];selected=None
for gender,offset,iris in [('Male',-.40,blue),('Female',.40,green)]:
 collection=bpy.data.collections.new(gender+' - editable head');bpy.context.scene.collection.children.link(collection)
 head=import_model('Heads/Head.fbx');face=import_model('Faces/'+gender+'_Emotion_Usual_01.fbx')
 for obj,name in [(head,gender+'_Head'),(face,gender+'_Expression_Usual_01')]:
  obj.name=name
  for c in list(obj.users_collection):c.objects.unlink(obj)
  collection.objects.link(obj);obj.location.x+=offset;bind_texture(obj)
 eyes=components(face.data)
 if len(eyes)!=2:raise RuntimeError('Expected exactly two inspected eye components: '+gender)
 for side,(lo,hi) in zip(['Left','Right'],eyes):
  center=(lo+hi)*.5;center.z=hi.z+.0012
  rx=(hi.x-lo.x)*.5*.74;ry=(hi.y-lo.y)*.5*.74
  obj=disc(gender+'_Eye_'+side+'_IRIS',face,center,rx,ry,iris,collection)
  if selected is None:selected=obj
  center.z+=.0006;disc(gender+'_Eye_'+side+'_PUPIL',face,center,rx*.47,ry*.60,pupil,collection)
  center.z+=.0006;center.x-=rx*.28;center.y+=ry*.32
  disc(gender+'_Eye_'+side+'_GLINT',face,center,min(rx,ry)*.20,min(rx,ry)*.20,glint,collection)
 report.append({'gender':gender,'eyes':len(eyes),'expression':'Usual_01','iris_material':iris.name})

scene=bpy.context.scene
world=bpy.data.worlds.new('Studio World');world.use_nodes=True
world.node_tree.nodes['Background'].inputs[0].default_value=(.075,.12,.19,1)
world.node_tree.nodes['Background'].inputs[1].default_value=.5;scene.world=world
for name,pos,power,size in [('Key',(-2,-3,3),220,3),('Fill',(2,-1,2),120,2),('Rim',(0,1,2.4),180,2)]:
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size
 obj=bpy.data.objects.new(name,data);scene.collection.objects.link(obj);obj.location=pos
 obj.rotation_euler=(Vector((0,0,.85))-obj.location).to_track_quat('-Z','Y').to_euler()
camdata=bpy.data.cameras.new('Preview Camera');camera=bpy.data.objects.new('Preview Camera',camdata);scene.collection.objects.link(camera)
camera.location=(0,-3.2,1.02);camera.rotation_euler=(Vector((0,-.04,.87))-camera.location).to_track_quat('-Z','Y').to_euler();camdata.type='ORTHO';camdata.ortho_scale=1.65;scene.camera=camera
scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.resolution_x=1400;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.view_settings.view_transform='Standard'
text=bpy.data.texts.new('START_HERE')
text.write('EYE COLOUR PROTOTYPE\nOnly the copied Usual_01 heads are changed. Unity assets are untouched.\nSelect an object ending in IRIS. Material Properties > EDIT_EyeColor_* > Base Color.\nMale and female are separate collections. Pupil and glint stay black and white.\nDo not export to the original FBXs. Other facial expressions are NOT yet supported.\nThe full hairstyle source is in cute-characters-mini/Cute_Characters_Mini.blend.\n')
bpy.ops.object.select_all(action='DESELECT');selected.select_set(True);bpy.context.view_layer.objects.active=selected
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   area.spaces.active.region_3d.view_location=(0,0,.87);area.spaces.active.region_3d.view_distance=1.8
   area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
   area.spaces.active.region_3d.view_perspective='ORTHO';area.spaces.active.shading.type='MATERIAL'
  if area.type=='PROPERTIES':area.spaces.active.context='MATERIAL'
scene['PrototypeScope']='Usual_01 male/female only. Not integrated into Unity or network profile.'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CuteMini_EyeColor_Workshop.blend'))
scene.render.filepath=str(OUT/'eye-color-preview.png');bpy.ops.render.render(write_still=True)
(OUT/'verification.json').write_text(json.dumps({'heads':report,'packed_texture':bool(texture.packed_file),'blender':bpy.app.version_string},indent=2))
print('EYE_WORKSHOP_COMPLETE')
