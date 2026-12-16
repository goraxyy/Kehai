"""Studio views of the delivered geometry. Camera and lights live only in memory."""
from pathlib import Path
import sys
import bpy
from mathutils import Vector

args=sys.argv[sys.argv.index('--')+1:]
folder=Path(args[0])/'Review'
draft=args[1]=='draft'
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=4 if draft else 18
scene.cycles.max_bounces=3
scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.render.resolution_x=1024 if draft else 1920
scene.render.resolution_y=610 if draft else 1136
scene.render.image_settings.file_format='PNG'
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('Soft light')
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.40,.48,.55,1)
world.node_tree.nodes.get('Background').inputs[1].default_value=.44
scene.world=world
bpy.ops.mesh.primitive_plane_add(size=80,location=(0,0,-.0005))
floor=bpy.context.object
floor.name='Preview floor'
mat=bpy.data.materials.new('Studio floor')
mat.diffuse_color=(.12,.147,.155,1)
floor.data.materials.append(mat)


def aim(o,t):
    o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()


def light(name,pos,size,power,color):
    data=bpy.data.lights.new(name,'AREA')
    data.shape='DISK'
    data.energy=power
    data.size=size
    data.color=color
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=pos
    aim(obj,(0,0,.35))


light('Broad window',(-2.7,-3.3,4.6),3.5,395,(1,.91,.77))
light('Cool fill',(3.3,-1.1,2.5),2.7,170,(.75,.88,1))
light('Overhead strip',(-.5,2.6,3.9),2.4,470,(.85,.97,1))
cam=bpy.data.objects.new('Review',bpy.data.cameras.new('Review'))
scene.collection.objects.link(cam)
cam.data.lens=64
scene.camera=cam


def photo(title,location,target):
    cam.location=location
    aim(cam,target)
    scene.render.filepath=str(folder/(title+'.png'))
    bpy.ops.render.render(write_still=True)


if args[1]=='cards':
    # One clean silhouette per model, so search results can be identified visually.
    scene.render.resolution_x=scene.render.resolution_y=520
    scene.cycles.samples=7
    cam.data.type='ORTHO'
    models=[o for o in scene.objects if o.type=='MESH' and o!=floor]
    for model in models:
        model.hide_render=True
    for model in models:
        if not model.name.startswith('KH_'):
            continue
        model.hide_render=False
        model.rotation_euler.z=0
        center=sum((Vector(v) for v in model.bound_box),Vector())/8
        target=model.location+center
        cam.data.ortho_scale=max(model.dimensions)*1.48
        photo('Items/'+model.name,target+Vector((1.8,-3.7,2.2)),target)
        model.hide_render=True
elif draft:
    photo('Draft',(2.5,-5.52,2.92),(.07,0,.48))
else:
    photo('Receiving and recycling',(2.5,-5.52,2.92),(.07,0,.48))
    bpy.data.collections['02   Receiving'].hide_render=True
    photo('Waste stations',(1.38,-4.55,2.61),(-.30,.24,.53))
    bpy.data.collections['02   Receiving'].hide_render=False
    bpy.data.collections['01   Waste stations'].hide_render=True
    photo('Stockroom',(2.13,-3.84,2.23),(.39,-.12,.24))
