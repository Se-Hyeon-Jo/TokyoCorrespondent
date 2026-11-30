using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// 두 손을 물건 손잡이로 보낸다. 사람 뼈대 IK를 동작 계산 안에서 푼다(LateUpdate에서 뼈를 돌리면 덮어써진다)
public struct HandIK : IAnimationJob
{
    public Vector3 r, l, rh, lh; public Quaternion rr, rl; public float wr, wl, curl, rot, shrug;   // rot: 손 방향도 맞출지(깃대를 감아 쥘 때)   // 손 목표, 팔꿈치 방향, 오른손·왼손 무게, 손가락 오므림
    public void ProcessRootMotion(AnimationStream s) { }
    public void ProcessAnimation(AnimationStream s)
    {
        if (wr <= 0 && wl <= 0) return; var h = s.AsHuman();
        if (shrug > 0) { var sm = new MuscleHandle(HumanPartDof.RightArm, ArmDof.ShoulderDownUp); h.SetMuscle(sm, Mathf.Lerp(h.GetMuscle(sm), .6f, shrug * wr)); }   // 던지는 쪽 어깨를 든다
        h.SetGoalPosition(AvatarIKGoal.RightHand, r); h.SetGoalWeightPosition(AvatarIKGoal.RightHand, wr);
        h.SetGoalPosition(AvatarIKGoal.LeftHand, l); h.SetGoalWeightPosition(AvatarIKGoal.LeftHand, wl);
        if (rot > 0) { h.SetGoalRotation(AvatarIKGoal.RightHand, rr); h.SetGoalWeightRotation(AvatarIKGoal.RightHand, wr * rot); h.SetGoalRotation(AvatarIKGoal.LeftHand, rl); h.SetGoalWeightRotation(AvatarIKGoal.LeftHand, wl * rot); }
        h.SetHintPosition(AvatarIKHint.RightElbow, rh); h.SetHintWeightPosition(AvatarIKHint.RightElbow, wr);
        h.SetHintPosition(AvatarIKHint.LeftElbow, lh); h.SetHintWeightPosition(AvatarIKHint.LeftElbow, wl);
        h.SolveIK();
        // 손목은 곧게 편다(원래 동작의 손목 꺾임이 그대로 남아 팔이 꺾여 보였다)
        if (rot <= 0) foreach (var (part, wgt) in new[] { (HumanPartDof.RightArm, wr), (HumanPartDof.LeftArm, wl) })
            if (wgt > 0) foreach (var dof in new[] { ArmDof.HandDownUp, ArmDof.HandInOut, ArmDof.ForeArmRollInOut })
                { var mh = new MuscleHandle(part, dof); h.SetMuscle(mh, Mathf.Lerp(h.GetMuscle(mh), 0, wgt * .85f)); }
        float w = curl; if (w <= 0) return;
        // 손가락을 오므려 손잡이를 감싸 쥔다(엄지는 반쯤)
        for (int f = 0; f < 5; f++)
            foreach (var part in new[] { HumanPartDof.LeftThumb + f, HumanPartDof.RightThumb + f })
            {
                float c = f == 0 ? -.35f : -.9f;
                h.SetMuscle(new MuscleHandle(part, FingerDof.ProximalDownUp), Mathf.Lerp(h.GetMuscle(new MuscleHandle(part, FingerDof.ProximalDownUp)), c, w));
                h.SetMuscle(new MuscleHandle(part, FingerDof.IntermediateCloseOpen), Mathf.Lerp(h.GetMuscle(new MuscleHandle(part, FingerDof.IntermediateCloseOpen)), c, w));
                h.SetMuscle(new MuscleHandle(part, FingerDof.DistalCloseOpen), Mathf.Lerp(h.GetMuscle(new MuscleHandle(part, FingerDof.DistalCloseOpen)), c * .8f, w));
            }
    }
}

/// 거리의 한 사람. 맡은 일에 따라 걷고, 외치고, 지켜본다.
/// 아래 몸은 걷기·서 있기, 윗몸은 몸짓을 따로 섞는다. 사람마다 빠르기·시작 시각·몸짓 순서가 다르다.
public class Walker : MonoBehaviour
{
    public enum Role { March, Counter, Police, Escort, Bystander, Passer }
    public Role role;
    public AnimationClip walk;                 // 걷기
    public AnimationClip[] stand;              // 서 있을 때
    public AnimationClip[] upper;              // 윗몸 몸짓(외치기, 손뼉, 주먹)
    public Vector3[] path;                     // 걷는 길. 끝에 닿으면 처음으로 돌아간다(행진·행인)
    public float speed = 1f, offset;           // 걷는 빠르기, 길 위 시작점(m)
    public Vector3 lookAt;                     // 서 있을 때 보는 곳
    public Transform prop; public Vector3 gripR, gripL; public bool raise;   // 든 물건과 손잡이(물건 기준)
    public float temper = .5f;                 // 얼마나 자주, 세게 외치나
    public bool march;                         // 행진 대열을 따른다

    public static float MarchSpeed = 1.3f, Chant;   // 대열 전체의 빠르기, 구호를 외치는 순간(0~1)
    public bool Busy;                          // 장면이 직접 움직이는 중(시비 장면)
    public Vector3 Goal; public bool HasGoal;  // 길 대신 갈 곳
    public float Anger;                        // 0~1. 표정과 몸짓
    public AnimationClip[] scene;              // 시비 장면에서 쓰는 동작(장면이 Act로 고른다)
    public Transform phone;                    // 따지는 남자가 던지는 휴대전화
    public Vector3 Reach, ReachHint; public float ReachW, Shrug;   // ReachHint: 팔꿈치가 향할 곳(비우면 아래 옆) // 오른손을 뻗을 곳과 무게(카메라를 잡으려 할 때)
    AnimationClip actBody; float actArmsW; Vector3 lastGoal, goDir; float bestD, stuckT;
    /// 장면이 직접 정하는 동작: 아래 몸(서 있는 자세)과 윗몸 몸짓, 윗몸을 얼마나 섞을지
    public void Act(AnimationClip body, AnimationClip arms, float armsW) { actBody = body; if (arms != null) Gesture(arms); actArmsW = armsW; }

    Animator an; PlayableGraph g; AnimationScriptPlayable ik; float chestH = 1.2f, sideZ; Vector3 slip; bool wasOff;
    static readonly HashSet<Walker> Loose = new HashSet<Walker>(); public static readonly List<Walker> All = new List<Walker>();   // 대열을 벗어나 서 있는 사람. 다른 사람이 비켜 간다
    AnimationMixerPlayable lower, upperMix; AnimationLayerMixerPlayable layers;
    readonly AnimationClipPlayable[] lo = new AnimationClipPlayable[2], up = new AnimationClipPlayable[2];
    int loCur, upCur; float loFade = 1, upFade = 1, upW, nextUp, nextStand, dist, gait, mouth;
    AnimationClip loClip, upClip; SkinnedMeshRenderer face; readonly Dictionary<string, int> keys = new Dictionary<string, int>();
    System.Random rnd;

    void Start()
    {
        rnd = new System.Random((int)(offset * 1000) + name.GetHashCode());
        All.Add(this); an = GetComponent<Animator>(); an.applyRootMotion = false;
        g = PlayableGraph.Create(name); g.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        lower = AnimationMixerPlayable.Create(g, 2); upperMix = AnimationMixerPlayable.Create(g, 2); layers = AnimationLayerMixerPlayable.Create(g, 2);
        g.Connect(lower, 0, layers, 0); g.Connect(upperMix, 0, layers, 1); layers.SetInputWeight(0, 1); layers.SetInputWeight(1, 0);
        var mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        foreach (var p in new[] { AvatarMaskBodyPart.Head,   // 엉덩이(Body)는 빼서 외치는 동작의 들썩임이 다리로 가지 않게
                                  AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers }) mask.SetHumanoidBodyPartActive(p, true);
        layers.SetLayerMaskFromAvatarMask(1, mask);
        ik = AnimationScriptPlayable.Create(g, new HandIK(), 1); g.Connect(layers, 0, ik, 0); ik.SetInputWeight(0, 1);
        var o = AnimationPlayableOutput.Create(g, "out", an); o.SetSourcePlayable(ik); g.Play();
        var ch = an.GetBoneTransform(HumanBodyBones.Chest); if (ch != null) chestH = ch.position.y - transform.position.y;
        dist = offset; gait = Random.Range(.92f, 1.08f);
        Play(Moving ? walk : Pick(stand), true); nextStand = Time.time + Random.Range(3f, 9f); nextUp = Time.time + Random.Range(1f, 6f);
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name == "body") { face = r; for (int i = 0; i < r.sharedMesh.blendShapeCount; i++) { var n = r.sharedMesh.GetBlendShapeName(i); keys[n.Substring(n.LastIndexOf('.') + 1)] = i; } }
    }
    void OnDestroy() { All.Remove(this); Loose.Remove(this); if (g.IsValid()) g.Destroy(); }
    bool Moving => HasGoal || (path != null && path.Length > 1 && (role == Role.March || role == Role.Passer || role == Role.Escort));
    AnimationClip Pick(AnimationClip[] l) => l == null || l.Length == 0 ? walk : l[rnd.Next(l.Length)];

    /// 아래 몸 동작을 바꾼다. 0.6초에 걸쳐 섞는다
    void Play(AnimationClip c, bool now = false)
    {
        if (c == null || c == loClip) return;
        int n = 1 - loCur; if (lo[n].IsValid()) { g.Disconnect(lower, n); lo[n].Destroy(); }
        lo[n] = AnimationClipPlayable.Create(g, c); lo[n].SetTime(Random.Range(0f, c.length)); g.Connect(lo[n], 0, lower, n);
        loCur = n; loClip = c; loFade = now ? 1 : 0;
        lower.SetInputWeight(n, loFade); lower.SetInputWeight(1 - n, 1 - loFade);   // 바로 맞춘다. 새로 이은 입력이 무게 1로 남아 두 동작이 합 2로 섞이면 몸이 두 배 높이로 튀었다
    }
    void Gesture(AnimationClip c)
    {
        if (c == null) return;
        int n = 1 - upCur; if (up[n].IsValid()) { g.Disconnect(upperMix, n); up[n].Destroy(); }
        up[n] = AnimationClipPlayable.Create(g, c); up[n].SetTime(Random.Range(0f, c.length * .3f)); g.Connect(up[n], 0, upperMix, n);
        upCur = n; upClip = c; upFade = 0;
        upperMix.SetInputWeight(n, 0); upperMix.SetInputWeight(1 - n, 1);
    }

    void Update()
    {
        float t = Time.time, dt = Time.deltaTime;
        loFade = Mathf.Min(1, loFade + dt / .6f); upFade = Mathf.Min(1, upFade + dt / .5f);
        lower.SetInputWeight(loCur, loFade); lower.SetInputWeight(1 - loCur, 1 - loFade);
        upperMix.SetInputWeight(upCur, upFade); upperMix.SetInputWeight(1 - upCur, 1 - upFade);
        bool off = Busy || HasGoal || role == Role.March && !march; if (off || slip.sqrMagnitude > .0025f) Loose.Add(this); else Loose.Remove(this);
        if (wasOff && !off && path != null && path.Length > 1) { var d0 = (path[1] - path[0]).normalized; dist = Vector3.Dot(transform.position - path[0], d0); At(dist, out var p0, out _); slip = transform.position - p0; slip.y = 0; }
        wasOff = off;
        if (Busy)
        {
            Play(actBody != null ? actBody : loClip != walk && loClip != null ? loClip : Pick(stand)); if (lo[loCur].IsValid()) lo[loCur].SetSpeed(1);
            layers.SetInputWeight(1, upW = Mathf.MoveTowards(upW, actArmsW, dt * 2.5f));
            mouth = Mathf.MoveTowards(mouth, Anger > .5f ? .4f + .4f * Mathf.Abs(Mathf.Sin(t * 7)) : 0, dt * 4); Hold(); return;
        }
        actBody = null;

        // ---- 걷기 ----
        if (Moving)
        {
            float v = HasGoal ? speed : march ? MarchSpeed : speed * gait;
            Vector3 at, dir;
            if (HasGoal)
            {
                // 목표로 가되, 가까운 사람은 옆으로 비켜 간다(곧장 가면 사람을 뚫고 지나갔다)
                var d = Goal - transform.position; d.y = 0; var push = Vector3.zero;
                if (d.magnitude > .3f)
                    foreach (var o in All)
                    {
                        // 같이 움직이는 사람끼리는 밀어내지 않는다(서로 맞붙어 떨렸다)
                        if (o == this || o.HasGoal || (role == Role.Escort && o.scene != null && o.scene.Length > 0)) continue;   // 경찰은 따지는 남자를 피해 돌지 않고 곧장 간다
                        var e = transform.position - o.transform.position; e.y = 0; float m = e.magnitude;
                        if (m < .7f && m > 1e-4f && Vector3.Dot(-e, d) > 0) push += (e / m) * (.7f - m) / .7f;
                    }
                var go = (d.normalized + push * 2.2f); go.y = 0; go = go.sqrMagnitude > 1e-4f ? go.normalized : d.normalized;
                // 막혀서 1.2초 넘게 더 다가가지 못하면 그 자리에 선다(막힌 채 밀고 당기며 깜빡였다). 방향은 부드럽게 바꾼다
                if (Goal != lastGoal) { lastGoal = Goal; bestD = float.MaxValue; stuckT = 0; goDir = go; }
                if (d.magnitude < bestD - .03f) { bestD = d.magnitude; stuckT = 0; } else stuckT += dt;
                goDir = Vector3.Slerp(goDir, go, 1 - Mathf.Exp(-dt * 6)); go = goDir;
                at = transform.position + go * Mathf.Min(d.magnitude, v * dt); dir = d.sqrMagnitude > .0004f ? go : transform.forward;
                if (scene != null && scene.Length > 0) at.z = Mathf.Max(at.z, -5.15f);   // 따지는 남자만 가드레일을 넘지 않게 한다(경찰에게 걸면 피하려는 움직임과 맞서 떨었다)
                if (d.magnitude < .08f || stuckT > 1.2f) { HasGoal = false; v = 0; }
            }
            else
            {
                // 앞에 대열을 벗어난 사람이 서 있으면 경찰은 멈추고, 행진은 차도 쪽으로 비켜 간다
                At(dist + v * dt, out at, out dir); float want = 0;
                foreach (var b in Loose)
                {
                    if (b == this) continue; float dx = b.transform.position.x - at.x, dz = at.z - b.transform.position.z;
                    if (role == Role.Escort && dx > 0 && dx < 1.3f && Mathf.Abs(dz) < .6f) v = 0;
                    else if (Mathf.Abs(dx) < 1.1f && Mathf.Abs(dz) < .75f) want = b.transform.position.z + .75f - at.z;   // ponytail: 길이 x축을 따라 곧게 뻗었다고 보고 z로만 비킨다
                }
                dist += v * dt; At(dist, out at, out dir);
                if (v > 0) sideZ = Mathf.MoveTowards(sideZ, Mathf.Max(0, want), dt * .9f); at.z += sideZ;   // 멈춰 있을 땐 옆으로 밀리지 않는다(경찰이 행진 속으로 밀려 들어갔다)
                slip = Vector3.MoveTowards(slip, Vector3.zero, dt * .5f * Mathf.Clamp01(v)); at += slip;   // 멈춰 있는 동안은 비켜 선 자리에 그대로 있는다
            }
            transform.position = at;
            if (v > .05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-dt * 5));
            Play(v > .05f ? walk : loClip != null && loClip != walk ? loClip : Pick(stand));   // 멈춰 서 있는 동안은 같은 동작을 이어 간다(매 프레임 새로 고르면 들썩였다)
            float clipV = walk != null && walk.averageSpeed.magnitude > .1f ? walk.averageSpeed.magnitude : 1.2f;
            if (lo[loCur].IsValid()) lo[loCur].SetSpeed(loClip == walk ? v / clipV : 1);
        }
        else if (t > nextStand)   // 서 있는 사람은 가끔 자세를 바꾼다
        {
            Play(Pick(stand)); nextStand = t + Random.Range(5f, 12f);
            if (lookAt != Vector3.zero) { var d = lookAt - transform.position; d.y = 0; if (d.sqrMagnitude > .01f) target = Quaternion.LookRotation(d) * Quaternion.Euler(0, Random.Range(-25f, 25f), 0); }
        }
        if (!Moving && target != default) transform.rotation = Quaternion.Slerp(transform.rotation, target, 1 - Mathf.Exp(-dt * 1.5f));

        // ---- 윗몸 몸짓: 구호에 맞춰 외치거나, 저마다 손뼉·주먹 ----
        // 저마다 따로 외치고 주먹을 든다. 대열 구호가 나올 때는 더 많은 사람이 따라 한다
        float urge = Mathf.PerlinNoise(t * .45f, offset * 3);
        bool chant = role == Role.March && march && (urge > .62f - temper * .3f || Chant > .5f && urge > .3f)
                  || role == Role.Counter && urge > .58f - temper * .25f
                  || role == Role.Escort && urge > .82f;
        if (upper != null && upper.Length > 0 && prop == null)
        {
            if (chant && t > nextUp) { Gesture(upper[rnd.Next(upper.Length)]); nextUp = t + Random.Range(1.6f, 4f); }
            layers.SetInputWeight(1, upW = Mathf.MoveTowards(upW, chant ? Mathf.Lerp(.75f, 1, temper) : 0, dt * 2.2f));
        }
        else layers.SetInputWeight(1, upW = 0);
        mouth = Mathf.MoveTowards(mouth, chant && role != Role.Escort ? (.5f + .5f * Mathf.Abs(Mathf.Sin(t * 6 + offset))) * temper : 0, dt * 4);
        if (prop != null) propLift = Mathf.MoveTowards(propLift, chant ? 1 : raise ? .25f : 0, dt * 1.6f);
        Hold();
    }
    /// 든 물건: 몸 앞에서 걸음에 맞춰 흔들리고, 두 손이 손잡이를 쥔다(동작 계산 전에 자리를 정한다)
    void Hold()
    {
        var d = new HandIK(); if (prop != null)
        {
            float t = Time.time; Vector3 f = transform.forward, r = transform.right, u = Vector3.up;
            float bob = Mathf.Sin(t * 5.2f * gait + offset) * .015f, lift = Mathf.SmoothStep(0, 1, propLift);
            // 깃발은 외칠 때 높이 들어 위아래로 흔든다
            float pump = raise ? 0 : lift * (.28f + Mathf.Sin(t * 7.5f + offset) * .08f);
            prop.position = transform.position + u * (chestH - .42f + (raise ? .55f * lift : 0) + pump + bob) + f * .32f + r * (raise ? .02f : .12f);
            float swing = raise ? 1 : 1 + lift * 1.5f;
            prop.rotation = Quaternion.LookRotation(f, u) * Quaternion.Euler(Mathf.Sin(t * 1.3f + offset) * 3 * swing, 0, Mathf.Sin(t * (1.7f + lift * 2) + offset * 2) * 4 * swing);
            var c = transform.position + u * chestH;
            // 깃대를 감아 쥔다: 엄지는 위, 손가락은 팔뚝 방향으로 뻗어 깃대를 둘러싼다. 손목(IK 목표)은 쥔 자리에서 팔뚝 쪽으로 7cm
            Vector3 gr = prop.TransformPoint(gripR), gl = prop.TransformPoint(gripL), shR = c + r * .2f + u * .15f, shL = c - r * .2f + u * .15f;
            Vector3 Flat(Vector3 x) { x.y = 0; return x.sqrMagnitude > 1e-4f ? x.normalized : f; }
            Vector3 dR = Flat(gr - shR), dL = Flat(gl - shL), yR = Vector3.Cross(u, dR), yL = Vector3.Cross(u, -dL);
            d = new HandIK { r = gr - dR * .07f + yR * .02f, l = gl - dL * .07f + yL * .02f, rr = Quaternion.LookRotation(u, yR), rl = Quaternion.LookRotation(u, yL),
                             rh = c + r * .4f - u * .45f + f * .05f, lh = c - r * .4f - u * .45f + f * .05f, wr = 1, wl = 1, curl = 1, rot = 1 };   // 팔꿈치는 아래 옆으로
        }
        else if (ReachW > 0)
        {
            var c = transform.position + Vector3.up * chestH;
            d = new HandIK { r = Reach, rh = ReachHint != Vector3.zero ? ReachHint : c + transform.right * .45f - Vector3.up * .3f, wr = Mathf.SmoothStep(0, 1, ReachW), curl = Mathf.SmoothStep(0, 1, ReachW) * .7f, shrug = Shrug };
        }
        ik.SetJobData(d);
    }
    Quaternion target; float propLift;

    /// 대열에서 이 사람 자리(행진이 멈춰 있으면 비워 둔 그 자리)
    public Vector3 Slot() { if (path == null || path.Length < 2) return transform.position; At(dist, out var at, out _); return at; }
    /// 길 위 거리(m)의 자리와 방향. 끝을 넘으면 처음으로 돌아간다
    void At(float s, out Vector3 at, out Vector3 dir)
    {
        float total = 0; for (int i = 1; i < path.Length; i++) total += (path[i] - path[i - 1]).magnitude;
        s = Mathf.Repeat(s, total);
        for (int i = 1; i < path.Length; i++)
        {
            float l = (path[i] - path[i - 1]).magnitude;
            if (s <= l) { dir = (path[i] - path[i - 1]).normalized; at = path[i - 1] + dir * s; return; }
            s -= l;
        }
        dir = Vector3.forward; at = path[0];
    }

    public static int BadMix;                  // 점검: 아래 몸 두 동작의 무게 합이 1을 넘은 프레임 수(0이어야 한다)
    void LateUpdate()
    {
        float t = Time.time; if (lower.GetInputWeight(0) + lower.GetInputWeight(1) > 1.01f) BadMix++;
        if (face != null)
        {
            Key("mouth-open", mouth * .8f + Anger * .25f); Key("eyebrows-left-down", Anger * .9f); Key("eyebrows-right-down", Anger * .9f); Key("mouth-depression", Anger * .5f);
            Key("eye-left-closure", Bell(t)); Key("eye-right-closure", Bell(t));
        }
    }
    float Bell(float t) { float k = (t * .31f + offset * .17f) % 1; return k < .04f ? 1 : 0; }   // 깜빡임
    void Key(string n, float v) { if (keys.TryGetValue(n, out var i)) face.SetBlendShapeWeight(i, Mathf.Clamp01(v) * 100); }

}
