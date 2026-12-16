"""Studio photos of M2 cabinet bodies. Preview lighting is never saved into the game file."""
import sys
from math import radians
from pathlib import Path

import bpy
from mathutils import Vector

output = Path(sys.argv[sys.argv.index('--')+1]).resolve()
output.mkdir(exist_ok=True, parents=True)
sc = bpy.data.scenes.new('Cold cases • studio')
bpy.context.window.scene = sc
sc.render.engine = 'CYCLES'
sc.cycles.samples = 12
sc.cycles.max_bounces = 4
sc.cycles.use_denoising = True
sc.cycles.use_adaptive_sampling = True
sc.render.resolution_percentage = 100
sc.render.resolution_x = 1500
sc.render.resolution_y = 1000
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGB'
sc.view_settings.view_transform = 'AgX'
sc.view_settings.look = 'AgX - Medium High Contrast'
sc.world = bpy.data.worlds.new('Studio grey')
sc.world.color = (.26, .30, .33)


def add(name, data):
    o = bpy.data.objects.new(name, data)
    sc.collection.objects.link(o)
    return o


def aim(obj, target):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat('-Z', 'Y').to_euler()


def light(name, pos, target, power, size, color, height):
    data = bpy.data.lights.new(name, 'AREA')
    data.energy, data.shape, data.size, data.size_y, data.color = power, 'RECTANGLE', size, height, color
    o = add(name, data)
    o.location = pos
    aim(o, target)


def preview_material(name, glowing):
    source = bpy.data.materials[name]
    img = next(n.image for n in source.node_tree.nodes if n.label == 'Original printed colour')
    m = bpy.data.materials.new('Studio ' + name)
    m.use_nodes = True
    shader = m.node_tree.nodes.get('Principled BSDF')
    tex = m.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = img
    m.node_tree.links.new(tex.outputs['Color'], shader.inputs['Base Color'])
    shader.inputs['Roughness'].default_value = .32
    shader.inputs['Metallic'].default_value = .1
    if glowing:
        m.node_tree.links.new(tex.outputs['Color'], shader.inputs['Emission Color'])
        shader.inputs['Emission Strength'].default_value = 2.3
    return m


ceramic, lamp = preview_material('Ceramic', False), preview_material('Lamp', True)
cases = []
for index, name in enumerate(('Module_Retail_Chiller', 'Module_Retail_Freezer')):
    obj = add(name + ' studio', bpy.data.objects[name].data.copy())
    obj.data.materials[0], obj.data.materials[1] = ceramic, lamp
    obj.location.x = (-1.16, 1.16)[index]
    obj.rotation_euler.z = radians(-17)
    cases.append(obj)
    # The game drives the lamps at runtime. These softboxes reveal the interior in studio.
    for sign in (-1, 1):
        pos = Vector((sign*.746, -.504, 1.165))
        target = Vector((0, .3, 1.24))
        for point in (pos, target):
            point.rotate(obj.rotation_euler)
            point += obj.location
        light(name+str(sign), pos, target, 14, .044, (.68, .865, 1), 1.83)

floor = bpy.data.meshes.new('Floor')
floor.from_pydata([(-99, -99, 0), (99, -99, 0), (99, 99, 0), (-99, 99, 0)], [], [(0, 1, 2, 3)])
ground = add('Floor', floor)
mat = bpy.data.materials.new('Graphite')
mat.diffuse_color = (.106, .126, .141, 1)
floor.materials.append(mat)
light('Key', (-3.6,-3.9,5.9), (0,0,1.2), 490, 4.4, (1,.94,.86), 3.8)
light('Fill', (4.8,-3,4.6), (.7,0,1.4), 315, 2.2, (.74,.86,1), 3.3)
light('Rim', (.4,2.9,4.8), (0,0,1.7), 610, 5, (.77,.88,1), 1.6)
camera = add('Studio camera', bpy.data.cameras.new('Camera'))
sc.camera = camera
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 5.52
camera.location = (0, -10.7, 3.32)
aim(camera, (0,-.04,1.26))
sc.render.filepath = str(output/'Cold cases.png')
bpy.ops.render.render(write_still=True, scene=sc.name)
