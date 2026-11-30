# 반다이남코 BVH → 정상 기본자세 뼈대로 옮겨 구운 FBX + 걷기 한 주기(반복 구간) 찾기
# blender -b -P convert.py -- 입력.bvh 출력.fbx
import bpy, sys, json, math
from mathutils import Matrix
a = sys.argv[sys.argv.index("--") + 1:]; src, dst = a[0], a[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_anim.bvh(filepath=src, global_scale=0.01, rotate_mode='NATIVE', use_fps_scale=False, update_scene_fps=True, update_scene_duration=True)
old = bpy.context.selected_objects[0]; sc = bpy.context.scene; fr = old.animation_data.action.frame_range; f0, f1 = int(fr[0]), int(fr[1]); sc.frame_start, sc.frame_end = f0, f1
# 첫 프레임 자세를 새 기본자세로 삼은 복사본을 만든다
sc.frame_set(f0)
new = old.copy(); new.data = old.data.copy(); new.animation_data_clear(); new.name = "Armature"; sc.collection.objects.link(new)
for pb in new.pose.bones: pb.matrix_basis = Matrix()
bpy.context.view_layer.objects.active = old; bpy.ops.object.mode_set(mode='POSE')
pose = {pb.name: pb.matrix.copy() for pb in old.pose.bones}
bpy.ops.object.mode_set(mode='OBJECT')
bpy.context.view_layer.objects.active = new; bpy.ops.object.mode_set(mode='EDIT')
eb = new.data.edit_bones
for b in eb: b.use_connect = False
for b in eb:
    m = pose[b.name]; L = b.length; b.matrix = m; b.length = L
bpy.ops.object.mode_set(mode='OBJECT')
# 원본의 세계 자세를 그대로 따라가게 하고 굽는다
for pb in new.pose.bones:
    c = pb.constraints.new('COPY_TRANSFORMS'); c.target = old; c.subtarget = pb.name; c.target_space = 'WORLD'; c.owner_space = 'WORLD'
bpy.ops.object.select_all(action='DESELECT'); new.select_set(True); bpy.context.view_layer.objects.active = new
bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.select_all(action='SELECT')
bpy.ops.nla.bake(frame_start=f0, frame_end=f1, only_selected=True, visual_keying=True, clear_constraints=True, bake_types={'POSE'})
bpy.ops.object.mode_set(mode='OBJECT')
# 걷기 한 주기: 다리 자세와 속도가 가장 비슷한 두 프레임(0.8~1.6초 간격, 가운데 구간)
legs = ["UpperLeg_L", "LowerLeg_L", "UpperLeg_R", "LowerLeg_R", "Foot_L", "Foot_R", "Hips"]
Q = {}
for f in range(f0, f1 + 1):
    sc.frame_set(f); Q[f] = [new.pose.bones[n].matrix.to_quaternion() if n != "Hips" else (new.matrix_world.inverted() @ new.pose.bones[n].matrix).to_quaternion() for n in legs]
def d(i, j): return sum(1 - abs(Q[i][k].dot(Q[j][k])) for k in range(len(legs) - 1))
lo, hi = f0 + int((f1 - f0) * .2), f1 - int((f1 - f0) * .15); fps = sc.render.fps
best = (1e9, lo, lo + 30)
for i in range(lo, hi):
    for j in range(i + int(.8 * fps), min(hi, i + int(1.6 * fps)) + 1):
        if j + 1 > f1 or i + 1 > f1: continue
        e = d(i, j) + d(i + 1, j + 1)
        if e < best[0]: best = (e, i, j)
bpy.data.objects.remove(old)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y')
print("LOOP", json.dumps({"file": dst, "first": best[1] - f0, "last": best[2] - f0, "err": round(best[0], 4), "fps": fps, "frames": f1 - f0 + 1}))
