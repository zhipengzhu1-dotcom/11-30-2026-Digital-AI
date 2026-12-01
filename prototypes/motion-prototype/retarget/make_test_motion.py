"""PROTOTYPE, throwaway. Synthetic SMPL-H test clips with known poses, to test retarget.py before real clips exist.

  Blender -b --python make_test_motion.py -- <out_dir>

Writes (y up, SMPL-H 52 joints, axis-angle, 30 fps):
  test_poses.npz  held poses, 20 frames each with 10-frame blends between. Hold centres (output frames):
                  P0 T-pose @10, P1 arms down @40, P2 left arm forward + head turned to her left @70,
                  P3 knee bend @100, P4 sit (hips 90, knees 90, pelvis lowered, hands on lap) @130, P5 stand @160
  test_seated.npz stand, sit down, then 6 s seated with a gentle torso/head sway (Sway and drape test)
  test_walk.npz   a sinusoidal walk, 1.0 s cycle, 1.1 m/s forward, 4 cycles
  test_poses.bvh  the same poses through Blender's BVH exporter (exercises the BVH path, ExMR-like T-pose rest)
  test_poses.fbx  the same poses through Blender's FBX exporter (exercises the FBX path, HY-Motion-like)
"""
import bpy, sys, os, math
import numpy as np
from mathutils import Quaternion, Vector, Euler

out = sys.argv[sys.argv.index('--') + 1]
os.makedirs(out, exist_ok=True)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
J = 52
BODY = ['pelvis', 'left_hip', 'right_hip', 'spine1', 'left_knee', 'right_knee', 'spine2', 'left_ankle', 'right_ankle',
        'spine3', 'left_foot', 'right_foot', 'neck', 'left_collar', 'right_collar', 'head', 'left_shoulder',
        'right_shoulder', 'left_elbow', 'right_elbow', 'left_wrist', 'right_wrist']
IDX = {n: i for i, n in enumerate(BODY)}
D = math.radians


def q(axis, deg): return Quaternion(Vector(axis), D(deg))


def pose(**rots):
    """rots: joint -> Quaternion (local, SMPL frame: x her left, y up, z forward)"""
    return {k: v for k, v in rots.items()}


arms_down = dict(left_shoulder=q((0, 0, 1), -75), right_shoulder=q((0, 0, 1), 75))
P = [
    (pose(), 0.0),
    (pose(**arms_down), 0.0),
    (pose(left_shoulder=q((0, 1, 0), -90), right_shoulder=q((0, 0, 1), 75), neck=q((0, 1, 0), 15), head=q((0, 1, 0), 20)), 0.0),
    (pose(**arms_down, left_hip=q((1, 0, 0), -30), right_hip=q((1, 0, 0), -30), left_knee=q((1, 0, 0), 55), right_knee=q((1, 0, 0), 55),
          left_ankle=q((1, 0, 0), -25), right_ankle=q((1, 0, 0), -25), spine1=q((1, 0, 0), 10)), -0.09),
    (pose(left_shoulder=q((0, 0, 1), -70) @ q((0, 1, 0), -30), right_shoulder=q((0, 0, 1), 70) @ q((0, 1, 0), 30),
          left_elbow=q((0, 1, 0), -60), right_elbow=q((0, 1, 0), 60),
          left_hip=q((1, 0, 0), -90), right_hip=q((1, 0, 0), -90), left_knee=q((1, 0, 0), 90), right_knee=q((1, 0, 0), 90)), -0.40),
    (pose(**arms_down), 0.0),
]
HOLD, BLEND = 20, 10


def write_npz(path, frames, trans):
    poses = np.zeros((len(frames), J * 3))
    for f, fr in enumerate(frames):
        for k, qq in fr.items():
            aa = qq.to_axis_angle()
            poses[f, 3 * IDX[k]:3 * IDX[k] + 3] = np.array(aa[0]) * aa[1]
    np.savez(path, poses=poses, trans=np.array(trans), mocap_frame_rate_note=np.array('y-up synthetic'), fps=np.array(30.0))
    print('wrote', path, poses.shape)


def blend(a, b, u):
    keys = set(a) | set(b)
    u = u * u * (3 - 2 * u)
    return {k: a.get(k, Quaternion()).slerp(b.get(k, Quaternion()), u) for k in keys}


frames, trans = [], []
for i, (p, dy) in enumerate(P):
    for _ in range(HOLD): frames.append(p); trans.append((0.0, dy, 0.0))
    if i + 1 < len(P):
        p2, dy2 = P[i + 1]
        for k in range(BLEND):
            u = (k + 1) / (BLEND + 1)
            frames.append(blend(p, p2, u)); trans.append((0.0, dy + (dy2 - dy) * (u * u * (3 - 2 * u)), 0.0))
write_npz(os.path.join(out, 'test_poses.npz'), frames, trans)

# seated: stand, sit down over 20 frames, hold 6 s with a gentle torso and head sway (so Sway has something to follow)
sit = P[4][0]
sf, st = [], []
for k in range(15): sf.append(P[1][0]); st.append((0.0, 0.0, 0.0))
for k in range(20):
    u = (k + 1) / 21; sf.append(blend(P[1][0], sit, u)); st.append((0.0, -0.40 * (u * u * (3 - 2 * u)), 0.0))
for k in range(180):
    ph = 2 * math.pi * k / 60
    fr = dict(sit)
    fr['spine1'] = q((0, 0, 1), 6 * math.sin(ph)) @ q((1, 0, 0), 3 * math.sin(2 * ph))
    fr['head'] = q((0, 1, 0), 12 * math.sin(ph * 0.5))
    sf.append(fr); st.append((0.0, -0.40, 0.0))
write_npz(os.path.join(out, 'test_seated.npz'), sf, st)

# walk: 1 s cycle at 30 fps, forward +z
wf, wt = [], []
for f in range(120):
    ph = 2 * math.pi * f / 30
    s = math.sin(ph)
    lk = max(0.0, math.sin(ph + 1.2)) * 55
    rk = max(0.0, math.sin(ph + 1.2 + math.pi)) * 55
    wf.append(dict(left_hip=q((1, 0, 0), -25 * s), right_hip=q((1, 0, 0), 25 * s),
                   left_knee=q((1, 0, 0), lk + 5), right_knee=q((1, 0, 0), rk + 5),
                   left_shoulder=q((0, 0, 1), -75) @ q((1, 0, 0), 0) @ q((0, 1, 0), 18 * s),
                   right_shoulder=q((0, 0, 1), 75) @ q((0, 1, 0), 18 * s),
                   pelvis=q((0, 1, 0), 5 * s)))
    wt.append((0.0, -0.01 + 0.015 * math.cos(2 * ph), 1.1 * f / 30))
write_npz(os.path.join(out, 'test_walk.npz'), wf, wt)

# the poses as a BVH via a Blender armature (T-pose rest, bones in SMPL positions, y up -> Blender z up)
PAR = [-1, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 9, 9, 12, 13, 14, 16, 17, 18, 19]
TPL = {'pelvis': (-0.002, -0.223, 0.028), 'left_hip': (0.070, -0.314, 0.023), 'right_hip': (-0.068, -0.315, 0.022),
       'spine1': (-0.002, -0.108, -0.013), 'left_knee': (0.104, -0.697, 0.016), 'right_knee': (-0.106, -0.702, 0.015),
       'spine2': (0.006, 0.030, 0.004), 'left_ankle': (0.089, -1.089, -0.027), 'right_ankle': (-0.092, -1.092, -0.027),
       'spine3': (0.004, 0.086, 0.028), 'left_foot': (0.115, -1.142, 0.095), 'right_foot': (-0.118, -1.143, 0.095),
       'neck': (-0.013, 0.290, -0.031), 'left_collar': (0.072, 0.199, -0.025), 'right_collar': (-0.079, 0.200, -0.029),
       'head': (0.010, 0.380, 0.019), 'left_shoulder': (0.169, 0.238, -0.024), 'right_shoulder': (-0.169, 0.235, -0.027),
       'left_elbow': (0.415, 0.221, -0.047), 'right_elbow': (-0.416, 0.219, -0.043), 'left_wrist': (0.667, 0.224, -0.040),
       'right_wrist': (-0.668, 0.223, -0.045)}
bpy.ops.wm.read_factory_settings(use_empty=True)
ad = bpy.data.armatures.new('smpl'); ob = bpy.data.objects.new('smpl', ad)
bpy.context.scene.collection.objects.link(ob)
bpy.context.view_layer.objects.active = ob
ob.rotation_euler = (math.radians(90), 0, 0)   # SMPL y up -> Blender z up
bpy.ops.object.mode_set(mode='EDIT')
names = BODY
for i, n in enumerate(names):
    b = ad.edit_bones.new(n)
    h = Vector(TPL[n]); b.head = h; b.tail = h + Vector((0, 0.05, 0)); b.roll = 0
    if PAR[i] >= 0: b.parent = ad.edit_bones[names[PAR[i]]]
bpy.ops.object.mode_set(mode='POSE')
sc = bpy.context.scene; sc.render.fps = 30
for f, fr in enumerate(frames):
    for n in names:
        pb = ob.pose.bones[n]; pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = fr.get(n, Quaternion())
        pb.keyframe_insert('rotation_quaternion', frame=f)
    pb = ob.pose.bones['pelvis']; pb.location = Vector(trans[f]); pb.keyframe_insert('location', frame=f)
bpy.ops.object.mode_set(mode='OBJECT')
ob.select_set(True)
sc.frame_start, sc.frame_end = 0, len(frames) - 1
bpy.ops.export_anim.bvh(filepath=os.path.join(out, 'test_poses.bvh'), frame_start=0, frame_end=len(frames) - 1, rotate_mode='NATIVE', root_transform_only=False)
print('wrote bvh')
print('action', ob.animation_data.action)
bpy.context.view_layer.objects.active = ob
bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'test_poses.fbx'), use_selection=False, object_types={'ARMATURE'},
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, add_leaf_bones=False,
                         bake_anim_simplify_factor=0.0, bake_anim_force_startend_keying=True)
print('wrote fbx')
