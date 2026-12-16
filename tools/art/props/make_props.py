"""Generate the private review collection and one metre-scale FBX per prop, in Blender."""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from surfaces import region

ROOT = Path(sys.argv[sys.argv.index('--')+1]).resolve()
OUT = ROOT / 'Exports'
SRC = ROOT / 'Source'
REVIEW = ROOT / 'Review'
for folder in (SRC, REVIEW):
    folder.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
mat = bpy.data.materials.new('KH_ShopProps_Matte')
mat.use_nodes = True
tree = mat.node_tree
shader = tree.nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value = .56
tex = tree.nodes.new('ShaderNodeTexImage')
tex.image = bpy.data.images.load(str(OUT / 'KH_ShopProps_BaseColor.png'))
tex.location=(-450,190)
tree.links.new(tex.outputs[0],shader.inputs['Base Color'])
groups = {}
items = {}
records = []


def rounded(x,y,w,d,r,n=3):
    # Counterclockwise, starting just below the back right corner.
    r = min(r,w*.4999,d*.4999)
    if r <= 0:
        return [(x+w*i/2,y+d*j/2) for i,j in ((1,1),(-1,1),(-1,-1),(1,-1))]
    out=[]
    for k,(i,j) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        for step in range(n+1):
            a=(k+step/n)*math.pi/2
            out.append((x+i*(w/2-r)+r*math.cos(a),y+j*(d/2-r)+r*math.sin(a)))
    return out


class Model:
    def __init__(self, name):
        self.name='KH_'+name+'_01'
        self.verts=[]
        self.polys=[]
        self.uvs=[]

    def face(self, points, key, uv=None):
        start=len(self.verts)
        points=list(points)
        self.verts.extend(points)
        self.polys.append(tuple(range(start,len(self.verts))))
        if uv is None:
            if len(points)==4:
                uv=[(0,0),(1,0),(1,1),(0,1)]
            else:
                xs,ys,_=zip(*points)
                uv=[((x-min(xs))/(max(xs)-min(xs)), (y-min(ys))/(max(ys)-min(ys))) for x,y,z in points]
        x,y,w,h=region(key)
        self.uvs.extend([((x+u*w)/2048,1-(y+(1-v)*h)/2048) for u,v in uv])

    def bridge(self, lower, upper, key):
        assert len(lower)==len(upper)
        for j in range(len(lower)):
            self.face([lower[j-1],lower[j],upper[j],upper[j-1]],key)

    def shell(self, x,y,profile, bottom=None, top=None, n=3):
        prev=None
        for z,w,d,r,key in profile:
            ring=[(a,b,z) for a,b in rounded(x,y,w,d,r,n)]
            if prev is not None:
                self.bridge(prev,ring,key)
            elif bottom:
                self.face(reversed(ring),bottom)
            prev=ring
        if top:
            self.face(prev,top)

    def box(self,x,y,z,w,d,h,key,r=0,bevel=0,n=2):
        # Corner radius and the narrower edge break are independently controllable.
        b=min(bevel,h*.4,r*.85)
        levels=[(z-h/2,w-2*b,d-2*b,r-b,key)]
        if b:
            levels.extend([(z-h/2+b,w,d,r,key),(z+h/2-b,w,d,r,key)])
        levels.append((z+h/2,w-2*b,d-2*b,r-b,key))
        self.shell(x,y,levels,key,key,n)

    def label(self,x,y,z,w,h,key,side=False):
        self.face([(x if side else x+i*w/2, y+i*w/2 if side else y,z+j*h/2)
                   for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))],key)

    def slat(self,x,y,z,w,d,h,tilt,axis,key):
        # Tilt about a scored fold in the board. The thin edge is exposed fibre.
        c,s=math.cos(tilt),math.sin(tilt)
        def point(i,j,k):
            a,b,t=i*w/2,j*d/2,k*h/2
            if axis=='x':
                return x+a,y+c*b-s*t,z+s*b+c*t
            return x+c*a+s*t,y+b,z-s*a+c*t
        rings=[[point(i,j,k) for i,j in ((1,1),(-1,1),(-1,-1),(1,-1))] for k in (-1,1)]
        self.bridge(*rings,'flute')
        self.face(reversed(rings[0]),'inner')
        self.face(rings[1],key)

    def finish(self,group,pivot,at):
        mesh=bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts,[],self.polys)
        assert not mesh.validate(),self.name
        mesh.update()
        uv=mesh.uv_layers.new(name='UVMap')
        assert len(uv.data)==len(self.uvs)
        for loop,coords in zip(uv.data,self.uvs):
            loop.uv=coords
        # Join touching points within each face island while retaining hard edges and UV seams.
        import bmesh
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.000002)
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        assert all(p.area>1e-10 for p in mesh.polygons),self.name
        low=Vector([min(v.co[i] for v in mesh.vertices) for i in range(3)])
        high=Vector([max(v.co[i] for v in mesh.vertices) for i in range(3)])
        center=(low+high)/2
        if pivot=='base':
            center.z=low.z
        for v in mesh.vertices:
            v.co-=center
        mesh.update()
        obj=bpy.data.objects.new(self.name,mesh)
        if group not in groups:
            groups[group]=bpy.data.collections.new(group)
            scene.collection.children.link(groups[group])
        groups[group].objects.link(obj)
        mesh.materials.append(mat)
        obj['Pivot']=pivot
        obj['Units']='metres'
        mesh.calc_loop_triangles()
        count=len(mesh.loop_triangles)
        assert count<4500 and all(v>0 for v in high-low), (self.name,count)
        records.append(dict(name=self.name,metres_XYZ=[round(v,5) for v in high-low],pivot=pivot,triangles=count))
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        bpy.ops.export_scene.fbx(filepath=str(OUT/(self.name+'.fbx')),use_selection=True,
            object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,
            use_mesh_modifiers=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
            path_mode='RELATIVE',use_triangles=True,bake_anim=False)
        obj.location=(at[0],at[1],center.z)
        obj.rotation_euler.z=math.radians(at[2])
        items[self.name]=obj


def waste(kind, name, at):
    public = kind=='public'
    w=.70 if public else .50
    a=w/2
    m=Model('Waste_'+name)
    b=m.box
    # Recessed kick plate, gasket, rolled shell, open hopper and liner.
    b(0,0,.032,w-.065,.54,.064,'base',.025,.006)
    b(0,0,.066,w-.022,.58,.015,'pewter',.035,.003)
    if kind=='paper':
        opening=(.378,.088,.03)
    elif kind=='plastic':
        opening=(.225,.225,.1124)
    else:
        opening=(w-.144,.37,.055)
    ow,od,orr=opening
    m.shell(0,0,[
        (.068,w-.012,.584,.034,'cream'),(.078,w-.004,.592,.035,'cream'),
        (.925,w-.004,.592,.035,'cream'),(.935,w-.012,.584,.032,'cream'),
        (.935,w,.600,.043,'seam'),(.947,w,.600,.043,'seam'),
        (.947,w-.004,.596,.042,kind),(.997,w,.600,.043,kind),
        (1.026,w-.008,.592,.042,kind),(1.04,w-.036,.564,.04,'edge'),
        (1.04,ow+.036,od+.036,orr+.018,'steel'),(1.034,ow+.018,od+.018,orr+.009,kind),
        (1.026,ow,od,orr,kind),(.993,ow,od,orr,'base'),
        (.962,ow+.008,od+.008,orr+.004,'liner'),(.805,ow+.01,od+.01,orr+.005,'hole')],
        'base','hole',n=5)
    # Front door seam, flush lock, two hinges, louvres and enamel wayfinding.
    b(0,-.296,.50,w-.078,.009,.79,'seam',.003)
    b(0,-.301,.50,w-.087,.009,.779,'porcelain',.004,.001)
    sign=.403 if public else .361
    m.label(0,-.3065,.711,sign,sign*320/496,kind+'_mark')
    b(0,-.307,.488,w-.15,.003,.009,kind)
    for z in (.235,.747):
        b(-a+.042,-.305,z,.022,.019,.072,'pewter',.005,.002)
        b(-a+.042,-.315,z,.011,.004,.043,'edge')
    b(a-.089,-.307,.424,.045,.008,.061,'steel',.003)
    b(a-.089,-.312,.424,.027,.006,.027,'seam',.003)
    b(a-.089,-.316,.424,.004,.003,.018,'edge')
    if public:
        for z in (.285,.410):
            b(.208,-.324,z,.022,.048,.023,'pewter',.006,.002)
        b(.208,-.341,.348,.031,.018,.165,'steel',.008,.003)
    for z in (.159,.184,.209):
        b(0,-.306,z,w*.46,.003,.009,'shadow')
        b(0,-.309,z+.005,w*.46,.006,.005,'cream')
    for side in (-1,1):
        for y in (-.184,.184):
            b(side*(a-.002),y,.488,.004,.022,.727,'paperedge')
    m.finish('01   Waste stations','base',at)


def carton(opened,at):
    m=Model('Stock_Carton_'+('Open' if opened else 'Sealed'))
    b=m.box
    w,d,h=.56,.374,.334
    # The box has a real cavity, short flaps and scored top seams.
    m.shell(0,0,[(0,w-.006,d-.006,.006,'kraft'),(.005,w,d,.006,'kraft'),
                 (h,w,d,.006,'kraft'),(h,w-.011,d-.011,.003,'flute'),
                 (.009,w-.011,d-.011,.003,'inner')],'inner','inner',n=2)
    if opened:
        for s in (-1,1):
            tilt=math.radians(36 if s==1 else 21)
            length=.132
            m.slat(0,s*(d/2+length*math.cos(tilt)/2-.002),h+length*math.sin(tilt)/2,
                   w-.012,length,.0045,s*tilt,'x','kraft')
            tilt=math.radians(64 if s==1 else 76)
            length=.125
            m.slat(s*(w/2+length*math.cos(tilt)/2-.003),0,h+length*math.sin(tilt)/2,
                   length,d-.016,.0045,-s*tilt,'y','kraft')
        for off in (-.089,.089):
            b(0,off,.011,w-.021,.175,.004,'kraft')
    else:
        for s in (-1,1):
            b(0,s*.093,h+.001,w-.004,.184,.004,'kraft',.001)
        b(0,0,h+.0036,w,.056,.0012,'tape')
        b(0,0,h+.0044,w-.002,.002,.0005,'sealtape')
        for s in (-1,1):
            b(s*.2801,0,h-.05,.001,.056,.106,'tape')
            b(s*.202,0,h+.0045,.014,d,.0014,'tide')
            b(s*.202,0,h/2,.014,d+.002,h,'tide')
    m.label(-.035,-d/2-.0015,.17,.218,.141,'dispatch')
    m.label(.2811,-.096,.162,.132,.092,'handling',True)
    for x in (-.244,.244):
        for z in (.021,.038):
            b(x,-d/2-.0006,z,.038,.001,.005,'ink')
    m.finish('02   Receiving','centre',at)


def insulated(at):
    m=Model('Stock_ColdBox')
    b=m.box
    b(0,0,.116,.605,.392,.232,'foam',.024,.008)
    b(0,0,.229,.604,.392,.009,'shadow',.018,.003)
    b(0,0,.253,.614,.400,.041,'porcelain',.021,.007)
    b(0,0,.275,.561,.346,.010,'foam',.018,.004)
    for s in (-1,1):
        b(s*.214,0,.139,.019,.403,.278,'ice',.002)
        b(s*.214,0,.280,.019,.378,.002,'ice')
        b(0,s*.197,.19,.385,.005,.008,'ice')
        b(s*.304,0,.17,.006,.153,.038,'paperedge')
        b(s*.307,0,.16,.004,.136,.022,'pewter')
    m.label(0,-.197,.109,.211,.136,'cold_chain')
    m.finish('02   Receiving','centre',at)


def crate(at):
    m=Model('Stock_ReturnCrate')
    b=m.box
    b(0,0,.021,.572,.371,.042,'pine',.015,.003)
    b(0,0,.048,.595,.396,.032,'tide',.014,.004)
    for s in (-1,1):
        for v in (-1,1):
            b(s*.277,v*.176,.164,.041,.04,.249,'tide',.007,.003)
        for z in (.104,.162,.22):
            b(0,s*.184,z,.565,.017,.04,'tide')
        for z in (.082,.142,.193):
            b(s*.283,0,z,.016,.374,.035,'tide')
        for x in (-.23,-.172,-.115,-.057,0,.057,.115,.172,.23):
            b(x,s*.191,.17,.012,.014,.215,'jade')
        for y in (-.125,-.065,0,.065,.125):
            b(s*.29,y,.124,.014,.012,.168,'jade')
        for v in (-1,1):
            b(s*.282,v*.133,.239,.02,.085,.063,'tide')
        b(s*.285,0,.27,.027,.202,.015,'pine',.004,.002)
    m.shell(0,0,[(.268,.597,.397,.017,'tide'),(.272,.6,.40,.018,'jade'),
        (.293,.60,.4,.018,'tide'),(.30,.59,.39,.017,'jade'),
        (.30,.543,.343,.014,'jade'),(.294,.535,.335,.012,'tide'),
        (.268,.535,.335,.012,'pine'),(.268,.597,.397,.017,'pine')],n=2)
    b(0,-.199,.166,.225,.006,.145,'pine')
    m.label(0,-.203,.166,.207,.1335,'crate_id')
    m.finish('02   Receiving','centre',at)


waste('public','PublicBin',(-1.13,.23,8))
waste('general','GeneralBin',(-.475,.25,0))
waste('paper','PaperBin',(.06,.25,0))
waste('plastic','PlasticBin',(.595,.25,0))
carton(False,(1.24,.23,-12))
carton(True,(1.21,-.43,-9))
insulated((.328,-.46,-7))
crate((-.525,-.48,7))
# Place a second instance of the sealed carton on the first, for the review scene only.
twin=items['KH_Stock_Carton_Sealed_01'].copy()
twin.name='Review only | second carton'
groups['02   Receiving'].objects.link(twin)
twin.location.z+=twin.dimensions.z+.0003
twin.rotation_euler.z+=math.radians(5)
twin.location.x+=.025
(OUT/'Models.json').write_text(json.dumps(records,indent=2)+'\n')
tex.image.pack()
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'KH_ShopProps_01.blend'),compress=True)
print(json.dumps(records,indent=2))
