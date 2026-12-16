"""Reopen every interchange file and check the geometry, UVs, texture, units and origin."""
from pathlib import Path
import json
import sys
import bpy
import math
from mathutils import Vector

folder=Path(sys.argv[sys.argv.index('--')+1])/'Exports'
specs=json.loads((folder/'Models.json').read_text())
assert len(specs)==len(set(row['name'] for row in specs))==8
for row in specs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path=folder/(row['name']+'.fbx')
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    obj,=bpy.context.scene.objects
    assert obj.type=='MESH' and obj.name==row['name'],obj.name
    mesh=obj.data
    assert len(mesh.materials)==1 and len(mesh.uv_layers)==1
    img,=[n.image for n in mesh.materials[0].node_tree.nodes if n.type=='TEX_IMAGE']
    assert img and list(img.size)==[2048,2048] and Path(bpy.path.abspath(img.filepath)).resolve()==(folder/'KH_ShopProps_BaseColor.png').resolve(), img
    assert all(0<=c<=1 for uv in mesh.uv_layers[0].data for c in uv.uv)
    mesh.calc_loop_triangles()
    assert len(mesh.loop_triangles)==row['triangles']
    assert all(math.isfinite(p.area) and p.area>1e-10 for p in mesh.polygons)
    coords=[obj.matrix_world @ v.co for v in mesh.vertices]
    lo=Vector([min(p[i] for p in coords) for i in range(3)])
    hi=Vector([max(p[i] for p in coords) for i in range(3)])
    assert (hi-lo-Vector(row['metres_XYZ'])).length<.0001,(path,hi-lo)
    center=(lo+hi)/2
    if row['pivot']=='base':
        center.z=lo.z
    assert center.length<.0001 and obj.location.length<.0001,(path,center)
    print('PASS',obj.name,row['triangles'])
print('All eight FBX files passed.')
