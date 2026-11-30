using UnityEngine;

public static partial class LookMock
{
    /// 일어나는 동작과 걷는 동작을 시간별로 잰다
    public static void ExitRun()
    {
        ImportSettings(); Build(false); var a = Person("Business_Male_02", "m008", Vector3.zero, 180);
        foreach (var (n, end) in new[] { ("m_sit_stand_up_table_left", 9f), ("m_walk_neutral", 9f) })
        {
            var c = Clip(n); Vector3 last = Vector3.zero;
            for (float t = 0; t <= Mathf.Min(end, c.length); t += n.Contains("walk") ? .1f : .2f)
            {
                c.SampleAnimation(a.gameObject, t); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
                var p = a.Bone("Pelvis").position; var f = a.FaceForward; var b = (a.Bone("Neck").position - p).normalized; Vector3 l = a.Bone("L Foot").position, r = a.Bone("R Foot").position;
                Debug.Log($"EXIT {n.Substring(2, 4)} len {c.length:F2} t {t:F1} pelvis {p:F2} face {Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg:F0} bend {Vector3.Angle(b, Vector3.up):F0} footL {l:F2} footR {r:F2}"); last = p;
            }
        }
        UnityEditor.EditorApplication.Exit(0);
    }
}
public static class ExitProbe { public static void Run() => LookMock.ExitRun(); }
