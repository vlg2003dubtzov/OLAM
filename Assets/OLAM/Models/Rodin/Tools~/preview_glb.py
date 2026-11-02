import bpy
from mathutils import Vector
path = r"C:\Users\akopy\Projects\UnityGame\Assets\OLAM\Models\Rodin\Incoming\OLAM_tandoor_window_view.glb"
out = r"C:\Users\akopy\Projects\UnityGame\Assets\OLAM\Models\Rodin\Incoming\_preview_window_view.png"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=path)
objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
mins = Vector((1e9,1e9,1e9)); maxs = Vector((-1e9,-1e9,-1e9))
for o in objs:
    for corner in o.bound_box:
        w = o.matrix_world @ Vector(corner)
        mins.x=min(mins.x,w.x); mins.y=min(mins.y,w.y); mins.z=min(mins.z,w.z)
        maxs.x=max(maxs.x,w.x); maxs.y=max(maxs.y,w.y); maxs.z=max(maxs.z,w.z)
size = maxs - mins
center = (mins + maxs) * 0.5
print("SIZE_XYZ", [round(v,3) for v in size])
cam_data = bpy.data.cameras.new("C")
cam = bpy.data.objects.new("C", cam_data)
bpy.context.scene.collection.objects.link(cam)
bpy.context.scene.camera = cam
dist = max(size) * 1.6 + 0.5
cam.location = (center.x + dist*0.75, center.y - dist*1.0, center.z + dist*0.4)
direction = center - cam.location
cam.rotation_euler = direction.to_track_quat("-Z","Y").to_euler()
light_data = bpy.data.lights.new("L", "SUN"); light_data.energy = 3
light = bpy.data.objects.new("L", light_data)
bpy.context.scene.collection.objects.link(light)
light.rotation_euler = (0.7, 0.2, 0.4)
# second light
l2d = bpy.data.lights.new("F", "AREA"); l2d.energy = 200; l2d.size = 3
l2 = bpy.data.objects.new("F", l2d)
bpy.context.scene.collection.objects.link(l2)
l2.location = (center.x, center.y - 2, center.z + 2)
bpy.context.scene.render.engine = "BLENDER_WORKBENCH"
bpy.context.scene.display.shading.light = "STUDIO"
bpy.context.scene.display.shading.color_type = "TEXTURE"
bpy.context.scene.render.resolution_x = 900
bpy.context.scene.render.resolution_y = 600
bpy.context.scene.render.filepath = out
bpy.ops.render.render(write_still=True)
print("PREVIEW", out)
