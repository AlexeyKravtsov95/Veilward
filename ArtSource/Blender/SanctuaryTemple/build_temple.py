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
    "step": ("675c57", "cfb99a"),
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


# Blender +Y смотрит в глубину храма. Западный подход и pivot совпадают с осью дороги.
box((.03, 0, .075), (1.38, .98, .15), "stone")
box((.03, 0, .151), (1.40, .99, .046), "shadow")
box((.03, 0, .194), (1.42, .99, .09), "step")
box((.03, 0, .25), (1.30, .95, .045), "stone")
for i in range(4):
    x = -1.07 + i * .123
    h = .033 + i * .056
    box((x, 0, h / 2), (.15, .965, h), "stone")
    box((x - .008, 0, h), (.153, .985, .026), "step")
    for y in (-.455, .455):
        box((x, y, h + .035), (.16, .075, .07), "stone")

# Open sides keep the actual Heart sprite visible from the battle camera.
for x in (-.60, .75):
    for y in (-.36, .39):
        box((x, y, .29), (.23, .22, .155), "stone")
        box((x, y, .37), (.185, .175, .058), "trim")
        box((x, y, 1.16), (.14, .14, 1.60), "wood")
        box((x, y, 1.75), (.21, .19, .092), "endwood")
        box((x, y, 1.85), (.27, .23, .075), "trim")
    box((x, .04, 1.88), (.155, 1.00, .13), "wood")
for y in (-.36, .40):
    box((.075, y, 1.965), (1.63, .109, .086), "wood")
    box((.075, y, 2.055), (.88, .13, .046), "trim")
    for sign in (-1, 1):
        x = .075 + sign * .67
        beam((x, y, 1.71), (x - sign * .19, y, 1.95), .081, "wood", 4)

# A narrow rear screen frames the crystal with warm wood and leaves the west approach open.
for i in range(9):
    x = -.49 + .14 * i
    box((x, .56, .71), (.062, .08, .73), "endwood")
box((.07, .56, .49), (1.25, .085, .08), "wood")
box((.07, .56, 1.06), (1.25, .085, .075), "wood")

# Two concave roof slopes with upswept corners and a raised ridge cap.
roof_sections = (0, .115, .24, .38, .52, .66, .79, .90, 1)
roof_levels = (2.32, 2.25, 2.18, 2.105, 2.053, 2.018, 2.006, 2.021, 2.09)
center_x = .075


def roof(u, v, offset=0):
    t = abs(u)
    for i in range(1, len(roof_sections)):
        if t <= roof_sections[i] + 1e-6:
            a, b = roof_sections[i - 1:i + 1]
            height = roof_levels[i - 1] + (roof_levels[i] - roof_levels[i - 1]) * (t - a) / (b - a)
            break
    return (center_x + u * 1.02, v * (.48 + .045 * t ** 3),
            height + .032 * abs(v) ** 4 + .051 * t ** 5 * abs(v) ** 3 + offset)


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
    line([(x, y + v * .032, z - .063) for x, y, z in edge], .026, "slate")
    # Резной фронтон следует нижней линии крыши и оставляет проём открытым.
    for i in range(len(us) - 1):
        u, nxt = us[i:i + 2]
        low = 2.058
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
    line([(center_x, sign * .36, 2.39), (center_x, sign * .44, 2.416),
          (center_x, sign * .43, 2.448)], .057, "brass", 6)

# Braided threshold cord and three gold pendants identify the painted campaign shrine.
cord = [(.075 + x, -.416, 1.99 + .13 * (x / .47) ** 2) for x in
        (-.47, -.35, -.24, -.12, 0, .12, .24, .35, .47)]
line(cord, .036, "cord", 6)
for x in (-.27, 0, .27):
    h = 1.98 + .13 * (x / .47) ** 2
    beam((.075 + x, -.42, h), (.084 + x, -.44, h - .09), .051, "cord", 4, .024)

# Two hanging lanterns. Opaque warm paper is baked into the atlas; no real-time lights.
for x in (-.66, .81):
    y = -.40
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
