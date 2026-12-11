"""Generate the editable model, Unity FBX and painted stone/wood/roof atlas."""
from pathlib import Path
from math import cos, sin, tau, pi
import random

import bpy
import numpy as np
from mathutils import Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2]
ART = PROJECT / "Assets/_Game/Art"
MODEL = ART / "Models/Battlefield/Environment_SanctuaryTemple.fbx"
ATLAS = ART / "Textures/Battlefield/Environment_SanctuaryTemple_BaseColor_512.png"
rng = random.Random(217)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1
bpy.context.preferences.filepaths.save_version = 0

palette = {
    "slate": ("222c3e", "5a6c85"),
    "edge": ("172132", "384655"),
    "wood": ("522c29", "ad624c"),
    "endwood": ("3c2426", "763d36"),
    "trim": ("805135", "c69259"),
    "stone": ("454651", "918a7f"),
    "step": ("79634c", "dbc09a"),
    "step_edge": ("554e49", "9a866d"),
    "paper": ("e7802d", "ffe3a2"),
    "brass": ("896038", "e0b378"),
    "shadow": ("201922", "4b2d2b"),
    "cord": ("a16c30", "eac581"),
}
materials = list(palette)
tile = 64
size = 512
atlas = np.ones((size, size, 4), dtype=np.float32)
noise = np.random.default_rng(217)
yy, xx = np.mgrid[0:tile, 0:tile] / (tile - 1)


def rgb(code):
    return np.array([int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def atlas_slot(surface, light):
    return (materials.index(surface) * 5 + light) % 8, (materials.index(surface) * 5 + light) // 8


for surface, (dark, bright) in palette.items():
    grain = noise.normal(0, .027, (tile, tile))
    brush = .08 * np.sin(xx * tau * 3 + yy * 5) + .05 * np.cos((xx - yy) * tau * 4)
    if surface in ("wood", "endwood", "trim"):
        brush = .15 * np.sin(xx * tau * 5 + np.cos(yy * tau) * .75)
    for light in range(5):
        col, row = atlas_slot(surface, light)
        value = .19 + light * .145 + grain + brush
        if surface == "paper":
            value = .12 + .89 * np.sin(pi * xx) ** 2 * np.sin(pi * yy) ** .45 + grain
        base, peak = rgb(dark), rgb(bright)
        patch = base + np.clip(value, 0, 1)[..., None] * (peak - base)
        atlas[row * tile:(row + 1) * tile, col * tile:(col + 1) * tile, :3] = patch

image = bpy.data.images.new("Temple painted atlas", size, size, alpha=False)
image.colorspace_settings.name = "sRGB"
image.pixels.foreach_set(atlas.ravel())
image.filepath_raw = str(ATLAS)
image.file_format = "PNG"
image.save()
image.pack()

material = bpy.data.materials.new("Temple painted atlas")
material.use_nodes = True
nodes = material.node_tree.nodes
nodes.clear()
texture = nodes.new("ShaderNodeTexImage")
texture.image = image
emission = nodes.new("ShaderNodeEmission")
output = nodes.new("ShaderNodeOutputMaterial")
material.node_tree.links.new(texture.outputs["Color"], emission.inputs["Color"])
material.node_tree.links.new(emission.outputs[0], output.inputs["Surface"])

vertices, faces, surfaces = [], [], []


def polygon(indices, surface):
    faces.append(indices)
    surfaces.append(surface)


def mesh_part(points, polygons, surface):
    first = len(vertices)
    vertices.extend(points)
    for face in polygons:
        polygon(tuple(first + index for index in face), surface)


def box(center, dimensions, surface):
    x, y, z = center
    a, b, c = [v / 2 for v in dimensions]
    mesh_part([(x + dx, y + dy, z + dz)
               for dz in (-c, c) for dy in (-b, b) for dx in (-a, a)],
              [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4),
               (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)], surface)


def beam(start, end, width, surface, sides=6, end_width=None):
    a, b = Vector(start), Vector(end)
    direction = (b - a).normalized()
    reference = Vector((0, 0, 1)) if abs(direction.z) < .94 else Vector((0, 1, 0))
    u = direction.cross(reference).normalized()
    v = direction.cross(u)
    points = []
    for center, diameter in ((a, width), (b, end_width or width)):
        for i in range(sides):
            angle = tau * i / sides + pi / sides
            points.append(tuple(center + diameter / 2 * (cos(angle) * u + sin(angle) * v)))
    polys = [tuple(reversed(range(sides))), tuple(range(sides, sides * 2))]
    for i in range(sides):
        following = (i + 1) % sides
        polys.append((i, following, following + sides, i + sides))
    mesh_part(points, polys, surface)


def line(points, width, surface, sides=5):
    points = [Vector(point) for point in points]
    reference = Vector((0, 0, 1))
    if abs((points[-1] - points[0]).normalized().z) > .85:
        reference = Vector((0, 1, 0))

    rings = []
    for i, point in enumerate(points):
        tangent = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        u = tangent.cross(reference).normalized()
        v = tangent.cross(u)
        for side in range(sides):
            angle = tau * side / sides + pi / sides
            rings.append(tuple(point + width / 2 * (cos(angle) * u + sin(angle) * v)))
    end = (len(points) - 1) * sides
    quads = [tuple(reversed(range(sides))), tuple(range(end, end + sides))]
    for ring in range(0, end, sides):
        for side in range(sides):
            next_side = (side + 1) % sides
            quads.append((ring + side, ring + next_side, ring + next_side + sides, ring + side + sides))
    mesh_part(rings, quads, surface)


# Ступени продолжают ось последних плит (+X). Первый проступь почти вровень с покрытием.
box((.12, 0, .068), (1.28, .96, .136), "stone")
box((.12, 0, .142), (1.30, .98, .037), "shadow")
box((.12, 0, .183), (1.31, .98, .058), "step")
box((.12, 0, .216), (1.28, .94, .022), "stone")
stair_edges = (-1.20, -1.03, -.86, -.69, -.515)
for i, (start, end) in enumerate(zip(stair_edges, stair_edges[1:])):
    height = .009 + i * .064
    length = end - start
    x = (start + end) / 2
    box((x, 0, height / 2), (length + .003, .96, height), "stone")
    box((x + .001, 0, height - .004), (length, .956, .010), "step")
    for side in (-1, 1):
        box((x + .001, side * .449, height + .001), (length, .058, .004), "step_edge")

# Левая пара стоек обрамляет проход с западного конца дороги.
facade_yaw = -pi * 36 / 180
facade_center = .075


def facade(point):
    x, y, z = point
    return (facade_center + x * cos(facade_yaw) - y * sin(facade_yaw),
            x * sin(facade_yaw) + y * cos(facade_yaw), z)


front_posts = ((-.70, 0), (.70, 0))
rear_posts = ((-.45, .21), (.66, .29))
for u, v in front_posts + rear_posts:
    x, y, _ = facade((u, v, 0))
    box((x, y, .270), (.175, .155, .112), "stone")
    box((x, y, .335), (.159, .145, .047), "trim")
    box((x, y, 1.115), (.135, .134, 1.55), "wood")
    box((x, y, 1.74), (.192, .173, .075), "endwood")
    box((x, y, 1.85), (.228, .190, .079), "trim")

# Верхние брусья следуют повороту фасада. Порог и алтарь остаются на оси дороги.
for (a, b) in ((front_posts[0], front_posts[1]), (front_posts[1], rear_posts[1]),
               (rear_posts[0], rear_posts[1]), (rear_posts[0], front_posts[0])):
    beam(facade((*a, 1.915)), facade((*b, 1.915)), .122, "wood", 4)
for direction in (-1, 1):
    x = .64 * direction
    beam(facade((x, 0, 1.75)), facade((x - direction * .16, 0, 1.955)), .068, "wood", 4)

# Центральный пик фасада выше заднего конька, углы карниза остаются загнутыми.
roof_sections = (0, .115, .24, .38, .52, .66, .79, .90, 1)
roof_levels = (2.34, 2.27, 2.19, 2.11, 2.055, 2.02, 2.00, 2.016, 2.08)


def roof(u, v, offset=0):
    t = abs(u)
    for i in range(1, len(roof_sections)):
        if t <= roof_sections[i] + 1e-6:
            a, b = roof_sections[i - 1:i + 1]
            height = roof_levels[i - 1] + (roof_levels[i] - roof_levels[i - 1]) * (t - a) / (b - a)
            break
    front_lift = .271 * max(0, -v) ** 1.55 * (1 - t) ** 1.6
    height += front_lift + .027 * abs(v) ** 4 + .051 * t ** 5 * abs(v) ** 3
    return facade((u * .94, v * (.41 + .043 * t ** 3), height + offset))


us = sorted({0, *roof_sections, *(-u for u in roof_sections)})
vs = [-1 + i / 3 for i in range(7)]
for i, u in enumerate(us[:-1]):
    for j, v in enumerate(vs[:-1]):
        nxt = us[i + 1]
        far = vs[j + 1]
        mesh_part([roof(u, v), roof(nxt, v), roof(nxt, far), roof(u, far)],
                  [(0, 1, 2, 3)], "slate")
        mesh_part([roof(u, v, -.085), roof(u, far, -.085),
                   roof(nxt, far, -.085), roof(nxt, v, -.085)], [(0, 1, 2, 3)], "shadow")
for v in (-1, 1):
    edge = [roof(u, v) for u in us]
    line(edge, .093, "edge")
    line([(x - sin(facade_yaw) * v * .032, y + cos(facade_yaw) * v * .032, z - .063)
          for x, y, z in edge], .026, "slate")
    # Резной фронтон следует нижней линии крыши и оставляет проём открытым.
    for i in range(len(us) - 1):
        u, nxt = us[i:i + 2]
        low = 2.145
        a, b = roof(u, v * .90, -.105), roof(nxt, v * .90, -.105)
        if min(a[2], b[2]) > low + .035:
            points = [a, b, (b[0], b[1], low), (a[0], a[1], low)]
            mesh_part(points, [(0, 1, 2, 3) if v > 0 else (0, 3, 2, 1)], "endwood")
for u in (-1, 1):
    line([roof(u, v) for v in vs], .078, "slate")

# Roll tiles cast a rhythmic line across each curved slope in the gameplay view.
for i in range(1, 10):
    v = -1 + i / 5
    for u, next_u in zip(us, us[1:]):
        mesh_part([roof(u, v - .019, .006), roof(next_u, v - .019, .006),
                   roof(next_u, v + .019, .006), roof(u, v + .019, .006)],
                  [(0, 1, 2, 3)], "edge")
line([roof(0, v, .036) for v in vs], .112, "edge")
line([roof(0, v, .090) for v in vs], .035, "trim")
for sign in (-1, 1):
    ridge = roof(0, sign, .04)
    ornament = (ridge, facade((0, sign * .423, ridge[2] + .037)),
                facade((0, sign * .414, ridge[2] + .065)))
    line(ornament, .054, "brass", 6)

# Под фронтоном виден золотой шнур, проём открыт до основания.
cord = [facade((x, -.086, 2.027 + .035 * (x / .40) ** 2))
        for x in (-.40, -.30, -.20, -.10, 0, .10, .20, .30, .40)]
line(cord, .036, "cord", 6)
for x in (-.22, 0, .22):
    h = 2.021 + .035 * (x / .40) ** 2
    beam(facade((x, -.086, h)), facade((x + .01, -.103, h - .046)), .050, "cord", 4, .024)

# Парные фонари по сторонам входа. Тёплый цвет запечён в атлас.
for u, v in front_posts:
    x, y, _ = facade((u, v - .070, 0))
    beam((x, y, 1.92), (x, y, 1.48), .031, "brass")
    box((x, y, 1.325), (.20, .18, .28), "paper")
    for z in (1.154, 1.486):
        box((x, y, z), (.25, .229, .057), "endwood")
        box((x, y, z - .039), (.22, .204, .027), "brass")
    for dx in (-.091, 0, .091):
        box((x + dx, y - .093, 1.32), (.023, .017, .30), "endwood")
    for dy in (-.082, .082):
        box((x - .103, y + dy, 1.32), (.017, .025, .30), "endwood")
    beam((x, y, 1.15), (x, y, 1.04), .038, "cord", 4, .065)

mesh = bpy.data.meshes.new("SanctuaryTemple")
mesh.from_pydata(vertices, [], faces)
mesh.update()
obj = bpy.data.objects.new("SanctuaryTemple", mesh)
scene.collection.objects.link(obj)
obj.data.materials.append(material)
uv = mesh.uv_layers.new(name="TempleAtlas")
lamp = Vector((-.41, -.50, .76)).normalized()

# Directional facets and small variations are preserved independently of scene lighting.
for face, surface in zip(mesh.polygons, surfaces):
    intensity = face.normal.dot(lamp) * .5 + .5
    level = max(0, min(4, round(intensity * 4 + rng.uniform(-.58, .58))))
    col, row = atlas_slot(surface, level)
    indices = list(face.loop_indices)
    corners = [(5, 5), (59, 5), (59, 59), (5, 59)]
    if len(indices) != 4:
        corners = [(32 + 24 * cos(tau * i / len(indices)), 32 + 24 * sin(tau * i / len(indices)))
                   for i in range(len(indices))]
    for index, (u, v) in zip(indices, corners):
        uv.data[index].uv = ((col * tile + u) / size, (row * tile + v) / size)

bpy.context.view_layer.objects.active = obj
obj.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "Environment_SanctuaryTemple.blend"), compress=True)
bpy.ops.export_scene.fbx(filepath=str(MODEL), use_selection=True, axis_forward="-Z", axis_up="Y",
                         bake_anim=False, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         mesh_smooth_type="FACE")
print(f"Temple: {len(mesh.vertices)} vertices, {sum(len(f.vertices) - 2 for f in mesh.polygons)} triangles")
