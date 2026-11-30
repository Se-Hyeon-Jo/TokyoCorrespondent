using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// MPFB 몸. 보이지 않는 Actor의 자세와 표정을 매 장면 따라 한다.
public class Puppet
{
    static readonly (string, string)[] Map = {
        ("Pelvis","pelvis"),("Spine","spine_01"),("Spine1","spine_02"),("Spine2","spine_03"),("Neck","neck_01"),("Head","head"),
        ("L Clavicle","clavicle_l"),("L UpperArm","upperarm_l"),("L Forearm","lowerarm_l"),("L Hand","hand_l"),("R Clavicle","clavicle_r"),("R UpperArm","upperarm_r"),("R Forearm","lowerarm_r"),("R Hand","hand_r"),
        ("L Thigh","thigh_l"),("L Calf","calf_l"),("L Foot","foot_l"),("R Thigh","thigh_r"),("R Calf","calf_r"),("R Foot","foot_r"),
        ("L Finger0","thumb_01_l"),("L Finger01","thumb_02_l"),("L Finger02","thumb_03_l"),("L Finger1","index_01_l"),("L Finger11","index_02_l"),("L Finger12","index_03_l"),("L Finger2","middle_01_l"),("L Finger21","middle_02_l"),("L Finger22","middle_03_l"),("L Finger3","ring_01_l"),("L Finger31","ring_02_l"),("L Finger32","ring_03_l"),("L Finger4","pinky_01_l"),("L Finger41","pinky_02_l"),("L Finger42","pinky_03_l"),
        ("R Finger0","thumb_01_r"),("R Finger01","thumb_02_r"),("R Finger02","thumb_03_r"),("R Finger1","index_01_r"),("R Finger11","index_02_r"),("R Finger12","index_03_r"),("R Finger2","middle_01_r"),("R Finger21","middle_02_r"),("R Finger22","middle_03_r"),("R Finger3","ring_01_r"),("R Finger31","ring_02_r"),("R Finger32","ring_03_r"),("R Finger4","pinky_01_r"),("R Finger41","pinky_02_r"),("R Finger42","pinky_03_r") };
    public readonly GameObject Go; public readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>();
    readonly Dictionary<string, Quaternion> rs = new Dictionary<string, Quaternion>(), rd = new Dictionary<string, Quaternion>();
    public readonly List<(SkinnedMeshRenderer r, Mesh m, GameObject g)> Parts = new List<(SkinnedMeshRenderer, Mesh, GameObject)>();
    readonly Quaternion headRest; readonly float legRatio; Vector3 eyeL, eyeR; public Vector3 EyeL => B["head"].TransformPoint(eyeL); public Vector3 EyeR => B["head"].TransformPoint(eyeR); float lookX, lookY; readonly Actor a;
    static readonly Dictionary<string, (string, float)[]> FaceMap = new Dictionary<string, (string, float)[]> {
        ["EyeBlink"] = new[] { ("eye-left-closure", 1f), ("eye-right-closure", 1f) }, ["EyeWide"] = new[] { ("eye-left-opened-up", .9f), ("eye-right-opened-up", .9f) }, ["EyeSquint"] = new[] { ("eye-left-slit", .7f), ("eye-right-slit", .7f) },
        ["BrowInnerUp"] = new[] { ("eyebrows-left-inner-up", 1f), ("eyebrows-right-inner-up", 1f) }, ["BrowDown"] = new[] { ("eyebrows-left-down", .9f), ("eyebrows-right-down", .9f) },
        ["JawOpen"] = new[] { ("mouth-open", .5f) }, ["MouthFunnel"] = new[] { ("mouth-pursing", .4f) }, ["MouthStretch"] = new[] { ("mouth-retraction", .25f) }, ["MouthFrown"] = new[] { ("mouth-depression", .75f) }, ["MouthPress"] = new[] { ("mouth-compression", .3f) }, ["MouthPucker"] = new[] { ("mouth-pursing", 1f) }, ["MouthSmile"] = new[] { ("mouth-corner-puller", .35f) }, ["NoseSneer"] = new[] { ("nose-left-elevation", .6f), ("nose-right-elevation", .6f) } };
    readonly Dictionary<string, float> w = new Dictionary<string, float>();

    public Puppet(GameObject go, Actor a, float scale)
    {
        this.a = a; var ar = Quaternion.Inverse(a.transform.rotation);
        Go = go;
        Go.transform.localScale *= scale;
        foreach (var x in Go.GetComponentsInChildren<Transform>()) B[x.name] = x;
        foreach (var f in Fingers) for (int n = 1; n <= 3; n++) { var b = B[f + "_0" + n + "_l"]; flat[b] = b.localRotation; b = B[f + "_0" + n + "_r"]; flatR[b] = b.localRotation; }
        string D(string s) { foreach (var m in Map) if (m.Item1 == s) return m.Item2; return null; }
        var child = new Dictionary<string, string>(); foreach (var m in Map) foreach (var k in Map) if (a.Bone(k.Item1).parent == a.Bone(m.Item1) && !child.ContainsKey(m.Item1)) child[m.Item1] = k.Item1;
        child["Spine2"] = "Neck"; child["L Hand"] = "L Finger2"; child["R Hand"] = "R Finger2";
        headRest = B["head"].rotation;
        foreach (var (s, d) in Map) if (child.TryGetValue(s, out var c) && s != "Head" && s != "Pelvis")
            B[d].rotation = Quaternion.FromToRotation(B[D(c)].position - B[d].position, ar * (a.Bone(c).position - a.Bone(s).position)) * B[d].rotation;
        B["head"].rotation = headRest;
        foreach (var (s, d) in Map) { rs[s] = ar * a.Bone(s).rotation; rd[s] = B[d].rotation; }
        legRatio = B["thigh_l"].position.y / a.Bone("L Thigh").position.y;
        foreach (var r in Go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.enabled = false;
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; var g = new GameObject(r.name); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials;
            if (r.name.Contains("eyelash") || r.name.Contains("eyebrow")) mr.shadowCastingMode = ShadowCastingMode.Off;
            Parts.Add((r, m, g));
        }
        foreach (var (r, m, g) in Parts) if (r.name.StartsWith("eye_")) { r.BakeMesh(m, true); var c = Matrix4x4.TRS(r.transform.position, r.transform.rotation, r.transform.lossyScale).MultiplyPoint3x4(m.bounds.center); var loc = B["head"].InverseTransformPoint(c); if (r.name == "eye_l") eyeL = loc; else eyeR = loc; }
        a.OnFace = Face; a.OnClear = () => { w.Clear(); lookX = lookY = 0; };
    }
    public Vector3 Forward => B["head"].rotation * Quaternion.Inverse(headRest) * Vector3.forward;
    public Vector3 Up => B["head"].rotation * Quaternion.Inverse(headRest) * Vector3.up;
    public Vector3 EyeMid => (B["head"].TransformPoint(eyeL) + B["head"].TransformPoint(eyeR)) / 2;
    public Vector3 Grip => B["index_02_l"].position * .55f + B["index_03_l"].position * .45f;

    void Face(string n, float v)
    {
        if (n == "EyeLookOutRight") lookX += v; else if (n == "EyeLookOutLeft") lookX -= v; else if (n == "EyeLookUp") lookY += v; else if (n == "EyeLookDown") lookY -= v;
        else if (FaceMap.TryGetValue(n, out var l)) foreach (var (k, f) in l) w[k] = Mathf.Max(w.TryGetValue(k, out var o) ? o : 0, v * f);
    }
    /// dt: 팔을 책상 위로 비키는 움직임이 튀지 않게 이어 가는 시간. 1이면 바로 맞춘다
    public void Sync(float armIk, float standing, float tipL = 0, float tipR = 0, float dt = 1)
    {
        var R = a.transform.rotation; var inv = Quaternion.Inverse(R);
        foreach (var (s, d) in Map) B[d].rotation = R * (inv * a.Bone(s).rotation) * Quaternion.Inverse(rs[s]) * rd[s];
        var pp = a.Bone("Pelvis").position; B["pelvis"].position = new Vector3(pp.x, Mathf.Lerp(pp.y, pp.y * legRatio, standing), pp.z);
        foreach (var (s, k) in new[] { ("L", "_l"), ("R", "_r") })
        {
            Tidy(k);
            Transform h = B["hand" + k], l = B["lowerarm" + k]; var hq = h.rotation; var hint = l.position - B["upperarm" + k].position; var hp = h.position;
            var goal = Vector3.Lerp(hp, a.Bone(s + " Hand").position, armIk); float tw = s == "L" ? tipL : tipR; var target = goal; int c = s == "L" ? 0 : 1;
            hints[c] = hints[c] == Vector3.zero ? hint.normalized : Vector3.Slerp(hints[c], hint.normalized, 1 - Mathf.Exp(-dt * 14)); hint = hints[c];
            if (armIk > 0 || tw > 0) for (int n = 0; n < 3; n++)
            {
                target = goal;
                if (n > 0) target += (a.Tip(s) - (B["index_03" + k].position * .6f + B["thumb_03" + k].position * .4f) + h.position - goal) * tw;  // 손끝을 맞춘다
                Arm(k, target, hq, hint, swivel[c]);
            }
            // 팔꿈치는 어깨와 손을 잇는 축을 따라 돌려 책상 밖으로 빼고, 손과 팔뚝은 파고든 만큼 들어 올린다
            float ease = 1 - Mathf.Exp(-dt * (Calm ? 1.5f : 14)), total = 0;
            swivel[c] = Mathf.Lerp(swivel[c], Swing(k, target, hint, c), ease);
            for (int n = 0; n < 4; n++) { Arm(k, target + Vector3.up * total, hq, hint, swivel[c]); float up = Sunk(k); if (up < .0005f) break; total = Mathf.Min(.14f, total + up); }
            lift[c] = Mathf.Lerp(lift[c], Calm ? Mathf.Max(total, lift[c]) : total, 1 - Mathf.Exp(-dt * (TableY <= 0 ? 7 : Calm ? 2.5f : total > lift[c] ? 26 : 8)));   // 가만히 있을 때는 높이를 지킨다
            Arm(k, target + Vector3.up * lift[c], hq, hint, swivel[c]);
            foreach (var f in Fingers) Lay(f + "_01" + k, f + "_02" + k, f + "_03" + k);
        }
    }
    public bool Calm;
    readonly float[] swivel = new float[3], lift = new float[3]; readonly Vector3[] hints = new Vector3[2];
    static readonly string[] Fingers = { "thumb", "index", "middle", "ring", "pinky" };
    void Elbow(string k, Vector3 target, Vector3 hint, out Vector3 mid, out Vector3 side, out Vector3 cross, out float r, out Vector3 end)
    {
        Transform u = B["upperarm" + k], l = B["lowerarm" + k], h = B["hand" + k];
        float la = (l.position - u.position).magnitude, lb = (h.position - l.position).magnitude;
        var to = target - u.position; float dist = Mathf.Clamp(to.magnitude, .05f, la + lb - .003f); to.Normalize(); float cos = Mathf.Clamp((la * la + dist * dist - lb * lb) / (2 * la * dist), -1, 1);
        side = Vector3.ProjectOnPlane(hint, to).normalized; cross = Vector3.Cross(to, side); mid = u.position + to * (la * cos); r = la * Mathf.Sqrt(1 - cos * cos); end = u.position + to * dist;
    }
    void Arm(string k, Vector3 target, Quaternion hq, Vector3 hint, float swing)
    {
        Transform u = B["upperarm" + k], l = B["lowerarm" + k], h = B["hand" + k];
        Elbow(k, target, hint, out var mid, out var side, out var cross, out var r, out var end); float th = swing * Mathf.Deg2Rad; var elbow = mid + (side * Mathf.Cos(th) + cross * Mathf.Sin(th)) * r;
        u.rotation = Quaternion.FromToRotation(l.position - u.position, elbow - u.position) * u.rotation; l.rotation = Quaternion.FromToRotation(h.position - l.position, end - l.position) * l.rotation; h.rotation = hq;
    }
    /// 팔꿈치가 책상에 잠기지 않는 가장 작은 각도. 바깥쪽으로 돌린다
    float Swing(string k, Vector3 target, Vector3 hint, int c)
    {
        if (TableY <= 0) return 0;
        Elbow(k, target, hint, out var mid, out var side, out var cross, out var r, out _);
        float out1 = Vector3.Dot(cross, a.transform.right) * (c == 0 ? -1 : 1) > 0 ? 1 : -1, best = 0, bestNeed = 9;
        for (int n = 0; n <= 100; n += 2)
        {
            float th = n * out1 * Mathf.Deg2Rad; var e = mid + (side * Mathf.Cos(th) + cross * Mathf.Sin(th)) * r;
            float inside = Mathf.Clamp01(Mathf.Min(TableXZ.w + .03f - e.z, Mathf.Min(e.x - TableXZ.x + .03f, TableXZ.y + .03f - e.x)) / .06f), need = inside <= 0 || e.y < TableY - .16f ? 0 : Mathf.Max(0, TableY + ElbowR - e.y) * inside;
            if (need < bestNeed - .0005f) { bestNeed = need; best = n * out1; } if (need < .001f) break;
        }
        return best;
    }
    // ---------- 손가락 ----------
    static readonly string[] Four = { "index", "middle", "ring", "pinky" };
    void HandFrame(string k, out Vector3 f, out Vector3 palm)
    {
        f = (B["middle_01" + k].position - B["hand" + k].position).normalized; var t = Vector3.ProjectOnPlane(B["index_01" + k].position - B["pinky_01" + k].position, f).normalized;
        palm = k == "_l" ? Vector3.Cross(t, f) : Vector3.Cross(f, t);
    }
    /// 손가락 하나를 곧게 편 다음, 축 하나로 세 마디를 차례로 굽힌다. 마디가 서로 다른 쪽으로 꺾이지 않는다
    void Shape(string k, string n, float a1, float a2, float a3)
    {
        HandFrame(k, out var f, out var palm); var axis0 = Vector3.Cross(f, palm); var rest = k == "_l" ? flat : flatR;
        Transform b1 = B[n + "_01" + k], b2 = B[n + "_02" + k], b3 = B[n + "_03" + k]; b1.localRotation = rest[b1]; b2.localRotation = rest[b2]; b3.localRotation = rest[b3];
        // 검지에서 새끼로 갈수록 아주 조금씩 벌어진다
        float fan = n == "index" ? 3.5f : n == "middle" ? 0 : n == "ring" ? -3.5f : -8; if (Vector3.Dot(Quaternion.AngleAxis(5, palm) * f - f, B["index_01" + k].position - B["pinky_01" + k].position) < 0) fan = -fan;
        fan *= Mathf.Lerp(1, .3f, a1 / 60); var d = Quaternion.AngleAxis(fan, palm) * f; var axis = Vector3.Cross(d, palm).normalized;
        d = Quaternion.AngleAxis(a1, axis) * d; b1.rotation = Quaternion.FromToRotation(b2.position - b1.position, d) * b1.rotation;
        d = Quaternion.AngleAxis(a2, axis) * d; b2.rotation = Quaternion.FromToRotation(b3.position - b2.position, d) * b2.rotation;
        b3.rotation = Quaternion.AngleAxis(a3, axis) * b3.rotation;
    }
    /// 옮겨 온 동작에서 굽힌 양만 읽어 손가락을 다시 세운다. 쉬는 손은 달걀을 쥔 듯 둥글다
    void Tidy(string k)
    {
        HandFrame(k, out var f, out var palm); var axis = Vector3.Cross(f, palm);
        foreach (var n in Four)
        {
            Vector3 p1 = B[n + "_01" + k].position, p2 = B[n + "_02" + k].position, p3 = B[n + "_03" + k].position;
            float Flex(Vector3 from, Vector3 to) => Vector3.SignedAngle(Vector3.ProjectOnPlane(from, axis), Vector3.ProjectOnPlane(to, axis), axis);
            float a1 = Mathf.Clamp(Flex(f, p2 - p1), -8, 85), a2 = Mathf.Clamp(Flex(p2 - p1, p3 - p2), 26, 95); Shape(k, n, Mathf.Max(a1, 12 + (n == "pinky" ? 6 : n == "ring" ? 4 : n == "middle" ? 2 : 0)), a2, a2 * .6f);
        }
    }

    // ---------- 담배를 끼운 왼손 ----------
    readonly Dictionary<Transform, Quaternion> flatR = new Dictionary<Transform, Quaternion>();
    readonly Dictionary<Transform, Quaternion> flat = new Dictionary<Transform, Quaternion>();
    Vector3 HandF => (B["middle_01_l"].position - B["hand_l"].position).normalized;
    Vector3 HandT { get { var f = HandF; return Vector3.ProjectOnPlane(B["index_01_l"].position - B["pinky_01_l"].position, f).normalized; } }
    /// 검지와 중지 사이의 담배. 필터는 손바닥 쪽, 불은 손등 쪽
    Vector3 Mid(string f) => Vector3.Lerp(B[f + "_02_l"].position, B[f + "_03_l"].position, .6f);
    public Vector3 CigAt => (Mid("index") + Mid("middle")) / 2 + CigSide * cigOff;
    Vector3 CigSide { get { return Vector3.ProjectOnPlane(Mid("index") - Mid("middle"), Phalanx).normalized; } }
    /// 담배는 그 마디의 손가락과 직각으로 손등 쪽을 향한다. 손가락 뿌리 쪽으로 조금만 눕는다
    Vector3 Phalanx => (B["index_03_l"].position - B["index_02_l"].position + B["middle_03_l"].position - B["middle_02_l"].position).normalized;
    public Vector3 CigDir { get { var s = CigSide; var ph = Phalanx; return (-Vector3.Cross(s, ph).normalized - ph * CigTilt).normalized; } }   // 손가락이 말려도 불은 늘 손가락 등 쪽
    /// 손가락을 만 정도(0: 빨 때처럼 폄, 1: 탁자에 기댈 때처럼 둥글게)와 담배가 기운 정도
    public float CigCurl, CigTilt = .22f, ThumbFlick, IndexTap, IndexTouch;
    /// 담배의 실제 자리. 검지를 들어도 엄지와 중지가 잡고 있어 움직이지 않는다
    public Vector3 HeldAt, HeldDir;
    float cigGap = .022f, cigOff; readonly float[] gaps = { .022f, .022f }, offs = new float[2];   // 두 손가락 뼈 사이 거리. 피부가 담배에 닿는 값을 Fit이 찾는다
    /// 검지와 중지의 살이 담배를 양쪽에서 살짝 누르는 간격을 찾는다
    public string Fit(float radius)
    {
        string log = "";
        for (int c = 0; c < 2; c++)
        {
            float lo = .010f, hi = .036f, dI = 0, dM = 0; CigCurl = c; offs[c] = 0;
            for (int n = 0; n < 8; n++)
            {
                gaps[c] = (lo + hi) / 2; Cigarette(); Bake(); Measure(out dI, out dM);
                if (dI + dM > radius * 2) hi = gaps[c]; else lo = gaps[c];
            }
            offs[c] = (dI - dM) / 2; Cigarette(); Measure(out dI, out dM);
            log += $" curl{c} angle {Vector3.Angle(CigDir, Phalanx):F0} gap {gaps[c] * 1000:F1} index {dI * 1000:F1} middle {dM * 1000:F1}mm;";
        }
        for (int n = 0; n < tapPoses.Length; n++) { CigEnd = Mathf.Lerp(CigLong, CigShort, n / (tapPoses.Length - 1f)); log += FitTap(radius + .0006f, n == 0); tapPoses[n] = tapPose; }
        CigEnd = CigLong; return log;
    }
    void Measure(out float dI, out float dM)
    {
        dI = dM = .05f; Vector3 c = CigAt, d = CigDir, s = CigSide, f = Phalanx;
        foreach (var (r, m, g) in Parts) if (r.name == "body") foreach (var v in m.vertices)
        { var p = g.transform.TransformPoint(v) - c; if (p.sqrMagnitude > .0012f) continue; float along = Vector3.Dot(p, d), off = Vector3.Dot(p, f); if (Mathf.Abs(along) > .005f || Mathf.Abs(off) > .006f) continue; float x = Vector3.Dot(p, s); if (x > 0) dI = Mathf.Min(dI, x); else dM = Mathf.Min(dM, -x); }
    }
    void Cigarette()
    {
        foreach (var kv in flat) kv.Key.localRotation = kv.Value;
        cigGap = Mathf.Lerp(gaps[0], gaps[1], CigCurl); cigOff = Mathf.Lerp(offs[0], offs[1], CigCurl);
        Vector3 f = HandF, t = HandT, palm = Vector3.Cross(t, f), axis = Vector3.Cross(f, palm);
        foreach (var (n, a1, a2, a3, b1, b2, b3) in new[] { ("index", 10f, 18f, 11f, 27f, 38f, 23f), ("middle", 14f, 20f, 12f, 31f, 40f, 24f), ("ring", 32f, 38f, 23f, 35f, 42f, 25f), ("pinky", 38f, 42f, 25f, 38f, 43f, 26f) })
            Shape("_l", n, Mathf.Lerp(a1, b1, CigCurl), Mathf.Lerp(a2, b2, CigCurl), Mathf.Lerp(a3, b3, CigCurl));
        // 엄지는 벌리지 않고 검지 쪽으로 붙인다
        { var b = B["thumb_01_l"]; var dirT = (B["thumb_03_l"].position - b.position).normalized; b.rotation = Quaternion.FromToRotation(dirT, Vector3.Slerp(dirT, (f * .8f + t * .25f + palm * .45f).normalized, .55f)) * b.rotation; }
        if (CigCurl > 0)
        {
            var g = Mid("index") + Vector3.Cross(CigSide, Phalanx).normalized * (.02f + .006f * ThumbFlick) + t * .012f - f * .008f;
            for (int n = 0; n < 3; n++) foreach (var nm in new[] { "thumb_01_l" }) { var b = B[nm]; var to = g + (TipOf("thumb") - g).normalized * .012f; b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(TipOf("thumb") - b.position, to - b.position), .5f * CigCurl) * b.rotation; }
        }
        // 검지와 중지를 같은 높이에 두고, 담배 굵기만큼만 벌린다
        for (int n = 0; n < 5; n++)
        {
            Vector3 r = B["middle_01_l"].position, m = Mid("middle"), x = Mid("index"); float len = (m - r).magnitude; var dorsal = Vector3.Cross(t, (m - r).normalized);
            B["middle_01_l"].rotation = Quaternion.AngleAxis(Mathf.Clamp(Vector3.Dot(x - m, dorsal) / len * Mathf.Rad2Deg, -25, 25), axis) * B["middle_01_l"].rotation;
            float w = Vector3.Dot(Mid("index") - Mid("middle"), t), turn = (w - cigGap) / len * Mathf.Rad2Deg / 2; turn = Mathf.Clamp(turn, -15, 15);
            float sign = Vector3.Dot(Quaternion.AngleAxis(5, palm) * f - f, t) > 0 ? 1 : -1;
            B["middle_01_l"].rotation = Quaternion.AngleAxis(turn * sign, palm) * B["middle_01_l"].rotation; B["index_01_l"].rotation = Quaternion.AngleAxis(-turn * sign, palm) * B["index_01_l"].rotation;
        }
    }
    Vector3 TipOf(string n) { Vector3 b2 = B[n + "_02_l"].position, b3 = B[n + "_03_l"].position; return b3 + (b3 - b2) * .75f; }
    // ---------- 재 털기 ----------
    public const float CigLong = .048f, CigShort = .021f, CigBack = -.03f;   // 손가락에서 불까지. 새 담배와 다 탄 담배. 필터 끝
    public float CigEnd = CigLong;                                            // 지금 불까지의 길이
    public float TapAlong => CigEnd - (CigEnd - CigBack) / 3;                 // 지금 길이의 불 쪽 1/3 지점
    const float TapTurn = 52;                                                 // 재를 털 때 담배를 손가락 앞쪽으로 눕히는 각도
    readonly Vector3[] tapPoses = new Vector3[5];
    Vector3 tapPose, indexPad;              // 검지를 굽힌 양 둘과 옆으로 벌린 양, 검지 살의 자리
    Vector3 Pad => B["index_03_l"].TransformPoint(indexPad);
    void Reach1(Vector3 a)
    {
        Shape("_l", "index", a.x, a.y, a.y * .6f); HandFrame("_l", out var f, out var palm); var away = B["index_01_l"].position - B["pinky_01_l"].position;
        float sg = Vector3.Dot(Quaternion.AngleAxis(5, palm) * f - f, away) > 0 ? 1 : -1; B["index_01_l"].rotation = Quaternion.AngleAxis(a.z * sg, palm) * B["index_01_l"].rotation;
    }
    public const float TapBend = 4;         // 두드릴 때 담배가 눌리는 각도
    Vector3 heldTop = Vector3.up;
    /// 엄지와 중지로 눕혀 잡은 담배의 방향과, 검지가 내려오는 위쪽
    void TapAxes(out Vector3 dir, out Vector3 top) { Vector3 d0 = CigDir, ph = Phalanx; dir = (Quaternion.AngleAxis(TapTurn, Vector3.Cross(d0, ph)) * d0).normalized; top = Vector3.ProjectOnPlane(d0, dir).normalized; }
    public Vector3 TapDir { get { TapAxes(out var d, out _); return d; } }
    /// 두드리는 쪽 반대로 deg만큼 눌린 담배 방향
    public Quaternion Bent(float deg) => Quaternion.AngleAxis(deg, Vector3.Cross(HeldDir, -heldTop)) * Quaternion.FromToRotation(Vector3.up, HeldDir);
    /// 검지 살과 담배 겉면 사이 거리. 음수면 파고든 것이다. at: 가장 가까운 곳이 담배의 어디인가
    public float TapGap(Vector3 c, Vector3 d, float radius, out float at)
    {
        float best = 9; at = 0; Bake();
        foreach (var (r, m, g) in Parts) if (r.name == "body")
        {
            var w = r.sharedMesh.boneWeights; int i3 = System.Array.FindIndex(r.bones, b => b.name == "index_03_l"), i2 = System.Array.FindIndex(r.bones, b => b.name == "index_02_l"); var v = m.vertices;
            for (int n = 0; n < v.Length; n++)
            {
                if (!(w[n].boneIndex0 == i3 || w[n].boneIndex0 == i2) || w[n].weight0 < .4f) continue;
                var p = g.transform.TransformPoint(v[n]) - c; float x = Vector3.Dot(p, d), q = (p - d * x).magnitude - radius; if (x < -.012f || x > .04f || q > best) continue; best = q; at = x;
            }
        }
        return best;
    }
    /// 검지 살이 담배의 그 지점에 실제로 닿는 각도를 찾는다
    string FitTap(float radius, bool fresh)
    {
        Shape("_l", "index", 5, 5, 0); Bake(); Vector3 b2 = B["index_02_l"].position, b3 = B["index_03_l"].position, dd = (b3 - b2).normalized; float far = 0;
        foreach (var (r, m, g) in Parts) if (r.name == "body") foreach (var v in m.vertices) { var p = g.transform.TransformPoint(v) - b3; float x = Vector3.Dot(p, dd), y = (p - dd * x).magnitude; if (x > far && x < .035f && y < .012f) far = x; }
        indexPad = B["index_03_l"].InverseTransformPoint(b3 + dd * (far * .62f));
        CigCurl = 1; CigTilt = .12f; Cigarette(); TapAxes(out var d0, out var side); Vector3 c = CigAt, d = Quaternion.AngleAxis(TapBend, Vector3.Cross(d0, -side)) * d0; float lo = .003f, hi = .02f, gap = 9, at = 0, alongAim = TapAlong;
        for (int it = 0; it < 14; it++)   // 살이 겉면에 0.3mm 눌려 닿고, 가장 가까운 곳이 1/3 지점이 되게
        {
            float off = (lo + hi) / 2; var goal = c + d * alongAim + side * off; float best = 9; var from = tapPose;
            if (it == 0 && fresh) { for (float x = -26; x <= 60; x += 3) for (float y = 8; y <= 88; y += 4) for (float z = -16; z <= 12; z += 2) { Reach1(new Vector3(x, y, z)); float q = (Pad - goal).magnitude; if (q < best) { best = q; tapPose = new Vector3(x, y, z); } } }
            else { Reach1(tapPose); best = (Pad - goal).magnitude; }
            for (float h = 2.5f; h > .1f; h *= .6f) for (int n = 0; n < 6; n++) foreach (var o in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }) { Reach1(tapPose + o * h); float q = (Pad - goal).magnitude; if (q < best) { best = q; tapPose += o * h; } }
            Reach1(tapPose); gap = TapGap(c, d, radius, out at); if (gap > -.0003f) hi = off; else lo = off; alongAim += (TapAlong - at) * .35f;
        }
        return $"\n   end {CigEnd * 1000:F0} tap {tapPose} gap {gap * 1000:F2}mm at {at * 1000:F1} (want {TapAlong * 1000:F1})";
    }
    /// 엄지와 검지·중지 끝으로 집은 자리
    public Vector3 PinchAt => TipOf("thumb") * .5f + TipOf("index") * .27f + TipOf("middle") * .23f;
    void Pinched()
    {
        foreach (var kv in flat) kv.Key.localRotation = kv.Value;
        foreach (var (n, a1, a2, a3) in new[] { ("index", 42f, 36f, 20f), ("middle", 46f, 38f, 20f), ("ring", 56f, 48f, 28f), ("pinky", 60f, 50f, 30f) }) Shape("_l", n, a1, a2, a3);
        for (int k = 0; k < 4; k++)   // 엄지 끝을 두 손가락 끝에 담배 굵기만큼 남기고 붙인다
        {
            var goal = TipOf("index") * .55f + TipOf("middle") * .45f; goal += (TipOf("thumb") - goal).normalized * .013f;
            foreach (var n in new[] { "thumb_01_l", "thumb_02_l" }) { var b = B[n]; b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(TipOf("thumb") - b.position, goal - b.position), .6f) * b.rotation; }
        }
    }
    /// 담배가 dir을 향하고 손가락 마디가 finger 쪽을 향하게 하는 손 방향
    public static void HandFor(Vector3 dir, Vector3 finger, out Vector3 f, out Vector3 t)
    {
        dir = dir.normalized; var ph = Vector3.ProjectOnPlane(finger, dir).normalized; var palm = Vector3.Slerp(-dir, -ph, .12f).normalized; ph = Vector3.ProjectOnPlane(ph, palm).normalized;
        f = Quaternion.AngleAxis(-30, Vector3.Cross(ph, palm)) * ph; var pl = Quaternion.AngleAxis(-30, Vector3.Cross(ph, palm)) * palm; t = Vector3.Cross(f, pl).normalized;
    }
    /// 담배 위의 한 점(along: 필터 쪽이 음수)이 goal에 오도록 왼팔을 뻗는다. f: 손가락 방향, t: 엄지 방향
    public void Smoke(Vector3 goal, float along, Vector3 f, Vector3 t, Vector3 hint, float w, float dt, float pinch = 0, bool still = false)
    {
        if (w <= 0) return;
        Transform l = B["lowerarm_l"], h = B["hand_l"], u = B["upperarm_l"]; Quaternion u0 = u.localRotation, l0 = l.localRotation, hl0 = h.localRotation; Vector3 from = h.position; Quaternion q0 = h.rotation; var old = new Dictionary<Transform, Quaternion>(); foreach (var b in flat.Keys) old[b] = b.localRotation;
        Cigarette();
        if (pinch > 0) { var sc = new Dictionary<Transform, Quaternion>(); foreach (var b in flat.Keys) sc[b] = b.localRotation; Pinched(); foreach (var b in sc) b.Key.localRotation = Quaternion.Slerp(b.Value, b.Key.localRotation, pinch); }
        var q = h.rotation; Vector3 target = h.position;
        swivel[2] = Mathf.Lerp(swivel[2], Swing("_l", target, hint, 0), 1 - Mathf.Exp(-dt * (still ? 1.5f : 9)));
        for (int n = 0; n < 5; n++)
        {
            var fd = (h.position - l.position).normalized; var f1 = Vector3.RotateTowards(fd, f.normalized, Mathf.Lerp(38, 62, pinch) * Mathf.Deg2Rad, 0).normalized; var t1 = Vector3.ProjectOnPlane(t, f1).normalized;
            h.rotation = Quaternion.LookRotation(f1, t1) * Quaternion.Inverse(Quaternion.LookRotation(HandF, HandT)) * h.rotation; q = h.rotation;
            target = h.position + goal - Vector3.Lerp(CigAt + CigDir * along, PinchAt, pinch);
            Arm("_l", target, q, hint, swivel[2]);
        }
        float up = 0; for (int n = 0; n < 3; n++) { float s = Mathf.Max(Sunk("_l"), Dip()); if (s < .0005f) break; up = Mathf.Min(.1f, up + s); Arm("_l", target + Vector3.up * up, q, hint, swivel[2]); }
        lift[2] = Mathf.Lerp(lift[2], still ? Mathf.Max(up, lift[2]) : up, 1 - Mathf.Exp(-dt * (still ? 2.5f : 20))); Arm("_l", target + Vector3.up * lift[2], q, hint, swivel[2]);
        // 팔뚝이 손목의 비틀림을 절반 나눠 갖는다
        var ax = (h.position - l.position).normalized; var hq = h.rotation; float tw = Vector3.SignedAngle(Vector3.ProjectOnPlane(q0 * Quaternion.Inverse(hq) * HandT, ax), Vector3.ProjectOnPlane(HandT, ax), ax);
        l.rotation = Quaternion.AngleAxis(Mathf.Clamp(tw, -110, 110) * .45f, ax) * l.rotation; h.rotation = hq;
        HeldAt = CigAt; TapAxes(out var tapDir, out var tapTop); HeldDir = Vector3.Slerp(CigDir, tapDir, IndexTap).normalized; heldTop = Vector3.Slerp(CigSide, tapTop, IndexTap).normalized; var side0 = CigSide;
        if (IndexTap > 0)   // 검지를 담배에서 떼어 불 쪽 1/3 지점 위에 두고, 닿게 한다
        {
            // 검지가 떨어지는 동안 엄지가 필터 쪽을 받친다
            var th = new[] { B["thumb_01_l"], B["thumb_02_l"] }; var th0 = new[] { th[0].localRotation, th[1].localRotation }; var hold = HeldAt - tapDir * .005f + side0 * .0125f;
            for (int n = 0; n < 8; n++) foreach (var (b, k) in new[] { (th[1], .25f), (th[0], .6f) }) b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(TipOf("thumb") - b.position, hold - b.position), k) * b.rotation;
            for (int n = 0; n < 2; n++) th[n].localRotation = Quaternion.Slerp(th0[n], th[n].localRotation, IndexTap);
            var g = new[] { B["index_01_l"], B["index_02_l"], B["index_03_l"] }; var grip = new[] { g[0].localRotation, g[1].localRotation, g[2].localRotation };
            float ln = Mathf.InverseLerp(CigLong, CigShort, CigEnd) * (tapPoses.Length - 1); int li = Mathf.Min((int)ln, tapPoses.Length - 2); tapPose = Vector3.Lerp(tapPoses[li], tapPoses[li + 1], ln - li);
            Reach1(Vector3.Lerp(tapPose + new Vector3(-9, -5, 0), tapPose, IndexTouch));
            for (int n = 0; n < 3; n++) g[n].localRotation = Quaternion.Slerp(grip[n], g[n].localRotation, IndexTap);
        }
        if (w < 1) { u.localRotation = Quaternion.Slerp(u0, u.localRotation, w); l.localRotation = Quaternion.Slerp(l0, l.localRotation, w); h.localRotation = Quaternion.Slerp(hl0, h.localRotation, w); foreach (var b in old) b.Key.localRotation = Quaternion.Slerp(b.Value, b.Key.localRotation, w); foreach (var x in Fingers) Lay(x + "_01_l", x + "_02_l", x + "_03_l"); }
    }
    float Dip()
    {
        float s = 0; foreach (var f in Fingers) { Vector3 b2 = B[f + "_02_l"].position, b3 = B[f + "_03_l"].position, e = b3 + (b3 - b2) * .9f; foreach (var p in new[] { b2, b3, e }) if (Over(p)) s = Mathf.Max(s, TableY + .009f - p.y); }
        return Mathf.Min(s, .1f);
    }
    /// 입술 앞. 처음 한 번 얼굴에서 찾는다
    Vector3 lips; public Vector3 Lips => B["head"].TransformPoint(lips);
    public void FindLips()
    {
        Bake(); float best = -9; Vector3 e = EyeMid, r = Vector3.Cross(Up, Forward).normalized;
        foreach (var (s, m, g) in Parts) if (s.name == "body") foreach (var v in m.vertices)
        { var p = g.transform.TransformPoint(v) - e; float y = Vector3.Dot(p, Up), x = Vector3.Dot(p, r), z = Vector3.Dot(p, Forward); if (Mathf.Abs(x) < .012f && y < -.074f && y > -.1f && z > best) { best = z; lips = B["head"].InverseTransformPoint(g.transform.TransformPoint(v)); } }
    }

    /// 책상 윗면. 손이 이 안으로 들어가지 않는다
    public float TableY = -1; public Vector4 TableXZ;   // 왼쪽, 오른쪽, 앞, 뒤
    const float ElbowR = .075f;
    bool Over(Vector3 p) => TableY > 0 && p.y > TableY - .16f && p.x > TableXZ.x - .02f && p.x < TableXZ.y + .02f && p.z > TableXZ.z - .02f && p.z < TableXZ.w + .02f;
    float Sunk(string k)
    {
        float up = 0; void Point(Vector3 p, float r, float lever = 1) { if (Over(p)) up = Mathf.Max(up, Mathf.Min(.12f, (TableY + r - p.y) / lever)); }
        Vector3 e = B["lowerarm" + k].position, w = B["hand" + k].position;
        Point(w, .034f); foreach (var f in Fingers) if (f != "thumb") { { Vector3 b2 = B[f + "_02" + k].position, b3 = B[f + "_03" + k].position; Point(b3 + (b3 - b2) * .85f, -.018f); Point(b2, .006f); } var q = B[f + "_01" + k].position; Point(q, .014f); Point((w + q) / 2, .019f); }
        foreach (var m in new[] { .3f, .45f, .6f, .75f, .9f }) Point(Vector3.Lerp(e, w, m), Mathf.Lerp(.058f, .044f, m), m);
        return up;
    }
    void Lay(string n1, string n2, string n3)
    {
        Transform b1 = B[n1], b2 = B[n2], b3 = B[n3]; string k = n1.Substring(n1.Length - 2); HandFrame(k, out var f, out var palm); float used = 0;
        for (int n = 0; n < 5; n++)   // 마디는 그대로 두고 손가락 뿌리에서만 든다
        {
            var tip = b3.position + (b3.position - b2.position) * .85f; var low = tip.y < b3.position.y ? tip : b3.position; if (b2.position.y < low.y) low = b2.position;
            float d = TableY + .0085f - low.y; if (!Over(low) || d < .0005f) return;
            var arm = low - b1.position; float flat = new Vector2(arm.x, arm.z).magnitude; if (flat < .006f || used > 40) return; float deg = Mathf.Min(14, Mathf.Atan2(d, flat) * Mathf.Rad2Deg); used += deg;
            b1.rotation = Quaternion.AngleAxis(deg, Vector3.Cross(arm, Vector3.up).normalized) * b1.rotation;
        }
    }
    /// 살과 소매가 책상판 속으로 들어간 가장 깊은 길이(m). 확인용
    public string DepthAt = "";
    public float Depth()
    {
        float worst = 0;
        foreach (var (r, m, g) in Parts) if (r.name == "body" || r.name.Contains("suit")) foreach (var v in m.vertices)
        {
            var p = g.transform.TransformPoint(v);
            if (p.y < TableY && p.y > TableY - .036f && p.x > TableXZ.x + .012f && p.x < TableXZ.y - .012f && p.z > TableXZ.z + .012f && p.z < TableXZ.w - .012f) { float dd = Mathf.Min(TableY - p.y, Mathf.Min(TableXZ.w - p.z, p.x - TableXZ.x)); if (dd > worst) { worst = dd; string near = ""; float bd = 9; foreach (var b in B) if (b.Value.GetComponent<SkinnedMeshRenderer>() == null) { float q = (b.Value.position - p).sqrMagnitude; if (q < bd) { bd = q; near = b.Key; } } DepthAt = r.name + " " + near + " " + p.ToString("F3"); } }
        }
        return worst;
    }
    public void Bake()
    {
        foreach (var (r, m, g) in Parts)
        {
            var sm = r.sharedMesh;
            for (int i = 0; i < sm.blendShapeCount; i++) { var n = sm.GetBlendShapeName(i); n = n.Substring(n.LastIndexOf('.') + 1); r.SetBlendShapeWeight(i, w.TryGetValue(n, out var v) ? Mathf.Clamp01(v) * 100 : 0); }
            r.BakeMesh(m, true); m.RecalculateBounds(); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale;
            if (r.name.StartsWith("eye_"))
            {
                var c = B["head"].TransformPoint(r.name == "eye_l" ? eyeL : eyeR); Vector3 rt = Vector3.Cross(Up, Forward);
                var q = Quaternion.AngleAxis(Mathf.Clamp(lookX, -1, 1) * 26, Up) * Quaternion.AngleAxis(Mathf.Clamp(-lookY, -1, 1) * 18, rt);
                g.transform.SetPositionAndRotation(c + q * (g.transform.position - c), q * g.transform.rotation);
            }
        }
    }
}
