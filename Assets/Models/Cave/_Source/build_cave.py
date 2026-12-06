"""
build_cave.py
Written by:  Ashar

Builds the Hub cave models (Assets/Models/Cave, one folder per model, FBX for Unity), the reusable
models it uses (furniture, stalls, wall torch, level portal) into Assets/Models/General, and the level keys into
Assets/Models/Keys.
Style rules: MODELS.md. Every model uses one palette texture: Cave/Textures/CavePalette.png.

Run (Blender 4.2, no window needed):
    blender -b --python Assets/Models/Cave/_Source/build_cave.py

The cave outline is the hub diagram: a head chamber at the top with three tunnels (Level 1, 2, 3),
a big middle chamber made of two lobes (stalls on both sides), and a corridor down to the bedroom.
It is a smooth union of circles and capsules (CIRCLES, CAPSULES below), in Unity metres (x right, z forward).
"""
import bpy, bmesh, math, os, random
import numpy as np
from mathutils import Matrix, Vector, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)                      # the Cave folder
GENERAL_OUT = os.path.join(os.path.dirname(OUT), "General")   # reusable models (furniture, stalls, torch, portal)
KEYS_OUT = os.path.join(os.path.dirname(OUT), "Keys")         # the level keys

# ---------------------------------------------------------------- palette (first 31 match Nature's)
PALETTE = [
    ("bark", "6B4A2F"), ("bark_dark", "4A3220"), ("wood_light", "C49A6C"), ("wood_plank", "9C6B3F"),
    ("leaf", "5A9A3C"), ("leaf_dark", "3E7A2E"), ("leaf_light", "7DBB4A"), ("pine", "2F6B3E"),
    ("pine_light", "3F8048"), ("birch", "E8E4D8"), ("birch_mark", "3A3A3A"), ("birch_leaf", "9CCB5A"),
    ("rock", "8A8A85"), ("rock_dark", "6A6A66"), ("rock_light", "A8A8A0"), ("moss", "6E8B3D"),
    ("berry", "C0392B"), ("flower_yellow", "F4D03F"), ("flower_pink", "E87DA8"), ("flower_white", "F5F5F0"),
    ("flower_purple", "9B59B6"), ("mush_red", "D0453A"), ("mush_brown", "A0703C"), ("mush_stem", "EDE3C8"),
    ("grass", "6DAA45"), ("grass_dark", "4E8A34"), ("dirt", "7A5A3A"), ("sand", "C9B48A"),
    ("ember", "E67E22"), ("ember_yellow", "F7C948"), ("dead_wood", "8B7D6B"),
    # cave
    ("cave_floor", "5C4433"), ("cave_floor_dark", "463427"), ("cave_floor_light", "6E523F"),
    ("cave_wall", "84573A"), ("cave_wall_dark", "5B3B29"), ("cave_wall_light", "A8744C"), ("cave_rim", "3A2A21"),
    # cloth, metal, glow
    ("cloth_red", "B83A3A"), ("cloth_cream", "EDE0C4"), ("cloth_blue", "3A6EA5"), ("cloth_green", "4F8A4B"),
    ("cloth_purple", "5B3A8C"), ("cloth_purple_dark", "3E2766"), ("metal", "8E9399"), ("metal_dark", "4A4D52"),
    ("gold", "E3B341"), ("coal", "2A2522"), ("glow_orange", "FF8A2A"), ("crystal_cyan", "6FE3F0"),
    ("crystal_purple", "B07CF0"), ("skin", "E0B08A"), ("hair_grey", "BFBFBF"), ("leather", "7B4A2A"),
    ("leather_dark", "5A3520"), ("apron", "3F3A35"), ("bed_blue", "4B6FA8"), ("pillow", "F2EFE6"),
    ("rug_red", "9E3B32"), ("rug_gold", "C9A045"), ("paper", "E8DDC0"), ("potion_green", "5FD068"),
    ("stone", "8C8378"), ("black", "1E1E1E"),
]
GRID, CELL = 8, 32
SIZE = GRID * CELL
COL = {n: i for i, (n, _) in enumerate(PALETTE)}
assert len(PALETTE) <= GRID * GRID


def uv_of(name):
    i = COL[name]
    return ((i % GRID + 0.5) / GRID, (i // GRID + 0.5) / GRID)


def build_palette(folder, name):
    tex_dir = os.path.join(folder, "Textures")
    os.makedirs(tex_dir, exist_ok=True)
    px = np.full((SIZE, SIZE, 4), 0.5, dtype=np.float32)
    px[..., 3] = 1.0
    for i, (_, h) in enumerate(PALETTE):
        cx, cy = i % GRID, i // GRID
        px[cy * CELL:(cy + 1) * CELL, cx * CELL:(cx + 1) * CELL, :3] = [int(h[k:k + 2], 16) / 255 for k in (0, 2, 4)]
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=False)
    img.pixels.foreach_set(px.ravel())
    path = os.path.join(tex_dir, name + ".png")
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    img.filepath = path
    return img


def build_material(img):
    mat = bpy.data.materials.new("Palette")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = 'Closest'
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1.0
    return mat


# ---------------------------------------------------------------- mesh builder (same as Nature's)
def transform(loc, rot=(0, 0, 0), dir=None):
    R = Euler(rot, 'XYZ').to_matrix().to_4x4()
    if dir is not None:
        R = Vector((0, 0, 1)).rotation_difference(Vector(dir).normalized()).to_matrix().to_4x4() @ R
    return Matrix.Translation(Vector(loc)) @ R


class Model:
    """Collects primitive parts into one bmesh, each part coloured by a palette entry.
    Blender axes: front of the model faces -Y (becomes +Z in Unity), Z is up."""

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
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector(size), verts=verts)
        self._place(verts, color, transform(loc, rot), jitter)

    def cyl(self, r1, r2, depth, color, loc=(0, 0, 0), dir=None, rot=(0, 0, 0), seg=6, jitter=0.0):
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg,
                                      radius1=r1, radius2=r2, depth=depth)['verts']
        bmesh.ops.translate(self.bm, vec=Vector((0, 0, depth / 2)), verts=verts)
        self._place(verts, color, transform(loc, rot, dir), jitter)

    def ico(self, radius, color, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), subdiv=2, jitter=0.0):
        verts = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=radius)['verts']
        bmesh.ops.scale(self.bm, vec=Vector(scale), verts=verts)
        self._place(verts, color, transform(loc, rot), jitter)


def polar(a, d, z=0.0):
    return (math.cos(a) * d, math.sin(a) * d, z)


# ---------------------------------------------------------------- cave outline (Unity metres: x right, z forward)
CIRCLES = [            # (x, z, radius): the main cave, melted together
    (2.5, 27.0, 12.5),     # head chamber (the pathways to the levels start here)
    (1.0, 14.0, 10.0),     # neck joining the head to the body
    (-8.5, 0.0, 16.5),     # left lobe (Shop, Inventory, Welcome)
    (9.5, -8.0, 15.0),     # right lobe (Blacksmith, Skill Tree)
]
BLEND = 3.0            # how much the main cave's shapes melt into each other


def _path(angle_deg, start=11.0, length=16.0, radius=3.3):
    """The straight first part of a level pathway, leaving the head chamber at angle_deg (0 = +z, 90 = +x)."""
    a = math.radians(angle_deg)
    d = (math.sin(a), math.cos(a))
    ax, az = 2.5 + d[0] * start, 27.0 + d[1] * start
    return (ax, az, ax + d[0] * length, az + d[1] * length, radius)


def _bend(path, angle_deg, length=30.0, radius=2.9):
    """Where the pathway carries on after its straight part: turns to angle_deg and goes on into the dark."""
    a = math.radians(angle_deg)
    ax, az = path[2], path[3]
    return (ax, az, ax + math.sin(a) * length, az + math.cos(a) * length, radius)


# Separate rooms, joined to the main cave with a crisp doorway instead of melting into it
PATHS = [_path(-23.6), _path(23.6), _path(85.4)]          # Level 1 (top left), 2 (top right), 3 (right)
BENDS = [_bend(PATHS[0], -58.6), _bend(PATHS[1], 58.6), _bend(PATHS[2], 120.4)]   # each one turns away out of sight
PORTAL_IN = 7.0        # how far into its pathway each portal stands
DARK_FROM, DARK_TO = 9.0, 21.0                            # the pathway fades to black between these distances (black before the bend ends)
CORRIDOR = (-0.5, -19.0, -1.0, -33.5, 3.0)                # down to the bedroom
BEDROOM = (-1.0, -43.0, 10.0)                             # round room: centre x, z, radius
ROOM_BLEND = 1.0
WALL_H = 10.5


def _capsule(x, z, ax, az, bx, bz, r):
    px, pz, dx, dz = x - ax, z - az, bx - ax, bz - az
    h = max(0.0, min(1.0, (px * dx + pz * dz) / (dx * dx + dz * dz)))
    return math.hypot(px - dx * h, pz - dz * h) - r


def _smin(a, b, k):
    h = max(k - abs(a - b), 0.0) / k
    return min(a, b) - h * h * k * 0.25


def sdf(x, z):
    """Distance from (x, z) to the cave wall in Unity metres: negative inside, positive outside."""
    ds = [math.hypot(x - cx, z - cz) - r for cx, cz, r in CIRCLES]
    m = min(ds)
    d = m - BLEND * math.log(sum(math.exp(-(v - m) / BLEND) for v in ds))
    for p in PATHS + BENDS + [CORRIDOR]:
        d = _smin(d, _capsule(x, z, *p), ROOM_BLEND)
    return _smin(d, math.hypot(x - BEDROOM[0], z - BEDROOM[1]) - BEDROOM[2], ROOM_BLEND)


def darkness(x, z):
    """0 in the lit cave, rising to 1 towards the far end of each level pathway."""
    out = 0.0
    for path, bend in zip(PATHS, BENDS):
        before = 0.0
        for ax, az, bx, bz, r in (path, bend):
            dx, dz = bx - ax, bz - az
            L = math.hypot(dx, dz)
            t = ((x - ax) * dx + (z - az) * dz) / L
            side = abs((x - ax) * dz - (z - az) * dx) / L
            if side < r + 3.0 and (before == 0.0 or t > -r):
                out = max(out, min(1.0, max(0.0, (before + t - DARK_FROM) / (DARK_TO - DARK_FROM))))
            before += L
    return out


def dark_colour(colour, k):
    """The colour to use at darkness k."""
    return colour if k < 0.2 else 'cave_rim' if k < 0.45 else 'coal' if k < 0.7 else 'black'


def grad(x, z, e=0.05):
    g = Vector((sdf(x + e, z) - sdf(x - e, z), sdf(x, z + e) - sdf(x, z - e)))
    return g.normalized()


def to_level(x, z, level, steps=6):
    """Moves (x, z) along the wall normal until sdf == level."""
    for _ in range(steps):
        d = sdf(x, z) - level
        g = grad(x, z)
        x, z = x - g.x * d, z - g.y * d
    return x, z


# Unity (x, z) -> Blender (-x, -z): the FBX export turns Blender -Y into Unity +Z
def u2b(x, z, y=0.0):
    return Vector((-x, -z, y))


def smooth_noise(n, rng, passes=2):
    a = [rng.uniform(-1, 1) for _ in range(n)]
    for _ in range(passes):
        a = [(a[i - 1] + 2 * a[i] + a[(i + 1) % n]) / 4 for i in range(n)]
    m = max(abs(v) for v in a) or 1.0
    return [v / m for v in a]


# ---------------------------------------------------------------- cave shell
def build_floor(rng, cell=1.0, skirt=0.3):
    """Grid of floor cells inside the outline, edge snapped to just under the walls. Returns (bmesh, boundary loop)."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    xs = np.arange(-45, 64 + cell, cell)
    zs = np.arange(-60, 76 + cell, cell)
    verts = {}

    def vert(i, j):
        if (i, j) not in verts:
            verts[(i, j)] = bm.verts.new(u2b(xs[i], zs[j]))
        return verts[(i, j)]

    for i in range(len(xs) - 1):
        for j in range(len(zs) - 1):
            if sdf(xs[i] + cell / 2, zs[j] + cell / 2) < skirt:
                a, b, c, d = vert(i, j), vert(i + 1, j), vert(i + 1, j + 1), vert(i, j + 1)
                f = bm.faces.new((a, b, c, d))
                f.normal_update()
                if f.normal.z < 0:
                    f.normal_flip()
    bm.verts.ensure_lookup_table()
    # boundary loop (ordered)
    bedges = [e for e in bm.edges if e.is_boundary]
    adj = {}
    for e in bedges:
        for v in e.verts:
            adj.setdefault(v, []).append(e)
    used, loops = set(), []
    for e0 in bedges:
        if e0 in used:
            continue
        loop, e, v = [], e0, e0.verts[0]
        while True:
            used.add(e)
            loop.append(v)
            v = e.other_vert(v)
            nxt = [x for x in adj[v] if x not in used]
            if not nxt:
                break
            e = nxt[0]
        loops.append(loop)
    loop = max(loops, key=len)
    # snap the floor edge out to just under the walls
    for v in {v for e in bedges for v in e.verts}:
        x, z = to_level(-v.co.x, -v.co.y, skirt)
        v.co = u2b(x, z)
    outline = [(-v.co.x, -v.co.y) for v in loop]     # Unity coords, before triangulating
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for f in bm.faces:
        c = rng.choice(['cave_floor'] * 5 + ['cave_floor_dark', 'cave_floor_light'])
        mid = f.calc_center_median()
        x, z = -mid.x, -mid.y
        patch = math.sin(x * 0.31 + 1.3) * math.sin(z * 0.27 + 0.7) + 0.45 * math.sin(x * 0.7 + z * 0.55)
        if sdf(x, z) > -1.6:
            c = 'cave_floor_dark' if c != 'cave_floor_light' else 'cave_wall_dark'   # darker by the walls
        elif patch > 0.75:
            c = 'cave_floor_light' if c != 'cave_floor_dark' else 'cave_floor'       # worn, lighter patches
        elif patch < -0.8:
            c = 'cave_floor_dark' if c != 'cave_floor_light' else 'dirt'
        c = dark_colour(c, darkness(x, z))                 # level pathways fade to black
        for l in f.loops:
            l[uv].uv = uv_of(c)
    return bm, outline


def wall_contour(outline, spacing=1.5):
    """Points on the wall line (sdf == 0) every `spacing` metres, anticlockwise seen from above (Unity)."""
    pts = [Vector(to_level(x, z, 0.0)) for x, z in outline]
    seg = [(pts[i] - pts[i - 1]).length for i in range(len(pts))]
    total = sum(seg)
    n = max(8, int(total / spacing))
    out, acc, i = [], 0.0, 0
    cum = np.cumsum([0.0] + [(pts[(k + 1) % len(pts)] - pts[k]).length for k in range(len(pts))])
    for k in range(n):
        t = k * total / n
        while cum[i + 1] < t:
            i += 1
        a, b = pts[i], pts[(i + 1) % len(pts)]
        f = (t - cum[i]) / max(1e-6, cum[i + 1] - cum[i])
        p = a.lerp(b, f)
        out.append(Vector(to_level(p.x, p.y, 0.0, steps=3)))
    area = sum(out[k - 1].x * out[k].y - out[k].x * out[k - 1].y for k in range(len(out)))
    if area > 0:            # Unity x/z is left-handed seen from above, keep one direction for all
        out.reverse()
    return out


class Wall:
    """Rocky wall around the contour: rings of points pushed in/out along the wall normal.
    It rises straight for the first few metres, then leans in towards the top like the start of a roof,
    with a lip on top and a wide rock slope down the outside."""
    # ring: (offset out from the wall line, height). Negative offset = into the cave.
    INNER = 7          # faces between rings 0..7 face into the cave
    TOP = 9            # faces 7..8 are the lip on top, the rest face out
    BANDS = ['cave_wall_dark', 'cave_wall', 'cave_wall_light', 'cave_wall', 'dirt', 'cave_wall_light', 'cave_wall']

    def __init__(self, contour, rng):
        self.p = contour
        n = len(contour)
        self.n = [grad(q.x, q.y) for q in contour]
        a1, a2, a3, a4 = (smooth_noise(n, rng, 1) for _ in range(4))
        b1, b2, b3, b4, b5 = (smooth_noise(n, rng, 1) for _ in range(5))
        self.band = smooth_noise(n, rng, 2)              # bends the colour bands up and down
        H = WALL_H
        self.rings = []
        for i in range(n):
            # narrow places (pathways, corridor) lean in less, so the walls don't close over them
            q, nn = contour[i], self.n[i]
            room = max(-sdf(q.x - nn.x * s, q.y - nn.y * s) for s in np.arange(0.5, 14.0, 0.5))
            lean = max(0.2, min(1.0, (room - 1.5) / 5.0))
            rings = [
                (0.0, -0.05),
                (-0.25 + 0.45 * a1[i], 2.0),             # torches hang on this part, keep it as it is
                (-0.6 + 0.5 * a2[i], 4.0),
                (-0.3 + 0.55 * b1[i], 5.5 + 0.3 * b2[i]),
                (-0.75 + 0.6 * b2[i], 6.9 + 0.3 * b3[i]),
                (-1.1 + 0.55 * b3[i], 8.1 + 0.3 * b4[i]),
                (-1.6 + 0.5 * b4[i], 9.2 + 0.3 * b5[i]),
                (-2.1 + 0.6 * b5[i], H + 0.4 * a4[i]),   # leans in: the start of the roof
                (-0.9 + 0.5 * b1[i], H + 0.7 + 0.5 * a3[i]),
                (1.6 + 0.6 * a2[i], H + 1.0 + 0.4 * b2[i]),
                (4.8 + 0.8 * a1[i], H * 0.5 + 0.8 * b3[i]),
                (7.0 + 0.8 * b4[i], -0.05),
            ]
            self.rings.append([(off * lean if 3 <= k <= 8 and off < 0 else off, h)
                               for k, (off, h) in enumerate(rings)])

    def point(self, i, k):
        off, h = self.rings[i][k]
        q = self.p[i] + self.n[i] * off
        return u2b(q.x, q.y, h)


def build_wall_piece(wall, idxs, rng):
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    nr = len(wall.rings[0])
    rings = [[bm.verts.new(wall.point(i, k)) for i in idxs] for k in range(nr)]
    for k in range(nr - 1):
        for j in range(len(idxs) - 1):
            f = bm.faces.new((rings[k][j], rings[k][j + 1], rings[k + 1][j + 1], rings[k + 1][j]))
            f.normal_update()
            nu = (wall.n[idxs[j]] + wall.n[idxs[j + 1]]).normalized()
            out = Vector((-nu.x, -nu.y, 0.0))            # outward, Blender axes
            want = -out if k < Wall.INNER else (Vector((0, 0, 1)) if k < Wall.TOP else out)
            if f.normal.dot(want) < 0:
                f.normal_flip()
            if k < Wall.INNER:
                # rock layers: colour bands by height, bent up and down along the wall, a few odd stones
                h = f.calc_center_median().z + 1.2 * wall.band[idxs[j]]
                colour = Wall.BANDS[max(0, min(len(Wall.BANDS) - 1, int(h / 1.6)))]
                roll = rng.random()
                if k == 0:
                    colour = 'cave_wall_dark' if roll < 0.7 else 'cave_rim'   # dark, damp foot of the wall
                elif roll < 0.1:
                    colour = 'cave_wall_dark'
            elif k < Wall.TOP:
                colour = rng.choice(['cave_rim', 'cave_wall_dark', 'cave_wall_dark'])
            else:
                colour = rng.choice(['cave_wall_dark', 'cave_rim'])
            mid = f.calc_center_median()
            colour = dark_colour(colour, darkness(-mid.x, -mid.y))   # level pathways fade to black
            for l in f.loops:
                l[uv].uv = uv_of(colour)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    centre = sum((wall.point(i, 0) for i in idxs), Vector()) / len(idxs)
    centre.z = 0
    bmesh.ops.translate(bm, vec=-centre, verts=bm.verts[:])
    return bm, centre


def mesh_object(name, bm, mat, parent=None, location=(0, 0, 0)):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = location
    if parent:
        obj.parent = parent
    return obj


def build_shell(mat, rng):
    """Cave_Shell: Floor + Walls (an empty holding Wall_00, Wall_01 ... so WallHider can hide each piece)."""
    floor_bm, outline = build_floor(rng)
    contour = wall_contour(outline)
    wall = Wall(contour, rng)
    root = bpy.data.objects.new("Cave_Shell", None)
    bpy.context.scene.collection.objects.link(root)
    mesh_object("Floor", floor_bm, mat, root)
    walls = bpy.data.objects.new("Walls", None)
    bpy.context.scene.collection.objects.link(walls)
    walls.parent = root
    n, per = len(contour), 6
    for p, s in enumerate(range(0, n, per)):
        idxs = [(s + j) % n for j in range(per + 1)]
        bm, centre = build_wall_piece(wall, idxs, rng)
        mesh_object(f"Wall_{p:02d}", bm, mat, walls, centre)
    return root


# ---------------------------------------------------------------- stalls
# Footprint about 4 m wide (x) and 2.2 m deep (y), front (customer side) at -Y, origin on the floor in the middle.
CANOPY_ANGLE = math.atan2(0.42, 2.6)


def canopy_z(y):
    """Height of the canopy's top at depth y."""
    return 2.82 + y * math.tan(CANOPY_ANGLE) + 0.04


def stall_frame(m, c1, c2, shelves=True, post='wood_plank', frame='bark_dark'):
    m.box((3.8, 0.8, 1.0), 'wood_plank', (0, -0.6, 0.5), jitter=0.01)          # counter
    m.box((4.0, 0.95, 0.08), 'wood_light', (0, -0.6, 1.04))                    # counter top
    for x in (-1.3, 0.0, 1.3):
        m.box((0.06, 0.02, 0.9), frame, (x, -1.01, 0.5))
    m.box((3.6, 0.06, 2.3), 'wood_plank', (0, 1.03, 1.15))                     # back panel
    if shelves:
        for z in (1.2, 1.8):
            m.box((3.6, 0.45, 0.06), 'wood_light', (0, 0.8, z))
    for x in (-1.9, 1.9):
        m.box((0.14, 0.14, 2.62), post, (x, -1.0, 1.31))
        m.box((0.14, 0.14, 3.02), post, (x, 1.0, 1.51))
    n, w = 6, 4.3 / 6
    for i in range(n):
        x = -2.15 + w * (i + 0.5)
        c = c1 if i % 2 == 0 else c2
        m.box((w, 2.6, 0.06), c, (x, 0, 2.82), rot=(CANOPY_ANGLE, 0, 0))
        m.box((w * 0.96, 0.04, 0.32), c, (x, -1.29, 2.47))                     # flaps along the front
    # sign board on two short posts above the canopy front
    for x in (-1.0, 1.0):
        m.box((0.08, 0.08, 0.5), frame, (x, -1.17, 2.85))
    m.box((2.7, 0.08, 0.8), 'wood_plank', (0, -1.2, 3.35))
    for z in (2.95, 3.75):
        m.box((2.84, 0.1, 0.07), frame, (0, -1.2, z))
    for x in (-1.385, 1.385):
        m.box((0.07, 0.1, 0.8), frame, (x, -1.2, 3.35))


def stall_market(m):
    stall_frame(m, 'cloth_red', 'cloth_cream')
    for cx, fruit in [(-1.1, ['berry', 'berry', 'leaf_light']), (0.1, ['ember', 'ember_yellow', 'ember']), (1.2, ['leaf_light', 'berry', 'flower_yellow'])]:
        m.box((0.7, 0.5, 0.25), 'wood_light', (cx, -0.6, 1.2))
        for k in range(7):
            m.ico(0.075, fruit[k % 3], (cx + m.r(-0.25, 0.25), -0.6 + m.r(-0.15, 0.15), 1.36 + m.r(0, 0.04)), subdiv=1)
    for x in (2.35, 2.75):                                                     # sacks
        m.ico(0.32, 'sand', (x, -0.8 + (x - 2.35), 0.38), scale=(1, 1, 1.3), jitter=0.03)
        m.cyl(0.08, 0.05, 0.12, 'leather', (x, -0.8 + (x - 2.35), 0.78), seg=5)
    m.cyl(0.36, 0.36, 0.95, 'wood_plank', (-2.45, -0.5, 0), seg=8)            # barrel
    for z in (0.15, 0.8):
        m.cyl(0.375, 0.375, 0.06, 'metal_dark', (-2.45, -0.5, z), seg=8)
    for k in range(6):                                                         # loaves and jars on the shelves
        m.ico(0.12, 'mush_brown', (-1.5 + k * 0.6, 0.8, 1.3), scale=(1.4, 0.8, 0.6), subdiv=1)
        m.cyl(0.08, 0.08, 0.22, m.pick(['potion_green', 'gold', 'berry']), (-1.4 + k * 0.55, 0.8, 1.83), seg=6)


def backpack(m, x, y, z, s, body):
    m.box((0.5 * s, 0.32 * s, 0.62 * s), body, (x, y, z + 0.31 * s), jitter=0.01 * s)
    m.box((0.52 * s, 0.06 * s, 0.26 * s), 'leather_dark', (x, y - 0.17 * s, z + 0.5 * s))      # flap
    m.box((0.36 * s, 0.1 * s, 0.24 * s), 'leather_dark', (x, y - 0.2 * s, z + 0.17 * s))      # front pocket
    m.box((0.07 * s, 0.03 * s, 0.07 * s), 'gold', (x, y - 0.21 * s, z + 0.4 * s))           # buckle
    for dx in (-0.12, 0.12):
        m.box((0.06 * s, 0.04 * s, 0.55 * s), 'leather_dark', (x + dx * s, y + 0.17 * s, z + 0.32 * s))
    m.cyl(0.1 * s, 0.1 * s, 0.56 * s, 'cloth_green', (x - 0.28 * s, y, z + 0.73 * s), dir=(1, 0, 0), seg=6)  # bedroll


def stall_backpack(m):
    stall_frame(m, 'cloth_blue', 'cloth_cream')
    for x, c in [(-1.2, 'leather'), (0.0, 'cloth_green'), (1.2, 'cloth_blue')]:
        backpack(m, x, -0.6, 1.08, 0.75, c)
    for k in range(5):
        x = -1.5 + k * 0.75
        m.ico(0.13, m.pick(['leather', 'leather_dark']), (x, 0.8, 1.33), scale=(1, 0.8, 0.9), subdiv=1)   # pouches
        m.cyl(0.06, 0.06, 0.4, 'paper', (x - 0.15, 0.8, 1.9), dir=(1, 0, 0), seg=6)                     # rolled maps
    backpack(m, 2.75, -0.3, 0.0, 2.2, 'leather')                                                        # big one on the floor


def stall_blacksmith(m):
    stall_frame(m, 'apron', 'metal_dark', shelves=False)
    m.box((1.3, 1.0, 1.2), 'stone', (1.15, 0.45, 0.6), jitter=0.03)                    # forge
    m.box((1.0, 0.7, 0.1), 'coal', (1.15, 0.45, 1.22))
    for k in range(8):
        m.box((0.14, 0.14, 0.08), m.pick(['glow_orange', 'ember_yellow', 'ember']),
              (1.15 + m.r(-0.38, 0.38), 0.45 + m.r(-0.25, 0.25), 1.29), rot=(0, 0, m.r(0, 1.5)))
    m.cyl(0.3, 0.26, 3.7, 'stone', (1.5, 0.8, 1.2), seg=6, jitter=0.02)               # chimney, through the roof
    for x in (-1.4, -0.95, -0.5):                                                       # swords on the back wall
        m.box((0.07, 0.02, 0.75), 'metal', (x, 0.98, 1.6))
        m.box((0.26, 0.04, 0.05), 'gold', (x, 0.98, 1.2))
        m.box((0.05, 0.04, 0.2), 'leather', (x, 0.98, 1.07))
        m.ico(0.04, 'gold', (x, 0.98, 0.95), subdiv=1)
    m.cyl(0.36, 0.36, 0.05, 'cloth_red', (0.15, 0.97, 1.75), dir=(0, -1, 0), seg=8)   # shield
    m.cyl(0.08, 0.08, 0.06, 'gold', (0.15, 0.94, 1.75), dir=(0, -1, 0), seg=6)
    for row, n in enumerate((3, 2, 1)):                                                 # ingots on the counter
        for k in range(n):
            m.box((0.22, 0.11, 0.07), 'gold' if (row + k) % 2 else 'metal', (-1.2 + k * 0.24 + row * 0.12, -0.6, 1.12 + row * 0.07))
    ax, ay = -2.65, -0.3                                                                # anvil beside the stall
    m.box((0.36, 0.36, 0.45), 'metal_dark', (ax, ay, 0.225))
    m.box((0.22, 0.22, 0.15), 'metal_dark', (ax, ay, 0.52))
    m.box((0.7, 0.3, 0.18), 'metal', (ax, ay, 0.68))
    m.cyl(0.14, 0.02, 0.35, 'metal', (ax - 0.35, ay, 0.68), dir=(-1, 0, 0), seg=6)
    m.cyl(0.3, 0.3, 0.75, 'wood_plank', (2.5, 0.45, 0), seg=8)                         # quench barrel
    m.cyl(0.27, 0.27, 0.03, 'cloth_blue', (2.5, 0.45, 0.74), seg=8)
    smith(m, -0.35, 0.25)


def smith(m, x, y):
    for dx in (-0.11, 0.11):
        m.box((0.17, 0.2, 0.8), 'apron', (x + dx, y, 0.4))
    m.box((0.52, 0.32, 0.62), 'leather', (x, y, 1.1))
    m.box((0.44, 0.04, 0.8), 'apron', (x, y - 0.17, 1.0))
    m.box((0.15, 0.15, 0.55), 'skin', (x - 0.34, y, 1.1))
    m.box((0.15, 0.15, 0.55), 'skin', (x + 0.36, y - 0.18, 1.38), rot=(-1.1, 0, 0))   # arm up with the hammer
    m.cyl(0.025, 0.025, 0.45, 'bark', (x + 0.36, y - 0.48, 1.5), dir=(0, 0, 1), seg=5)
    m.box((0.2, 0.1, 0.1), 'metal_dark', (x + 0.36, y - 0.48, 1.95))
    m.ico(0.17, 'skin', (x, y, 1.6), scale=(1, 1, 1.1))
    m.box((0.28, 0.12, 0.24), 'bark_dark', (x, y - 0.12, 1.5))                         # beard
    m.box((0.32, 0.32, 0.08), 'bark_dark', (x, y + 0.02, 1.77))                        # hair


def stall_wizard(m):
    stall_frame(m, 'cloth_purple', 'cloth_purple_dark')
    for k in range(9):                                                                  # gold stars on the canopy
        y = m.r(-1.0, 1.0)
        m.box((0.16, 0.16, 0.03), 'gold', (m.r(-1.9, 1.9), y, canopy_z(y)), rot=(CANOPY_ANGLE, 0, math.pi / 4))
    m.cyl(0.13, 0.1, 0.1, 'gold', (0.7, -0.6, 1.08), seg=6)                           # crystal ball
    m.ico(0.2, 'crystal_purple', (0.7, -0.6, 1.38))
    for k, c in enumerate(['cloth_red', 'cloth_blue', 'cloth_green', 'cloth_purple']):  # books
        m.box((0.36, 0.26, 0.07), c, (-1.25, -0.6, 1.12 + k * 0.07), rot=(0, 0, m.r(-0.3, 0.3)))
    for k, c in enumerate(['potion_green', 'cloth_red', 'crystal_cyan']):              # potions
        x = -0.45 + k * 0.25
        m.ico(0.08, c, (x, -0.65, 1.16), subdiv=1)
        m.cyl(0.025, 0.025, 0.08, 'rock_light', (x, -0.65, 1.22), seg=5)
        m.cyl(0.03, 0.03, 0.03, 'bark', (x, -0.65, 1.3), seg=5)
    for x in (1.45, 1.6):                                                               # candles
        m.cyl(0.04, 0.04, 0.16, 'paper', (x, -0.75, 1.08), seg=5)
        m.cyl(0.03, 0.0, 0.07, 'ember_yellow', (x, -0.75, 1.24), seg=4)
    for k in range(4):                                                                  # crystals hanging from the roof
        x = -1.5 + k * 1.0
        m.cyl(0.01, 0.01, 0.35, 'metal_dark', (x, -0.4, 2.3), seg=3)
        m.cyl(0.08, 0.0, 0.25, 'crystal_cyan', (x, -0.4, 2.3), dir=(0, 0, -1), seg=5)
    for k in range(10):                                                                 # books and jars on the shelves
        m.box((0.08, 0.25, m.r(0.22, 0.32)), m.pick(['cloth_red', 'cloth_blue', 'cloth_green', 'cloth_purple', 'leather']),
              (-1.6 + k * 0.12, 0.8, 1.36))
        m.cyl(0.07, 0.07, 0.2, m.pick(['potion_green', 'crystal_purple', 'crystal_cyan']), (0.3 + k * 0.13, 0.8, 1.23), seg=6)
    wizard(m, -0.3, 0.25)


def wizard(m, x, y):
    m.cyl(0.4, 0.18, 1.35, 'cloth_purple', (x, y, 0), seg=8)                           # robe
    for side in (-1, 1):
        m.cyl(0.1, 0.08, 0.45, 'cloth_purple', (x + side * 0.15, y, 1.2), dir=(side * 0.8, -0.5, -0.5), seg=6)
        m.ico(0.06, 'skin', (x + side * 0.45, y - 0.22, 0.98), subdiv=1)
    m.ico(0.16, 'skin', (x, y, 1.5))
    m.cyl(0.15, 0.01, 0.5, 'hair_grey', (x, y - 0.1, 1.45), dir=(0, -0.25, -1), seg=6)  # beard
    m.cyl(0.32, 0.32, 0.04, 'cloth_purple_dark', (x, y, 1.62), seg=10)                 # hat brim
    m.cyl(0.19, 0.01, 0.6, 'cloth_purple_dark', (x, y, 1.64), dir=(0.15, 0.1, 1), seg=8)
    m.box((0.08, 0.02, 0.08), 'gold', (x, y - 0.15, 1.8), rot=(0, math.pi / 4, 0))
    m.cyl(0.03, 0.03, 1.9, 'bark', (x + 0.5, y - 0.1, 0), seg=5)                       # staff
    m.ico(0.09, 'crystal_cyan', (x + 0.5, y - 0.1, 1.97), subdiv=1)


def notice_board(m):
    for x in (-1.15, 1.15):
        m.box((0.13, 0.13, 2.9), 'bark', (x, 0, 1.45), jitter=0.01)
    m.box((2.5, 0.1, 1.5), 'wood_plank', (0, 0, 1.9))
    for z in (1.15, 2.65):
        m.box((2.6, 0.12, 0.08), 'bark_dark', (0, 0, z))
    for k in range(5):                                                                  # notes pinned to the bottom half
        m.box((0.32, 0.02, 0.36), 'paper', (-0.95 + k * 0.48, -0.06, 1.5 + m.r(-0.06, 0.06)), rot=(0, m.r(-0.15, 0.15), 0))
        m.ico(0.025, 'cloth_red', (-0.95 + k * 0.48, -0.08, 1.66), subdiv=1)
    for side in (-1, 1):                                                                # little roof
        m.box((1.45, 0.4, 0.06), 'bark_dark', (side * 0.68, 0, 2.95), rot=(0, side * 0.35, 0))


# ---------------------------------------------------------------- bedroom
def bed(m):
    """2.2 long (y), 1.5 wide. Head at the back (+Y), so put the back against a wall."""
    for x in (-0.68, 0.68):
        for y in (-1.02, 1.02):
            m.box((0.12, 0.12, 0.25), 'bark', (x, y, 0.125))
    m.box((1.5, 2.2, 0.2), 'wood_plank', (0, 0, 0.32))
    m.box((1.4, 2.05, 0.22), 'pillow', (0, 0, 0.53))
    m.box((1.46, 1.45, 0.1), 'bed_blue', (0, -0.33, 0.66), jitter=0.01)
    m.box((1.48, 0.16, 0.12), 'cloth_cream', (0, 0.38, 0.67))
    m.box((0.95, 0.42, 0.16), 'pillow', (0, 0.76, 0.72), jitter=0.015)
    m.box((1.62, 0.12, 1.15), 'wood_plank', (0, 1.12, 0.58))
    m.box((1.7, 0.16, 0.08), 'bark_dark', (0, 1.12, 1.18))
    m.box((1.62, 0.1, 0.6), 'wood_plank', (0, -1.12, 0.38))


def rug(m):
    m.box((2.4, 3.2, 0.03), 'rug_red', (0, 0, 0.015))
    for x in (-1.15, 1.15):
        m.box((0.12, 3.2, 0.035), 'rug_gold', (x, 0, 0.018))
    for y in (-1.55, 1.55):
        m.box((2.4, 0.12, 0.035), 'rug_gold', (0, y, 0.018))
    m.box((0.8, 0.8, 0.04), 'rug_gold', (0, 0, 0.02), rot=(0, 0, math.pi / 4))
    m.box((0.45, 0.45, 0.045), 'rug_red', (0, 0, 0.022), rot=(0, 0, math.pi / 4))


def candle(m, x, y, z):
    m.cyl(0.07, 0.07, 0.03, 'gold', (x, y, z), seg=6)
    m.cyl(0.035, 0.035, 0.15, 'paper', (x, y, z + 0.03), seg=5)
    m.cyl(0.03, 0.0, 0.07, 'ember_yellow', (x, y, z + 0.18), seg=4)


def nightstand(m):
    m.box((0.5, 0.45, 0.6), 'wood_plank', (0, 0, 0.3))
    m.box((0.56, 0.5, 0.04), 'wood_light', (0, 0, 0.62))
    m.box((0.4, 0.02, 0.18), 'bark_dark', (0, -0.235, 0.42))
    m.ico(0.025, 'gold', (0, -0.25, 0.42), subdiv=1)
    candle(m, 0.08, 0.02, 0.64)


def wardrobe(m):
    m.box((1.3, 0.6, 2.1), 'wood_plank', (0, 0, 1.1))
    m.box((1.42, 0.68, 0.1), 'bark_dark', (0, 0, 2.18))
    for x in (-0.55, 0.55):
        m.box((0.1, 0.1, 0.06), 'bark_dark', (x, 0, 0.03))
    m.box((0.03, 0.02, 1.9), 'bark_dark', (0, -0.31, 1.1))
    for x in (-0.32, 0.32):
        for z in (0.6, 1.5):
            m.box((0.5, 0.02, 0.75), 'wood_light', (x, -0.31, z))
        m.box((0.04, 0.03, 0.14), 'gold', (x * 0.25, -0.33, 1.1))


def chest(m):
    m.box((0.9, 0.55, 0.45), 'wood_plank', (0, 0, 0.225))
    m.box((0.94, 0.59, 0.18), 'wood_light', (0, 0, 0.54), jitter=0.008)
    for x in (-0.3, 0.3):
        m.box((0.07, 0.61, 0.66), 'metal_dark', (x, 0, 0.32))
    m.box((0.12, 0.04, 0.14), 'gold', (0, -0.31, 0.44))


def bookshelf(m):
    for x in (-0.62, 0.62):
        m.box((0.06, 0.35, 1.85), 'bark', (x, 0, 0.925))
    m.box((1.3, 0.03, 1.85), 'wood_plank', (0, 0.17, 0.925))
    for z in (0.05, 0.5, 0.95, 1.4, 1.85):
        m.box((1.24, 0.35, 0.05), 'wood_light', (0, 0, z))
    for z in (0.075, 0.525, 0.975, 1.425):
        x = -0.56
        while x < 0.5:
            w, h = m.r(0.05, 0.1), m.r(0.25, 0.38)
            if m.r(0, 1) > 0.12:
                m.box((w, 0.24, h), m.pick(['cloth_red', 'cloth_blue', 'cloth_green', 'cloth_purple', 'leather', 'rug_gold']),
                      (x + w / 2, -0.02, z + h / 2))
            x += w + 0.01


def desk(m):
    m.box((1.4, 0.7, 0.06), 'wood_light', (0, 0, 0.78))
    for x in (-0.62, 0.62):
        for y in (-0.28, 0.28):
            m.box((0.07, 0.07, 0.75), 'bark', (x, y, 0.375))
    m.box((0.28, 0.36, 0.03), 'paper', (-0.15, -0.05, 0.83), rot=(0, 0.12, 0.1))       # open book
    m.box((0.28, 0.36, 0.03), 'paper', (0.13, -0.05, 0.83), rot=(0, -0.12, 0.1))
    m.box((0.5, 0.35, 0.01), 'sand', (0.4, 0.12, 0.815), rot=(0, 0, -0.3))             # map
    candle(m, -0.5, 0.15, 0.81)


def stool(m):
    m.cyl(0.22, 0.22, 0.06, 'wood_light', (0, 0, 0.44), seg=8)
    for k in range(3):
        a = k * 2 * math.pi / 3
        m.cyl(0.03, 0.03, 0.46, 'bark', polar(a, 0.15), dir=(math.cos(a) * 0.15, math.sin(a) * 0.15, 1), seg=4)


def crate(m, x, y, z, s, yaw=0.0):
    m.box((s, s, s), 'wood_light', (x, y, z + s / 2), rot=(0, 0, yaw))
    for dx in (-1, 1):
        for dy in (-1, 1):
            off = Matrix.Rotation(yaw, 3, 'Z') @ Vector((dx * s * 0.47, dy * s * 0.47, 0))
            m.box((s * 0.1, s * 0.1, s * 1.01), 'bark', (x + off.x, y + off.y, z + s / 2), rot=(0, 0, yaw))


def crates(m):
    crate(m, -0.4, 0, 0, 0.75)
    crate(m, 0.45, 0.05, 0, 0.7, 0.2)
    crate(m, 0.0, 0.0, 0.75, 0.6, -0.35)


# ---------------------------------------------------------------- cave decor
def wall_torch(m):
    """Origin is where it touches the wall, sticks out towards -Y."""
    m.box((0.18, 0.04, 0.3), 'metal_dark', (0, -0.02, 0))
    m.box((0.05, 0.28, 0.05), 'metal_dark', (0, -0.15, -0.06))
    m.cyl(0.07, 0.07, 0.05, 'metal_dark', (0, -0.3, -0.1), seg=6)
    m.cyl(0.035, 0.045, 0.55, 'bark', (0, -0.3, -0.3), dir=(0, -0.25, 1), seg=5)
    top = Vector((0, -0.3, -0.3)) + Vector((0, -0.25, 1)).normalized() * 0.55
    m.cyl(0.07, 0.06, 0.1, 'coal', top, seg=6)
    m.cyl(0.09, 0.0, 0.35, 'glow_orange', top + Vector((0, 0, 0.08)), seg=5)
    m.cyl(0.05, 0.0, 0.22, 'ember_yellow', top + Vector((0, -0.02, 0.1)), seg=4)


def stalagmites(m):
    for k in range(5):
        a, d = k * 2.4, 0.0 if k == 0 else m.r(0.35, 0.8)
        h = 2.2 if k == 0 else m.r(0.6, 1.4)
        m.cyl(h * 0.22, 0.03, h, m.pick(['cave_wall', 'cave_wall_light', 'cave_wall_dark']), polar(a, d), seg=6, jitter=0.04)
    m.ico(0.5, 'cave_wall_dark', (0, 0, 0.05), scale=(1.5, 1.2, 0.35), subdiv=1, jitter=0.05)


def crystals(m):
    m.ico(0.55, 'cave_wall_dark', (0, 0, 0.15), scale=(1.3, 1.1, 0.6), subdiv=1, jitter=0.08)
    for k in range(6):
        a = k * 1.05 + m.r(-0.3, 0.3)
        h = m.r(0.6, 1.4) if k else 1.7
        tilt = 0.0 if k == 0 else 0.55
        m.cyl(h * 0.16, 0.0, h, 'crystal_cyan' if k % 3 else 'crystal_purple', polar(a, 0.25 if k else 0.0, 0.2),
              dir=(math.cos(a) * tilt, math.sin(a) * tilt, 1), seg=5)


# ---------------------------------------------------------------- level portal, keys, selector, door
PORTAL_R = 1.95        # inner opening radius, centre 2.5 m up


def portal(m):
    """Stone arch, opening 3.9 m wide, centre 2.5 m up. The spiral is its own model (Portal_Spiral)."""
    m.box((6.4, 1.6, 0.25), 'stone', (0, 0, 0.125), jitter=0.03)                      # step
    for x in (-2.5, 2.5):
        for k in range(4):                                                             # stacked pillar blocks
            m.box((1.05, 1.05, 0.62), m.pick(['stone', 'rock', 'rock_dark']), (x, 0, 0.25 + 0.31 + k * 0.63),
                  rot=(0, 0, m.r(-0.06, 0.06)), jitter=0.04)
        m.box((0.18, 0.05, 1.3), 'crystal_purple', (x * 0.86, -0.53, 1.6))            # glowing runes on the front
    n = 9
    for k in range(n):                                                                 # arch blocks round the top
        a = math.pi * k / (n - 1)
        r = PORTAL_R + 0.55
        m.box((1.0, 1.05, 0.62), m.pick(['stone', 'rock', 'rock_light']),
              (math.cos(a) * r * 1.13, 0, 2.75 + math.sin(a) * r), rot=(0, -(a - math.pi / 2), 0), jitter=0.04)
    m.box((0.7, 0.4, 0.55), 'crystal_purple', (0, -0.4, 2.75 + PORTAL_R + 0.75))      # keystone gem
    m.box((0.95, 0.3, 0.8), 'rock_dark', (0, -0.2, 2.75 + PORTAL_R + 0.75))


def portal_spiral(m):
    """Purple disc with spiral arms on both faces. Pivot in the middle (it spins), faces -Y."""
    m.cyl(PORTAL_R, PORTAL_R, 0.08, 'cloth_purple_dark', (0, 0.04, 0), dir=(0, -1, 0), seg=24)
    for face in (-1, 1):
        for arm in range(3):
            for k in range(26):
                t = k / 25
                a = arm * 2 * math.pi / 3 + t * 3.4 * face
                r = 0.12 + t * (PORTAL_R - 0.2)
                colour = 'crystal_purple' if k % 3 else 'cloth_purple'
                m.box((0.11 + 0.18 * t, 0.03, 0.09 + 0.1 * t), colour,
                      (math.cos(a) * r, face * 0.055, math.sin(a) * r), rot=(0, -a, 0))
        m.cyl(0.22, 0.22, 0.03, 'crystal_cyan', (0, face * 0.04, 0), dir=(0, face, 0), seg=8)


def key_pedestal(m):
    """Stone pedestal with a key-shaped slot on top (top at 1.0 m). Front at -Y."""
    m.box((0.8, 0.8, 0.16), 'rock_dark', (0, 0, 0.08), jitter=0.02)
    m.box((0.52, 0.52, 0.72), 'stone', (0, 0, 0.52), jitter=0.025)
    m.box((0.9, 0.7, 0.14), 'rock', (0, 0, 0.95), jitter=0.02)
    m.box((0.62, 0.16, 0.02), 'coal', (0, 0, 1.025))                                  # the slot the key lies in
    m.cyl(0.11, 0.11, 0.02, 'coal', (-0.27, 0, 1.015), seg=8)
    m.box((0.08, 0.04, 0.3), 'crystal_purple', (0, -0.27, 0.52))                      # rune on the front


def key(m, metal, gem):
    """Big key lying flat along X, 0.72 long, bow at -X. Pivot under its middle."""
    for k in range(8):                                                                 # ring of the bow
        a = k * math.pi / 4
        m.box((0.07, 0.07, 0.05), metal, (-0.24 + math.cos(a) * 0.1, math.sin(a) * 0.1, 0.025), rot=(0, 0, a))
    m.cyl(0.04, 0.04, 0.055, gem, (-0.24, 0, 0.0), seg=6)
    m.box((0.42, 0.05, 0.05), metal, (0.1, 0, 0.025))                                  # shaft
    for x, h in ((0.24, 0.1), (0.3, 0.07), (0.24 + 0.1, 0.12)):                        # teeth
        m.box((0.04, h, 0.05), metal, (x, h / 2 + 0.02, 0.025))


def key_gold(m):
    key(m, 'gold', 'ember_yellow')


def key_purple(m):
    key(m, 'crystal_purple', 'cloth_purple')


def rune_circle(m):
    """Flat selector circle, 1 unit across, 1.5 cm thick (Unity gives it a glowing material)."""
    for r1, r2, n in ((0.45, 0.5, 32), (0.34, 0.37, 24)):
        for k in range(n):
            a = 2 * math.pi * k / n
            w = 2 * math.pi * r2 / n * 1.08
            m.box((r2 - r1, w, 0.015), 'gold', (math.cos(a) * (r1 + r2) / 2, math.sin(a) * (r1 + r2) / 2, 0.0075),
                  rot=(0, 0, a))
    for k in range(8):                                                                 # rune marks between the rings
        a = 2 * math.pi * k / 8 + 0.2
        m.box((0.05, 0.012 if k % 2 else 0.04, 0.015), 'gold', (math.cos(a) * 0.41, math.sin(a) * 0.41, 0.0075),
              rot=(0, 0, a + (0.7 if k % 2 else 0)))


def door_exit(m):
    """Wooden door in a stone frame, 1.7 wide, 2.7 tall. Front at -Y."""
    for x in (-1.05, 1.05):
        m.box((0.42, 0.55, 2.9), 'stone', (x, 0, 1.45), jitter=0.03)
    m.box((2.6, 0.6, 0.4), 'rock', (0, 0, 3.0), jitter=0.03)
    m.box((1.7, 0.16, 2.7), 'wood_plank', (0, 0, 1.35))
    for z in (0.45, 1.35, 2.25):
        m.box((1.74, 0.2, 0.1), 'metal_dark', (0, -0.02, z))
    for x in (-0.42, 0.0, 0.42):
        m.box((0.03, 0.17, 2.6), 'bark_dark', (x, -0.005, 1.35))
    m.cyl(0.07, 0.07, 0.08, 'gold', (0.6, -0.08, 1.3), dir=(0, -1, 0), seg=6)


def cave_rocks(m):
    for k, (x, y, r) in enumerate([(0, 0, 0.55), (0.65, 0.25, 0.35), (-0.45, 0.4, 0.3), (0.3, -0.5, 0.22)]):
        m.ico(r, m.pick(['cave_wall', 'cave_wall_dark', 'cave_wall_light']), (x, y, r * 0.55), scale=(1.2, 1, 0.75),
              subdiv=1, jitter=r * 0.15)


def map_table(m):
    """Table with the map of the levels on it, 1.8 wide (x), 1.1 deep, top at 0.95. Front at -Y."""
    for x in (-0.78, 0.78):
        for y in (-0.42, 0.42):
            m.box((0.12, 0.12, 0.88), 'bark', (x, y, 0.44), jitter=0.01)
    m.box((1.9, 1.15, 0.08), 'wood_plank', (0, 0, 0.91), jitter=0.01)
    m.box((1.96, 0.1, 0.06), 'bark_dark', (0, -0.55, 0.86))
    m.box((1.96, 0.1, 0.06), 'bark_dark', (0, 0.55, 0.86))
    m.box((1.4, 0.85, 0.015), 'paper', (0, 0.02, 0.957), rot=(0, 0, 0.04))            # the map
    for x, y, a, l in [(-0.35, 0.05, 0.6, 0.5), (0.3, 0.05, -0.6, 0.5), (0.05, -0.2, 0.0, 0.35)]:
        m.box((0.03, l, 0.004), 'bark_dark', (x, y, 0.966), rot=(0, 0, a))           # paths drawn on it
    for x, y, flag in [(-0.55, 0.3, 'cloth_purple'), (0.5, 0.3, 'gold'), (0.62, -0.08, 'crystal_purple')]:
        m.cyl(0.012, 0.012, 0.28, 'bark_dark', (x, y, 0.965), seg=5)                   # level markers
        m.box((0.16, 0.012, 0.1), flag, (x + 0.08, y, 1.18))
    for x in (-0.72, 0.72):                                                            # map held flat at the ends
        m.cyl(0.04, 0.04, 0.88, 'paper', (x, 0.02, 0.98), dir=(0, 1, 0), seg=6)
    m.cyl(0.06, 0.07, 0.04, 'metal_dark', (-0.72, -0.42, 0.95), seg=6)                 # candle
    m.cyl(0.035, 0.035, 0.16, 'pillow', (-0.72, -0.42, 0.99), seg=6)
    m.ico(0.025, 'glow_orange', (-0.72, -0.42, 1.18), scale=(1, 1, 1.6), subdiv=1)


MODELS = [
    ("Stall_Market", stall_market), ("Stall_Backpack", stall_backpack),
    ("Stall_Blacksmith", stall_blacksmith), ("Stall_Wizard", stall_wizard),
    ("Notice_Board", notice_board),
    ("Bed", bed), ("Rug", rug), ("Nightstand", nightstand), ("Wardrobe", wardrobe), ("Chest", chest),
    ("Bookshelf", bookshelf), ("Desk", desk), ("Stool", stool), ("Crates", crates),
    ("Wall_Torch", wall_torch), ("Stalagmites", stalagmites), ("Crystals", crystals), ("Cave_Rocks", cave_rocks),
    ("Portal", portal), ("Portal_Spiral", portal_spiral), ("Key_Pedestal", key_pedestal), ("Rune_Circle", rune_circle),
    ("Door_Exit", door_exit), ("Key_Gold", key_gold), ("Key_Purple", key_purple),
    ("Map_Table", map_table),
]
CAVE_ONLY = {"Stalagmites", "Crystals", "Cave_Rocks"}   # the rest go in Models/General to be reused
KEYS = {"Key_Gold", "Key_Purple"}                        # go in Models/Keys


# ---------------------------------------------------------------- export
def export_fbx(root, name, bake=True, out=OUT):
    """bake=False for models with child objects that have their own offsets (Cave_Shell's wall pieces):
    Blender's bake_space_transform moves the meshes but not the child positions, so those are exported
    as they are and Unity turns them the right way up instead (bakeAxisConversion in the .meta).
    Unbaked, Unity's import turns the model 180 degrees, so the root is turned 180 degrees for the export
    to end up the same way round (keep that rotation when placing it)."""
    if not bake:
        root.rotation_euler.z += math.pi
    folder = os.path.join(out, name)
    os.makedirs(folder, exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in [root] + list(root.children_recursive):
        o.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={'MESH', 'EMPTY'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
        bake_space_transform=bake, mesh_smooth_type='FACE', add_leaf_bones=False,
        path_mode='RELATIVE', embed_textures=False)
    if not bake:
        root.rotation_euler.z -= math.pi


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = build_material(build_palette(OUT, "CavePalette"))
    general_mat = build_material(build_palette(GENERAL_OUT, "GeneralPalette"))
    keys_mat = build_material(build_palette(KEYS_OUT, "KeysPalette"))
    shell = build_shell(mat, random.Random(26))
    export_fbx(shell, "Cave_Shell", bake=False)
    for idx, (name, fn) in enumerate(MODELS):
        m = Model(seed=2000 + idx)
        fn(m)
        out, use = (OUT, mat) if name in CAVE_ONLY else (KEYS_OUT, keys_mat) if name in KEYS else (GENERAL_OUT, general_mat)
        obj = mesh_object(name, m.bm, use)
        export_fbx(obj, name, out=out)
        print(f"MODEL {name}: {len(obj.data.polygons)} faces")


main()
