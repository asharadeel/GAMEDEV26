# ============================================================
# Title:       sekhara_boss.py (Blender script)
# Version:     1.0
# Written by:  cthullu96
# Description: builds Sekhara, Wraith of the Dunes (the level 3
#              boss) as a low poly model and exports it straight
#              into the Unity project as Assets/Resources/Models/
#              Sekhara.fbx, where SandWraithModel picks it up.
#              how to use: Blender > Scripting tab > Open this file
#              > Run Script. it clears the scene first.
#              parts are named so the game can find them:
#              Arm_UL / Arm_UR / Arm_LL / Arm_LR (origin at the
#              shoulder), BladeTip_* (empties at the blade tips, the
#              game puts slash trails on them), Cape (origin at the
#              shoulders), SandRibbons (spun by the game), EyeGlow.
#              the model faces -Y (Blender's front view), feet on
#              the ground, about 4.6 tall.
# ============================================================

import bpy
import bmesh
import math
import os
from mathutils import Vector, Matrix

# ---------------------------------------------------------------- setup
for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob, do_unlink=True)
for me in list(bpy.data.meshes):
    bpy.data.meshes.remove(me)

col = bpy.data.collections.get('Sekhara') or bpy.data.collections.new('Sekhara')
if col.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(col)


# ---------------------------------------------------------------- materials
def material(name, colour, metallic=0.0, rough=0.75, emit=None, strength=3.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if bpy.app.version < (5, 0, 0):
        m.use_nodes = True      # always on from blender 5
    b = m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value = (*colour, 1)
    b.inputs['Metallic'].default_value = metallic
    b.inputs['Roughness'].default_value = rough
    if emit:
        key = 'Emission Color' if 'Emission Color' in b.inputs else 'Emission'
        b.inputs[key].default_value = (*emit, 1)
        if 'Emission Strength' in b.inputs:
            b.inputs['Emission Strength'].default_value = strength
    m.diffuse_color = (*colour, 1)   # colour in the solid viewport
    return m

M = {
    'Robe': material('Sekhara_Robe', (0.68, 0.55, 0.34)),
    'RobeDark': material('Sekhara_RobeDark', (0.42, 0.31, 0.19)),
    'Wraps': material('Sekhara_Wraps', (0.33, 0.07, 0.05)),
    'Bone': material('Sekhara_Bone', (0.9, 0.86, 0.76), rough=0.6),
    'BoneDark': material('Sekhara_BoneDark', (0.33, 0.28, 0.23)),
    'Iron': material('Sekhara_Iron', (0.12, 0.11, 0.11), metallic=0.6, rough=0.5),
    'Silver': material('Sekhara_Silver', (0.86, 0.87, 0.92), metallic=0.4, rough=0.3),
    'Gold': material('Sekhara_Gold', (1.0, 0.76, 0.24), metallic=0.5, rough=0.35),
    'Void': material('Sekhara_Void', (0.01, 0.01, 0.01), rough=1.0),
    'EyeGlow': material('Sekhara_EyeGlow', (1.0, 0.12, 0.04), emit=(1.0, 0.12, 0.04), strength=6),
    'RuneGlow': material('Sekhara_RuneGlow', (1.0, 0.7, 0.2), emit=(1.0, 0.6, 0.15), strength=3),
    'EdgeGlow': material('Sekhara_EdgeGlow', (1.0, 0.45, 0.3), emit=(1.0, 0.3, 0.15), strength=2),
    'Sand': material('Sekhara_Sand', (0.93, 0.79, 0.52)),
}


# ---------------------------------------------------------------- helpers
def new_object(name, bm, mat, parent=None, location=(0, 0, 0)):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False        # flat shaded, low poly look
    ob = bpy.data.objects.new(name, me)
    ob.data.materials.append(mat)
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    return ob


def empty(name, parent=None, location=(0, 0, 0)):
    ob = bpy.data.objects.new(name, None)
    ob.empty_display_size = 0.2
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    return ob


def lathe(name, profile, segments, mat, parent=None, location=(0, 0, 0), ragged=0.0, scale_y=1.0, seed=1):
    # profile = [(radius, height), ...] from the bottom up, spun round the Z axis
    import random
    rnd = random.Random(seed)
    bm = bmesh.new()
    rings = []
    for i, (r, z) in enumerate(profile):
        ring = []
        for s in range(segments):
            a = 2 * math.pi * s / segments
            rr = r
            zz = z
            if i == 0 and ragged:
                zz += (ragged if s % 2 else 0) + rnd.uniform(-0.05, 0.05)
                rr *= rnd.uniform(0.92, 1.08)
            ring.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr * scale_y, zz)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for s in range(segments):
            a, b = rings[i][s], rings[i][(s + 1) % segments]
            c, d = rings[i + 1][(s + 1) % segments], rings[i + 1][s]
            bm.faces.new((a, b, c, d))
    if profile[-1][0] > 0.01:
        bm.faces.new(list(reversed(rings[-1])))
    return new_object(name, bm, mat, parent, location)


def prim(kind, name, mat, parent=None, location=(0, 0, 0), scale=(1, 1, 1), rotation=(0, 0, 0), **kw):
    bm = bmesh.new()
    if kind == 'cone':
        bmesh.ops.create_cone(bm, cap_ends=True, segments=kw.get('segments', 8), radius1=kw.get('r1', 0.5),
                              radius2=kw.get('r2', 0.5), depth=kw.get('depth', 1.0))
    elif kind == 'ico':
        bmesh.ops.create_icosphere(bm, subdivisions=kw.get('sub', 1), radius=kw.get('r', 0.5))
    elif kind == 'uv':
        bmesh.ops.create_uvsphere(bm, u_segments=kw.get('u', 8), v_segments=kw.get('v', 6), radius=kw.get('r', 0.5))
    elif kind == 'cube':
        bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(scale), verts=bm.verts)
    rot = Matrix.Rotation(rotation[2], 4, 'Z') @ Matrix.Rotation(rotation[1], 4, 'Y') @ Matrix.Rotation(rotation[0], 4, 'X')
    bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
    return new_object(name, bm, mat, parent, location)


def torus(name, mat, parent=None, location=(0, 0, 0), major=0.5, minor=0.06, seg=10, ring=4, rotation=(0, 0, 0), scale_y=1.0):
    bm = bmesh.new()
    rings = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        ringv = []
        for j in range(ring):
            b = 2 * math.pi * j / ring
            r = major + math.cos(b) * minor
            ringv.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r * scale_y, math.sin(b) * minor)))
        rings.append(ringv)
    for i in range(seg):
        for j in range(ring):
            bm.faces.new((rings[i][j], rings[(i + 1) % seg][j], rings[(i + 1) % seg][(j + 1) % ring], rings[i][(j + 1) % ring]))
    rot = Matrix.Rotation(rotation[2], 4, 'Z') @ Matrix.Rotation(rotation[1], 4, 'Y') @ Matrix.Rotation(rotation[0], 4, 'X')
    bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
    return new_object(name, bm, mat, parent, location)


def strip(name, centres, widths, sides, mat, parent=None, location=(0, 0, 0), thickness=0.03):
    # cloth/ribbon: a strip through the centre points, 'sides' = the width direction at each point.
    # given a little thickness so it shows from both sides in Unity
    bm = bmesh.new()
    n = len(centres)
    front, back = [], []
    for i in range(n):
        c, w, sd = Vector(centres[i]), widths[i], Vector(sides[i]).normalized()
        tang = (Vector(centres[min(i + 1, n - 1)]) - Vector(centres[max(i - 1, 0)])).normalized()
        nrm = tang.cross(sd).normalized() * thickness / 2
        front.append((bm.verts.new(c - sd * w / 2 + nrm), bm.verts.new(c + sd * w / 2 + nrm)))
        back.append((bm.verts.new(c - sd * w / 2 - nrm), bm.verts.new(c + sd * w / 2 - nrm)))
    for i in range(n - 1):
        a, b = front[i], front[i + 1]
        bm.faces.new((a[0], a[1], b[1], b[0]))
        a, b = back[i], back[i + 1]
        bm.faces.new((a[0], b[0], b[1], a[1]))
        bm.faces.new((front[i][0], front[i + 1][0], back[i + 1][0], back[i][0]))
        bm.faces.new((front[i][1], back[i][1], back[i + 1][1], front[i + 1][1]))
    return new_object(name, bm, mat, parent, location)


def frame(d, forward):
    # rotation that points local -Z along d (the arm) and local -Y as close to 'forward' as possible
    z = -Vector(d).normalized()
    f = Vector(forward)
    f = (f - f.dot(-z) * -z).normalized()
    y = -f
    x = y.cross(z).normalized()
    y = z.cross(x).normalized()
    m = Matrix((x, y, z)).transposed()
    return m.to_quaternion()


# ---------------------------------------------------------------- the body
root = empty('Sekhara')

# robe: flares out to a ragged hem that breaks up into sand
lathe('Robe', [(1.25, 0.0), (1.1, 0.45), (0.92, 1.1), (0.72, 1.65), (0.56, 2.05), (0.5, 2.2)], 12, M['Robe'], root, ragged=0.28, seed=3)
lathe('RobeUnder', [(1.05, 0.05), (0.95, 0.5), (0.8, 1.0)], 10, M['RobeDark'], root, ragged=0.2, seed=7)
for k, (a, length) in enumerate([(100, 1.6), (125, 2.1), (150, 1.4), (60, 1.2), (175, 1.8)]):
    # tails of sand pouring off the back of the robe
    ang = math.radians(a)
    base = Vector((math.cos(ang) * 1.05, math.sin(ang) * 1.05, 0.25 + 0.15 * (k % 2)))
    out = Vector((math.cos(ang), math.sin(ang), 0)).normalized()
    pts, ws, sd = [], [], []
    for i in range(6):
        s = i / 5
        pts.append(base + out * length * s + Vector((0, 0, -0.2 * s + 0.15 * math.sin(s * math.pi))))
        ws.append(0.55 * (1 - s) + 0.05)
        sd.append(Vector((-out.y, out.x, 0.25)))
    strip(f'SandTail_{k}', pts, ws, sd, M['Sand'] if k % 2 else M['RobeDark'], root, thickness=0.02)

# glowing runes stitched down the front of the robe
for k, z in enumerate((0.55, 0.9, 1.25, 1.55)):
    r = 1.08 - z * 0.24
    prim('cube', f'Rune_{k}', M['RuneGlow'], root, (0, -r - 0.01, z), scale=(0.18 - k * 0.025, 0.02, 0.09), rotation=(0, 0, 0))

# waist: dark wraps, an iron belt and hanging gold chains
prim('cone', 'Torso', M['Wraps'], root, (0, 0, 2.6), scale=(1, 0.78, 1), segments=8, r1=0.48, r2=0.6, depth=0.95)
torus('Belt', M['Iron'], root, (0, 0, 2.15), major=0.55, minor=0.07, seg=10, ring=4, scale_y=0.8)
for k in range(3):
    torus(f'Chain_{k}', M['Gold'], root, (0, -0.42, 1.95 - k * 0.12), major=0.32 - k * 0.04, minor=0.025, seg=8, ring=3,
          rotation=(math.radians(80), 0, 0), scale_y=0.6)

# mantle over the shoulders
prim('cone', 'Mantle', M['Robe'], root, (0, 0.02, 3.05), scale=(1.05, 0.85, 1), segments=10, r1=0.95, r2=0.32, depth=0.55)

# long scarf that sweeps back and out to the left, like the art
pts, ws, sd = [], [], []
for i in range(9):
    s = i / 8
    pts.append(Vector((-0.45 - 1.9 * s, 0.35 + 1.1 * s, 3.25 - 0.6 * s + 0.35 * math.sin(s * math.pi * 1.5))))
    ws.append(0.55 * (1 - s * 0.7))
    sd.append(Vector((0.3, 0.2, 1)))
strip('Scarf', pts, ws, sd, M['Robe'], root, thickness=0.03)

# cape down the back (origin at the shoulders so the game can sway it)
cape_root = empty('Cape', root, (0, 0.45, 3.2))
pts, ws, sd = [], [], []
for i in range(7):
    s = i / 6
    pts.append(Vector((0, 0.15 * s + 0.25 * s * s, -2.8 * s)))
    ws.append(1.4 + 0.5 * s)
    sd.append(Vector((1, 0, 0)))
strip('CapeCloth', pts, ws, sd, M['RobeDark'], cape_root, thickness=0.03)
for k in range(5):
    x = -0.8 + k * 0.4
    prim('cone', f'CapeTatter_{k}', M['RobeDark'], cape_root, (x, 0.42, -2.95 - 0.12 * (k % 2)), scale=(1, 0.3, 1),
         rotation=(math.pi, 0, 0), segments=3, r1=0.18, r2=0.0, depth=0.4 + 0.15 * (k % 3))

# ---------------------------------------------------------------- the head
prim('uv', 'Hood', M['Robe'], root, (0, 0.05, 3.62), scale=(1.05, 1.15, 1.25), u=10, v=7, r=0.5)
prim('cone', 'HoodPoint', M['Robe'], root, (0, 0.25, 4.12), rotation=(math.radians(-25), 0, 0), segments=6, r1=0.3, r2=0.0, depth=0.45)
prim('uv', 'HoodShadow', M['Void'], root, (0, -0.33, 3.56), scale=(0.78, 0.5, 0.95), u=8, v=6, r=0.42)
prim('ico', 'Skull', M['Bone'], root, (0, -0.42, 3.56), scale=(0.56, 0.5, 0.62), sub=1, r=0.42)
prim('cube', 'Jaw', M['Bone'], root, (0, -0.48, 3.3), scale=(0.3, 0.22, 0.14))
for k, x in enumerate((-0.1, 0.1)):
    prim('ico', f'EyeSocket_{k}', M['Void'], root, (x, -0.6, 3.62), scale=(1.1, 0.6, 0.9), sub=1, r=0.075)
    prim('ico', f'EyeGlow_{k}', M['EyeGlow'], root, (x, -0.64, 3.62), sub=1, r=0.045)
eye_point = empty('EyeGlow', root, (0, -0.75, 3.62))
for k in range(4):
    prim('cube', f'Tooth_{k}', M['Bone'], root, (-0.09 + k * 0.06, -0.6, 3.38), scale=(0.04, 0.03, 0.06))

# crown: iron band, three spikes with silver rings, a gold jewel
torus('CrownBand', M['Iron'], root, (0, 0.02, 3.98), major=0.42, minor=0.05, seg=10, ring=4, rotation=(math.radians(-12), 0, 0))
for k, (x, tilt) in enumerate(((-0.28, -0.35), (0.0, 0.0), (0.28, 0.35))):
    prim('cone', f'Spike_{k}', M['Iron'], root, (x, -0.22, 4.35), rotation=(math.radians(-12), tilt, 0), segments=5, r1=0.08, r2=0.0, depth=0.7)
    torus(f'SpikeRing_{k}', M['Silver'], root, (x * 1.05, -0.33, 4.08), major=0.09, minor=0.025, seg=8, ring=3, rotation=(math.radians(90), 0, 0))
prim('ico', 'Jewel', M['Gold'], root, (0, -0.48, 3.98), scale=(0.7, 0.5, 1.2), sub=0, r=0.07)

# ---------------------------------------------------------------- four arms with curved blades
def arm(name, shoulder, direction, length=1.0, blade_len=1.3, curve=1.0, side=1):
    pivot = empty(name, root, shoulder)
    pivot.rotation_mode = 'QUATERNION'
    pivot.rotation_quaternion = frame(direction, (0, -1, 0.3))
    s = length
    prim('cone', name + '_Upper', M['Wraps'], pivot, (0, 0, -0.38 * s), segments=6, r1=0.11, r2=0.14, depth=0.76 * s)
    prim('ico', name + '_Elbow', M['BoneDark'], pivot, (0, 0, -0.78 * s), sub=1, r=0.1)
    prim('cone', name + '_Fore', M['BoneDark'], pivot, (0, 0, -1.12 * s), segments=6, r1=0.07, r2=0.1, depth=0.7 * s)
    prim('cone', name + '_Bracer', M['Gold'], pivot, (0, 0, -1.2 * s), segments=8, r1=0.13, r2=0.12, depth=0.22)
    prim('ico', name + '_Hand', M['BoneDark'], pivot, (0, 0, -1.52 * s), sub=1, r=0.11)
    prim('cube', name + '_Guard', M['Gold'], pivot, (0, -0.1, -1.55 * s), scale=(0.28, 0.05, 0.05))
    # blade: flat side up (so the top down camera sees it), starts forward (-Y) out of the fist
    # and curves out to the side like a scimitar
    hand = Vector((0, -0.12, -1.55 * s))
    R = blade_len / 1.1
    # worked out in the arm's own space: forward f, the blade's flat facing world up, curving to the arm's side
    inv = pivot.rotation_quaternion.inverted()
    f = Vector((0, -1, 0))
    up = inv @ Vector((0, 0, 1))
    n = up - f * up.dot(f)
    n = n.normalized() if n.length > 0.01 else Vector((1, 0, 0))
    g = n.cross(f).normalized()
    if g.dot(inv @ Vector((side, 0, 0))) < 0:
        g = -g
    mid = hand + g * R
    centres, widths, sides = [], [], []
    for i in range(8):
        t = i / 7
        th = t * 1.1 * curve
        p = hand + g * (R * (1 - math.cos(th))) + f * (R * math.sin(th))
        out = (p - mid).normalized()                 # away from the curve's middle, the cutting edge
        w = 0.07 + 0.22 * math.sin(min(1, t * 1.2) * math.pi * 0.85)
        centres.append(p + out * w * 0.3)
        widths.append(w)
        sides.append(out)
    strip(name + '_Blade', centres, widths, sides, M['Silver'], pivot, thickness=0.035)
    edge = [c + sides[i] * widths[i] * 0.5 for i, c in enumerate(centres)]
    strip(name + '_Edge', edge, [0.025] * 8, sides, M['EdgeGlow'], pivot, thickness=0.04)
    empty('BladeTip_' + name[4:], pivot, tuple(centres[-1]))
    return pivot

arm('Arm_UL', (-0.62, 0.0, 3.1), (-0.55, -0.25, 0.8), 1.0, 1.35, side=-1)     # raised high like the art
arm('Arm_UR', (0.62, 0.0, 3.1), (0.85, -0.45, -0.1), 1.0, 1.35, side=1)
arm('Arm_LL', (-0.5, 0.05, 2.62), (-0.6, -0.5, -0.6), 0.9, 1.15, side=-1)
arm('Arm_LR', (0.5, 0.05, 2.62), (0.6, -0.6, -0.45), 0.9, 1.15, side=1)

# ---------------------------------------------------------------- effects: ribbons of sand spiralling round it (the game spins them)
ribbons = empty('SandRibbons', root, (0, 0, 0))
for k in range(3):
    pts, ws, sd = [], [], []
    turns, steps = 1.15, 22
    for i in range(steps):
        s = i / (steps - 1)
        a = 2 * math.pi * (turns * s + k / 3)
        r = 1.75 - 0.6 * s
        pts.append(Vector((math.cos(a) * r, math.sin(a) * r, 0.2 + 3.4 * s)))
        ws.append(0.15 * math.sin(s * math.pi) + 0.02)
        sd.append(Vector((0, 0, 1)))
    strip(f'SandRibbon_{k}', pts, ws, sd, M['Sand'], ribbons, thickness=0.015)

# ---------------------------------------------------------------- preview camera and light (not exported)
bpy.ops.object.light_add(type='SUN', location=(4, -6, 8))
sun = bpy.context.object
sun.data.energy = 3.5
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
bpy.ops.object.camera_add(location=(6.5, -8.5, 4.8), rotation=(math.radians(78), 0, math.radians(38)))
bpy.context.scene.camera = bpy.context.object

# ---------------------------------------------------------------- export into the Unity project
def unity_path():
    home = os.path.expanduser('~')
    for base in (os.path.join(home, 'Documents', 'GAMEDEV26'), os.path.join(home, 'OneDrive', 'Documents', 'GAMEDEV26')):
        if os.path.isdir(os.path.join(base, 'Assets')):
            return os.path.join(base, 'Assets', 'Resources', 'Models', 'Sekhara.fbx')
    return os.path.join(home, 'Sekhara.fbx')

path = unity_path()
os.makedirs(os.path.dirname(path), exist_ok=True)
bpy.ops.object.select_all(action='DESELECT')
for ob in col.objects:
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'},
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=False, mesh_smooth_type='FACE', add_leaf_bones=False)
# note: 'Apply Transform' (bake_space_transform) is left off, it turns parts that hang off another part
# (the arms, cape and ribbons) on their side. Unity gets a turn on the root instead, which is fine
print('Sekhara exported to', path)
