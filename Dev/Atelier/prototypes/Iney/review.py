"""Run in Blender background mode with --factory-startup --python-exit-code 1."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

if not bpy.app.background:
    raise RuntimeError("Use a separate background Blender process")
source = Path(__file__).resolve().parent
output = source.parents[3] / "artifacts" / "iney"
output.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source / "Iney.glb"))
scene = bpy.context.scene
parts = [ob for ob in scene.objects if ob.type == 'MESH']
materials = {ob.active_material.name for ob in parts}
assert 22 <= len(parts) <= 36 and 4 <= len(materials) <= 6, (len(parts), materials)
vertices = [ob.matrix_world @ v.co for ob in parts for v in ob.data.vertices]
assert all(math.isfinite(c) for v in vertices for c in v)
extents = [max(v[i] for v in vertices)-min(v[i] for v in vertices) for i in range(3)]
assert abs(min(v.z for v in vertices)) < 1e-5
assert all(lo <= n <= 1.8 for n,lo in zip(extents,(1.1,1.3,1.2))), extents
triangles = sum(len(ob.data.polygons) for ob in parts)
print("GLB", len(parts), materials, triangles, "triangles", extents, flush=True)

scene.render.engine = 'CYCLES'
scene.cycles.samples = 16
scene.cycles.max_bounces = 4
scene.cycles.use_denoising = True
scene.render.resolution_x = 1080
scene.render.resolution_y = 960
scene.render.resolution_percentage = 100
scene.world = bpy.data.worlds.new("Studio")
scene.world.color = (.13,.18,.26)
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'AgX - Medium High Contrast'
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-0.002))
floor = bpy.context.object
floor.name = 'Studio ground'
mat = bpy.data.materials.new('Slate')
mat.diffuse_color = (.035,.06,.10,1)
floor.data.materials.append(mat)
def aim(ob):
    ob.rotation_euler = (Vector((0,0,.78))-ob.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size,rgb in [
        ((3,2,4.6),360,3,(1,.93,.84)),
        ((1,-3,2),150,3,(.58,.81,1)),
        ((-2,-1.7,3),275,2,(.46,.92,1))]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    ob=bpy.context.object
    ob.data.energy,ob.data.size,ob.data.color=power,size,rgb
    aim(ob)
bpy.ops.object.camera_add(location=(4.5,-2.8,3.55))
camera=scene.camera=bpy.context.object
camera.data.type='ORTHO'
camera.data.ortho_scale=2.62
aim(camera)
scene.render.filepath=str(output/'Iney.png')
bpy.ops.wm.save_as_mainfile(filepath=str(output/'Iney.blend'),compress=True)
bpy.ops.render.render(write_still=True)
print("PASS Blender",bpy.app.version_string,flush=True)
