"""PROTOTYPE, throwaway (issue #26). Retarget SMPL-family motion onto her MMD skeleton and export a .glb.

  Blender -b --python retarget.py -- <motion> [<motion> ...] <out.glb> [options]

<motion> is a .npz (AMASS / HY-Motion: SMPL, SMPL-H, SMPL-X axis-angle), .bvh (ExMR SMPL-X, CMU) or .fbx
(HY-Motion SMPL-H). Each becomes one action named after the file stem (or name it with file.npz@Name).
Options:
  --pmx PATH          the Model (default: <repo>/vodyanitsa_genshin_impact_character/沃雅妮莎.pmx)
  --inplace / --loop  force in-place (strip forward root travel, face travel direction) / loop closing.
                      Default: both on when the clip name contains "walk".
  --seat auto|off     place hips on the 0.50 m seat top for seated frames, and drape hair + Tails (default auto)
  --up y|z            up axis of NPZ data (default: z if the file has mocap_framerate (AMASS), else y)
  --render DIR        also render Workbench stills of the last clip (front 3/4 + side) at --frames
  --frames 0,30,60    frames for --render (output frame numbers, 30 fps)
  --no-export         skip the glb export (render only)
  --keyed             also build the hand-keyed SitDown / GetUp / SeatedRest (keyed_sit.py), first in the glb;
                      with --keyed, no <motion> is needed
  --keyed-render DIR  render check stills of the keyed clips and print pose measurements

Route B of research/ai-motion-models.md section 4: our own bone map, rest-pose conjugation per mapped bone
(arms calibrated from her A-pose to the source rest, which is a T-pose for SMPL), the hip midpoint carries
the root translation onto センター scaled by the leg-length ratio, legs are FK on the D bones (the only leg
bones with skin; IK and helper links are stripped by the export anyway), then a cleanup pass: ground the feet
on the Floor, lock feet during contact (two-bone IK on 足D/ひざD), hips onto the 0.50 m seat top in seated
frames, a draped pose for back hair, skirt and Tails over the Chair in seated frames, in-place + loop for Walk.
Writes <out>.json beside the glb: per-clip facts the Godot prototype reads (seated, in-place, stride speed).
"""
import bpy, sys, os, json, math, struct
from mathutils import Quaternion, Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
MAIN = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
FPS = 30
SEAT_TOP = 0.50                 # Chair seat top (m), #9; raised from 0.45 for the keyed Sit down
HIP_CLEAR = 0.075               # hip joint above the seat top when seated (thigh thickness under the joint)
SEAT_XY = Vector((0.0, 0.02))   # seated hip midpoint relative to the Chair centre (Blender: +Y is behind her)
CUSHION_R, CUSHION_TOP = 0.215, SEAT_TOP + 0.025   # drape obstacle: the cushion as a cylinder (her hair has thickness)
FLOOR_EPS = 0.012

# ------------------------------------------------------------------------------------------- args
argv = sys.argv[sys.argv.index('--') + 1:]
opts = {'pmx': os.path.join(MAIN, 'vodyanitsa_genshin_impact_character', '沃雅妮莎.pmx'), 'seat': 'auto',
        'up': None, 'render': None, 'frames': '0', 'inplace': None, 'loop': None, 'export': True,
        'keyed': False, 'keyed-render': None}
pos = []
i = 0
while i < len(argv):
    a = argv[i]
    if a in ('--pmx', '--seat', '--up', '--render', '--frames', '--keyed-render'): opts[a[2:]] = argv[i + 1]; i += 2; continue
    if a == '--inplace': opts['inplace'] = True
    elif a == '--loop': opts['loop'] = True
    elif a == '--no-loop': opts['loop'] = False
    elif a == '--no-export': opts['export'] = False
    elif a == '--keyed': opts['keyed'] = True
    else: pos.append(a)
    i += 1
OUT = pos[-1]
MOTIONS = pos[:-1]
assert (MOTIONS or opts['keyed']) and OUT.endswith('.glb'), __doc__

# ------------------------------------------------------------------------------------------- names
BODY = ['pelvis', 'left_hip', 'right_hip', 'spine1', 'left_knee', 'right_knee', 'spine2', 'left_ankle', 'right_ankle',
        'spine3', 'left_foot', 'right_foot', 'neck', 'left_collar', 'right_collar', 'head', 'left_shoulder',
        'right_shoulder', 'left_elbow', 'right_elbow', 'left_wrist', 'right_wrist']
BODY_PARENT = [-1, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 9, 9, 12, 13, 14, 16, 17, 18, 19]
FINGERS = ['index', 'middle', 'pinky', 'ring', 'thumb']   # SMPL-H / SMPL-X hand order (MANO)


def hand_names(side):
    return [f'{side}_{f}{k}' for f in FINGERS for k in (1, 2, 3)]


def smpl_joints(J):
    """Joint names and parents for an SMPL-family pose vector with J joints."""
    names, par = list(BODY), list(BODY_PARENT)
    def add_hand(side, wrist):
        for fi in range(5):
            for k in range(3):
                names.append(f'{side}_{FINGERS[fi]}{k + 1}')
                par.append(wrist if k == 0 else len(names) - 2)
    if J == 24: names += ['left_hand', 'right_hand']; par += [20, 21]
    elif J == 52: add_hand('left', 20); add_hand('right', 21)
    elif J == 55:
        names += ['jaw', 'left_eye', 'right_eye']; par += [15, 15, 15]
        add_hand('left', 20); add_hand('right', 21)
    elif J != 22: raise SystemExit(f'unknown joint count {J}')
    return names, par


# Approximate SMPL neutral rest joints (y up, x = her left, z forward, metres). Only proportions,
# contact heights and facing come from these; rotations carry the motion.
TEMPLATE = {
    'pelvis': (-0.002, -0.223, 0.028), 'left_hip': (0.070, -0.314, 0.023), 'right_hip': (-0.068, -0.315, 0.022),
    'spine1': (-0.002, -0.108, -0.013), 'left_knee': (0.104, -0.697, 0.016), 'right_knee': (-0.106, -0.702, 0.015),
    'spine2': (0.006, 0.030, 0.004), 'left_ankle': (0.089, -1.089, -0.027), 'right_ankle': (-0.092, -1.092, -0.027),
    'spine3': (0.004, 0.086, 0.028), 'left_foot': (0.115, -1.142, 0.095), 'right_foot': (-0.118, -1.143, 0.095),
    'neck': (-0.013, 0.290, -0.031), 'left_collar': (0.072, 0.199, -0.025), 'right_collar': (-0.079, 0.200, -0.029),
    'head': (0.010, 0.380, 0.019), 'left_shoulder': (0.169, 0.238, -0.024), 'right_shoulder': (-0.169, 0.235, -0.027),
    'left_elbow': (0.415, 0.221, -0.047), 'right_elbow': (-0.416, 0.219, -0.043), 'left_wrist': (0.667, 0.224, -0.040),
    'right_wrist': (-0.668, 0.223, -0.045), 'jaw': (0.0, 0.33, 0.06), 'left_eye': (0.03, 0.42, 0.08), 'right_eye': (-0.03, 0.42, 0.08),
    'left_hand': (0.75, 0.22, -0.04), 'right_hand': (-0.75, 0.22, -0.04),
}
for side, s in (('left', 1), ('right', -1)):
    w = Vector(TEMPLATE[f'{side}_wrist'])
    base = {'index': (0.088, -0.004, 0.025), 'middle': (0.095, -0.004, 0.002), 'ring': (0.088, -0.004, -0.019),
            'pinky': (0.076, -0.004, -0.038), 'thumb': (0.025, -0.015, 0.030)}
    step = {'index': (0.032, 0, 0), 'middle': (0.034, 0, 0), 'ring': (0.031, 0, 0), 'pinky': (0.024, 0, 0), 'thumb': (0.024, -0.008, 0.020)}
    for f in FINGERS:
        p = w + Vector((s * base[f][0], base[f][1], base[f][2]))
        for k in (1, 2, 3):
            TEMPLATE[f'{side}_{f}{k}'] = tuple(p)
            p = p + Vector((s * step[f][0], step[f][1], step[f][2]))

# CMU / Mixamo style names -> canonical
ALIAS_MIXAMO = {'hips': 'pelvis', 'leftupleg': 'left_hip', 'rightupleg': 'right_hip', 'leftleg': 'left_knee',
                'rightleg': 'right_knee', 'leftfoot': 'left_ankle', 'rightfoot': 'right_ankle', 'lefttoebase': 'left_foot',
                'righttoebase': 'right_foot', 'neck': 'neck', 'head': 'head', 'leftshoulder': 'left_collar',
                'rightshoulder': 'right_collar', 'leftarm': 'left_shoulder', 'rightarm': 'right_shoulder',
                'leftforearm': 'left_elbow', 'rightforearm': 'right_elbow', 'lefthand': 'left_wrist', 'righthand': 'right_wrist'}


def canon(name, mixamo):
    n = name.split(':')[-1].split('|')[-1].lower().replace(' ', '_')
    for pre in ('mixamorig', 'm_avg_', 'f_avg_', 'smplx_', 'smplh_', 'smpl_', 'bip01_'):
        if n.startswith(pre): n = n[len(pre):]
    if mixamo:
        k = n.replace('_', '')
        if k in ('lowerback',): return 'spine1'          # CMU: Hips > LowerBack > Spine > Spine1 > Neck
        if k == 'spine': return 'spine2' if mixamo == 'cmu' else 'spine1'
        if k == 'spine1': return 'spine3' if mixamo == 'cmu' else 'spine2'
        if k == 'spine2': return 'spine3'
        return ALIAS_MIXAMO.get(k)
    if n.startswith('l_'): n = 'left_' + n[2:]
    elif n.startswith('r_'): n = 'right_' + n[2:]
    elif n.startswith('left') and not n.startswith('left_'): n = 'left_' + n[4:]
    elif n.startswith('right') and not n.startswith('right_'): n = 'right_' + n[5:]
    return n


# SMPL joint -> her MMD bone. Legs go on the D bones (the only leg bones with skin, #14).
MAP = {'pelvis': '下半身', 'spine1': '上半身', 'spine2': '上半身1', 'spine3': '上半身2', 'neck': '首', 'head': '頭'}
MMD_FINGER = {'thumb': ('親指０', '親指１', '親指２'), 'index': ('人指１', '人指２', '人指３'), 'middle': ('中指１', '中指２', '中指３'),
              'ring': ('薬指１', '薬指２', '薬指３'), 'pinky': ('小指１', '小指２', '小指３')}
for side, jp in (('left', '左'), ('right', '右')):
    MAP.update({f'{side}_collar': jp + '肩', f'{side}_shoulder': jp + '腕', f'{side}_elbow': jp + 'ひじ', f'{side}_wrist': jp + '手首',
                f'{side}_hip': jp + '足D', f'{side}_knee': jp + 'ひざD', f'{side}_ankle': jp + '足首D', f'{side}_foot': jp + '足先EX'})
    for f, bones in MMD_FINGER.items():
        for k in range(3): MAP[f'{side}_{f}{k + 1}'] = jp + bones[k]
ROOT = 'センター'


def qrot(m):
    return m.to_3x3().normalized().to_quaternion()


# ------------------------------------------------------------------------------------------- source loaders
def load_npz(path):
    import numpy as np
    z = np.load(path, allow_pickle=True)
    keys = list(z.keys())
    print('[npz]', os.path.basename(path), {k: getattr(z[k], 'shape', None) for k in keys})
    def g(*names):
        for n in names:
            if n in z: return np.asarray(z[n], dtype=np.float64)
        return None
    poses = g('poses', 'pose', 'smpl_poses', 'fullpose', 'full_pose')
    if poses is None:   # split SMPL-X / AMASS style
        parts = [g('root_orient', 'global_orient'), g('pose_body', 'body_pose')]
        if parts[0] is None or parts[1] is None: raise SystemExit(f'{path}: no poses in keys {keys}')
        hands = g('pose_hand', 'hand_pose')
        lh, rh = g('left_hand_pose'), g('right_hand_pose')
        if hands is None and lh is not None: hands = np.concatenate([lh, rh], 1)
        n = parts[0].shape[0]
        parts = [p.reshape(n, -1) for p in parts]
        if hands is not None: parts.append(hands.reshape(n, -1))
        poses = np.concatenate(parts, 1)
    if poses.ndim == 3: poses = poses.reshape(poses.shape[0], -1)
    N = poses.shape[0]
    J = poses.shape[1] // 3
    if J == 21 + 15 * 2 + 1: J = 52      # body without root handled above; keep simple
    trans = g('trans', 'transl', 'root_trans', 'smpl_trans')
    if trans is None: trans = np.zeros((N, 3))
    trans = trans.reshape(N, 3)
    fps = float(g('mocap_framerate', 'mocap_frame_rate', 'fps', 'frame_rate') if g('mocap_framerate', 'mocap_frame_rate', 'fps', 'frame_rate') is not None else 30.0)
    up = opts['up'] or ('z' if ('mocap_framerate' in z or 'mocap_frame_rate' in z) else 'y')
    names, par = smpl_joints(J)
    # data world -> Blender (Z up): y-up data rotates +90 deg about X; z-up data is already Blender-like.
    M = Quaternion((1, 0, 0), math.radians(90)) if up == 'y' else Quaternion()
    Rup = Quaternion() if up == 'y' else Quaternion((1, 0, 0), math.radians(90))   # template -> upright in data world
    Mm = M.to_matrix()
    tpl = [Vector(TEMPLATE.get(n, (0, 0, 0))) for n in names]
    rest_rot = {n: M @ Rup for n in names}
    rest_pos = {n: Mm @ (Rup.to_matrix() @ tpl[j]) for j, n in enumerate(names)}
    rot = {n: [] for n in names}; posd = {n: [] for n in names}
    for f in range(N):
        G = [None] * J; P = [None] * J
        for j in range(J):
            aa = Vector(poses[f, 3 * j:3 * j + 3])
            q = Quaternion(aa.normalized(), aa.length) if aa.length > 1e-9 else Quaternion()
            p = par[j]
            if p < 0:
                G[j] = q; P[j] = tpl[j] + Vector(trans[f])
            else:
                G[j] = G[p] @ q; P[j] = P[p] + G[p].to_matrix() @ (tpl[j] - tpl[p])
        for j, n in enumerate(names):
            rot[n].append(M @ G[j]); posd[n].append(Mm @ P[j])
    print(f'[npz] {N} frames @ {fps} fps, {J} joints, up={up}')
    return dict(fps=fps, rot=rot, pos=posd, rest_rot=rest_rot, rest_pos=rest_pos, n=N)


def load_armature_file(path):
    ext = path.lower().rsplit('.', 1)[-1]
    before = set(bpy.data.objects)
    fps = 30.0
    if ext == 'bvh':
        for line in open(path, errors='ignore'):
            if line.strip().lower().startswith('frame time'): fps = 1.0 / float(line.split(':')[1]); break
        bpy.ops.import_anim.bvh(filepath=path, global_scale=1.0, frame_start=0, use_fps_scale=False,
                                update_scene_fps=False, update_scene_duration=False, rotate_mode='NATIVE',
                                axis_forward='-Z', axis_up='Y')
    else:
        bpy.ops.import_scene.fbx(filepath=path, use_anim=True, ignore_leaf_bones=False, automatic_bone_orientation=False)
        fps = bpy.context.scene.render.fps / bpy.context.scene.render.fps_base
    arm = next(o for o in bpy.data.objects if o not in before and o.type == 'ARMATURE')
    act = arm.animation_data.action
    f0, f1 = [int(round(x)) for x in act.frame_range]
    raw = [b.name for b in arm.data.bones]
    low = {r.lower().split(':')[-1].replace('_', '') for r in raw}
    mixamo = 'cmu' if 'lowerback' in low else ('mixamo' if 'leftupleg' in low else None)
    names = {}
    for r in raw:
        c = canon(r, mixamo)
        if c and (c in TEMPLATE or c in MAP) and c not in names: names[c] = r
    print(f'[{ext}] {os.path.basename(path)}: {len(raw)} bones, frames {f0}-{f1} @ {fps:.2f} fps, style={mixamo or "smpl"}, mapped {len(names)}')
    missing = [c for c in BODY if c not in names]
    if missing: print('[warn] source joints not found:', missing)
    mw = arm.matrix_world
    rest_rot = {c: qrot(mw @ arm.data.bones[r].matrix_local) for c, r in names.items()}
    rest_pos = {c: mw @ arm.data.bones[r].head_local for c, r in names.items()}
    rot = {c: [] for c in names}; posd = {c: [] for c in names}
    sc = bpy.context.scene
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        for c, r in names.items():
            m = mw @ arm.pose.bones[r].matrix
            rot[c].append(qrot(m)); posd[c].append(m.translation.copy())
    for o in [o for o in bpy.data.objects if o not in before]: bpy.data.objects.remove(o, do_unlink=True)
    k = 1 if mixamo == 'cmu' else 0   # CMU BVH frame 0 is a T-pose calibration frame
    if k:
        rot = {c: v[k:] for c, v in rot.items()}; posd = {c: v[k:] for c, v in posd.items()}
    return dict(fps=fps, rot=rot, pos=posd, rest_rot=rest_rot, rest_pos=rest_pos, n=f1 - f0 + 1 - k)


def resample(src):
    """to FPS by time: slerp rotations, lerp positions"""
    n, fps = src['n'], src['fps']
    if abs(fps - FPS) < 1e-3: return src
    dur = (n - 1) / fps
    m = int(math.floor(dur * FPS + 1e-6)) + 1
    out = dict(src); out['n'] = m; out['fps'] = FPS
    out['rot'] = {}; out['pos'] = {}
    for c in src['rot']:
        R, P = src['rot'][c], src['pos'][c]
        rr, pp = [], []
        for k in range(m):
            t = k / FPS * fps
            a = min(int(t), n - 1); b = min(a + 1, n - 1); u = t - a
            rr.append(R[a].slerp(R[b], u)); pp.append(P[a].lerp(P[b], u))
        out['rot'][c] = rr; out['pos'][c] = pp
    print(f'[resample] {n} frames @ {fps:.2f} -> {m} @ {FPS}')
    return out


# ------------------------------------------------------------------------------------------- her model (as export_glb.py)
def load_model():
    bpy.ops.preferences.addon_enable(module='bl_ext.blender_org.mmd_tools')
    bpy.ops.mmd_tools.import_model(filepath=opts['pmx'], scale=0.08, rename_bones=False)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = next(o for o in arm.children if o.type == 'MESH')
    bpy.context.view_layer.objects.active = arm
    for pb in arm.pose.bones:
        for c in list(pb.constraints): pb.constraints.remove(c)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    for b in [b for b in eb if b.name.startswith(('_dummy_', '_shadow_'))]: eb.remove(b)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
    bpy.ops.mmd_tools.convert_materials(use_principled=True, clean_nodes=True)
    TRANSPARENT = {'瞳', '目光', '目光2', '照れ', '结晶', '裙2+', '裙2内+', '裙饰2', '髮+'}
    DROP = {'颜2', '麦克风2'}
    for m in [s.material for s in mesh.material_slots]:
        nt = m.node_tree
        p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        a = p.inputs['Alpha']
        if m.name not in TRANSPARENT:
            for l in list(a.links): nt.links.remove(l)
            a.default_value = 1.0
            m.surface_render_method = 'DITHERED'
        elif m.name == '照れ':
            tex = a.links[0].from_socket
            mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 0.0
            nt.links.new(tex, mul.inputs[0]); nt.links.new(mul.outputs[0], a)
    import bmesh
    drop_idx = {i for i, s in enumerate(mesh.material_slots) if s.material.name in DROP}
    bm = bmesh.new(); bm.from_mesh(mesh.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in drop_idx], context='FACES')
    bm.to_mesh(mesh.data); bm.free()
    for i in sorted(drop_idx, reverse=True):
        mesh.active_material_index = i
        bpy.ops.object.material_slot_remove()
    print('[model] bones', len(arm.data.bones), 'materials', len(mesh.material_slots))
    return arm, mesh


# ------------------------------------------------------------------------------------------- rig tables
class Rig:
    def __init__(self, arm):
        self.arm = arm
        bones = arm.data.bones
        self.order = []
        def walk(b):
            self.order.append(b.name)
            for c in b.children: walk(c)
        for b in bones:
            if b.parent is None: walk(b)
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in bones}
        self.R = {b.name: qrot(b.matrix_local) for b in bones}
        self.H = {b.name: b.head_local.copy() for b in bones}
        self.T = {b.name: b.tail_local.copy() for b in bones}
        self.rel, self.off = {}, {}
        for n in self.order:
            p = self.parent[n]
            if p:
                pi = self.R[p].inverted()
                self.rel[n] = pi @ self.R[n]
                self.off[n] = pi.to_matrix() @ (self.H[n] - self.H[p])
        self.children = {n: [] for n in self.order}
        for n in self.order:
            if self.parent[n]: self.children[self.parent[n]].append(n)

    def subset(self, names):
        keep = set()
        for n in names:
            while n and n not in keep: keep.add(n); n = self.parent[n]
        return [n for n in self.order if n in keep]

    def fk(self, W, root_loc, order=None, hook=None):
        """W: bone -> world rotation (explicit). Unlisted bones follow their parent rigidly."""
        Wr, P = {}, {}
        for n in (order or self.order):
            p = self.parent[n]
            if p is None:
                Wr[n] = W.get(n, self.R[n]); P[n] = self.H[n].copy()
            else:
                Wr[n] = W.get(n) or (Wr[p] @ self.rel[n])
                P[n] = P[p] + Wr[p].to_matrix() @ self.off[n]
            if n == ROOT: P[n] = P[n] + root_loc
            if hook: hook(n, Wr, P)
        return Wr, P


def swing(a, b):
    return a.normalized().rotation_difference(b.normalized())


def yaw_between(a, b):
    a = Vector((a.x, a.y, 0)); b = Vector((b.x, b.y, 0))
    if a.length < 1e-6 or b.length < 1e-6: return Quaternion()
    return a.normalized().rotation_difference(b.normalized())


def smoothstep(e0, e1, x):
    t = min(max((x - e0) / (e1 - e0), 0.0), 1.0)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------------------------------- retarget one clip
def calibrate(rig, src):
    """Her rest pose world rotations, with arms and legs swung onto the source rest directions (A -> T pose;
    also covers sources whose zero pose has splayed legs, like CMU)."""
    W = {}
    sr = src['rest_pos']
    chains = []
    for side, jp in (('left', '左'), ('right', '右')):
        hand_tip = f'{side}_middle1' if f'{side}_middle1' in sr else None
        chains += [(jp + '腕', jp + 'ひじ', f'{side}_shoulder', f'{side}_elbow'),
                   (jp + 'ひじ', jp + '手首', f'{side}_elbow', f'{side}_wrist')]
        if hand_tip: chains.append((jp + '手首', jp + '中指１', f'{side}_wrist', hand_tip))
        chains += [(jp + '足D', jp + 'ひざD', f'{side}_hip', f'{side}_knee'),          # thigh and shin (not the foot:
                   (jp + 'ひざD', jp + '足首D', f'{side}_knee', f'{side}_ankle')]      #  she keeps her heel pitch)
    for tb, tchild, sa, sb in chains:
        if sa not in sr or sb not in sr: continue
        Wr, P = rig.fk(W, Vector())
        d_t = P[tchild] - P[tb]
        d_s = sr[sb] - sr[sa]
        W[tb] = swing(d_t, d_s) @ Wr[tb]
    Wr, P = rig.fk(W, Vector())
    return Wr


def leg_names(jp): return jp + '足D', jp + 'ひざD', jp + '足首D'


def two_bone_ik(rig, W, root_loc, order, side_jp, target):
    hip, knee, ank = leg_names(side_jp)
    Wr, P = rig.fk(W, root_loc, order)
    H, K, A = P[hip], P[knee], P[ank]
    l1, l2 = (K - H).length, (A - K).length
    d_vec = target - H
    d = min(max(d_vec.length, 1e-4), (l1 + l2) * 0.9995)
    u = d_vec.normalized()
    fwd = Wr[hip].to_matrix() @ (rig.R[hip].inverted().to_matrix() @ Vector((0, -1, 0)))   # knee bends forward
    bend = fwd - u * fwd.dot(u)
    v = bend.normalized()
    ca = max(-1.0, min(1.0, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)))
    a = math.acos(ca)
    K2 = H + l1 * (math.cos(a) * u + math.sin(a) * v)
    q1 = swing(K - H, K2 - H)
    W[hip] = q1 @ Wr[hip]
    knee_inh = q1 @ Wr[knee]
    A_inh = K2 + q1.to_matrix() @ (A - K)
    W[knee] = swing(A_inh - K2, target - K2) @ knee_inh
    W[ank] = Wr[ank]          # keep the foot's world orientation
    toe = side_jp + '足先EX'
    W[toe] = Wr[toe]


def retarget(rig, src, name, inplace, loop):
    n = src['n']
    have = [c for c in MAP if c in src['rot'] and MAP[c] in rig.R]
    RtT = calibrate(rig, src)
    sr = src['rest_pos']
    # proportions
    def leglen(rp, a, b, c): return (rp[b] - rp[a]).length + (rp[c] - rp[b]).length
    ratio = leglen(rig.H, '左足D', '左ひざD', '左足首D') / leglen(sr, 'left_hip', 'left_knee', 'left_ankle')
    # facing: source rest forward -> her forward (-Y)
    fwd_t = Vector((0, -1, 0))
    def fwd_of(left, right): return (left - right).cross(Vector((0, 0, 1)))
    Y0 = yaw_between(fwd_of(sr['left_hip'], sr['right_hip']), fwd_t)
    hipmid_s = [(src['pos']['left_hip'][f] + src['pos']['right_hip'][f]) / 2 for f in range(n)]
    if inplace:
        travel = hipmid_s[-1] - hipmid_s[0]
        Y1 = yaw_between(Y0 @ travel, fwd_t)
    else:
        Dp0 = src['rot']['pelvis'][0] @ src['rest_rot']['pelvis'].inverted()
        Y1 = yaw_between((Y0 @ Dp0 @ Y0.inverted()) @ fwd_t, fwd_t)   # first frame faces her forward
    Y = Y1 @ Y0
    Yi = Y.inverted()
    print(f'[{name}] mapped {len(have)} bones, leg ratio {ratio:.3f}, yaw {math.degrees(Y.angle):.1f} deg')

    # 1. rotations: rest-pose conjugation, D = Ws Rs^-1 in world, applied to her calibrated rest
    frames = []
    for f in range(n):
        W = {}
        for c in have:
            D = src['rot'][c][f] @ src['rest_rot'][c].inverted()
            W[MAP[c]] = Y @ D @ Yi @ RtT[MAP[c]]
        frames.append(W)
    # 2. root: hip midpoint, scaled by leg ratio
    feet_s = [min(src['pos'][j][f].z for j in ('left_ankle', 'right_ankle', 'left_foot', 'right_foot') if j in src['pos']) for f in range(n)]
    floor_s = sorted(feet_s)[max(0, int(0.05 * n) - 0)]
    body = rig.subset(list(MAP.values()) + [ROOT])
    hip_rest_t = (rig.H['左足D'] + rig.H['右足D']) / 2
    roots = []
    for f in range(n):
        Wr, P = rig.fk(frames[f], Vector(), body)
        h0 = (P['左足D'] + P['右足D']) / 2
        d = Y.to_matrix() @ (hipmid_s[f] - hipmid_s[0]) * ratio
        want = Vector((hip_rest_t.x + d.x, hip_rest_t.y + d.y, (hipmid_s[f].z - floor_s) * ratio))
        roots.append(want - h0)

    def positions(f, order=body):
        return rig.fk(frames[f], roots[f], order)[1]

    # 3. ground: the per-frame lowest ankle sits at her rest ankle height (median frame)
    ank_rest = rig.H['左足首D'].z
    low = sorted(min(positions(f)['左足首D'].z, positions(f)['右足首D'].z) for f in range(n))
    dz = ank_rest - low[(n - 1) // 2]
    for r in roots: r.z += dz
    # 4. seated frames: hips onto the seat top, the seated hip midpoint over the Chair centre
    seat = [0.0] * n
    if opts['seat'] != 'off':
        for f in range(n):
            P = positions(f)
            hm = (P['左足D'] + P['右足D']) / 2
            thigh = min(math.degrees((P[j + 'ひざD'] - P[j + '足D']).angle(Vector((0, 0, -1)))) for j in '左右')
            seat[f] = smoothstep(0.80, 0.66, hm.z) * smoothstep(40, 60, thigh)
    seated = [f for f in range(n) if seat[f] > 0.9]
    if seated:
        hm = [((lambda P: (P['左足D'] + P['右足D']) / 2)(positions(f))) for f in seated]
        mean = sum(hm, Vector()) / len(hm)
        shift = Vector((SEAT_XY.x - mean.x, SEAT_XY.y - mean.y, 0))
        for f in range(n):
            P = positions(f)
            hz = (P['左足D'].z + P['右足D'].z) / 2
            roots[f] += shift
            roots[f].z += seat[f] * (SEAT_TOP + HIP_CLEAR - hz)
        print(f'[{name}] seated frames {len(seated)} (first {seated[0]}, last {seated[-1]}), horizontal shift {tuple(round(x, 3) for x in shift)}')
    # 5. foot contacts and lock targets (world, before in-place)
    targets = {}
    stride_v = Vector()
    for jp in '左右':
        ank = jp + '足首D'
        A = [positions(f)[ank] for f in range(n)]
        vel = [((A[min(f + 1, n - 1)] - A[max(f - 1, 0)]) * (FPS / 2)) for f in range(n)]
        hv = [Vector((v_.x, v_.y)).length for v_ in vel]
        contact = [A[f].z < ank_rest + 0.04 and hv[f] < 0.35 for f in range(n)]
        zs = sorted(a.z - ank_rest for a in A); vs = sorted(hv)
        print(f'[{name}] {jp} ankle height above rest p10/p50/p90 {zs[n // 10]:.3f}/{zs[n // 2]:.3f}/{zs[9 * n // 10]:.3f} m, '
              f'speed p10/p50/p90 {vs[n // 10]:.2f}/{vs[n // 2]:.2f}/{vs[9 * n // 10]:.2f} m/s')
        segs, f = [], 0
        while f < n:
            if contact[f]:
                g = f
                while g + 1 < n and contact[g + 1]: g += 1
                if g - f >= 2: segs.append((f, g))
                f = g + 1
            else: f += 1
        tg = [None] * n
        for a, b in segs:
            lock = sum((A[k] for k in range(a, b + 1)), Vector()) / (b - a + 1)
            lock.z = ank_rest
            for k in range(a, b + 1): tg[k] = lock.copy()
        targets[jp] = (A, tg)
        print(f'[{name}] {jp} foot contacts: {len(segs)} segments, {sum(b - a + 1 for a, b in segs)}/{n} frames')
    # 6. in-place: strip the forward travel trend (root and lock targets), keep the sway
    if inplace and n > 2:
        hm = [(lambda P: (P['左足D'] + P['右足D']) / 2)(positions(f)) for f in range(n)]
        t_mean = (n - 1) / 2
        mx = sum(hm, Vector()) / n
        num = sum(((hm[f] - mx) * (f - t_mean) for f in range(n)), Vector())
        den = sum((f - t_mean) ** 2 for f in range(n))
        v = num / den; v.z = 0
        stride_v = v * FPS
        for f in range(n):
            off = v * (f - t_mean) + Vector((mx.x - hip_rest_t.x, mx.y - hip_rest_t.y, 0))
            roots[f] -= off
            for jp in '左右':
                if targets[jp][1][f] is not None: targets[jp][1][f] = targets[jp][1][f] - off
        print(f'[{name}] in place: stripped travel {stride_v.length:.3f} m/s')
    # 7. IK on the D legs: lock targets (blended in over 3 frames at segment edges); never below the Floor
    for jp in '左右':
        A0, tg = targets[jp]
        for f in range(n):
            cur = positions(f)[jp + '足首D']
            if tg[f] is None:
                if cur.z >= ank_rest - 0.002: continue
                goal = cur.copy()
            else:
                k = 1.0
                for e in (1, 2, 3):
                    if f - e < 0 or tg[f - e] is None or f + e >= n or tg[f + e] is None: k = min(k, e / 4)
                goal = cur.lerp(tg[f], k)
            goal.z = max(goal.z, ank_rest)
            two_bone_ik(rig, frames[f], roots[f], body, jp, goal)
    # 8. seated drape: back hair, skirt, Tails and bow tails over the cushion
    drape_bones = []
    if seated:
        drape_bones = drape(rig, frames, roots, seat, name)
    # 9. local channels
    rots, locs, keyed = local_channels(rig, frames, roots, drape_bones)
    # 10. loop: pick the end frame closest to frame 0 in the second half, spread the residual
    if loop and n > 10:
        legs = [b for b in keyed if b.endswith(('足D', 'ひざD'))] or keyed
        def ang(a, b): d = abs(a.dot(b)); return 2 * math.acos(min(1.0, d))
        def dist(e): return sum(ang(rots[b][0], rots[b][e]) for b in legs)
        e = min(range(n // 2, n), key=dist)
        print(f'[{name}] loop: frames 0..{e - 1} (frame {e} ~ frame 0, leg error {math.degrees(dist(e)):.1f} deg)')
        n = e
        for b in keyed:
            r = rots[b][0] @ rots[b][e].inverted()
            rots[b] = [(Quaternion().slerp(r, f / e) @ rots[b][f]).normalized() for f in range(e)]
        dl = locs[0] - locs[e]
        dl_h = Vector((dl.x, dl.y, dl.z))
        locs = [locs[f] + dl_h * (f / e) for f in range(e)]
    return dict(rots=rots, locs=locs, n=n, seated=bool(seated), seat=seat[:n], inplace=bool(inplace),
                stride=stride_v.length, keyed=keyed)


def local_channels(rig, frames, roots, extra=()):
    """world rotations per frame (+ root offsets) -> local quaternions per keyed bone and centre locations"""
    n = len(frames)
    ks = set(extra)
    for W in frames: ks |= set(W)
    keyed = [b for b in rig.order if b in ks]
    order_k = rig.subset(keyed + [ROOT])
    rots = {b: [] for b in keyed}
    locs = []
    for f in range(n):
        Wr, P = rig.fk(frames[f], roots[f], order_k)
        for b in keyed:
            p = rig.parent[b]
            rots[b].append((rig.rel[b].inverted() @ Wr[p].inverted() @ Wr[b]).normalized())
        locs.append(rig.R[ROOT].inverted().to_matrix() @ roots[f])
    for b in keyed:   # quaternion continuity
        for f in range(1, n):
            if rots[b][f].dot(rots[b][f - 1]) < 0: rots[b][f].negate()
    return rots, locs, keyed


def drape_chains(rig):
    out = []
    for n in rig.order:
        if '錘' in n: continue
        if n.startswith(('左f', '右f', 'q_', '左qd', '右qd', '左RibbonD', '右RibbonD')):
            out.append(n)
    return out


def drape(rig, frames, roots, seat, name):
    chain = set(drape_chains(rig))
    order = rig.subset(list(chain))
    centre = Vector((0, 0, 0))
    def child_of(b):
        ks = [k for k in rig.children[b] if k in chain]
        return ks[0] if ks else None
    count = 0
    for f in range(len(frames)):
        w = seat[f]
        if w <= 0.01: continue
        base_W, base_P = rig.fk(frames[f], roots[f], order)   # posed body, chains hanging rigidly
        newW = {}
        def hook(nm, Wr, P):
            if nm not in chain: return
            c = child_of(nm)
            off = rig.off[c] if c else (rig.R[nm].inverted().to_matrix() @ (rig.T[nm] - rig.H[nm]))
            L = off.length
            if L < 1e-5: return
            d_inh = Wr[nm].to_matrix() @ off
            d_free = base_W[nm].to_matrix() @ off
            head = P[nm]
            cand = head + d_free
            rxy = Vector((cand.x - centre.x, cand.y - centre.y))
            if rxy.length < CUSHION_R and cand.z < CUSHION_TOP:
                if head.z >= CUSHION_TOP - 0.02:
                    out = Vector((head.x - centre.x, head.y - centre.y))
                    if out.length < 1e-3: out = Vector((0, 1))
                    out.normalize()
                    cand = head + Vector((out.x, out.y, 0)) * L
                    cand.z = max(CUSHION_TOP, head.z - 0.3 * L)
                else:
                    if rxy.length < 1e-3: rxy = Vector((0, 1))
                    rxy = rxy.normalized() * (CUSHION_R + 0.005)
                    cand = Vector((centre.x + rxy.x, centre.y + rxy.y, cand.z))
            if cand.z < FLOOR_EPS: cand.z = FLOOR_EPS
            dn = cand - head
            if dn.length < 1e-6: return
            Wr[nm] = swing(d_inh, dn) @ Wr[nm]     # children are solved against the fully draped parent
            newW[nm] = Wr[nm]
        rig.fk(frames[f], roots[f], order, hook)
        # undraped part of the blend: slerp from the rigid pose
        for nm, q in newW.items():
            frames[f][nm] = base_W[nm].slerp(q, w)
        count += 1
    print(f'[{name}] drape: {len(chain)} chain bones on {count} frames')
    return sorted(chain)


# ------------------------------------------------------------------------------------------- keys, export
def bake(arm, res, name):
    act = bpy.data.actions.new(name)
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = act
    n = res['n']
    def put(path, idx, vals, group):
        fc = act.fcurve_ensure_for_datablock(arm, path, index=idx, group_name=group)
        fc.keyframe_points.add(n)
        co = [0.0] * (2 * n)
        for f in range(n): co[2 * f] = f; co[2 * f + 1] = vals[f]
        fc.keyframe_points.foreach_set('co', co)
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
        fc.update()
    for b, qs in res['rots'].items():
        pb = arm.pose.bones[b]; pb.rotation_mode = 'QUATERNION'
        for k in range(4): put(f'pose.bones["{b}"].rotation_quaternion', k, [q[k] for q in qs], b)
    for k in range(3): put(f'pose.bones["{ROOT}"].location', k, [l[k] for l in res['locs']], ROOT)
    act.frame_range = (0, n - 1)
    act.use_frame_range = True
    track = arm.animation_data.nla_tracks.new(); track.name = name
    track.strips.new(name, 0, act)
    arm.animation_data.action = None
    print(f'[bake] {name}: {len(res["rots"])} bones x {n} frames')
    return act


def export(arm, mesh, out):
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True); mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=True, export_yup=True,
        export_apply=False, export_animations=True, export_animation_mode='NLA_TRACKS', export_force_sampling=True,
        export_frame_step=1, export_anim_slide_to_zero=True, export_optimize_animation_size=True,
        export_morph=True, export_morph_normal=True, export_skins=True, export_texcoords=True, export_normals=True,
        export_materials='EXPORT', export_image_format='AUTO', export_def_bones=False)
    b = bytearray(open(out, 'rb').read())
    jl = struct.unpack('<I', b[12:16])[0]
    j = json.loads(b[20:20 + jl])
    for mt in j['materials']:
        if mt['name'] == '照れ': mt['alphaMode'] = 'BLEND'; mt.pop('alphaCutoff', None)
    js = json.dumps(j, ensure_ascii=False, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    nb = b[:12] + struct.pack('<I', len(js)) + b'JSON' + js + b[20 + jl:]
    nb[8:12] = struct.pack('<I', len(nb))
    open(out, 'wb').write(nb)
    print('[export]', out, len(nb) // 1024, 'KB; animations', [a['name'] for a in j.get('animations', [])])


def render(arm, act, outdir, frames, name, seat):
    os.makedirs(outdir, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'TEXTURE'
    sc.display.shading.show_cavity = False
    sc.render.resolution_x, sc.render.resolution_y = 700, 900
    sc.render.film_transparent = False
    sc.world = sc.world or bpy.data.worlds.new('w')
    # chair proxy (wireframe so it hides nothing) and a thin Floor bar at z = 0
    if 'chair_proxy' not in bpy.data.objects:
        bpy.ops.mesh.primitive_cylinder_add(radius=0.20, depth=SEAT_TOP, location=(0, 0, SEAT_TOP / 2), vertices=24)
        ch = bpy.context.object; ch.name = 'chair_proxy'; ch.display_type = 'WIRE'
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, -0.005)); fl = bpy.context.object; fl.name = 'floor_proxy'
        fl.scale = (3, 3, 0.01)
        m2 = bpy.data.materials.new('floormat'); m2.diffuse_color = (0.15, 0.15, 0.15, 1); fl.data.materials.append(m2)
    arm.animation_data.action = act
    for t in arm.animation_data.nla_tracks: t.mute = True
    cams = {}
    for view, yaw in {'front': 0, 'q34': 35, 'side': -90}.items():
        cam = bpy.data.cameras.new(view); cam.type = 'ORTHO'; cam.ortho_scale = 2.0
        o = bpy.data.objects.new('cam_' + view, cam); sc.collection.objects.link(o)
        a = math.radians(yaw)
        o.location = (math.sin(a) * 4.0, -math.cos(a) * 4.0, 0.9)   # yaw 0: in front of her (she faces -Y)
        o.rotation_euler = (math.radians(88), 0, a)
        cams[view] = o
    for f in frames:
        sc.frame_set(f)
        bpy.data.objects['chair_proxy'].hide_render = not (f < len(seat) and seat[f] > 0.5)
        for view, o in cams.items():
            sc.camera = o
            sc.render.filepath = os.path.join(outdir, f'{name}_f{f:03d}_{view}.png')
            bpy.ops.render.render(write_still=True)
    print('[render]', outdir, frames)


# ------------------------------------------------------------------------------------------- main
bpy.ops.wm.read_factory_settings(use_empty=True)
sources = []
for m in MOTIONS:
    path, _, nm = m.partition('@')
    nm = nm or os.path.splitext(os.path.basename(path))[0]
    src = load_npz(path) if path.lower().endswith('.npz') else load_armature_file(path)
    sources.append((nm, resample(src)))
arm, mesh = load_model()
bpy.context.scene.render.fps = FPS
rig = Rig(arm)
meta = {}
last = None
if opts['keyed']:   # hand-keyed Sit down / Get up / seated rest (#26), baked first so they lead the clip list
    sys.path.insert(0, HERE)
    import keyed_sit
    import types
    R_ = types.SimpleNamespace(**globals())
    keyed_res = keyed_sit.build(R_, rig)
    keyed_acts = {}
    for nm, res in keyed_res:
        keyed_acts[nm] = bake(arm, res, nm)
        meta[nm] = {'frames': res['n'], 'fps': FPS, 'seated': True, 'inplace': False, 'loop': nm == 'SeatedRest',
                    'stride_speed_mps': 0.0, 'seated_frames': res['seated_frames'], 'keyed': True}
    if opts['keyed-render']:
        keyed_sit.render_checks(R_, rig, arm, mesh, keyed_acts, keyed_res, opts['keyed-render'])
for nm, src in sources:
    walk = 'walk' in nm.lower()
    inplace = opts['inplace'] if opts['inplace'] is not None else walk
    loop = opts['loop'] if opts['loop'] is not None else walk
    res = retarget(rig, src, nm, inplace, loop)
    last = bake(arm, res, nm)
    last_seat = res['seat']
    meta[nm] = {'frames': res['n'], 'fps': FPS, 'seated': res['seated'], 'inplace': res['inplace'], 'loop': bool(loop),
                'stride_speed_mps': round(res['stride'], 3),
                'seated_frames': [f for f in range(res['n']) if res['seat'][f] > 0.9][:1] + [f for f in range(res['n']) if res['seat'][f] > 0.9][-1:]}
if opts['render']:
    render(arm, last, opts['render'], [int(x) for x in opts['frames'].split(',')], sources[-1][0], last_seat)
if opts['export']:
    arm.animation_data.action = None
    for t in arm.animation_data.nla_tracks: t.mute = False
    for pb in arm.pose.bones:
        pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0)
    export(arm, mesh, OUT)
    json.dump(meta, open(OUT[:-4] + '.json', 'w'), ensure_ascii=False, indent=1)
    print('[meta]', json.dumps(meta, ensure_ascii=False))
