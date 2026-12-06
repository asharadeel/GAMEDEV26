"""
generate_models.py
Written by:  Ashar

Builds the low-poly nature props in the Models folder (one folder per model, FBX for Unity).
Every model uses one shared palette texture: Models/Textures/NaturePalette.png.
Each face's UVs sit in the middle of one colour cell, so one material covers everything.

Run (Blender 4.2, no window needed):
    blender -b --python generate_models.py -- [optional preview folder]

Units are metres, pivot is at the bottom centre of each model, exported Y-up for Unity.
To change a model, edit its function below and re-run; it overwrites the FBX files.
"""
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Matrix, Vector, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)                      # the Models folder
TEX_DIR = os.path.join(OUT, "Textures")
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW_DIR = argv[0] if argv else None

# ---------------------------------------------------------------- palette
PALETTE = [
    ("bark", "6B4A2F"), ("bark_dark", "4A3220"), ("wood_light", "C49A6C"), ("wood_plank", "9C6B3F"),
    ("leaf", "5A9A3C"), ("leaf_dark", "3E7A2E"), ("leaf_light", "7DBB4A"), ("pine", "2F6B3E"),
    ("pine_light", "3F8048"), ("birch", "E8E4D8"), ("birch_mark", "3A3A3A"), ("birch_leaf", "9CCB5A"),
    ("rock", "8A8A85"), ("rock_dark", "6A6A66"), ("rock_light", "A8A8A0"), ("moss", "6E8B3D"),
    ("berry", "C0392B"), ("flower_yellow", "F4D03F"), ("flower_pink", "E87DA8"), ("flower_white", "F5F5F0"),
    ("flower_purple", "9B59B6"), ("mush_red", "D0453A"), ("mush_brown", "A0703C"), ("mush_stem", "EDE3C8"),
    ("grass", "6DAA45"), ("grass_dark", "4E8A34"), ("dirt", "7A5A3A"), ("sand", "C9B48A"),
    ("ember", "E67E22"), ("ember_yellow", "F7C948"), ("dead_wood", "8B7D6B"),
]
GRID, CELL = 8, 32
SIZE = GRID * CELL
COL = {n: i for i, (n, _) in enumerate(PALETTE)}
ROCKS = ["rock", "rock_light", "rock_dark"]


def uv_of(name):
    i = COL[name]
    return ((i % GRID + 0.5) / GRID, (i // GRID + 0.5) / GRID)


def build_palette():
    os.makedirs(TEX_DIR, exist_ok=True)
    px = np.full((SIZE, SIZE, 4), 0.5, dtype=np.float32)
    px[..., 3] = 1.0
    for i, (_, h) in enumerate(PALETTE):
        cx, cy = i % GRID, i // GRID
        px[cy * CELL:(cy + 1) * CELL, cx * CELL:(cx + 1) * CELL, :3] = [int(h[k:k + 2], 16) / 255 for k in (0, 2, 4)]
    img = bpy.data.images.new("NaturePalette", SIZE, SIZE, alpha=False)
    img.pixels.foreach_set(px.ravel())
    path = os.path.join(TEX_DIR, "NaturePalette.png")
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    img.filepath = path
    return img


def build_material(img):
    mat = bpy.data.materials.new("NaturePalette")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = 'Closest'
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1.0
    return mat


# ---------------------------------------------------------------- mesh builder
def transform(loc, rot=(0, 0, 0), dir=None):
    R = Euler(rot, 'XYZ').to_matrix().to_4x4()
    if dir is not None:
        R = Vector((0, 0, 1)).rotation_difference(Vector(dir).normalized()).to_matrix().to_4x4() @ R
    return Matrix.Translation(Vector(loc)) @ R


class Model:
    """Collects primitive parts into one bmesh, each part coloured by a palette entry."""

    def __init__(self, seed):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.rng = random.Random(seed)

    def r(self, a, b):
        return self.rng.uniform(a, b)

    def pick(self, options):
        return self.rng.choice(options)

    def _place(self, verts, color, matrix, jitter):
        if jitter:
            for v in verts:
                v.co += Vector((self.r(-1, 1), self.r(-1, 1), self.r(-1, 1))) * jitter
        bmesh.ops.transform(self.bm, matrix=matrix, verts=verts)
        uv = uv_of(color)
        for f in {f for v in verts for f in v.link_faces}:
            for l in f.loops:
                l[self.uv].uv = uv

    def box(self, size, color, loc=(0, 0, 0), rot=(0, 0, 0), jitter=0.0):
        """Box centred on loc."""
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector(size), verts=verts)
        self._place(verts, color, transform(loc, rot), jitter)

    def cyl(self, r1, r2, depth, color, loc=(0, 0, 0), dir=None, rot=(0, 0, 0), seg=6, jitter=0.0):
        """Cylinder/cone starting at loc (its base) and growing along dir (default up)."""
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                      radius1=r1, radius2=r2, depth=depth)['verts']
        bmesh.ops.translate(self.bm, vec=Vector((0, 0, depth / 2)), verts=verts)
        self._place(verts, color, transform(loc, rot, dir), jitter)

    def ico(self, radius, color, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), subdiv=2, jitter=0.0):
        """Icosphere centred on loc (subdiv 1 = 20 faces, 2 = 80 faces)."""
        verts = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=radius)['verts']
        bmesh.ops.scale(self.bm, vec=Vector(scale), verts=verts)
        self._place(verts, color, transform(loc, rot), jitter)


def polar(a, d, z=0.0):
    return (math.cos(a) * d, math.sin(a) * d, z)


# ---------------------------------------------------------------- trees
def tree_oak(m):
    m.cyl(.24, .15, 2.1, 'bark', seg=7, jitter=.015)
    m.cyl(.09, .04, 1.0, 'bark', (0, 0, 1.2), dir=(.8, .3, 1), seg=5)
    m.cyl(.08, .04, .9, 'bark', (0, 0, 1.4), dir=(-.7, -.4, 1), seg=5)
    for loc, r, c in [((0, 0, 2.75), 1.15, 'leaf'), ((.75, .3, 2.4), .8, 'leaf_dark'),
                      ((-.7, -.35, 2.5), .85, 'leaf'), ((.15, -.65, 3.15), .75, 'leaf_light'),
                      ((-.3, .6, 3.05), .75, 'leaf_dark')]:
        m.ico(r, c, loc, jitter=r * .12)


def tree_pine(m):
    m.cyl(.16, .1, 1.4, 'bark', seg=6)
    for i, (z, r, d) in enumerate([(.8, 1.45, 1.6), (1.55, 1.15, 1.35), (2.25, .85, 1.15), (2.9, .55, 1.0)]):
        m.cyl(r, .03, d, 'pine' if i % 2 == 0 else 'pine_light', (0, 0, z),
              rot=(m.r(-.04, .04), m.r(-.04, .04), m.r(0, 6.28)), seg=8)


def tree_birch(m):
    H = 3.6
    m.cyl(.13, .08, H, 'birch', seg=6)
    for _ in range(9):
        z, a = m.r(.25, H - .6), m.r(0, 2 * math.pi)
        m.box((.09, .03, .035), 'birch_mark', polar(a, .13 - .05 * z / H, z), rot=(0, 0, a + math.pi / 2))
    m.cyl(.04, .02, .7, 'birch', (0, 0, 2.4), dir=(.6, .2, 1), seg=4)
    for loc, r, c in [((0, 0, 3.7), .8, 'birch_leaf'), ((.45, .15, 3.2), .6, 'leaf_light'),
                      ((-.35, -.25, 4.15), .55, 'birch_leaf'), ((-.3, .35, 3.3), .5, 'leaf_light')]:
        m.ico(r, c, loc, scale=(1, 1, 1.3), jitter=r * .12)


def tree_dead(m):
    m.cyl(.2, .09, 2.7, 'dead_wood', seg=6, jitter=.015)
    for z, d, l in [(1.3, (.9, .2, .8), .9), (1.75, (-.6, .7, .9), .8),
                    (2.15, (-.3, -.9, 1), .7), (2.45, (.6, -.2, 1.2), .55)]:
        m.cyl(.07, .02, l, 'dead_wood', (0, 0, z), dir=d, seg=5)
    for i in range(4):
        a = i * math.pi / 2 + m.r(-.3, .3)
        m.cyl(.1, .03, .5, 'dead_wood', polar(a, .12, .15), dir=(math.cos(a), math.sin(a), -.35), seg=5)


def tree_stump(m):
    m.cyl(.42, .36, .5, 'bark', seg=8, jitter=.012)
    m.cyl(.34, .34, .03, 'wood_light', (0, 0, .49), seg=8)
    for i in range(5):
        a = i * 2 * math.pi / 5 + m.r(-.3, .3)
        m.cyl(.14, .07, .45, 'bark', polar(a, .28, .18), dir=(math.cos(a), math.sin(a), -.75), seg=5)


def log(m):
    m.cyl(.25, .25, 2.0, 'bark', (-1, 0, .25), dir=(1, 0, 0), seg=8, jitter=.012)
    m.cyl(.21, .21, .03, 'wood_light', (-1.015, 0, .25), dir=(1, 0, 0), seg=8)
    m.cyl(.21, .21, .03, 'wood_light', (.985, 0, .25), dir=(1, 0, 0), seg=8)
    m.cyl(.06, .03, .3, 'bark', (.35, 0, .42), dir=(.3, .3, 1), seg=5)
    m.ico(.14, 'moss', (-.3, .05, .48), scale=(2, 1.2, .4))


# ---------------------------------------------------------------- bushes
def bush_round(m):
    for loc, r, c in [((0, 0, .45), .6, 'leaf'), ((.45, .15, .35), .45, 'leaf_dark'),
                      ((-.4, -.2, .35), .45, 'leaf_light'), ((.05, .42, .3), .4, 'leaf_dark')]:
        m.ico(r, c, loc, jitter=r * .12)


def bush_dotted(m, dot_color, count):
    blobs = [((0, 0, .5), .62, 'leaf_dark'), ((.4, .2, .38), .45, 'leaf'),
             ((-.35, -.25, .38), .45, 'leaf_dark'), ((-.1, .4, .32), .4, 'leaf')]
    for loc, r, c in blobs:
        m.ico(r, c, loc, jitter=r * .1)
    placed = 0
    while placed < count:
        loc, r, _ = blobs[placed % len(blobs)]
        d = Vector((m.r(-1, 1), m.r(-1, 1), m.r(0, 1))).normalized()
        p = Vector(loc) + d * r * .97
        if p.z < .2:
            continue
        m.ico(.055, dot_color, p, subdiv=1)
        placed += 1


def bush_berry(m):
    bush_dotted(m, 'berry', 18)


def bush_flowering(m):
    bush_dotted(m, 'flower_pink', 22)


# ---------------------------------------------------------------- built props
def bench(m):
    for y in (-.16, 0, .16):
        m.box((1.6, .14, .04), 'wood_plank', (0, y, .45), jitter=.004)
    for z in (.66, .84):
        m.box((1.6, .12, .035), 'wood_plank', (0, .285, z), jitter=.004)
    for x in (-.7, .7):
        m.box((.06, .06, .43), 'bark_dark', (x, -.17, .215))       # front leg
        m.box((.06, .06, .92), 'bark_dark', (x, .24, .46))         # back leg / back support
        m.box((.06, .5, .05), 'bark_dark', (x, .03, .405))         # seat support
        m.box((.05, .05, .22), 'bark_dark', (x, -.17, .54))        # arm post
        m.box((.07, .5, .04), 'bark_dark', (x, .0, .66))           # armrest
    m.box((1.4, .04, .04), 'bark_dark', (0, .24, .15))             # back stretcher


def post(m, x, h=1.1, w=.12):
    m.box((w, w, h), 'bark', (x, 0, h / 2), jitter=.005)
    m.cyl(w * .72, .01, .1, 'bark_dark', (x, 0, h), rot=(0, 0, math.pi / 4), seg=4)


def fence_rail(m):
    """2 m segment: one post at x=-1, rails run to x=+1 where the next segment's post goes."""
    post(m, -1.0)
    for z in (.45, .85):
        m.box((2.0, .05, .13), 'wood_plank', (0, .085, z), jitter=.006)


def fence_picket(m):
    post(m, -1.0, h=1.0, w=.1)
    for z in (.3, .7):
        m.box((2.0, .04, .09), 'wood_plank', (0, .065, z))
    for i in range(10):
        x, h = -.9 + i * .2, .85
        m.box((.09, .025, h), 'wood_light', (x, .1, h / 2))
        m.box((.064, .025, .064), 'wood_light', (x, .1, h), rot=(0, math.pi / 4, 0))


def fence_post(m):
    post(m, 0.0)


# ---------------------------------------------------------------- rocks
def rock_boulder(m):
    m.ico(.8, 'rock', (0, 0, .45), scale=(1.25, 1, .75), jitter=.12)
    m.ico(.45, 'rock_dark', (.75, .35, .25), scale=(1, 1.1, .8), jitter=.07)


def rock_small(m):
    m.ico(.3, 'rock', (0, 0, .15), scale=(1.15, 1, .7), jitter=.05)


def rock_mossy(m):
    m.ico(.8, 'rock_dark', (0, 0, .4), scale=(1.1, 1, .8), jitter=.1)
    m.ico(.62, 'moss', (.08, -.05, .86), scale=(1.0, .9, .4), rot=(.15, -.1, 0), jitter=.08)


def rock_pebbles(m):
    for _ in range(8):
        r, a, d = m.r(.07, .16), m.r(0, 6.28), m.r(0, .5)
        m.ico(r, m.pick(ROCKS), polar(a, d, r * .3), scale=(1.2, 1, .6), subdiv=1, jitter=r * .15)


def stepping_stone(m):
    m.cyl(.42, .38, .08, 'rock_light', seg=8, jitter=.035)


# ---------------------------------------------------------------- 2x2 m ground tiles (tile seamlessly)
def tile_cobble(m):
    m.box((2, 2, .06), 'dirt', (0, 0, .03))
    n = 5
    c = 2 / n
    for i in range(n):
        for j in range(n):
            s = c * .82
            m.box((s * m.r(.9, 1), s * m.r(.9, 1), .08), m.pick(ROCKS),
                  (-1 + c * (i + .5) + m.r(-.015, .015), -1 + c * (j + .5) + m.r(-.015, .015), .08),
                  rot=(0, 0, m.r(-.08, .08)), jitter=.02)


def tile_flagstone(m):
    m.box((2, 2, .06), 'dirt', (0, 0, .03))
    for x, y, w, h in [(0, 0, 1.1, .8), (1.1, 0, .9, 1.2), (0, .8, .6, 1.2), (.6, .8, .5, 1.2), (1.1, 1.2, .9, .8)]:
        g = .05
        m.box((w - g, h - g, .07), m.pick(ROCKS), (-1 + x + w / 2, -1 + y + h / 2, .075), jitter=.015)


def tile_path(m):
    m.box((2, 2, .06), 'sand', (0, 0, .03))
    for _ in range(45):
        r = m.r(.05, .12)
        m.ico(r, m.pick(ROCKS), (m.r(-.9, .9), m.r(-.9, .9), .06), scale=(1.2, 1, .45), subdiv=1, jitter=r * .15)


# ---------------------------------------------------------------- small plants
def mushroom(m, loc, s, cap, spots):
    x, y, z = loc
    m.cyl(.055 * s, .045 * s, .25 * s, 'mush_stem', (x, y, z), seg=6)
    m.cyl(.22 * s, .07 * s, .11 * s, cap, (x, y, z + .21 * s), seg=8)
    m.cyl(.07 * s, .02 * s, .03 * s, cap, (x, y, z + .32 * s), seg=8)
    if spots:
        for k in range(5):
            a = k * 2 * math.pi / 5 + m.r(-.2, .2)
            m.ico(.025 * s, 'flower_white', (x + math.cos(a) * .14 * s, y + math.sin(a) * .14 * s, z + .274 * s), subdiv=1)


def mushroom_red(m):
    mushroom(m, (0, 0, 0), 1.0, 'mush_red', True)


def mushroom_cluster(m):
    mushroom(m, (0, 0, 0), .8, 'mush_brown', False)
    mushroom(m, (.24, .08, 0), .55, 'mush_brown', False)
    mushroom(m, (-.1, .22, 0), .45, 'mush_brown', False)


def grass_tuft(m, n=11):
    for _ in range(n):
        a, d, h, t = m.r(0, 6.28), m.r(0, .1), m.r(.25, .45), m.r(.15, .5)
        m.cyl(.03, .003, h, m.pick(['grass', 'grass_dark']), polar(a, d),
              dir=(math.cos(a) * t, math.sin(a) * t, 1), rot=(0, 0, m.r(0, 6.28)), seg=3)


def flower_patch(m):
    grass_tuft(m, 9)
    colors = ['flower_yellow', 'flower_pink', 'flower_white', 'flower_purple']
    for i in range(6):
        a, d, h, t = m.r(0, 6.28), m.r(.03, .15), m.r(.3, .5), m.r(.05, .3)
        base = Vector(polar(a, d))
        dv = Vector((math.cos(a) * t, math.sin(a) * t, 1)).normalized()
        m.cyl(.008, .008, h, 'grass_dark', base, dir=dv, seg=3)
        top, c = base + dv * h, colors[i % 4]
        for k in range(5):
            m.ico(.03, c, top + Vector(polar(k * 2 * math.pi / 5, .035)), scale=(1, 1, .5), subdiv=1)
        m.ico(.025, 'ember' if c == 'flower_yellow' else 'flower_yellow', top + Vector((0, 0, .01)), subdiv=1)


def campfire(m):
    for i in range(9):
        m.ico(.13, m.pick(ROCKS), polar(i * 2 * math.pi / 9, .5, .07), scale=(1.2, 1, .7), subdiv=1, jitter=.025)
    m.cyl(.32, .32, .03, 'bark_dark', seg=9)
    for i in range(5):
        base = Vector(polar(i * 2 * math.pi / 5 + .3, .32))
        dv = Vector((0, 0, .5)) - base
        m.cyl(.055, .04, dv.length, 'bark', base, dir=dv, seg=6)
    m.cyl(.16, .01, .45, 'ember', (0, 0, .03), rot=(0, 0, .4), seg=5)
    m.cyl(.09, .01, .32, 'ember_yellow', (0, 0, .03), rot=(0, 0, 1.1), seg=5)


MODELS = [
    ("Tree_Oak", tree_oak), ("Tree_Pine", tree_pine), ("Tree_Birch", tree_birch), ("Tree_Dead", tree_dead),
    ("Tree_Stump", tree_stump), ("Log", log),
    ("Bush_Round", bush_round), ("Bush_Berry", bush_berry), ("Bush_Flowering", bush_flowering),
    ("Bench_Wood", bench), ("Fence_Rail", fence_rail), ("Fence_Picket", fence_picket), ("Fence_Post", fence_post),
    ("Rock_Boulder", rock_boulder), ("Rock_Small", rock_small), ("Rock_Mossy", rock_mossy),
    ("Rock_Pebbles", rock_pebbles), ("Stepping_Stone", stepping_stone),
    ("RockTile_Cobble", tile_cobble), ("RockTile_Flagstone", tile_flagstone), ("RockTile_Path", tile_path),
    ("Mushroom_Red", mushroom_red), ("Mushroom_Cluster", mushroom_cluster),
    ("Grass_Tuft", grass_tuft), ("Flower_Patch", flower_patch), ("Campfire", campfire),
]


# ---------------------------------------------------------------- export / preview
def export_fbx(obj):
    folder = os.path.join(OUT, obj.name)
    os.makedirs(folder, exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(folder, obj.name + ".fbx"), use_selection=True, object_types={'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False,
        path_mode='RELATIVE', embed_textures=False)


def setup_preview():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'TEXTURE'
    sc.render.resolution_x = sc.render.resolution_y = 256
    if sc.world is None:
        sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.82, 0.87, 0.92)
    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def render_preview(obj, cam, path):
    bpy.context.view_layer.update()
    bb = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn, mx = Vector(map(min, zip(*bb))), Vector(map(max, zip(*bb)))
    center, radius = (mn + mx) / 2, (mx - mn).length / 2
    dist = radius / math.sin(cam.data.angle / 2) * 1.02
    cam.location = center + Vector((1.0, -1.3, 0.8)).normalized() * dist
    cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.clip_end = dist * 4
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def contact_sheet(paths, out_path, cols=6, cell=256):
    rows = math.ceil(len(paths) / cols)
    sheet = np.ones((rows * cell, cols * cell, 4), dtype=np.float32)
    for i, p in enumerate(paths):
        img = bpy.data.images.load(p)
        arr = np.array(img.pixels[:], dtype=np.float32).reshape(cell, cell, 4)
        r, c = divmod(i, cols)
        y0 = (rows - 1 - r) * cell
        sheet[y0:y0 + cell, c * cell:(c + 1) * cell] = arr
    out = bpy.data.images.new("Sheet", cols * cell, rows * cell, alpha=False)
    out.pixels.foreach_set(sheet.ravel())
    out.filepath_raw, out.file_format = out_path, 'PNG'
    out.save()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = build_material(build_palette())
    cam = setup_preview() if PREVIEW_DIR else None
    previews = []
    for idx, (name, fn) in enumerate(MODELS):
        m = Model(seed=1000 + idx)
        fn(m)
        mesh = bpy.data.meshes.new(name)
        m.bm.to_mesh(mesh)
        m.bm.free()
        mesh.materials.append(mat)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        export_fbx(obj)
        if cam:
            p = os.path.join(PREVIEW_DIR, f"{idx:02d}_{name}.png")
            render_preview(obj, cam, p)
            previews.append(p)
        print(f"MODEL {name}: {len(mesh.polygons)} faces")
        bpy.data.objects.remove(obj)
        bpy.data.meshes.remove(mesh)
    if previews:
        contact_sheet(previews, os.path.join(PREVIEW_DIR, "_contact_sheet.png"))


main()
