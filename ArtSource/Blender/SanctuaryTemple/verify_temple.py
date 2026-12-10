"""Check the authored mesh and its FBX round trip in Blender."""
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

directory = Path(__file__).resolve().parent
source = directory / "Environment_SanctuaryTemple.blend"
export = directory.parents[2] / "Assets/_Game/Art/Models/Battlefield/Environment_SanctuaryTemple.fbx"
bpy.ops.wm.open_mainfile(filepath=str(source))
assert bpy.context.scene.unit_settings.system == "METRIC"
assert bpy.context.scene.unit_settings.scale_length == 1

def measurements():
    obj, = [item for item in bpy.context.scene.objects if item.type == "MESH"]
    assert len(obj.data.materials) == 1
    assert len(obj.data.uv_layers) == 1
    assert obj.matrix_world.translation.length < 1e-5
    assert all(abs(n - 1) < 1e-5 for n in obj.matrix_world.to_scale())
    assert all(poly.normal.length > .99 for poly in obj.data.polygons)
    positions = np.array([obj.matrix_world @ vertex.co for vertex in obj.data.vertices])
    return np.min(positions, axis=0), np.max(positions, axis=0), sum(len(p.vertices) - 2 for p in obj.data.polygons)

before = measurements()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(export))
after = measurements()
np.testing.assert_allclose(before[0], after[0], atol=1e-5)
np.testing.assert_allclose(before[1], after[1], atol=1e-5)
assert after[2] == before[2]
assert abs(before[0][2]) < 1e-5
print("Blender → FBX → Blender PASS")
print(f"Bounds (m) {after[0].round(4)} to {after[1].round(4)}")
print(f"{after[2]} triangles, 1 UV set, 1 material slot; unit scale, pivot, normals verified")
