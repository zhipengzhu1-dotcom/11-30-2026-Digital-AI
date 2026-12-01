"""PROTOTYPE, throwaway (issue #26). Hand-keyed Sit down, Get up and a held seated rest, on her MMD rig.

Imported by retarget.py --keyed (it passes its own globals as R, so model loading, the Rig tables, the drape, the
local-channel conversion, baking and export are reused). Run:

  Blender -b --python retarget.py -- [<motion> ...] <out.glb> --keyed [--keyed-render DIR]

Her pose is built per frame from a few scalar curves (hip position, lean, arm blend), each a Hermite spline with
explicit keys, then solved: legs by two-bone IK on the D bones onto feet that never move (planted heels, rest foot
rotation, so both feet stay flat), knees aimed at a point between her feet so they stay together; arms blend from a
relaxed standing pose (arms down by her sides) to a clasp at the waist solved by two-bone IK, right hand over left,
fingers curled. Seated target (from the game's sofa footage, reference_videos/IDLE_SUMMARY.md): upright, toward the
front edge of the seat, knees and feet together, shins vertical, thighs about level, hands clasped at the waist.
"""
import math, os
from mathutils import Vector, Quaternion, Matrix

FPS = 30
SEAT_HIP_Y = -0.055      # seated hip midpoint, Chair-relative (Blender +Y is behind her): toward the front edge
KNEE_X = 0.042           # knee joint |x| aimed for (rest 0.051; skin touches at about 0.040)
ANKLE_X = 0.025          # planted ankle |x| (her rest: feet together)


# ------------------------------------------------------------------------------------------- curves
class Curve:
    """Cubic Hermite through (frame, value[, slope]) keys; slope defaults to auto-clamped (0 at extremes and ends)."""
    def __init__(self, keys):
        self.k = sorted(keys, key=lambda k: k[0])
        n = len(self.k)
        self.s = []
        for i, key in enumerate(self.k):
            if len(key) > 2: self.s.append(key[2]); continue
            if i == 0 or i == n - 1: self.s.append(0.0); continue
            (f0, v0), (f1, v1), (f2, v2) = self.k[i - 1][:2], key[:2], self.k[i + 1][:2]
            if (v1 - v0) * (v2 - v1) <= 0: self.s.append(0.0)
            else: self.s.append((v2 - v0) / (f2 - f0))

    def __call__(self, f):
        k = self.k
        if f <= k[0][0]: return k[0][1]
        if f >= k[-1][0]: return k[-1][1]
        i = max(j for j in range(len(k) - 1) if k[j][0] <= f)
        f0, v0 = k[i][:2]; f1, v1 = k[i + 1][:2]
        h = f1 - f0; t = (f - f0) / h
        h00 = 2 * t ** 3 - 3 * t ** 2 + 1; h10 = t ** 3 - 2 * t ** 2 + t
        h01 = -2 * t ** 3 + 3 * t ** 2; h11 = t ** 3 - t ** 2
        return h00 * v0 + h10 * h * self.s[i] + h01 * v1 + h11 * h * self.s[i + 1]


def rx(deg): return Quaternion((1, 0, 0), math.radians(deg))
def ry(deg): return Quaternion((0, 1, 0), math.radians(deg))
def rz(deg): return Quaternion((0, 0, 1), math.radians(deg))


# ------------------------------------------------------------------------------------------- solver
class Poser:
    def __init__(self, R, rig):
        self.R, self.rig = R, rig
        self.ROOT = R.ROOT
        H = rig.H
        self.l_thigh = (H['左ひざD'] - H['左足D']).length
        self.l_shin = (H['左足首D'] - H['左ひざD']).length
        self.ank_z = H['左足首D'].z
        self.hip_rest = (H['左足D'] + H['右足D']) / 2
        # seated geometry: hip joint HIP_CLEAR over the seat top; knee straight above the ankle
        self.hip_seat_z = R.SEAT_TOP + R.HIP_CLEAR
        knee_z = self.ank_z + math.sqrt(self.l_shin ** 2 - (KNEE_X - ANKLE_X) ** 2)
        dx, dz = H['左足D'].x - KNEE_X, self.hip_seat_z - knee_z
        reach = math.sqrt(self.l_thigh ** 2 - dx * dx - dz * dz)
        self.feet_y = SEAT_HIP_Y - reach
        self.feet = {'左': Vector((ANKLE_X, self.feet_y, self.ank_z)), '右': Vector((-ANKLE_X, self.feet_y, self.ank_z))}
        self.stand_hip = Vector((0.0, self.feet_y + (self.hip_rest.y - H['左足首D'].y), self.hip_rest.z))
        self.seat_hip = Vector((0.0, SEAT_HIP_Y, self.hip_seat_z))
        self.fingers = {jp: [jp + f for f in ('親指０', '親指１', '親指２', '人指１', '人指２', '人指３', '中指１', '中指２', '中指３',
                                              '薬指１', '薬指２', '薬指３', '小指１', '小指２', '小指３')] for jp in '左右'}
        names = [self.ROOT, '腰', '下半身', '上半身2', '首', '頭']
        for jp in '左右':
            names += [jp + b for b in ('足D', 'ひざD', '足首D', '足先EX', '腕', 'ひじ', '手捩', '手首')] + self.fingers[jp]
        self.order = rig.subset(names)
        # rest hand frames: finger direction and palm normal (A-pose: palms down, thumbs forward)
        self.hand0 = {}
        for jp, s in (('左', 1), ('右', -1)):
            m = rig.R[jp + '手首'].to_matrix()
            d0 = m.col[1].normalized(); n0 = (m.col[2] * s).normalized()
            self.hand0[jp] = (d0, n0)
        print(f'[keyed] thigh {self.l_thigh:.3f} shin {self.l_shin:.3f}; feet planted at y {self.feet_y:.3f}; '
              f'stand hip {tuple(round(x, 3) for x in self.stand_hip)} seat hip {tuple(round(x, 3) for x in self.seat_hip)}')

    def fk(self, W, root):
        return self.rig.fk(W, root, self.order)

    def two_bone(self, W, root, a, b, c, target, pole):
        Wr, P = self.fk(W, root)
        A, B, C = P[a], P[b], P[c]
        l1, l2 = (B - A).length, (C - B).length
        dv = target - A
        d = min(max(dv.length, 1e-4), (l1 + l2) * 0.9995)
        u = dv.normalized()
        v = pole - u * pole.dot(u)
        v = v.normalized()
        ca = max(-1.0, min(1.0, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)))
        al = math.acos(ca)
        B2 = A + l1 * (math.cos(al) * u + math.sin(al) * v)
        q1 = self.R.swing(B - A, B2 - A)
        W[a] = q1 @ Wr[a]
        lower = q1 @ Wr[b]
        C_inh = B2 + q1.to_matrix() @ (C - B)
        W[b] = self.R.swing(C_inh - B2, (A + u * d) - B2) @ lower

    def hand_rot(self, jp, d, n):
        d0, n0 = self.hand0[jp]
        def frame(d_, n_):
            d_ = d_.normalized(); n_ = (n_ - d_ * n_.dot(d_)).normalized()
            return Matrix((d_, n_, d_.cross(n_))).transposed()
        M = frame(d, n) @ frame(d0, n0).transposed()
        return (M.to_quaternion() @ self.rig.R[jp + '手首']).normalized()

    def set_hand(self, W, root, jp, Hq):
        """hand world rotation Hq; 60% of its twist about the forearm goes onto the forearm twist bone (手捩)"""
        Wr, P = self.fk(W, root)
        tw = jp + '手捩'
        axis = (P[jp + '手首'] - P[jp + 'ひじ']).normalized()
        D = Hq @ Wr[jp + '手首'].inverted()
        proj = Vector((D.x, D.y, D.z)).dot(axis)
        twist = Quaternion((D.w, axis.x * proj, axis.y * proj, axis.z * proj)).normalized()
        W[tw] = Quaternion().slerp(twist, 0.6) @ Wr[tw]
        W[jp + '手首'] = Hq

    def curl(self, W, root, jp, ang):
        """ang: (thumb, index, middle, ring, pinky) per-joint curl in degrees, toward the palm"""
        rig = self.rig
        d0, n0 = self.hand0[jp]
        ax_w = d0.cross(n0)
        Wr, _ = self.fk(W, root)
        names = self.fingers[jp]
        for i, nm in enumerate(names):
            finger = i // 3
            p = rig.parent[nm]
            par = W.get(p) or Wr[p]
            a = ang[finger] * (0.6 if finger == 0 else 1.0) * ((0.4, 1.0, 0.8)[i % 3] if finger == 0 else (1.0, 1.1, 0.8)[i % 3])
            loc = rig.R[nm].inverted().to_matrix() @ ax_w
            W[nm] = (par @ rig.rel[nm] @ Quaternion(loc.normalized(), math.radians(a))).normalized()

    def pose(self, hip, lean, arm, head_tilt=0.0, chest=0.0, pelvis=0.0):
        """hip: target hip-joint midpoint (world); lean: forward pitch of the whole trunk (deg); arm: 0 standing,
        1 clasped; returns (W, root)"""
        rig = self.rig
        Rr = rig.R
        W = {}
        Ql = rx(lean)
        Qc = Ql @ rx(chest)
        W['腰'] = (Ql @ Rr['腰']).normalized()
        W['下半身'] = (Ql @ rx(pelvis) @ Rr['下半身']).normalized()
        W['上半身2'] = (Qc @ Rr['上半身2']).normalized()
        W['首'] = (Qc @ rx(-0.35 * lean) @ Rr['首']).normalized()
        Qh = Qc @ rx(-0.35 * lean) @ rx(-0.3 * lean + 3.0 * arm) @ ry(-head_tilt)
        W['頭'] = (Qh @ Rr['頭']).normalized()
        # root: hip midpoint onto the target
        Wr, P = self.fk(W, Vector())
        root = hip - (P['左足D'] + P['右足D']) / 2
        # legs: IK onto the planted feet, knees aimed at KNEE_X above the feet
        for jp, s in (('左', 1), ('右', -1)):
            W[jp + '足首D'] = Rr[jp + '足首D'].copy()
            W[jp + '足先EX'] = Rr[jp + '足先EX'].copy()
            Wr, P = self.fk(W, root)
            Hh = P[jp + '足D']; A = self.feet[jp]
            kp = Vector((s * KNEE_X, A.y, A.z + self.l_shin))      # where the knee should be when seated
            self.two_bone(W, root, jp + '足D', jp + 'ひざD', jp + '足首D', A, kp - Hh)
        # arms: standing (FK, hanging) and clasped (IK), blended per bone
        stand, clasp = {}, {}
        for jp, s in (('左', 1), ('右', -1)):
            Qa = ry(s * 47.0)                              # A-pose (35 deg below horizontal) -> about 82 deg
            Ws = {}
            Ws[jp + '腕'] = (Qc @ Qa @ rz(s * 4.0) @ Rr[jp + '腕']).normalized()
            Ws[jp + 'ひじ'] = (Qc @ Qa @ rz(s * 4.0) @ rx(10.0) @ Rr[jp + 'ひじ']).normalized()
            Ws[jp + '手捩'] = Ws[jp + 'ひじ'] @ Rr[jp + 'ひじ'].inverted() @ Rr[jp + '手捩']
            Ws[jp + '手首'] = (Qc @ Qa @ rz(s * 4.0) @ rx(14.0) @ ry(s * -6.0) @ Rr[jp + '手首']).normalized()
            stand[jp] = Ws
        Wc = dict(W)
        for jp, s in (('左', 1), ('右', -1)):
            Wc[jp + '腕'] = (Qc @ Rr[jp + '腕']).normalized()
        Wr, P = self.fk(Wc, root)
        hm = (P['左足D'] + P['右足D']) / 2
        for jp, s in (('左', 1), ('右', -1)):
            # right hand in front of (over) the left; palms toward her body, fingers across to the other side
            off = Vector((s * 0.062, -0.152 if jp == '左' else -0.178, 0.170 if jp == '左' else 0.180))
            T = hm + Ql.to_matrix() @ off
            self.two_bone(Wc, root, jp + '腕', jp + 'ひじ', jp + '手首', T, Ql.to_matrix() @ Vector((s * 1.0, 0.9, -0.6)))
            d = Ql.to_matrix() @ Vector((-s * 1.0, -0.12, -0.42 if jp == '左' else -0.34))
            n = Ql.to_matrix() @ Vector((0.0, 1.0, 0.35))
            self.set_hand(Wc, root, jp, self.hand_rot(jp, d, n))
        for jp in '左右':
            for b in ('腕', 'ひじ', '手捩', '手首'):
                nm = jp + b
                W[nm] = stand[jp][nm].slerp(Wc[nm], arm).normalized() if arm < 1 else Wc[nm]
                if arm <= 0: W[nm] = stand[jp][nm]
        relaxed = (10, 14, 18, 20, 24)
        clasped = {'左': (14, 26, 30, 32, 36), '右': (18, 20, 24, 26, 30)}
        for jp in '左右':
            ang = tuple(r + (c - r) * arm for r, c in zip(relaxed, clasped[jp]))
            self.curl(W, root, jp, ang)
        return W, root


# ------------------------------------------------------------------------------------------- the clips
def seat_weight(ps, hip):
    """0 standing .. 1 seated, from hip height (drives the drape and the seated range)"""
    t = (ps.stand_hip.z - hip.z) / (ps.stand_hip.z - ps.seat_hip.z)
    return min(max((t - 0.75) / 0.2, 0.0), 1.0)


def clip_sitdown(ps):
    # 0-3 hold standing; 4-16 the drop (0.4 s), contact at ~15 with a 1.2 cm cushion dip; rebound 19; settled 22; hold
    S, T = ps.stand_hip, ps.seat_hip
    n = 30
    hy = Curve([(4, S.y), (8, S.y + 0.22 * (T.y - S.y)), (14, T.y + 0.006), (17, T.y)])
    hz = Curve([(4, S.z), (7, S.z - 0.025), (12, T.z + 0.10), (16, T.z - 0.012, 0.0), (19, T.z + 0.004, 0.0), (22, T.z, 0.0)])
    lean = Curve([(4, 0.0), (10, 11.0), (16, 3.0), (19, -1.2), (23, 0.0)])
    arm = Curve([(3, 0.0), (17, 1.0)])
    tilt = Curve([(12, 0.0), (22, 1.0)])
    return [(Vector((0.0, hy(f), hz(f))), lean(f), arm(f), tilt(f)) for f in range(n)]


def clip_getup(ps):
    # 0-2 hold seated; lean in 3-7; rise 5-15 (0.33 s), ease out into standing; settle 18; hold to 23
    S, T = ps.stand_hip, ps.seat_hip
    n = 24
    hy = Curve([(3, T.y), (9, T.y + 0.55 * (S.y - T.y)), (14, S.y - 0.004), (16, S.y)])
    hz = Curve([(5, T.z), (8, T.z + 0.05), (12, S.z - 0.06), (15, S.z, 0.0)])
    lean = Curve([(2, 0.0), (7, 10.0), (12, 4.0), (16, -1.0), (19, 0.0)])
    arm = Curve([(4, 1.0), (16, 0.0)])
    tilt = Curve([(3, 1.0), (13, 0.0)])
    return [(Vector((0.0, hy(f), hz(f))), lean(f), arm(f), tilt(f)) for f in range(n)]


def clip_rest(ps):
    T = ps.seat_hip
    return [(T.copy(), 0.0, 1.0, 1.0)] * 90


HEAD_TILT = 4.0   # deg, graceful tilt toward her left shoulder when seated


def bake_clip(R, rig, ps, name, keys):
    frames, roots, seat = [], [], []
    for hip, lean, arm, tilt in keys:
        W, root = ps.pose(hip, lean, arm, head_tilt=HEAD_TILT * tilt, chest=-2.0 * arm)
        frames.append(W); roots.append(root); seat.append(seat_weight(ps, hip))
    # the drape is a collision pass against the cushion, so it runs on every frame (also while she stands in front
    # of the Chair, where the hair and Tail tips would otherwise dip into it)
    drape_bones = R.drape(rig, frames, roots, [1.0] * len(frames), name)
    rots, locs, keyed = R.local_channels(rig, frames, roots, drape_bones)
    n = len(frames)
    seated = [f for f in range(n) if seat[f] > 0.9]
    measure(ps, name, frames, roots, keys)
    return dict(rots=rots, locs=locs, n=n, seat=seat, keyed=keyed,
                seated_frames=[seated[0], seated[-1]] if seated else [], frames=frames, roots=roots)


def measure(ps, name, frames, roots, keys):
    rig = ps.rig
    Z = Vector((0, 0, 1))
    def deg(a, b): return math.degrees(a.angle(b))
    rows = []
    for f in range(len(frames)):
        Wr, P = rig.fk(frames[f], roots[f], ps.order)
        kg = (P['左ひざD'] - P['右ひざD']).length
        ag = (P['左足首D'] - P['右足首D']).length
        shin = max(deg(P[j + 'ひざD'] - P[j + '足首D'], Z) for j in '左右')
        shin_side = max(math.degrees(math.atan2(abs((P[j + 'ひざD'] - P[j + '足首D']).y), (P[j + 'ひざD'] - P[j + '足首D']).z)) for j in '左右')
        thigh = [math.degrees(math.asin(max(-1, min(1, (P[j + 'ひざD'] - P[j + '足D']).normalized().z)))) for j in '左右']
        toe = [P[j + '足先EX'].z for j in '左右']
        ank = [P[j + '足首D'] for j in '左右']
        trunk = deg(P['首'] - (P['左足D'] + P['右足D']) / 2, Z)
        hm = (P['左足D'] + P['右足D']) / 2
        wr = (P['左手首'] - P['右手首']).length
        rows.append((f, hm, kg, ag, shin, shin_side, thigh, toe, ank, trunk, wr, P['首'].z))
    print(f'[measure] {name}: f | hip mid (x,y,z) | knee gap | ankle gap | shin from vertical (3D / side) | thigh slope L,R | '
          f'toe z L,R | ankle drift | trunk lean | wrist gap')
    a0 = rows[0][8]
    for r in rows:
        f, hm, kg, ag, shin, ss, th, toe, ank, trunk, wr, nz = r
        drift = max((ank[i] - a0[i]).length for i in range(2))
        print(f'[measure] {name} {f:3d} | {hm.x:+.3f},{hm.y:+.3f},{hm.z:.3f} | {kg:.3f} | {ag:.3f} | {shin:5.1f} / {ss:4.1f} | '
              f'{th[0]:+5.1f},{th[1]:+5.1f} | {toe[0]:.3f},{toe[1]:.3f} | {drift * 1000:.1f} mm | {trunk:4.1f} | {wr:.3f}')
        if name == 'SeatedRest': break


def build(R, rig):
    ps = Poser(R, rig)
    out = []
    for name, fn in (('SitDown', clip_sitdown), ('GetUp', clip_getup), ('SeatedRest', clip_rest)):
        out.append((name, bake_clip(R, rig, ps, name, fn(ps))))
    return out


# ------------------------------------------------------------------------------------------- check renders
def render_checks(R, rig, arm, mesh, acts, results, outdir):
    import bpy
    os.makedirs(outdir, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'TEXTURE'
    sc.render.resolution_x, sc.render.resolution_y = 600, 800
    sc.world = sc.world or bpy.data.worlds.new('w')
    sc.world.color = (0.8, 0.8, 0.82)
    if 'chair_proxy' not in bpy.data.objects:
        bpy.ops.mesh.primitive_cylinder_add(radius=0.20, depth=R.SEAT_TOP, location=(0, 0, R.SEAT_TOP / 2), vertices=32)
        ch = bpy.context.object; ch.name = 'chair_proxy'
        m = bpy.data.materials.new('chairmat'); m.diffuse_color = (0.35, 0.55, 0.6, 1); ch.data.materials.append(m)
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, -0.005)); fl = bpy.context.object; fl.name = 'floor_proxy'
        fl.scale = (3, 3, 0.01)
        m2 = bpy.data.materials.new('floormat'); m2.diffuse_color = (0.15, 0.15, 0.15, 1); fl.data.materials.append(m2)
    cams = {}
    for view, yaw in (('front', 0), ('q34', 35), ('side', -90), ('close', 20)):
        cam = bpy.data.cameras.new('k' + view); cam.type = 'ORTHO'; cam.ortho_scale = 1.75 if view != 'close' else 0.6
        o = bpy.data.objects.new('kcam_' + view, cam); sc.collection.objects.link(o)
        a = math.radians(yaw)
        c = Vector((0, -0.2, 0.78)) if view != 'close' else Vector((0, -0.15, 0.62))
        o.location = c + Vector((math.sin(a) * 4.0, -math.cos(a) * 4.0, 0.25))
        o.rotation_euler = (math.radians(86.4), 0, a)
        cams[view] = o
    for t in arm.animation_data.nla_tracks: t.mute = True
    res = dict(results)
    plan = {'SeatedRest': [0], 'SitDown': None, 'GetUp': None}
    for name, act in acts.items():
        n = res[name]['n']
        frames = plan[name] or [round(i * (n - 1) / 5) for i in range(6)]
        arm.animation_data.action = act
        for f in frames:
            sc.frame_set(f)
            if name == 'SeatedRest': mesh_gaps(mesh, rig, arm)
            for view, o in cams.items():
                if view == 'close' and name != 'SeatedRest': continue
                sc.camera = o
                sc.render.filepath = os.path.join(outdir, f'{name}_f{f:03d}_{view}.png')
                bpy.ops.render.render(write_still=True)
    arm.animation_data.action = None
    print('[keyed-render]', outdir)


def mesh_gaps(mesh, rig, arm):
    """skin gap between the knees and between the feet/floor, on the evaluated mesh"""
    import bpy
    dg = bpy.context.evaluated_depsgraph_get()
    ev = mesh.evaluated_get(dg)
    me = ev.to_mesh()
    mats = [s.material.name for s in mesh.material_slots]
    leg = mats.index('足'); shoe = mats.index('鞋')
    lv, sv = set(), set()
    for p in me.polygons:
        if p.material_index == leg: lv.update(p.vertices)
        elif p.material_index == shoe: sv.update(p.vertices)
    mw = mesh.matrix_world
    V = [mw @ v.co for v in me.vertices]
    kz = (arm.matrix_world @ arm.pose.bones['左ひざD'].head).z
    ky = (arm.matrix_world @ arm.pose.bones['左ひざD'].head).y
    near = [V[i] for i in lv if abs(V[i].y - ky) < 0.03 and abs(V[i].z - kz) < 0.05]
    L = [v.x for v in near if v.x > 0]; Rr = [v.x for v in near if v.x < 0]
    gap = (min(L) - max(Rr)) if L and Rr else float('nan')
    shoe_min = min(V[i].z for i in sv)
    # lowest skin of the thigh underside vs seat top (between hip and knee, y in the seat footprint)
    under = [V[i].z for i in lv if V[i].y > -0.18 and V[i].y < 0.05 and abs(V[i].x) < 0.15 and V[i].z < 0.75]
    print(f'[measure] mesh: knee skin gap {gap * 1000:.1f} mm at knee height {kz:.3f}; lowest shoe point z {shoe_min * 1000:.1f} mm; '
          f'lowest thigh/seat skin z {min(under):.3f} (seat top {0.50:.2f})')
    ev.to_mesh_clear()
