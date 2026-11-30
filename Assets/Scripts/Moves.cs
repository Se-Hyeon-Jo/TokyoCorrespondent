using System.Collections.Generic;
using UnityEngine;

/// 동작을 섞고 물건을 쥐는 계산
public static class Moves
{
    public class Pose { public Dictionary<Transform, (Vector3, Quaternion)> d = new Dictionary<Transform, (Vector3, Quaternion)>(); }
    public static Pose Grab(Actor a) { var p = new Pose(); foreach (var t in a.Bones.Values) if (t != a.transform) p.d[t] = (t.localPosition, t.localRotation); return p; }
    public static void Mix(Pose a, Pose b, float w) { foreach (var kv in a.d) { var o = b.d[kv.Key]; kv.Key.localPosition = Vector3.Lerp(kv.Value.Item1, o.Item1, w); kv.Key.localRotation = Quaternion.Slerp(kv.Value.Item2, o.Item2, w); } }
    public static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));      // a에서 b까지 0→1
    public static float Bell(float a, float b, float c, float d, float t) => S(a, b, t) * (1 - S(c, d, t));      // 올라갔다 내려옴

    public static readonly Quaternion CupYaw = Quaternion.Euler(0, -14, 0);
    public static readonly Vector3 Hole = new Vector3(.0605f, .037f, 0);   // 손잡이 구멍 한가운데
    /// 왼손 검지를 손잡이에 건다. 손은 컵 옆에 있고 검지만 구멍으로 들어간다
    public static void HoldCup(Actor a, Vector3 cup, float w) => a.Pinch("L", cup + CupYaw * Hole, new Vector3(.35f, -1, .5f), CupYaw * new Vector3(-.25f, .1f, -1), new Vector3(-.55f, 1, .1f), .62f, w, "L Finger11");
    /// 안경 다리 앞쪽을 엄지와 검지로 집는다. 손은 얼굴 옆 아래에 둔다
    public static void HoldGlasses(Actor a, Transform glasses, float w)
    {
        Vector3 f = glasses.forward, u = glasses.up, rgt = Vector3.Cross(u, f).normalized;
        if (Vector3.Dot(a.Bone("R UpperArm").position - a.Bone("Head").position, rgt) < 0) rgt = -rgt;
        var at = glasses.position + rgt * .058f + u * .004f - f * .004f;
        a.Pinch("R", at, rgt * .55f - u * 1f - f * .1f, u * 1f - rgt * .45f - f * .1f, -f * .8f - rgt * .5f, .55f, w);
    }
    public static Vector3 GripAt(Actor a) => a.Bone("L Finger11").position * .55f + a.Bone("L Finger12").position * .45f;
}
