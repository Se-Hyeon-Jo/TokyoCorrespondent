using UnityEngine;
using UnityEngine.Rendering.Universal;
using static Moves;

/// 담배 든 손만 세 자세, 세 방향에서 크게 찍는다
public static partial class LookMock
{
    public static void HandRun()
    {
        SetupPipeline(); System.IO.Directory.CreateDirectory("Mock"); ImportSettings(); TexSettings();
        Build(false); Night(); FaceLights(); vol.profile.TryGet<DepthOfField>(out var d); d.active = false;
        var a = Person("Business_Male_02", "m008", Vector3.zero, 180); a.GetComponentInChildren<SkinnedMeshRenderer>().enabled = false; var pup = Pup("sasaki", a, 1.09f);
        pup.TableY = .7525f; pup.TableXZ = new Vector4(-.46f, .46f, -.11f, .61f);
        var root = new GameObject("c").transform; void Part(float from, float to, float r, Color c) { var g = Go("p", Lathe(new[] { 0f, from, r, from, r, to, 0f, to }, 20), Mat("k" + from, c, .15f), Vector3.zero); g.transform.SetParent(root, false); }
        Part(-.03f, -.012f, .0041f, new Color(.62f, .4f, .2f)); Part(0, 1, .004f, new Color(.85f, .84f, .8f)); Part(.0001f, .004f, .0041f, new Color(.8f, .15f, .03f)); Part(.0002f, .0012f, .00425f, new Color(.1f, .3f, .9f));
        var paper = root.GetChild(1); var tipE = root.GetChild(2); var mark = root.GetChild(3);   // 파란 띠: 지금 길이의 1/3 지점
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if ((r.name == "cup" || r.name == "handle" || r.name == "coffee" || r.name == "saucer" || r.name == "cig") && r.transform.position.z > .1f) r.enabled = false;
        Clip("m_sit_table_idle_neutral_01").SampleAnimation(a.gameObject, 3); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0)); var pel = a.Bone("Pelvis").position; a.transform.position = new Vector3(.05f - pel.x, 0, .9f - pel.z);
        Debug.Log("MOCK fit " + pup.Fit(.0033f));
        for (int k = 0; k < 4; k++)
        {
            var (p, f, t, c) = Stage.Rests[Mathf.Min(k, 1)]; pup.IndexTap = k > 0 ? 1 : 0; pup.IndexTouch = k >= 2 ? 1 : 0; pup.CigEnd = k == 3 ? .024f : Puppet.CigLong; paper.localPosition = new Vector3(0, -.012f, 0); paper.localScale = new Vector3(1, pup.CigEnd + .012f, 1); tipE.localPosition = new Vector3(0, pup.CigEnd, 0); mark.localPosition = new Vector3(0, pup.TapAlong - .0007f, 0); pup.CigCurl = c; pup.CigTilt = .12f;
            for (int n = 0; n < 12; n++) { pup.Sync(1, 0); pup.Smoke(p, 0, f, t, new Vector3(.85f, -.4f, .35f), 1, 1); }
            pup.Bake(); root.position = pup.HeldAt; root.rotation = pup.Bent(k >= 2 ? Puppet.TapBend : 0); if (k >= 2) Debug.Log("MOCK rest touch gap " + (pup.TapGap(root.position, root.up, .0037f, out var where) * 1000).ToString("F2") + "mm at " + (where * 1000).ToString("F1"));
            var h = pup.B["hand_l"].position; var mid = (h + pup.CigAt) / 2; Debug.Log("MOCK rest " + k + " hand " + h.ToString("F3") + " cig " + pup.CigAt.ToString("F3") + " dir " + pup.CigDir.ToString("F2"));
            int v = 0; foreach (var (o, fov) in new[] { (new Vector3(-.3f, .18f, -.75f), 17f), (new Vector3(-.75f, .25f, -.15f), 17f), (new Vector3(.25f, .65f, -.35f), 17f) }) { cam.transform.position = mid + o; cam.transform.LookAt(mid); cam.fieldOfView = fov; Save("hand" + k + "_" + v++); }
        }
    }
}
