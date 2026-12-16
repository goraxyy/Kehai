"""Refine a copy of the private M2 full-store master with the existing two atlas slots.

Run this through Blender on the original M2 file. See README.md for paths and checks.
"""
import math
import runpy
import sys
from pathlib import Path

import bmesh
import bpy

STEEL, PALE, RIM, DARK, INDIGO, BLACK = (0, 0), (18, 7), (11, 12), (6, 2), (17, 3), (6, 12)
ICE, MINT, AMBER, WHITE, TEAL = (3, 1), (13, 12), (16, 0), (2, 0), (15, 4)
NAMES = ('Module_Retail_Chiller', 'Module_Retail_Freezer')


class Detail:
    """Add geometry to the existing module, using centres of swatches in Finishes.png."""

    def __init__(self, obj):
        self.obj = obj
        self.mesh = bmesh.new()
        self.mesh.from_mesh(obj.data)
        self.uv = self.mesh.loops.layers.uv.active
        assert [m.name for m in obj.data.materials] == ['Ceramic', 'Lamp']
        assert obj.get('Kehai export role') == 'Module'
        assert not obj.get('Cold case revision'), 'Use the original master as input'
        # Reserve 3 mm of the exterior skin for a flush service hatch. Set back the
        # upper fascia only, leaving the door opening and every support untouched.
        for v in self.mesh.verts:
            x, y, z = v.co
            # The original cabinet side and canopy overlap on the same top plane.
            # Lower only the side caps and tuck the canopy under the service cover.
            if z > 2.599 and (abs(y + .5941) < .0001 or abs(y + .5821) < .0001
                              or y > .582):
                v.co.z -= .003
            if abs(abs(x) - .899) < .0001 and z > 2.27:
                v.co.x = math.copysign(.896, x)
            if abs(x) > .8999:
                v.co.x = math.copysign(.897, x)
            if y < -.72 and z > 2.27:
                v.co.y += .016

    def face(self, points, swatch, lamp=False):
        f = self.mesh.faces.new([self.mesh.verts.new(v) for v in points])
        f.material_index = int(lamp)
        u, v = swatch
        for loop in f.loops:
            loop[self.uv].uv = ((u + .5) * 20 / 512, 1 - (v + .5) * 20 / 512)

    def front(self, x, y, z, w, h, color, lamp=False):
        self.face([(x+i*w/2, y, z+j*h/2) for i, j in
                   ((-1, -1), (1, -1), (1, 1), (-1, 1))], color, lamp)

    def block(self, x, y, z, w, d, h, color, chamfer=0):
        a, b, c = w/2, h/2, chamfer
        outline = [(-a, -b), (a, -b), (a, b), (-a, b)]
        if c:
            outline = [(-a+c, -b), (a-c, -b), (a, -b+c), (a, b-c),
                       (a-c, b), (-a+c, b), (-a, b-c), (-a, -b+c)]
        front = [(x+i, y-d/2, z+j) for i, j in outline]
        back = [(i, y+d/2, j) for i, _, j in front]
        self.face(front, color)
        self.face(back[::-1], color)
        for i in range(len(front)):
            self.face([front[i-1], back[i-1], back[i], front[i]], color)

    def disc(self, x, y, z, r, color, sides=16, hole=0, lamp=False):
        def circle(radius):
            return [(x + radius*math.cos(i*math.tau/sides), y,
                     z + radius*math.sin(i*math.tau/sides)) for i in range(sides)]
        outer = circle(r)
        if hole:
            inner = circle(hole)
            for i in range(sides):
                self.face([outer[i-1], outer[i], inner[i], inner[i-1]], color, lamp)
        else:
            self.face(outer, color, lamp)

    def stroke(self, x, y, z, length, width, angle, color):
        a, b = math.cos(angle), math.sin(angle)
        self.face([(x + a*i*length/2 - b*j*width/2, y, z + b*i*length/2 + a*j*width/2)
                   for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], color)

    def fan(self, x, z, r):
        # Layered front-facing guards over a shallow duct. The cabinet rear is opaque.
        self.disc(x, .492, z, r, RIM, 32)
        self.disc(x, .491, z, r*.94, BLACK, 32)
        for n in range(5):
            a = n*math.tau/5
            blade = [(x+r*p*math.cos(a+t), .489, z+r*p*math.sin(a+t))
                     for p, t in ((.15, .08), (.69, -.04), (.88, .12), (.91, .54),
                                  (.76, .62), (.44, .44), (.16, .57))]
            self.face(blade, DARK)
        for scale in (.41, .61, .81, .95):
            self.disc(x, .487, z, scale*r, STEEL, 24, scale*r-.003)
        for a in (math.pi/4, -math.pi/4):
            self.stroke(x, .486, z, 1.93*r, .006, a, STEEL)
        self.disc(x, .485, z, r*.23, RIM)
        self.disc(x, .484, z, r*.15, DARK)

    def display(self, frozen):
        # A seven-segment thermostat and three tactile controls in the fascia.
        self.block(.532, -.722, 2.421, .332, .012, .133, RIM, .012)
        self.block(.532, -.729, 2.421, .315, .004, .116, BLACK, .01)
        self.front(.473, -.732, 2.422, .174, .080, DARK)
        symbols = {'-': 'g', '1': 'bc', '8': 'abcdefg', '3': 'abcdg', '0': 'abcdef'}
        lit = ICE if frozen else AMBER
        for pos, digit in enumerate('-18' if frozen else ' 03'):
            x = .415 + pos*.042
            for code, dx, dz in [('a', 0, 2), ('b', 1, 1), ('c', 1, -1), ('d', 0, -2),
                                 ('e', -1, -1), ('f', -1, 1), ('g', 0, 0)]:
                if code in symbols.get(digit, ''):
                    self.front(x+dx*.013, -.733, 2.421+dz*.014,
                               .023 if not dx else .004, .004 if not dx else .023, lit, True)
        self.disc(.534, -.733, 2.446, .008, lit, 8, .005, True)
        for x, c in ((.59, RIM), (.627, RIM), (.664, TEAL)):
            self.disc(x, -.732, 2.418, .014, c, 10)
            self.front(x, -.733, 2.418, .014, .002, WHITE)
        self.front(.59, -.7335, 2.418, .002, .014, WHITE)
        self.disc(.664, -.733, 2.45, .005, MINT, 8, lamp=True)
        # A droplet and a snowflake are visible without relying on a text texture.
        if frozen:
            for i in range(3):
                a = i*math.pi/3
                self.stroke(.774, -.72, 2.423, .123, .007, a, ICE)
                for sign in (-1, 1):
                    for turn in (-1, 1):
                        dx = sign*.04*math.cos(a) + turn*.008*math.sin(a)
                        dz = sign*.04*math.sin(a) - turn*.008*math.cos(a)
                        self.stroke(.774+dx, -.721, 2.423+dz, .026, .006,
                                    a+turn*sign*math.pi/4, ICE)
        else:
            self.disc(.774, -.72, 2.408, .037, WHITE)
            self.face([(.74, -.721, 2.42), (.808, -.721, 2.42), (.774, -.721, 2.479)], WHITE)
            self.stroke(.755, -.722, 2.395, .018, .005, -.93, TEAL)

    def side_panels(self, frozen):
        for sign in (-1, 1):
            def panel(depth, y, z, width, height, swatch):
                corners = [(sign*depth, y+i*width/2, z+j*height/2)
                           for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
                self.face(corners[::sign], swatch)
            panel(.8975, 0, 2.266, 1.155, .008, BLACK)
            panel(.8975, .06, 2.426, .894, .245, BLACK)
            panel(.898, .06, 2.426, .885, .235, DARK if frozen else STEEL)
            for n in range(5):
                panel(.899, .128, 2.354+n*.036, .627, .016, BLACK)
                panel(.900, .128, 2.363+n*.036, .628, .005, RIM)
            for y in (-.353, .473):
                for z in (2.33, 2.52):
                    panel(.899, y, z, .013, .013, BLACK)
            panel(.8975, -.532, 1.177, .013, 2.109, RIM)
            panel(.8975, 0, .117, 1.16, .045, BLACK)
            panel(.898, 0, .127, 1.16, .009, RIM)
            # Factory identification plate with a small abstract barcode.
            panel(.8975, .343, .327, .228, .146, STEEL)
            panel(.898, .343, .365, .211, .045, PALE)
            panel(.898, .343, .298, .211, .066, WHITE)
            for i, width in enumerate((2, 6, 4, 8, 2, 5, 3, 3, 7, 4, 2, 5, 8, 4, 3, 7, 2)):
                panel(.899, .248+i*.011, .298, width*.001, .049, DARK)

    def build(self, frozen):
        self.display(frozen)
        self.side_panels(frozen)
        trim = INDIGO if frozen else TEAL
        # A recessed split grille with folded return lips and screw heads.
        self.block(-.23, -.722, 2.429, 1.123, .012, .17, DARK, .012)
        for x in (-.5, .04):
            self.front(x, -.7285, 2.429, .524, .143, BLACK)
            for n in range(6):
                z = 2.37 + .0235*n
                self.face([(x-.258, -.734, z), (x+.258, -.734, z),
                           (x+.258, -.729, z+.009), (x-.258, -.729, z+.009)], RIM)
                self.front(x, -.7345, z, .516, .003, STEEL)
        for x in (-.78, .32):
            for z in (2.36, 2.498):
                self.disc(x, -.729, z, .006, STEEL, 8)
        # Diffuser at the canopy, two guarded evaporator fans, and slotted rails.
        self.block(0, .505, 1.959, 1.534, .026, .404, RIM if frozen else STEEL, .026)
        self.block(0, .499, 1.959, 1.507, .017, .379, DARK if frozen else PALE, .02)
        for sign in (-1, 1):
            self.fan(sign*.407, 1.958, .157)
            for n in range(6):
                self.front(sign*.657, .489, 1.878+n*.032, .125, .013, RIM)
            for y in (-.329, .34):
                for i in range(29):
                    z = .231+.066*i
                    pts = [(sign*.792, y+dy, z+dz) for dy, dz in
                           ((-.007, -.012), (.007, -.012), (.007, .012), (-.007, .012))]
                    self.face(pts[::-sign], BLACK)
            self.block(sign*.848, -.605, 1.172, .062, .004, 2.136, BLACK, .008)
            self.block(sign*.843, -.607, 1.172, .009, .002, 2.114, RIM)
        self.block(0, -.513, 2.186, 1.584, .046, .032, DARK, .005)
        self.front(0, -.537, 2.186, 1.512, .017, ICE, True)
        for floor in (.4175, .9675, 1.5175):
            # These are blank price channels. Existing stock and labels stay in Unity.
            self.front(0, -.5215, floor-.018, 1.482, .021, trim)
            self.block(0, -.522, floor-.003, 1.501, .006, .007, STEEL)
            for sign in (-1, 1):
                self.block(sign*.74, -.519, floor-.023, .023, .017, .045, RIM, .004)
                for y in (-.329, .34):
                    self.block(sign*.751, y, floor-.053, .09, .058, .024, RIM)
                    self.block(sign*.784, y, floor-.076, .019, .041, .051, STEEL)
        # Bumper and floor return grille stay behind the original door sweep.
        self.block(0, -.54, .126, 1.57, .007, .07, DARK, .007)
        for x in (-.525, 0, .525):
            self.front(x, -.544, .125, .503, .05, BLACK)
            for z in (.111, .125, .139):
                self.front(x, -.545, z, .494, .004, RIM)
        self.front(0, -.735, .053, 1.731, .009, RIM)
        self.mesh.normal_update()
        self.mesh.to_mesh(self.obj.data)
        self.mesh.free()
        self.obj.data.update()
        self.obj['Cold case revision'] = 2
        self.obj.data.calc_loop_triangles()
        assert len(self.obj.data.loop_triangles) <= 8000
        assert all(f.area > 1e-9 for f in self.obj.data.polygons)
        vertices = [v.co for v in self.obj.data.vertices]
        for axis, lo, hi in ((0, -.9, .9), (1, -.735, .595), (2, 0, 2.6)):
            assert abs(min(v[axis] for v in vertices)-lo) < .0001
            assert abs(max(v[axis] for v in vertices)-hi) < .0001
        print(self.obj.name, len(self.obj.data.loop_triangles), 'triangles')


def main():
    source = Path(bpy.data.filepath)
    target = Path(sys.argv[sys.argv.index('--')+1]).resolve()
    if target.exists():
        raise FileExistsError(f'Choose a new revision folder: {target}')
    kit = source.parent / 'Transfer Kit'
    exporter = kit / 'export_market.py'
    if not exporter.is_file():
        raise FileNotFoundError(exporter)
    for name in NAMES:
        Detail(bpy.data.objects[name]).build(name.endswith('Freezer'))
    bpy.context.view_layer.update()
    target.mkdir(parents=True)
    saved = target / 'Kehai - Roadside Market Full Store - Cold Cases 02.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(saved), compress=True)
    sys.argv = [str(exporter), '--', str(target / 'Exchange-full-store')]
    runpy.run_path(str(exporter), run_name='__main__')


if __name__ == '__main__':
    main()
