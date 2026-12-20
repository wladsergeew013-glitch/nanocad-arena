# Verify named parts in an empty Blender scene, then add a playback test.
# Run with Blender --background --factory-startup --python-exit-code 1 --python this.py
from pathlib import Path
import math, json, bpy, time
if not bpy.app.background:
    raise RuntimeError('Use a new Blender process in background mode')
import tempfile
here=Path(__file__).resolve().parent
directory=Path(tempfile.mkdtemp(prefix='blender-review-',dir=here))
print('Output',directory)
bpy.ops.wm.read_factory_settings(use_empty=True)
t=time.perf_counter()
bpy.ops.import_scene.gltf(filepath=str(here/'models'/'D12.glb'))
elapsed=(time.perf_counter()-t)*1000
objs=bpy.data.objects
mesh=[o for o in objs if o.type=='MESH']
tri=sum(len(o.data.polygons) for o in mesh)
assert (len(mesh),tri)==(24,904),(len(mesh),tri)
scene=bpy.context.scene
scene.frame_start=1
scene.frame_end=97
scene.render.fps=24
yaw,arm,left,right=[objs[k] for k in ('yaw','elevation','recoil0','recoil1')]
assert objs['tube0'].parent==left and objs['tube1'].parent==right and left.parent==right.parent==arm and arm.parent==yaw
assert objs['base'].parent is None
for ob,xyz in [(yaw,(0,0,.12)),(arm,(.16,0,.594)),(left,(.603,-.255,.594)),(right,(.603,.255,.594))]:
    assert math.dist(ob.matrix_world.translation,xyz)<.00001, (ob.name,tuple(ob.matrix_world.translation))
for ob in [yaw,arm]: ob.rotation_mode='XYZ'
for frame,z,pitch in [(1,0,0),(24,38,12),(48,0,4),(73,-38,12),(97,0,0)]:
    yaw.rotation_euler.z=math.radians(z)
    arm.rotation_euler.y=math.radians(-pitch)
    yaw.keyframe_insert('rotation_euler',frame=frame)
    arm.keyframe_insert('rotation_euler',frame=frame)
for ob,delay in [(left,0),(right,6)]:
    x=ob.location.x
    for frame,dx in [(1,0),(23+delay,0),(24+delay,-.105),(27+delay,-.05),(32+delay,0),(72+delay,0),(73+delay,-.105),(79+delay,0),(97,0)]:
        ob.location.x=x+dx
        ob.keyframe_insert('location',frame=frame)
def sample(frame):
    scene.frame_set(frame)
    return {ob.name:tuple(ob.matrix_world.translation) for ob in [left,right,yaw,arm,objs['base']]}
a,b,c=[sample(f) for f in (1,24,97)]
assert a['base']==b['base'] and math.dist(a['recoil0'],b['recoil0'])>.1
assert all(math.dist(a[k],c[k])<1e-5 for k in a)
scene.frame_set(1)
bpy.ops.export_scene.gltf(filepath=str(directory/'D12-motion.glb'),export_format='GLB',export_animations=True, export_animation_mode='SCENE', export_frame_range=True)
bpy.ops.wm.save_as_mainfile(filepath=str(directory/'D12.blend'),compress=True)
data={'Blender':bpy.app.version_string,'material_count':len(bpy.data.materials),'objects':len(mesh),'triangles':tri,'import_ms':elapsed,'loop_seconds':4}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(directory/'D12-motion.glb'))
scene=bpy.context.scene
objs=bpy.data.objects
yaw,arm,left,right=[objs[k] for k in ('yaw','elevation','recoil0','recoil1')]
assert math.dist(sample(1)['recoil0'],sample(24)['recoil0'])>.1
assert objs['tube0'].parent==left
data['motion_reimport']=True
(directory/'blender-check.json').write_text(json.dumps(data,indent=2))
print('D12 OK',data)
