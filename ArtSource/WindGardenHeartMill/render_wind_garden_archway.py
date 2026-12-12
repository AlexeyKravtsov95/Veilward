"""Deterministic Blender 5.x renderer for the east-southeast opening vaulted stone archway and
phase-locked road threshold of the Wind Garden Windmill Heart, matched to Veilward's exact battle
orthographic camera and Ink & Lanterns aesthetic.

Usage:
    /Applications/Blender.app/Contents/MacOS/Blender --background \
        --python ArtSource/WindGardenHeartMill/render_wind_garden_archway.py
"""
import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
ROAD_TEX_PATH = str(REPO / "Assets/_Game/Art/Textures/Battlefield/BattleRoadFlagstone.png")
OUT_FULL = str(HERE / "WindGardenHeartMill_LowerArch.png")
OUT_STONE = str(HERE / "WindGardenHeartMill_LowerArchStone.png")


def u2b(ux: float, uy: float, uz: float) -> Vector:
    """Convert Unity left-handed (X east, Y up, Z north) into Blender right-handed (X east, Y north, Z up)."""
    return Vector((ux, uz, uy))


def srgb_to_lin(rgb255: tuple[int, int, int]) -> tuple[float, float, float]:
    return tuple(((c / 255.0) ** 2.2) for c in rgb255)


def aim_sun(light_obj, from_vec: Vector) -> None:
    z_ax = from_vec.normalized()
    x_ax = Vector((0.0, 0.0, 1.0)).cross(z_ax)
    if x_ax.length < 1e-4:
        x_ax = Vector((1.0, 0.0, 0.0))
    x_ax.normalize()
    y_ax = z_ax.cross(x_ax).normalized()
    light_obj.matrix_world = Matrix((
        (x_ax.x, y_ax.x, z_ax.x, 0.0),
        (x_ax.y, y_ax.y, z_ax.y, 0.0),
        (x_ax.z, y_ax.z, z_ax.z, 0.0),
        (0.0, 0.0, 0.0, 1.0),
    ))


def build_and_render() -> None:
    rng = random.Random(4037)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 32
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 896
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.compression = 15
    scene.render.use_stamp_date = False
    scene.render.use_stamp_time = False
    scene.render.use_stamp_render_time = False
    scene.render.use_stamp_frame = False
    scene.render.use_stamp_scene = False
    scene.render.use_stamp_camera = False
    scene.render.use_stamp_filename = False
    scene.render.use_stamp_memory = False
    scene.render.use_stamp_hostname = False
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"

    # Exact Veilward battle orthographic camera matching WindGardenHeartMill sprite (1024x896, height=2.42u)
    cam_pos_b = u2b(-2.2, 10.6, -13.6)
    cam_tgt_b = u2b(-0.5, 0.18, -0.15)
    fwd_b = (cam_tgt_b - cam_pos_b).normalized()
    right_b = fwd_b.cross(Vector((0.0, 0.0, 1.0))).normalized()
    up_b = right_b.cross(fwd_b).normalized()

    mill_h = 2.42
    mill_w = mill_h * (1024.0 / 896.0)
    pivot_u, pivot_v = 0.4673, 0.1462
    socket_x, socket_y = 0.02, 0.0
    y0 = -0.053  # BattleEnvironmentBuilder.RoadSurfaceY = -0.065 + 0.012
    heart_b = u2b(1.0, y0, 2.0)
    pivot_world_b = heart_b + right_b * socket_x + up_b * socket_y
    frame_center_b = (
        pivot_world_b
        + right_b * ((0.5 - pivot_u) * mill_w)
        + up_b * ((0.5 - pivot_v) * mill_h)
    )

    cam_data = bpy.data.cameras.new("VeilwardCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = mill_w
    cam_data.clip_start = 0.1
    cam_data.clip_end = 100.0
    cam_obj = bpy.data.objects.new("VeilwardCam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    cam_rot = Matrix((
        (right_b.x, up_b.x, -fwd_b.x, 0.0),
        (right_b.y, up_b.y, -fwd_b.y, 0.0),
        (right_b.z, up_b.z, -fwd_b.z, 0.0),
        (0.0, 0.0, 0.0, 1.0),
    ))
    cam_obj.matrix_world = Matrix.Translation(frame_center_b - fwd_b * 15.0) @ cam_rot

    # Warm daylight calibrated so outer sandstone matches the painted windmill drum (lit ~196,164,127)
    # while the recessed vaulted chamber behind the Heart stays deep twilight dark.
    sun_data = bpy.data.lights.new("SunKey", type="SUN")
    sun_data.energy = 6.35
    sun_data.color = (1.0, 0.94, 0.84)
    sun_data.angle = math.radians(14.0)
    sun_obj = bpy.data.objects.new("SunKey", sun_data)
    scene.collection.objects.link(sun_obj)
    aim_sun(sun_obj, Vector((0.32, -0.66, 0.68)))

    fill_data = bpy.data.lights.new("SkyFill", type="SUN")
    fill_data.energy = 1.32
    fill_data.color = (0.78, 0.82, 0.88)
    fill_data.use_shadow = False
    fill_obj = bpy.data.objects.new("SkyFill", fill_data)
    scene.collection.objects.link(fill_obj)
    aim_sun(fill_obj, Vector((-0.62, -0.36, 0.70)))

    # Subtle turquoise Heart bounce illuminating the dark recessed stone interior
    glow_data = bpy.data.lights.new("HeartBounce", type="POINT")
    glow_data.energy = 3.2
    glow_data.color = (0.10, 0.90, 0.96)
    glow_data.shadow_soft_size = 0.22
    glow_obj = bpy.data.objects.new("HeartBounce", glow_data)
    scene.collection.objects.link(glow_obj)
    glow_obj.location = u2b(1.00, y0 + 0.26, 2.00)

    world = bpy.data.worlds.new("World")
    scene.world = world
    bg_n = world.node_tree.nodes["Background"]
    bg_n.inputs["Color"].default_value = (0.36, 0.37, 0.40, 1.0)
    bg_n.inputs["Strength"].default_value = 0.65

    road_img = bpy.data.images.load(ROAD_TEX_PATH)

    def make_stone_mat(
        name: str,
        base_rgb255: tuple[int, int, int],
        dark_rgb255: tuple[int, int, int],
        noise_scale: float = 7.5,
        ao_strength: float = 0.40,
    ):
        m = bpy.data.materials.new(name)
        nt = m.node_tree
        nt.nodes.clear()
        out_n = nt.nodes.new("ShaderNodeOutputMaterial")
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Roughness"].default_value = 0.97
        bsdf.inputs["Specular IOR Level"].default_value = 0.02

        tex_coord = nt.nodes.new("ShaderNodeTexCoord")
        noise1 = nt.nodes.new("ShaderNodeTexNoise")
        noise1.inputs["Scale"].default_value = noise_scale
        noise1.inputs["Detail"].default_value = 7.0
        noise1.inputs["Roughness"].default_value = 0.65
        nt.links.new(tex_coord.outputs["Object"], noise1.inputs["Vector"])

        noise2 = nt.nodes.new("ShaderNodeTexNoise")
        noise2.inputs["Scale"].default_value = noise_scale * 2.8
        noise2.inputs["Detail"].default_value = 5.0
        nt.links.new(tex_coord.outputs["Object"], noise2.inputs["Vector"])

        mix_n = nt.nodes.new("ShaderNodeMix")
        mix_n.data_type = "FLOAT"
        mix_n.inputs["Factor"].default_value = 0.35
        nt.links.new(noise1.outputs["Fac"], mix_n.inputs["A"])
        nt.links.new(noise2.outputs["Fac"], mix_n.inputs["B"])

        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.28
        ramp.color_ramp.elements[1].position = 0.72
        nt.links.new(mix_n.outputs["Result"], ramp.inputs["Fac"])

        mix_col = nt.nodes.new("ShaderNodeMix")
        mix_col.data_type = "RGBA"
        mix_col.inputs["A"].default_value = (*srgb_to_lin(dark_rgb255), 1.0)
        mix_col.inputs["B"].default_value = (*srgb_to_lin(base_rgb255), 1.0)
        nt.links.new(ramp.outputs["Color"], mix_col.inputs["Factor"])

        ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
        ao.samples = 16
        ao.inputs["Distance"].default_value = 0.20
        ao_pow = nt.nodes.new("ShaderNodeMath")
        ao_pow.operation = "POWER"
        ao_pow.inputs[1].default_value = 1.50
        nt.links.new(ao.outputs["AO"], ao_pow.inputs[0])

        mix_ao = nt.nodes.new("ShaderNodeMix")
        mix_ao.data_type = "RGBA"
        mix_ao.blend_type = "MULTIPLY"
        mix_ao.inputs["Factor"].default_value = ao_strength
        nt.links.new(mix_col.outputs["Result"], mix_ao.inputs["A"])
        nt.links.new(ao_pow.outputs["Value"], mix_ao.inputs["B"])

        bump = nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.08
        bump.inputs["Distance"].default_value = 0.015
        nt.links.new(noise1.outputs["Fac"], bump.inputs["Height"])

        nt.links.new(mix_ao.outputs["Result"], bsdf.inputs["Base Color"])
        nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
        nt.links.new(bsdf.outputs["BSDF"], out_n.inputs["Surface"])
        return m

    # Unlit dark warm espresso ink outline (#241A14) matching Veilward Ink & Lanterns contours
    mat_ink = bpy.data.materials.new("InkOutline")
    mat_ink.use_backface_culling = True
    nt_i = mat_ink.node_tree
    nt_i.nodes.clear()
    out_i = nt_i.nodes.new("ShaderNodeOutputMaterial")
    em_i = nt_i.nodes.new("ShaderNodeEmission")
    em_i.inputs["Color"].default_value = (*srgb_to_lin((36, 26, 20)), 1.0)
    em_i.inputs["Strength"].default_value = 1.0
    nt_i.links.new(em_i.outputs["Emission"], out_i.inputs["Surface"])

    stone_mats = [
        make_stone_mat("StoneWarmA", (214, 180, 138), (164, 134, 102), noise_scale=7.5),
        make_stone_mat("StoneWarmB", (202, 168, 128), (150, 122, 94), noise_scale=6.8),
        make_stone_mat("StoneLit", (224, 192, 148), (174, 144, 110), noise_scale=8.2),
        make_stone_mat("StoneTaupe", (188, 158, 124), (140, 116, 92), noise_scale=7.0),
    ]
    mat_mortar = make_stone_mat("Mortar", (46, 36, 30), (26, 20, 18), noise_scale=10.0, ao_strength=0.65)
    mat_soffit = make_stone_mat("Soffit", (70, 62, 62), (36, 32, 36), noise_scale=7.0, ao_strength=0.70)
    mat_interior = make_stone_mat("InteriorWall", (24, 32, 44), (10, 15, 25), noise_scale=6.5, ao_strength=0.84)
    mat_chamber_dark = make_stone_mat("ChamberBack", (13, 19, 29), (7, 11, 18), noise_scale=5.5, ao_strength=0.88)
    mat_socket_rim = make_stone_mat("SocketRim", (196, 164, 124), (138, 114, 88), noise_scale=9.0, ao_strength=0.50)

    # Radial gradient recessed turquoise crystal well
    mat_socket_pool = bpy.data.materials.new("SocketPool")
    nt_p = mat_socket_pool.node_tree
    nt_p.nodes.clear()
    out_p = nt_p.nodes.new("ShaderNodeOutputMaterial")
    em_p = nt_p.nodes.new("ShaderNodeEmission")
    em_p.inputs["Strength"].default_value = 0.96
    tc_p = nt_p.nodes.new("ShaderNodeTexCoord")
    grad_p = nt_p.nodes.new("ShaderNodeTexGradient")
    grad_p.gradient_type = "SPHERICAL"
    map_p = nt_p.nodes.new("ShaderNodeMapping")
    map_p.inputs["Scale"].default_value = (6.8, 6.8, 6.8)
    nt_p.links.new(tc_p.outputs["Object"], map_p.inputs["Vector"])
    nt_p.links.new(map_p.outputs["Vector"], grad_p.inputs["Vector"])
    ramp_p = nt_p.nodes.new("ShaderNodeValToRGB")
    ramp_p.color_ramp.elements[0].position = 0.05
    ramp_p.color_ramp.elements[0].color = (*srgb_to_lin((14, 72, 78)), 1.0)
    e_mid = ramp_p.color_ramp.elements.new(0.45)
    e_mid.color = (*srgb_to_lin((34, 168, 166)), 1.0)
    ramp_p.color_ramp.elements[2].position = 0.92
    ramp_p.color_ramp.elements[2].color = (*srgb_to_lin((108, 242, 232)), 1.0)
    nt_p.links.new(grad_p.outputs["Fac"], ramp_p.inputs["Fac"])
    nt_p.links.new(ramp_p.outputs["Color"], em_p.inputs["Color"])
    nt_p.links.new(em_p.outputs["Emission"], out_p.inputs["Surface"])

    # Phase-locked road threshold material matching Unity MAT_Battle_RoadFlagstone outside the portal
    # and darkening smoothly beneath the vaulted stone arch shadow with a subtle turquoise floor aura.
    mat_road = bpy.data.materials.new("RoadThreshold")
    nt = mat_road.node_tree
    nt.nodes.clear()
    out_n = nt.nodes.new("ShaderNodeOutputMaterial")
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = road_img
    tex_n.extension = "REPEAT"

    em_sun = nt.nodes.new("ShaderNodeEmission")
    em_sun.inputs["Strength"].default_value = 0.965
    nt.links.new(tex_n.outputs["Color"], em_sun.inputs["Color"])

    mul_sh = nt.nodes.new("ShaderNodeMix")
    mul_sh.data_type = "RGBA"
    mul_sh.blend_type = "MULTIPLY"
    mul_sh.inputs["Factor"].default_value = 1.0
    mul_sh.inputs["B"].default_value = (*srgb_to_lin((92, 106, 122)), 1.0)
    nt.links.new(tex_n.outputs["Color"], mul_sh.inputs["A"])

    geom = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geom.outputs["Position"], sep.inputs["Vector"])

    dx_s = nt.nodes.new("ShaderNodeMath")
    dx_s.operation = "SUBTRACT"
    dx_s.inputs[1].default_value = 1.0
    dy_s = nt.nodes.new("ShaderNodeMath")
    dy_s.operation = "SUBTRACT"
    dy_s.inputs[1].default_value = 2.0
    nt.links.new(sep.outputs["X"], dx_s.inputs[0])
    nt.links.new(sep.outputs["Y"], dy_s.inputs[0])
    dx2 = nt.nodes.new("ShaderNodeMath")
    dx2.operation = "MULTIPLY"
    dy2 = nt.nodes.new("ShaderNodeMath")
    dy2.operation = "MULTIPLY"
    nt.links.new(dx_s.outputs["Value"], dx2.inputs[0])
    nt.links.new(dx_s.outputs["Value"], dx2.inputs[1])
    nt.links.new(dy_s.outputs["Value"], dy2.inputs[0])
    nt.links.new(dy_s.outputs["Value"], dy2.inputs[1])
    d2 = nt.nodes.new("ShaderNodeMath")
    d2.operation = "ADD"
    nt.links.new(dx2.outputs["Value"], d2.inputs[0])
    nt.links.new(dy2.outputs["Value"], d2.inputs[1])
    dist_sock = nt.nodes.new("ShaderNodeMath")
    dist_sock.operation = "SQRT"
    nt.links.new(d2.outputs["Value"], dist_sock.inputs[0])

    glow_fall = nt.nodes.new("ShaderNodeMapRange")
    glow_fall.clamp = True
    glow_fall.interpolation_type = "SMOOTHSTEP"
    glow_fall.inputs["From Min"].default_value = 0.20
    glow_fall.inputs["From Max"].default_value = 0.48
    glow_fall.inputs["To Min"].default_value = 0.30
    glow_fall.inputs["To Max"].default_value = 0.0
    nt.links.new(dist_sock.outputs["Value"], glow_fall.inputs["Value"])

    add_cyan = nt.nodes.new("ShaderNodeMix")
    add_cyan.data_type = "RGBA"
    add_cyan.blend_type = "SCREEN"
    add_cyan.inputs["B"].default_value = (*srgb_to_lin((46, 206, 212)), 1.0)
    nt.links.new(glow_fall.outputs["Result"], add_cyan.inputs["Factor"])
    nt.links.new(mul_sh.outputs["Result"], add_cyan.inputs["A"])

    em_dark = nt.nodes.new("ShaderNodeEmission")
    em_dark.inputs["Strength"].default_value = 0.88
    nt.links.new(add_cyan.outputs["Result"], em_dark.inputs["Color"])

    sub_z = nt.nodes.new("ShaderNodeMath")
    sub_z.operation = "SUBTRACT"
    sub_z.inputs[1].default_value = 2.0
    nt.links.new(sep.outputs["Y"], sub_z.inputs[0])
    mul_z = nt.nodes.new("ShaderNodeMath")
    mul_z.operation = "MULTIPLY"
    mul_z.inputs[1].default_value = 0.92
    nt.links.new(sub_z.outputs["Value"], mul_z.inputs[0])
    sub_x = nt.nodes.new("ShaderNodeMath")
    sub_x.operation = "SUBTRACT"
    sub_x.inputs[1].default_value = 1.13
    nt.links.new(sep.outputs["X"], sub_x.inputs[0])
    p_coord = nt.nodes.new("ShaderNodeMath")
    p_coord.operation = "SUBTRACT"
    nt.links.new(sub_x.outputs["Value"], p_coord.inputs[0])
    nt.links.new(mul_z.outputs["Value"], p_coord.inputs[1])

    map_sh = nt.nodes.new("ShaderNodeMapRange")
    map_sh.clamp = True
    map_sh.interpolation_type = "SMOOTHSTEP"
    map_sh.inputs["From Min"].default_value = -0.02
    map_sh.inputs["From Max"].default_value = 0.36
    map_sh.inputs["To Min"].default_value = 0.0
    map_sh.inputs["To Max"].default_value = 1.0
    nt.links.new(p_coord.outputs["Value"], map_sh.inputs["Value"])

    mix_road = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(map_sh.outputs["Result"], mix_road.inputs["Fac"])
    nt.links.new(em_dark.outputs["Emission"], mix_road.inputs[1])
    nt.links.new(em_sun.outputs["Emission"], mix_road.inputs[2])
    nt.links.new(mix_road.outputs["Shader"], out_n.inputs["Surface"])

    def add_block(
        name: str,
        corners: list[Vector],
        mat,
        bevel_w: float = 0.011,
        add_outline: bool = True,
        outline_t: float = 0.0082,
    ):
        bm = bmesh.new()
        vs = [bm.verts.new(c) for c in corners]
        for face_idx in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
            bm.faces.new([vs[i] for i in face_idx])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel_w > 0.0:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel_w, segments=2, affect="EDGES", clamp_overlap=True)
        mesh = bpy.data.meshes.new(name)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        obj.data.materials.append(mat)
        if add_outline:
            obj.data.materials.append(mat_ink)
            mod = obj.modifiers.new("InkHull", "SOLIDIFY")
            mod.thickness = outline_t
            mod.offset = 1.0
            mod.use_flip_normals = True
            mod.material_offset = 1
            mod.use_rim = False
        scene.collection.objects.link(obj)
        return obj

    # 1. Exact phase-locked road threshold (matches CreateRoundedRouteMesh UV on WindGardenRoute!)
    bm_r = bmesh.new()
    uv_layer = bm_r.loops.layers.uv.new("UVMap")
    xs = [0.64, 0.94, 1.24, 1.44, 1.56, 1.84, 2.16]
    zs = [1.52, 1.62, 2.38, 2.48]
    rep = 0.48
    acc_const = 18.36382  # exact cumulative path distance of WindGardenRoute up to x=0 on final segment
    grid_v = {}
    for ix, x in enumerate(xs):
        for iz, z in enumerate(zs):
            grid_v[(ix, iz)] = bm_r.verts.new(u2b(x, y0, z))
    for ix in range(len(xs) - 1):
        for iz in range(len(zs) - 1):
            if xs[ix + 1] <= 1.45 and iz == 2:
                continue
            f = bm_r.faces.new([
                grid_v[(ix, iz)],
                grid_v[(ix + 1, iz)],
                grid_v[(ix + 1, iz + 1)],
                grid_v[(ix, iz + 1)],
            ])
            u0 = (acc_const - xs[ix]) * rep
            u1 = (acc_const - xs[ix + 1]) * rep
            vv0 = (2.48 - zs[iz]) / 0.96
            vv1 = (2.48 - zs[iz + 1]) / 0.96
            for loop, uv in zip(f.loops, [(u0, vv0), (u1, vv0), (u1, vv1), (u0, vv1)]):
                loop[uv_layer].uv = uv
    mesh_r = bpy.data.meshes.new("ThresholdRoad")
    bm_r.to_mesh(mesh_r)
    bm_r.free()
    obj_r = bpy.data.objects.new("ThresholdRoad", mesh_r)
    obj_r.data.materials.append(mat_road)
    scene.collection.objects.link(obj_r)

    # 2. Carved circular sandstone socket + turquoise crystal well at exact Finish (1.0, y0, 2.0)
    bm_s = bmesh.new()
    n_s = 32
    r_in, r_out, h_rim = 0.145, 0.222, 0.026
    v_bi, v_bo, v_ti, v_to = [], [], [], []
    for k in range(n_s):
        a = (k / n_s) * 2.0 * math.pi
        ca, sa = math.cos(a), math.sin(a)
        v_bi.append(bm_s.verts.new(u2b(1.0 + r_in * ca, y0, 2.0 + r_in * sa)))
        v_bo.append(bm_s.verts.new(u2b(1.0 + r_out * ca, y0, 2.0 + r_out * sa)))
        v_ti.append(bm_s.verts.new(u2b(1.0 + (r_in + 0.009) * ca, y0 + h_rim, 2.0 + (r_in + 0.009) * sa)))
        v_to.append(bm_s.verts.new(u2b(1.0 + (r_out - 0.010) * ca, y0 + h_rim, 2.0 + (r_out - 0.010) * sa)))
    for k in range(n_s):
        kn = (k + 1) % n_s
        bm_s.faces.new([v_bo[k], v_bo[kn], v_to[kn], v_to[k]])
        bm_s.faces.new([v_to[k], v_to[kn], v_ti[kn], v_ti[k]])
        bm_s.faces.new([v_ti[k], v_ti[kn], v_bi[kn], v_bi[k]])
    bmesh.ops.recalc_face_normals(bm_s, faces=bm_s.faces)
    bmesh.ops.bevel(bm_s, geom=list(bm_s.edges), offset=0.004, segments=2, affect="EDGES", clamp_overlap=True)
    mesh_s = bpy.data.meshes.new("SocketRing")
    bm_s.to_mesh(mesh_s)
    bm_s.free()
    obj_s = bpy.data.objects.new("SocketRing", mesh_s)
    obj_s.data.materials.append(mat_socket_rim)
    obj_s.data.materials.append(mat_ink)
    mod_s = obj_s.modifiers.new("InkHull", "SOLIDIFY")
    mod_s.thickness = 0.0068
    mod_s.offset = 1.0
    mod_s.use_flip_normals = True
    mod_s.material_offset = 1
    mod_s.use_rim = False
    scene.collection.objects.link(obj_s)

    for k in range(8):
        a = (k / 8.0) * 2.0 * math.pi + 0.2
        ca, sa = math.cos(a), math.sin(a)
        pa, pb = -sa * 0.0042, ca * 0.0042
        add_block(
            f"SocketGroove_{k}",
            [
                u2b(1.0 + 0.152 * ca - pa, y0 + h_rim - 0.002, 2.0 + 0.152 * sa - pb),
                u2b(1.0 + 0.214 * ca - pa, y0 + h_rim - 0.002, 2.0 + 0.214 * sa - pb),
                u2b(1.0 + 0.214 * ca + pa, y0 + h_rim - 0.002, 2.0 + 0.214 * sa + pb),
                u2b(1.0 + 0.152 * ca + pa, y0 + h_rim - 0.002, 2.0 + 0.152 * sa + pb),
                u2b(1.0 + 0.152 * ca - pa, y0 + h_rim + 0.003, 2.0 + 0.152 * sa - pb),
                u2b(1.0 + 0.214 * ca - pa, y0 + h_rim + 0.003, 2.0 + 0.214 * sa - pb),
                u2b(1.0 + 0.214 * ca + pa, y0 + h_rim + 0.003, 2.0 + 0.214 * sa + pb),
                u2b(1.0 + 0.152 * ca + pa, y0 + h_rim + 0.003, 2.0 + 0.152 * sa + pb),
            ],
            mat_mortar,
            bevel_w=0.0,
            add_outline=False,
        )

    bpy.ops.mesh.primitive_cylinder_add(vertices=36, radius=0.149, depth=0.014, location=u2b(1.0, y0 + 0.009, 2.0))
    bpy.context.active_object.data.materials.append(mat_socket_pool)

    # 3. East-southeast opening vaulted Romanesque stone archway straddling both road curbs
    S = Vector((0.71, 1.61, y0))
    N = Vector((1.52, 2.45, y0))
    P_c = (S + N) * 0.5
    T_vec = N - S
    span = T_vec.length
    T_dir = T_vec.normalized()
    UP_dir = Vector((0.0, 0.0, 1.0))
    VAULT_IN = Vector((-0.992, 0.125, 0.0)).normalized()

    half_in = span * 0.5
    ring_w = 0.126
    spring_h = 0.30
    arch_h = 0.48
    depth_soffit = 0.20
    depth_vault = 0.42

    def arch_height(ang: float, r_h: float) -> float:
        return r_h * (max(0.0, math.sin(ang)) ** 0.78)

    def pt3(s: float, h: float, d_in: float, shrink: float = 1.0) -> Vector:
        return P_c + T_dir * (s * shrink) + UP_dir * (h * shrink) + VAULT_IN * d_in

    def build_pier(prefix: str, s_in: float, s_out: float, d_front: float, d_back_pier: float) -> None:
        sgn = 1.0 if s_out > s_in else -1.0
        plinth_h = 0.066
        s0_p = s_in - sgn * 0.008
        s1_p = s_out + sgn * 0.008
        df_p = d_front - 0.014
        db_p = d_back_pier + 0.010
        add_block(
            f"{prefix}_Plinth",
            [
                pt3(s0_p, 0.0, df_p), pt3(s1_p, 0.0, df_p), pt3(s1_p, 0.0, db_p), pt3(s0_p, 0.0, db_p),
                pt3(s0_p, plinth_h, df_p + 0.007), pt3(s1_p - sgn * 0.006, plinth_h, df_p + 0.007),
                pt3(s1_p - sgn * 0.006, plinth_h, db_p), pt3(s0_p, plinth_h, db_p),
            ],
            stone_mats[3],
            bevel_w=0.010,
            outline_t=0.0088,
        )

        y_cur = plinth_h + 0.004
        for ci, ch in enumerate([0.098, 0.094]):
            j_s = rng.uniform(-0.004, 0.005)
            j_f = rng.uniform(-0.005, 0.004)
            s0 = s_in
            s1 = s_out + sgn * j_s
            df = d_front + j_f
            add_block(
                f"{prefix}_Block_{ci}",
                [
                    pt3(s0, y_cur, df), pt3(s1, y_cur, df), pt3(s1, y_cur, d_back_pier), pt3(s0, y_cur, d_back_pier),
                    pt3(s0, y_cur + ch, df), pt3(s1, y_cur + ch, df),
                    pt3(s1, y_cur + ch, d_back_pier), pt3(s0, y_cur + ch, d_back_pier),
                ],
                stone_mats[(ci + (1 if sgn > 0 else 0)) % len(stone_mats)],
                bevel_w=0.012,
                outline_t=0.0088,
            )
            y_cur += ch + 0.004

        cap_h = 0.044
        s0_c = s_in - sgn * 0.009
        s1_c = s_out + sgn * 0.014
        df_c = d_front - 0.013
        add_block(
            f"{prefix}_Capital",
            [
                pt3(s0_c, y_cur, df_c), pt3(s1_c, y_cur, df_c), pt3(s1_c, y_cur, d_back_pier), pt3(s0_c, y_cur, d_back_pier),
                pt3(s0_c, y_cur + cap_h, df_c - 0.004), pt3(s1_c + sgn * 0.005, y_cur + cap_h, df_c - 0.004),
                pt3(s1_c + sgn * 0.005, y_cur + cap_h, d_back_pier), pt3(s0_c, y_cur + cap_h, d_back_pier),
            ],
            stone_mats[2],
            bevel_w=0.009,
            outline_t=0.0088,
        )

    build_pier("SouthPier", -half_in, -(half_in + ring_w + 0.004), -0.015, 0.22)
    build_pier("NorthPier", +half_in, +(half_in + ring_w + 0.018), -0.015, 0.28)

    # Warm sandstone connector courses sealing the left windmill drum into the South Pier & arch shoulder
    for bi, (by0, by1, x0_b, x1_b, z0_b, z1_b) in enumerate([
        (0.00, 0.11, 0.35, 0.64, 1.56, 1.84),
        (0.11, 0.23, 0.34, 0.62, 1.58, 1.86),
        (0.23, 0.43, 0.33, 0.60, 1.58, 1.88),
    ]):
        add_block(
            f"DrumJoin_{bi}",
            [
                u2b(x0_b, y0 + by0, z0_b), u2b(x1_b, y0 + by0, z0_b),
                u2b(x1_b, y0 + by0, z1_b), u2b(x0_b, y0 + by0, z1_b),
                u2b(x0_b, y0 + by1, z0_b), u2b(x1_b, y0 + by1, z0_b),
                u2b(x1_b, y0 + by1, z1_b), u2b(x0_b, y0 + by1, z1_b),
            ],
            stone_mats[(bi + 1) % 4],
            bevel_w=0.012,
            outline_t=0.0082,
        )

    # Stepped North Stone Buttress anchoring the flagpole masts behind the north curb (z=2.48)
    for bi, (bx0, bx1, by0, by1, bz0, bz1) in enumerate([
        (1.26, 1.62, y0, y0 + 0.17, 2.47, 2.66),
        (1.34, 1.60, y0 + 0.17, y0 + 0.30, 2.49, 2.64),
    ]):
        add_block(
            f"NorthButtress_{bi}",
            [
                u2b(bx0, by0, bz0), u2b(bx1, by0, bz0), u2b(bx1, by0, bz1), u2b(bx0, by0, bz1),
                u2b(bx0, by1, bz0), u2b(bx1, by1, bz0), u2b(bx1, by1, bz1), u2b(bx0, by1, bz1),
            ],
            stone_mats[(bi + 1) % 4],
            bevel_w=0.011,
            outline_t=0.0085,
        )

    # 13 hand-chiseled voussoir arch stones with keystone
    n_vous = 13
    y_spring = spring_h + 0.018
    for i in range(n_vous):
        ang0 = math.pi * (1.0 - i / n_vous) + 0.006
        ang1 = math.pi * (1.0 - (i + 1) / n_vous) - 0.006
        is_keystone = i == n_vous // 2
        extra_r = 0.024 if is_keystone else rng.uniform(-0.006, 0.009)
        d_f = -0.030 if is_keystone else (-0.016 + rng.uniform(-0.005, 0.005))
        d_b = depth_soffit + rng.uniform(-0.007, 0.010)
        r_in_s, r_in_h = half_in, arch_h
        r_out_s, r_out_h = half_in + ring_w + extra_r, arch_h + ring_w + extra_r
        add_block(
            f"Voussoir_{i:02d}",
            [
                pt3(r_in_s * math.cos(ang0), y_spring + arch_height(ang0, r_in_h), d_f),
                pt3(r_out_s * math.cos(ang0), y_spring + arch_height(ang0, r_out_h), d_f),
                pt3(r_out_s * math.cos(ang1), y_spring + arch_height(ang1, r_out_h), d_f),
                pt3(r_in_s * math.cos(ang1), y_spring + arch_height(ang1, r_in_h), d_f),
                pt3(r_in_s * math.cos(ang0), y_spring + arch_height(ang0, r_in_h), d_b),
                pt3(r_out_s * math.cos(ang0), y_spring + arch_height(ang0, r_out_h), d_b),
                pt3(r_out_s * math.cos(ang1), y_spring + arch_height(ang1, r_out_h), d_b),
                pt3(r_in_s * math.cos(ang1), y_spring + arch_height(ang1, r_in_h), d_b),
            ],
            stone_mats[2] if is_keystone else stone_mats[i % len(stone_mats)],
            bevel_w=0.011,
            outline_t=0.0088,
        )

    # Vault roof stone courses receding smoothly into the windmill base beneath the lower-right sail
    n_roof = 9
    for row, (d0, d1, shrink0, shrink1) in enumerate([
        (depth_soffit - 0.01, depth_soffit + 0.12, 0.99, 0.96),
        (depth_soffit + 0.11, depth_vault, 0.96, 0.92),
    ]):
        for i in range(n_roof):
            offset = 0.04 if row == 1 else 0.0
            a0 = min(math.pi * 0.88, math.pi * (1.0 - (i + offset) / n_roof) + 0.008)
            a1 = max(0.04, math.pi * (1.0 - (i + 1 + offset) / n_roof) - 0.008)
            if a0 <= a1 + 0.04:
                continue
            r_in_s, r_in_h = half_in + 0.01, arch_h + 0.01
            r_out_s = half_in + ring_w - 0.006 + rng.uniform(-0.005, 0.007)
            r_out_h = arch_h + ring_w - 0.006 + rng.uniform(-0.005, 0.007)
            add_block(
                f"VaultRoof_{row}_{i:02d}",
                [
                    pt3(r_in_s * math.cos(a0), y_spring + arch_height(a0, r_in_h), d0, shrink=shrink0),
                    pt3(r_out_s * math.cos(a0), y_spring + arch_height(a0, r_out_h), d0, shrink=shrink0),
                    pt3(r_out_s * math.cos(a1), y_spring + arch_height(a1, r_out_h), d0, shrink=shrink0),
                    pt3(r_in_s * math.cos(a1), y_spring + arch_height(a1, r_in_h), d0, shrink=shrink0),
                    pt3(r_in_s * math.cos(a0), y_spring + arch_height(a0, r_in_h), d1, shrink=shrink1),
                    pt3(r_out_s * math.cos(a0), y_spring + arch_height(a0, r_out_h), d1, shrink=shrink1),
                    pt3(r_out_s * math.cos(a1), y_spring + arch_height(a1, r_out_h), d1, shrink=shrink1),
                    pt3(r_in_s * math.cos(a1), y_spring + arch_height(a1, r_in_h), d1, shrink=shrink1),
                ],
                stone_mats[(i + row * 2) % len(stone_mats)],
                bevel_w=0.010,
                outline_t=0.0082,
            )

    # Deep twilight-dark interior stone chamber, back masonry courses, arched vault rib, and north inner wall
    n_arc = 28
    iprof = [(-half_in + 0.16, 0.0), (-half_in + 0.16, y_spring)]
    for k in range(1, n_arc):
        ang = math.pi * (1.0 - k / n_arc)
        s_val = max(-half_in + 0.14, (half_in - 0.01) * math.cos(ang))
        iprof.append((s_val, y_spring + arch_height(ang, arch_h - 0.01)))
    iprof.extend([(half_in - 0.01, y_spring), (half_in - 0.01, 0.0)])

    bm_ch = bmesh.new()
    vc_f = [bm_ch.verts.new(pt3(s, h, 0.09, shrink=0.99)) for s, h in iprof]
    vc_b = [bm_ch.verts.new(pt3(s, h, depth_vault + 0.01, shrink=0.90)) for s, h in iprof]
    for i in range(len(iprof) - 1):
        bm_ch.faces.new([vc_f[i], vc_f[i + 1], vc_b[i + 1], vc_b[i]])
    bc = bm_ch.verts.new(pt3(0.08, 0.0, depth_vault + 0.01, shrink=0.90))
    for i in range(len(iprof) - 1):
        bm_ch.faces.new([bc, vc_b[i + 1], vc_b[i]])
    bmesh.ops.recalc_face_normals(bm_ch, faces=bm_ch.faces)
    mesh_ch = bpy.data.meshes.new("DarkVaultLiner")
    bm_ch.to_mesh(mesh_ch)
    bm_ch.free()
    obj_ch = bpy.data.objects.new("DarkVaultLiner", mesh_ch)
    obj_ch.data.materials.append(mat_chamber_dark)
    scene.collection.objects.link(obj_ch)

    for row in range(4):
        ry0 = 0.01 + row * 0.145
        ry1 = ry0 + 0.132
        n_blk = 5
        for bi in range(n_blk):
            t0 = -0.64 + (bi + (0.35 if row % 2 else 0.0)) * (1.42 / n_blk)
            t1 = t0 + (1.42 / n_blk) - 0.04
            s0 = max(-half_in * 0.66, t0 * half_in)
            s1 = min(half_in * 0.82, t1 * half_in)
            if s1 - s0 < 0.06:
                continue
            d_w = depth_vault - 0.01
            d_f = d_w - 0.036 - rng.uniform(0.0, 0.008)
            add_block(
                f"InnerStone_{row}_{bi}",
                [
                    pt3(s0, ry0, d_f, shrink=0.91), pt3(s1, ry0, d_f, shrink=0.91),
                    pt3(s1, ry0, d_w, shrink=0.91), pt3(s0, ry0, d_w, shrink=0.91),
                    pt3(s0, ry1, d_f, shrink=0.91), pt3(s1, ry1, d_f, shrink=0.91),
                    pt3(s1, ry1, d_w, shrink=0.91), pt3(s0, ry1, d_w, shrink=0.91),
                ],
                mat_interior,
                bevel_w=0.008,
                add_outline=True,
                outline_t=0.0055,
            )

    n_rib = 11
    for i in range(n_rib):
        a0 = math.pi * (1.0 - i / n_rib) + 0.01
        a1 = math.pi * (1.0 - (i + 1) / n_rib) - 0.01
        if a0 > math.pi * 0.84:
            continue
        d0_r, d1_r = 0.22, 0.31
        r_in_s, r_in_h = half_in - 0.042, arch_h - 0.042
        r_out_s, r_out_h = half_in + 0.01, arch_h + 0.01
        add_block(
            f"VaultRib_{i}",
            [
                pt3(r_in_s * math.cos(a0), y_spring + arch_height(a0, r_in_h), d0_r, shrink=0.95),
                pt3(r_out_s * math.cos(a0), y_spring + arch_height(a0, r_out_h), d0_r, shrink=0.95),
                pt3(r_out_s * math.cos(a1), y_spring + arch_height(a1, r_out_h), d0_r, shrink=0.95),
                pt3(r_in_s * math.cos(a1), y_spring + arch_height(a1, r_in_h), d0_r, shrink=0.95),
                pt3(r_in_s * math.cos(a0), y_spring + arch_height(a0, r_in_h), d1_r, shrink=0.94),
                pt3(r_out_s * math.cos(a0), y_spring + arch_height(a0, r_out_h), d1_r, shrink=0.94),
                pt3(r_out_s * math.cos(a1), y_spring + arch_height(a1, r_out_h), d1_r, shrink=0.94),
                pt3(r_in_s * math.cos(a1), y_spring + arch_height(a1, r_in_h), d1_r, shrink=0.94),
            ],
            mat_soffit,
            bevel_w=0.006,
            add_outline=True,
            outline_t=0.005,
        )

    for row in range(3):
        ry0 = -0.010 + row * 0.135
        ry1 = ry0 + 0.128
        spans = [(0.94, 1.25), (1.25, 1.54)] if row % 2 == 0 else [(0.88, 1.15), (1.15, 1.52)]
        for bi, (x0_b, x1_b) in enumerate(spans):
            add_block(
                f"NorthInnerWall_{row}_{bi}",
                [
                    u2b(x0_b, y0 + ry0, 2.37), u2b(x1_b, y0 + ry0, 2.37),
                    u2b(x1_b, y0 + ry0, 2.54), u2b(x0_b, y0 + ry0, 2.54),
                    u2b(x0_b, y0 + ry1, 2.37), u2b(x1_b, y0 + ry1, 2.37),
                    u2b(x1_b, y0 + ry1, 2.54), u2b(x0_b, y0 + ry1, 2.54),
                ],
                mat_interior,
                bevel_w=0.007,
                add_outline=True,
                outline_t=0.0055,
            )

    scene.render.filepath = OUT_FULL
    bpy.ops.render.render(write_still=True)

    obj_r.hide_render = True
    scene.render.filepath = OUT_STONE
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_and_render()
