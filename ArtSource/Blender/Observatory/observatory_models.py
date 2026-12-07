"""Создаёт мастера «Обсерватории». Флаг --export экспортирует открытый .blend."""
from math import cos, pi, sin, tau
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Quaternion, Vector

HERE = Path(__file__).resolve().parent
ART = HERE.parents[2] / "Assets/_Game/Art"
MODELS = ART / "Models/Battlefield"


def texture_uv(x, y):
    return x / 1024, 1 - y / 512


def mesh(name, verts, faces, uvs):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    layer = data.uv_layers.new(name="BaseColor")
    for face, face_uv in zip(data.polygons, uvs):
        for loop, uv in zip(face.loop_indices, face_uv):
            layer.data[loop].uv = uv

    edit = bmesh.new()
    edit.from_mesh(data)
    bmesh.ops.recalc_face_normals(edit, faces=edit.faces)
    edit.to_mesh(data)
    edit.free()
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(bpy.data.materials["ObservatoryPaint"])
    return obj


def swatch(row, phase=0):
    return [texture_uv(48 + phase % 11 * 80 + x, 124 + row * 32 + y)
            for x, y in ((0, 7), (78, 7), (78, 23), (0, 23))]


def lathe(name, profile, sides, origin=(0, 0, 0), orientation=Quaternion(), offset=0):
    """Замкнутое тело вращения с отдельным оттенком для каждого яруса."""
    verts, faces, uvs = [], [], []
    for radius, height, _ in profile:
        for i in range(sides):
            angle = tau * (i + offset) / sides
            verts.append(orientation @ Vector((radius * cos(angle), radius * sin(angle), height)) + Vector(origin))

    faces.append(tuple(reversed(range(sides))))
    uvs.append(swatch(profile[0][2])[:1] * sides)
    for row, (_, _, tone) in enumerate(profile[1:]):
        for i in range(sides):
            a, b = i, (i + 1) % sides
            faces.append((row * sides + a, row * sides + b, (row + 1) * sides + b, (row + 1) * sides + a))
            lit = cos(tau * (i + offset + .5) / sides + 1.9)
            shift = 1 if lit > .64 else -1 if lit < -.45 else 0
            uvs.append(swatch(max(0, min(11, tone + shift)), i + row * 3))

    faces.append(tuple((len(profile) - 1) * sides + i for i in range(sides)))
    uvs.append(swatch(profile[-1][2], phase=4)[:1] * sides)
    return mesh(name, verts, faces, uvs)


def band(name, radius, width, depth, normal, center, atlas_row, engraved=True):
    # Грани металлического обода оставляют широкую полосу для делений.
    profile = ((-.50, -.28), (-.34, -.50), (.32, -.50), (.50, -.28),
               (.50, .28), (.32, .50), (-.34, .50), (-.50, .28))
    rotation = Vector((0, 0, 1)).rotation_difference(Vector(normal))
    segments = 64
    verts, faces, uvs = [], [], []
    for i in range(segments):
        theta = tau * i / segments
        for radial, axial in profile:
            r = radius + radial * width
            verts.append(Vector(center) + rotation @ Vector((r * cos(theta), r * sin(theta), depth * axial)))
    for i in range(segments):
        for j in range(len(profile)):
            after = (i + 1) % segments
            nxt = (j + 1) % len(profile)
            faces.append((i * 8 + j, after * 8 + j, after * 8 + nxt, i * 8 + nxt))
            if engraved and j in (1, 5):
                x = 24 + i * 976 / segments
                right = x + 976 / segments
                uvs.append([texture_uv(px, atlas_row + py) for px, py in
                            ((x, 7), (right, 7), (right, 43), (x, 43))])
            else:
                tone = (6, 5, 7, 5, 7, 5, 6, 4)[j] if engraved else (5, 8, 6, 5, 6, 8, 5, 4)[j]
                uvs.append(swatch(tone, i // 4))
    return mesh(name, verts, faces, uvs)


def armillary():
    lathe("OctagonalPlinth", ((.79, -.135, 0), (.79, -.079, 0), (.75, -.043, 1),
                             (.75, .010, 1), (.68, .055, 2), (.62, .065, 2)), 8, offset=.5)
    lathe("SteppedCoping", ((.63, .027, 1), (.63, .058, 1), (.60, .084, 2),
                           (.51, .084, 3), (.48, .127, 2), (.30, .127, 2)), 8, offset=.5)
    lathe("BronzeSocket", ((.34, .110, 4), (.34, .137, 5), (.31, .178, 6),
                          (.24, .178, 6), (.22, .192, 4)), 12, offset=.5)
    lathe("TaperedColumn", ((.21, .179, 1), (.19, .224, 2), (.125, .324, 1), (.145, .387, 8),
                            (.205, .410, 5), (.21, .452, 6), (.165, .478, 6)), 8, offset=.5)
    center = (0, 0, 1.062)
    meridian = Vector((.44, -.89, .14)).normalized()
    pole = Vector((.32, .30, .88)).normalized()
    band("GraduatedMeridian", .663, .093, .066, meridian, center, 6)
    band("GraduatedEquator", .557, .071, .053, pole, center, 64)
    band("InclinedEcliptic", .491, .046, .044, (-.56, .26, .79), center, 64, engraved=False)

    axle = Vector((.50, .12, .857)).normalized()
    orientation = Vector((0, 0, 1)).rotation_difference(axle)
    lathe("PolarAxis", ((.024, -.70, 5), (.024, .67, 6), (.017, .73, 7)), 8, center, orientation)
    for side in (-1, 1):
        lathe(f"AxleFinial{side:+d}", ((.048, -.030, 4), (.075, .0, 5), (.063, .040, 7), (.022, .078, 6)),
              10, Vector(center) + axle * (.677 * side), orientation if side > 0 else orientation @ Quaternion((1, 0, 0), pi))
    lathe("FacetedCelestialGlobe", ((.039, -.122, 8), (.102, -.085, 8), (.128, -.012, 9),
                                   (.125, .036, 9), (.083, .098, 10), (.025, .132, 10)),
          10, center, orientation, offset=.5)
    band("GlobeBelt", .126, .018, .029, axle, center, 64, engraved=False)

    for i in range(4):
        angle = pi * (.25 + i * .5)
        lathe(f"CopingStud{i + 1}", ((.027, .080, 4), (.033, .096, 5), (.018, .110, 7)),
              6, (.52 * cos(angle), .52 * sin(angle), 0.0))


def terrace():
    outline = ((-2.08, -.64), (-1.81, -.97), (1.81, -.97), (2.08, -.64),
               (2.08, .64), (1.81, .97), (-1.81, .97), (-2.08, .64))
    courses = ((1, -.132, 480), (1, -.103, 452), (.992, -.082, 435), (.98, -.064, 418))
    verts = [(x * scale, z * scale, height) for scale, height, _ in courses for x, z in outline]
    # Верхняя плоскость лежит под разметкой строительства и соседней дорогой.
    top = tuple(range(24, 32))
    faces = [tuple(reversed(range(8))), top]
    uvs = [[texture_uv(500, 485)] * 8,
           [texture_uv(512 + 464 * verts[i][0] / (2.08 * .98), 190 - 161 * verts[i][1] / (.97 * .98))
            for i in top]]
    lengths = [(Vector(outline[(i + 1) % 8]) - Vector(outline[i])).length for i in range(8)]
    for row in range(len(courses) - 1):
        x = 24
        for i, length in enumerate(lengths):
            a, b = i, (i + 1) % 8
            faces.append((row * 8 + a, row * 8 + b, (row + 1) * 8 + b, (row + 1) * 8 + a))
            right = x + 976 * length / sum(lengths)
            uvs.append([texture_uv(u, v) for u, v in
                        ((x, courses[row][2]), (right, courses[row][2]),
                         (right, courses[row + 1][2]), (x, courses[row + 1][2]))])
            x = right
    mesh("FlagstoneDeck", verts, faces, uvs)


def export(name):
    bpy.ops.object.select_all(action="DESELECT")
    objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    assert objects and bpy.context.scene.unit_settings.scale_length == 1
    for obj in objects:
        assert all(abs(n - 1) < 1e-6 for n in obj.scale)
        assert all(abs(n) < 1e-6 for n in (*obj.location, *obj.rotation_euler))
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    obj.data.calc_loop_triangles()
    assert len(obj.data.loop_triangles) <= 10000 and len(obj.data.materials) == 1
    print(f"{name}: {len(obj.data.loop_triangles)} triangles, one material")
    bpy.ops.export_scene.fbx(filepath=str(MODELS / f"{name}.fbx"), use_selection=True,
                             object_types={"MESH"}, global_scale=1, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             use_space_transform=True, bake_space_transform=True, use_mesh_modifiers=True,
                             mesh_smooth_type="FACE", use_triangles=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", use_custom_props=False)


if __name__ == "__main__":
    if "--export" in sys.argv:
        export(Path(bpy.data.filepath).stem)
    else:
        for suffix, author in (("Armillary", armillary), ("Terrace", terrace)):
            bpy.ops.wm.read_factory_settings(use_empty=True)
            bpy.context.scene.unit_settings.system = "METRIC"
            bpy.context.preferences.filepaths.save_version = 0
            name = f"Environment_Observatory{suffix}"
            resolution = 512 if suffix == "Armillary" else 1024
            texture_name = f"{name}_BaseColor_{resolution}.png"
            material = bpy.data.materials.new("ObservatoryPaint")
            material.use_nodes = True
            texture = material.node_tree.nodes.new("ShaderNodeTexImage")
            texture.image = bpy.data.images.load(str(ART / "Textures/Battlefield" / texture_name))
            texture.image.filepath = f"//../../../Assets/_Game/Art/Textures/Battlefield/{texture_name}"
            material.node_tree.links.new(texture.outputs["Color"], material.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
            author()
            bpy.ops.wm.save_as_mainfile(filepath=str(HERE / f"{name}.blend"), compress=True, relative_remap=False)
