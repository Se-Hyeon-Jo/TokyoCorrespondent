using System.Collections.Generic;
using UnityEngine;

/// 3D 인물. 앉은 동작 위에 표정·시선·손 움직임을 얹는다.
public class Actor : MonoBehaviour
{
    public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();
    SkinnedMeshRenderer skin;
    readonly Dictionary<string, int> shapes = new Dictionary<string, int>();

    public void Init()
    {
        foreach (var t in GetComponentsInChildren<Transform>()) Bones[t.name] = t;
        skin = GetComponentInChildren<SkinnedMeshRenderer>();
        for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
        {
            var n = skin.sharedMesh.GetBlendShapeName(i);   // blendShape1.AK_09_EyeBlinkLeft
            shapes[n.Substring(n.LastIndexOf('_') + 1)] = i; // EyeBlinkLeft
        }
    }

    /// 머리 뼈의 축은 얼굴보다 18도 숙여져 있어서 바로잡는다.
    public Vector3 FaceForward { get { var h = Bone("Head"); return Quaternion.AngleAxis(-18, Vector3.Cross(-h.right, h.up)) * h.up; } }
    public Vector3 FaceUp { get { var h = Bone("Head"); return Quaternion.AngleAxis(-18, Vector3.Cross(-h.right, h.up)) * -h.right; } }

    public Transform Bone(string n) => Bones["Bip01 " + n];

    /// 다른 몸에 표정을 그대로 보낼 때 쓴다
    public System.Action<string, float> OnFace;
    public System.Action OnClear;

    public void Face(string n, float v)
    {
        OnFace?.Invoke(n, v);
        if (shapes.TryGetValue(n, out int i)) { skin.SetBlendShapeWeight(i, v * 100); return; }
        Face2(n + "Left", v); Face2(n + "Right", v);
    }
    void Face2(string n, float v) { if (shapes.TryGetValue(n, out int i)) skin.SetBlendShapeWeight(i, v * 100); }

    public void ClearFace() { OnClear?.Invoke(); foreach (int i in shapes.Values) skin.SetBlendShapeWeight(i, 0); }

    /// 눈과 고개를 목표로 돌린다. head: 고개를 돌리는 정도(0~1)
    public void LookAt(Vector3 target, float head, Vector3 faceForward)
    {
        var h = Bone("Head"); var n = Bone("Neck");
        var dir = (target - h.position).normalized;
        var turn = Quaternion.FromToRotation(faceForward, dir);
        n.rotation = Quaternion.Slerp(Quaternion.identity, turn, head * .4f) * n.rotation;
        h.rotation = Quaternion.Slerp(Quaternion.identity, turn, head * .6f) * h.rotation;
    }

    public void Eyes(float right, float up)
    {
        Face("EyeLookOutRight", Mathf.Max(0, right)); Face("EyeLookInLeft", Mathf.Max(0, right));
        Face("EyeLookOutLeft", Mathf.Max(0, -right)); Face("EyeLookInRight", Mathf.Max(0, -right));
        Face("EyeLookUp", Mathf.Max(0, up)); Face("EyeLookDown", Mathf.Max(0, -up));
    }

    /// 손을 목표로 뻗는다(팔꿈치는 bend 쪽으로). w: 0~1
    public void Reach(string side, Vector3 target, Vector3 bend, float w)
    {
        if (w <= 0) return;
        Transform a = Bone(side + " UpperArm"), b = Bone(side + " Forearm"), c = Bone(side + " Hand");
        target = Vector3.Lerp(c.position, target, w);
        float la = (b.position - a.position).magnitude, lb = (c.position - b.position).magnitude;
        var to = target - a.position; float d = Mathf.Clamp(to.magnitude, .05f, la + lb - .005f); to.Normalize();
        float cos = Mathf.Clamp((la * la + d * d - lb * lb) / (2 * la * d), -1, 1);
        var side3 = Vector3.ProjectOnPlane(Vector3.Lerp(b.position - a.position, bend, w), to).normalized;
        var elbow = a.position + to * (la * cos) + side3 * (la * Mathf.Sqrt(1 - cos * cos));
        a.rotation = Quaternion.FromToRotation(b.position - a.position, elbow - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + to * d - b.position) * b.rotation;
    }

    /// 손끝(엄지와 검지 사이)이 goal에 닿게 팔을 뻗는다.
    public void Pinch(string side, Vector3 goal, Vector3 bend, Vector3 fingers, Vector3 thumb, float curl, float w, string anchor = null)
    {
        if (w <= 0) return;
        var hand = Bone(side + " Hand");
        var start = hand.position;
        Vector3 wrist = goal;
        for (int k = 0; k < 6; k++)
        {
            Reach(side, k == 0 ? Vector3.Lerp(start, goal, w) : wrist, bend, k == 0 ? 1 : 1);
            Orient(side, fingers, thumb, w);
            if (k == 0) Curl(side, curl * w);
            var tip = anchor == null ? Tip(side) : Bone(anchor).position;
            wrist = hand.position + (Vector3.Lerp(start + (tip - hand.position), goal, w) - tip);
        }
    }
    public Vector3 Tip(string side) => (Bone(side + " Finger12").position * .6f + Bone(side + " Finger02").position * .4f);

    /// 손목은 팔뚝에서 최대 각도 이상 꺾이지 않는다. 비틀림은 팔뚝이 절반 넘게 나눠 가진다.
    const float WristMax = 30;
    void Orient(string side, Vector3 fingers, Vector3 thumb, float w)
    {
        Transform h = Bone(side + " Hand"), arm = Bone(side + " Forearm");
        Vector3 fd = (h.position - arm.position).normalized;
        Vector3 f1 = Vector3.RotateTowards(fd, fingers.normalized, WristMax * Mathf.Deg2Rad, 0).normalized;
        Vector3 tNow = Vector3.ProjectOnPlane(Bone(side + " Finger0").position - h.position, fd), tWant = Vector3.ProjectOnPlane(thumb, fd);
        float twist = Vector3.SignedAngle(tNow, tWant, fd) * w;
        arm.rotation = Quaternion.AngleAxis(twist * .6f, fd) * arm.rotation;
        Vector3 f0 = (Bone(side + " Finger2").position - h.position).normalized, t0 = Vector3.ProjectOnPlane(Bone(side + " Finger0").position - h.position, f0).normalized, t1 = Vector3.ProjectOnPlane(thumb, f1).normalized;
        var q = Quaternion.LookRotation(f1, t1) * Quaternion.Inverse(Quaternion.LookRotation(f0, t0));
        h.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * h.rotation;
    }
    public float WristAngle(string side) => Vector3.Angle(Bone(side + " Hand").position - Bone(side + " Forearm").position, Bone(side + " Finger2").position - Bone(side + " Hand").position);

    /// 손가락을 오므린다. 1이면 주먹에 가깝다.
    public void Curl(string side, float amount)
    {
        var h = Bone(side + " Hand");
        Vector3 f = (Bone(side + " Finger2").position - h.position).normalized, th = Vector3.ProjectOnPlane(Bone(side + " Finger0").position - h.position, f).normalized;
        Vector3 axis = th;
        // 엄지 쪽으로 가까워지는 방향이 오므리는 방향이다
        Vector3 tip = Bone(side + " Finger12").position, root = Bone(side + " Finger1").position, tt = Bone(side + " Finger02").position;
        float d1 = (Quaternion.AngleAxis(25, axis) * (tip - root) + root - tt).magnitude, d2 = (Quaternion.AngleAxis(-25, axis) * (tip - root) + root - tt).magnitude;
        if (d2 < d1) axis = -axis;
        for (int n = 1; n <= 4; n++)
        {
            float k = amount * (n == 1 ? .8f : 1f + n * .08f);
            foreach (var (suffix, deg) in new[] { ("", 42f), ("1", 55f), ("2", 35f) })
            { var b = Bone(side + " Finger" + n + suffix); b.rotation = Quaternion.AngleAxis(deg * k, axis) * b.rotation; }
        }
    }
}
