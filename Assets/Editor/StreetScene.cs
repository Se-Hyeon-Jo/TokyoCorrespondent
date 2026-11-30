using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

/// 신오쿠보 오쿠보도리와 시위 군중을 장면으로 만든다.
/// 좌표: x는 도로 방향(동쪽 +), 차도는 z -5~5, 남쪽 인도(기자)는 z -7.6~-5, 북쪽 인도(맞불 시위)는 z 5~7.6
public static partial class LookMock
{
    const string StreetSet = "Assets/Settings/Street3D", ClipDir = "Assets/ThirdParty/RocketboxCrowd/", StreetScenePath = "Assets/Scenes/Street.unity";
    static readonly string[] Need = {
        "m_walk_slow_01","m_walk_slow_02","m_walk_neutral_01","m_walk_neutral_02","m_walk_neutral_03","m_walk_stroll_01","m_walk_fast_01","f_walk_slow_01","f_walk_neutral_01","f_walk_neutral_02","f_walk_stroll_01",
        "m_walk_fast_02","m_walk_cool_01","m_walk_cool_02","f_walk_fast_01","f_walk_self-assured","f_walk_cool_01","f_walk_neutral_03","f_walk_neutral_04","m_cheer_02","f_cheer_04","m_gestic_talk_excited_01","m_gestic_talk_excited_02","f_gestic_talk_excited_01","m_wave_01",
        "m_cheer_01","m_cheer_03","m_cheer_04","m_cheer_05","f_cheer_01","f_cheer_02","f_cheer_03","m_claphands_01","m_claphands_02","f_claphands_01","m_gestic_talk_angry_01","m_gestic_talk_angry_02","f_gestic_talk_angry_01",
        "m_idle_angry_01","m_idle_angry_02","f_idle_angry_01","m_idle_neutral_01","m_idle_neutral_02","m_idle_neutral_03","m_idle_neutral_05","m_idle_neutral_07","f_idle_neutral_01","f_idle_neutral_03","f_idle_neutral_05",
        "m_idle_look_around_01","m_idle_look_around_02","f_idle_look_around_01","m_idle_waiting_01","m_idle_breathe_01","f_idle_breathe_01","m_take_picture","f_take_picture","m_cell_phone_textmessage","f_cell_phone_textmessage","m_cell_phone_talk_01","m_moderate_01","m_moderate_02","m_gestic_listen_deny_01" };
    // 반다이남코 연구소 모션 데이터셋 1의 걷기(사람이 직접 연기한 모션 캡처). 숫자는 걷기 한 주기(프레임)
    const string BnDir = "Assets/ThirdParty/BandaiNamco/";
    static readonly Dictionary<string, (int a, int b)> BnLoops = new Dictionary<string, (int, int)> { {"bn_walk_angry_001", (58, 104)}, {"bn_walk_angry_002", (93, 128)}, {"bn_walk_proud_001", (167, 215)}, {"bn_walk_chimpira_001", (59, 86)}, {"bn_walk_chimpira_002", (74, 103)}, {"bn_walk_masculinity_001", (67, 98)}, {"bn_walk_masculinity_002", (37, 75)}, {"bn_walk_active_001", (62, 94)}, {"bn_walk_active_002", (64, 95)}, {"bn_walk_normal_001", (88, 120)} };
    static Dictionary<string, AnimationClip> clipOf;
    static AnimationClip[] Cl(params string[] n) => n.Select(x => clipOf[x]).ToArray();

    /// 동작 파일을 사람 뼈대 공용(Humanoid)으로 들여와 어느 몸에도 입힐 수 있게 한다
    static void CrowdImport()
    {
        Directory.CreateDirectory(ClipDir);
        // 원본 동작 묶음(Tools/RocketboxAnimations, 1.4GB)은 저장소에 없다. 쓰는 동작은 Assets/ThirdParty/RocketboxCrowd에 이미 복사돼 있고, 원본이 있을 때만 빠진 것을 채운다
        var src = Directory.Exists("Tools/RocketboxAnimations") ? Directory.GetFiles("Tools/RocketboxAnimations", "*.max.fbx", SearchOption.AllDirectories).ToDictionary(f => Path.GetFileName(f).Replace(".max.fbx", "")) : new Dictionary<string, string>();
        bool added = false; foreach (var n in Need) { var d = ClipDir + n + ".fbx"; if (!File.Exists(d)) { if (!src.ContainsKey(n)) { Debug.LogError("STREET missing clip " + n + " (Tools/RocketboxAnimations 필요)"); continue; } File.Copy(src[n], d); added = true; } }
        if (added) AssetDatabase.Refresh();
        clipOf = new Dictionary<string, AnimationClip>();
        foreach (var n in Need)
        {
            var p = ClipDir + n + ".fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (mi.animationType != ModelImporterAnimationType.Human)
            {
                mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.materialImportMode = ModelImporterMaterialImportMode.None;
                var cl = mi.defaultClipAnimations; foreach (var c in cl) { c.loopTime = true; c.lockRootRotation = true; c.keepOriginalOrientation = true; c.lockRootHeightY = true; c.keepOriginalPositionY = true; c.lockRootPositionXZ = false; }
                mi.clipAnimations = cl; mi.SaveAndReimport();
            }
            clipOf[n] = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        }
        foreach (var kv in BnLoops)
        {
            var p = BnDir + kv.Key + ".fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (mi.animationType != ModelImporterAnimationType.Human || mi.clipAnimations.Length == 0 || mi.clipAnimations[0].firstFrame != kv.Value.a)
            {
                mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.materialImportMode = ModelImporterMaterialImportMode.None;
                var c = mi.defaultClipAnimations[0]; c.name = kv.Key; c.firstFrame = kv.Value.a; c.lastFrame = kv.Value.b; c.loopTime = true; c.loopPose = false;
                c.lockRootRotation = true; c.keepOriginalOrientation = false; c.lockRootHeightY = true; c.keepOriginalPositionY = true; c.lockRootPositionXZ = false;
                mi.clipAnimations = new[] { c }; mi.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(x => !x.name.StartsWith("__preview")); clipOf[kv.Key] = clip;
            var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault();
            Debug.Log($"STREET bn {kv.Key} avatar {(av != null && av.isValid && av.isHuman)} len {clip.length:F2} speed {clip.averageSpeed.magnitude:F2} dir {clip.averageSpeed.normalized}");
        }
        foreach (var id in Directory.GetDirectories("Assets/Crowd").Select(Path.GetFileName))
        {
            var p = $"Assets/Crowd/{id}/{id}.fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (mi.animationType != ModelImporterAnimationType.Human) { mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.SaveAndReimport(); }
            var av = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault();
            if (av == null || !av.isValid || !av.isHuman) Debug.LogError("STREET avatar bad " + id);
        }
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Street/Tex" }))
        { var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)); if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 4; ti.SaveAndReimport(); } }
        TexSettings();
    }

    static System.Random srng;
    static float Rf(float a, float b) => a + (float)srng.NextDouble() * (b - a);
    static T Pick<T>(IList<T> l) => l[srng.Next(l.Count)];
    static Texture2D T2(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Street/Tex/" + n + ".png");

    /// 군중의 한 사람. 같은 몸을 다시 쓰면 옷 색과 키를 바꾼다
    static Walker Body(string id, Vector3 at, float yaw, Walker.Role role, int copy)
    {
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Crowd/{id}/{id}.fbx")); go.name = id + "_" + copy;
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.transform.localScale *= Rf(.97f, 1.03f);
        var shift = copy == 0 ? Color.white : srng.NextDouble() < .45 ? Color.HSVToRGB(Rf(0, 1), Rf(0, .05f), Rf(1.05f, 1.2f)) : Color.HSVToRGB(Rf(0, 1), Rf(.12f, .35f), Rf(.6f, 1.05f));
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var ms = Mats(id, r.name); if (r.name.Contains("suit") && copy > 0) foreach (var m in ms) m.SetColor("_BaseColor", shift);
            r.sharedMaterials = ms; r.updateWhenOffscreen = false; r.localBounds = Roomy(r);
            if (r.name.Contains("eyelash") || r.name.Contains("eyebrow") || r.name.StartsWith("eye_") || r.name.Contains("teeth")) r.shadowCastingMode = ShadowCastingMode.Off;
        }
        // 옷에 딸린 모자는 푹 눌러 씌우고 머리카락은 숨긴다(흰머리가 모자를 뚫고 나왔고, 머리만 숨기면 모자 밑 맨살이 보였다)
        var rs = go.GetComponentsInChildren<SkinnedMeshRenderer>(); var hatR = rs.FirstOrDefault(x => x.name.Contains("fedora") || x.name.Contains("hat"));
        if (hatR != null)
        {
            var hm = Object.Instantiate(hatR.sharedMesh); hm.name = hatR.sharedMesh.name + "_deep"; var hv = hm.vertices; var hc = hm.bounds.center;
            Vector3 upL = hatR.transform.InverseTransformDirection(Vector3.up).normalized;
            // 정수리(모자 꼭대기)는 그대로 두고 15% 키운다: 챙이 내려오고 넓어져 푹 눌러쓴 모양이 된다. 아래로 옮기면 정수리가 뚫고 나왔다
            float top = float.MinValue; foreach (var v0 in hv) top = Mathf.Max(top, Vector3.Dot(v0 - hc, upL)); var apex = hc + upL * top;
            for (int i = 0; i < hv.Length; i++) hv[i] = apex + (hv[i] - apex) * 1.15f;
            hm.vertices = hv; hm.RecalculateBounds(); hatR.sharedMesh = hm;
            foreach (var x in rs) if (x.name.StartsWith("short") || x.name.StartsWith("bob") || x.name.StartsWith("long0")) x.enabled = false;
        }
        var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        an.avatar = AssetDatabase.LoadAllAssetsAtPath($"Assets/Crowd/{id}/{id}.fbx").OfType<Avatar>().First(); an.runtimeAnimatorController = null; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        var w = go.AddComponent<Walker>(); w.role = role; w.offset = Rf(0, 100); w.temper = Rf(.35f, 1);
        bool f = id == "m_kimura" || id == "m_mori" || id == "c_inoue" || id == "c_yoshida" || id == "c_shimizu";
        w.walk = role != Walker.Role.March && role != Walker.Role.Escort ? (f ? Pick(Cl("f_walk_slow_01", "f_walk_neutral_01", "f_walk_neutral_02")) : Pick(Cl("m_walk_slow_01", "m_walk_neutral_01", "m_walk_neutral_02", "m_walk_neutral_03")))
            : role == Walker.Role.Escort ? Pick(Cl("bn_walk_normal_001", "bn_walk_masculinity_001", "bn_walk_active_001"))
            // 원래 걸음 속도가 행진 속도(1.3m/s)와 크게 다른 걷기(angry_001 2.1, proud 0.7, active_002 1.7)는 뺀다. 재생 속도를 맞추면 슬로모션처럼 보였다
            : f ? Pick(Cl("bn_walk_active_001", "bn_walk_normal_001", "bn_walk_masculinity_002"))
                : Pick(Cl("bn_walk_angry_002", "bn_walk_chimpira_001", "bn_walk_chimpira_002", "bn_walk_masculinity_001", "bn_walk_masculinity_002", "bn_walk_active_001", "bn_walk_normal_001"));
        w.stand = f ? Cl("f_idle_neutral_01", "f_idle_neutral_03", "f_idle_neutral_05", "f_idle_breathe_01", "f_idle_look_around_01") : Cl("m_idle_neutral_01", "m_idle_neutral_02", "m_idle_neutral_03", "m_idle_neutral_05", "m_idle_breathe_01", "m_idle_look_around_01");
        return w;
    }
    /// 모자·헬멧·마스크를 머리 뼈에 붙인다. 눈 위치로 머리 크기를 잰다
    /// 화면 밖 판정에 쓰는 범위: 기준 뼈 둘레 3.5m 정육면체. 빠듯하면 카메라 가까운 사람이 깜빡였다
    static Bounds Roomy(SkinnedMeshRenderer r) { var b = r.rootBone != null ? r.rootBone : r.transform; float s = Mathf.Max(1e-4f, b.lossyScale.x); return new Bounds(Vector3.zero, Vector3.one * (3.5f / s)); }
    static void Wear(Walker w, string hat, bool mask)
    {
        var an = w.GetComponent<Animator>(); var head = an.GetBoneTransform(HumanBodyBones.Head); if (head == null) return;
        var eyes = w.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith("eye_")).Select(r => r.bounds.center).ToList(); if (eyes.Count < 2) return;
        Vector3 e = (eyes[0] + eyes[1]) / 2, f = w.transform.forward, u = Vector3.up; var q = Quaternion.LookRotation(f, u);
        void Put(string n, Mesh m, Material mat, Vector3 at, Quaternion r) { var g = Go(n, m, mat, at); g.transform.rotation = r; g.transform.SetParent(head, true); }
        if (hat == "cap")
        {
            var cm = M("cap" + srng.Next(5), Color.HSVToRGB(Rf(0, 1), Rf(0, .5f), Rf(.12f, .9f)), .15f);
            Put("cap", Lathe(new[] { .108f, 0f, .104f, .035f, .085f, .07f, .045f, .095f, 0f, .1f }, 20), cm, e + u * .045f - f * .02f, q);
            Put("brim", Round(new Vector3(.17f, .008f, .08f), .004f, 2), cm, e + u * .052f + f * .1f, q * Quaternion.Euler(10, 0, 0));
        }
        if (hat == "helmet")
        {
            var hm = M("helmet", new Color(.05f, .055f, .07f), .7f);
            Put("helmet", Lathe(new[] { .125f, 0f, .124f, .04f, .105f, .095f, .06f, .13f, 0f, .14f }, 22), hm, e + u * .015f - f * .025f, q);
            Put("visor", Round(new Vector3(.2f, .035f, .02f), .008f, 3), M("visorM", new Color(.15f, .17f, .2f), .9f), e + u * .1f + f * .095f, q * Quaternion.Euler(-25, 0, 0));
            foreach (var r in w.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.StartsWith("short")) r.enabled = false;
        }
        if (mask)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= 10; i++) for (int j = 0; j <= 4; j++) { float a = Mathf.Lerp(-75, 75, i / 10f) * Mathf.Deg2Rad, y = Mathf.Lerp(-.045f, .035f, j / 4f); float bulge = .006f * Mathf.Cos(a) * Mathf.Sin(j / 4f * Mathf.PI); v.Add(new Vector3(Mathf.Sin(a) * (.072f + bulge), y, Mathf.Cos(a) * (.072f + bulge))); uv.Add(Vector2.zero); }
            for (int i = 0; i < 10; i++) for (int j = 0; j < 4; j++) { int k = i * 5 + j; t.AddRange(new[] { k, k + 1, k + 5, k + 1, k + 6, k + 5 }); }
            var mm = M("mask", new Color(.93f, .94f, .94f), .2f); mm.SetFloat("_Cull", 0);
            Put("mask", Make(v, uv, t), mm, e - u * .055f + f * .012f, q);
        }
    }
    /// 경찰 조끼: 가슴 뼈에 붙인 노란 형광 조끼와 은색 반사띠
    static int vestLog;
    static Material vestMat; static readonly Dictionary<Mesh, Mesh> vestMeshes = new Dictionary<Mesh, Mesh>();
    static void Vest(Walker w)
    {
        var an = w.GetComponent<Animator>(); var suit = w.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.name.Contains("suit")); if (suit == null) return;
        Transform B(HumanBodyBones h) => an.GetBoneTransform(h);
        var limbs = new HashSet<Transform> { B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.LeftHand), B(HumanBodyBones.RightHand),
                                             B(HumanBodyBones.Neck), B(HumanBodyBones.Head) };
        var bones = suit.bones; var m = suit.sharedMesh; var bw = m.boneWeights; var v = m.vertices; var nrm = m.normals;
        var baked = new Mesh(); suit.BakeMesh(baked, true); var wv = baked.vertices; var mat = suit.transform.localToWorldMatrix;
        float hipY = B(HumanBodyBones.Hips).position.y, chestY = (B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest)).position.y;
        float k = baked.bounds.size.y / Mathf.Max(1e-5f, m.bounds.size.y) * suit.transform.lossyScale.y;   // 메시 단위 → m
        float Limb(BoneWeight b) { float x = 0; if (limbs.Contains(bones[b.boneIndex0])) x += b.weight0; if (limbs.Contains(bones[b.boneIndex1])) x += b.weight1; if (limbs.Contains(bones[b.boneIndex2])) x += b.weight2; if (limbs.Contains(bones[b.boneIndex3])) x += b.weight3; return x; }
        // 경계는 삼각형으로 자르면 톱니가 졌다. 넉넉히 고른 뒤 투명도(uv)로 매끈하게 자른다: uv.x = 팔·목 쪽 무게, uv.y = 높이
        float y0 = hipY + .07f, y1 = chestY + .2f; var keep = new bool[v.Length]; var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++) { float y = mat.MultiplyPoint3x4(wv[i]).y, lw = Limb(bw[i]), t = Mathf.InverseLerp(y0, y1, y) + (y < y0 ? (y - y0) / (y1 - y0) : y > y1 ? (y - y1) / (y1 - y0) : 0); keep[i] = lw < .7f && t > -.3f && t < 1.3f; uv[i] = new Vector2(.05f + .9f * lw, .05f + .9f * t); }
        var tri = m.triangles; var nt = new List<int>(); for (int i = 0; i < tri.Length; i += 3) if (keep[tri[i]] || keep[tri[i + 1]] || keep[tri[i + 2]]) nt.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
        if (!vestMeshes.TryGetValue(m, out var vm))
        {
            var map = new Dictionary<int, int>(); var cv = new List<Vector3>(); var cn = new List<Vector3>(); var cu = new List<Vector2>(); var cb = new List<BoneWeight>(); var ct = new List<int>();
            foreach (var i in nt) { if (!map.TryGetValue(i, out var j)) { j = cv.Count; map[i] = j; cv.Add(v[i] + nrm[i] * (.012f / Mathf.Max(1e-5f, k))); cn.Add(nrm[i]); cu.Add(uv[i]); cb.Add(bw[i]); } ct.Add(j); }
            vm = new Mesh { name = "vest_" + m.name, vertices = cv.ToArray(), normals = cn.ToArray(), uv = cu.ToArray(), boneWeights = cb.ToArray(), bindposes = m.bindposes }; vm.triangles = ct.ToArray(); vm.RecalculateBounds();
            vestMeshes[m] = vm;
        }
        if (vestMat == null)
        {
            var vt = Tex(64, 128, (x, y) => { float t = (y - .05f) / .9f; bool band = (t > .2f && t < .27f) || (t > .52f && t < .59f); var c = band ? new Color(.78f, .8f, .82f) : new Color(.86f, .95f, .12f); c.a = t > 0 && t < 1 && x < .05f + .9f * .3f ? 1 : 0; return c; });
            vt.wrapMode = TextureWrapMode.Clamp; vt.filterMode = FilterMode.Bilinear;
            vestMat = M("vestM", Color.white, .3f, vt); vestMat.SetFloat("_Cull", 0); vestMat.SetFloat("_AlphaClip", 1); vestMat.EnableKeyword("_ALPHATEST_ON"); vestMat.SetFloat("_Cutoff", .5f);
        }
        var go = new GameObject("vest"); go.transform.SetParent(suit.transform.parent, false); go.transform.localPosition = suit.transform.localPosition; go.transform.localRotation = suit.transform.localRotation; go.transform.localScale = suit.transform.localScale;
        var sr = go.AddComponent<SkinnedMeshRenderer>(); sr.sharedMesh = vm; sr.bones = bones; sr.rootBone = suit.rootBone; sr.sharedMaterial = vestMat; sr.updateWhenOffscreen = false; sr.localBounds = Roomy(sr);
        if (vestLog++ == 0) Debug.Log($"STREET vest tris {nt.Count / 3} of {tri.Length / 3} k {k:F4}");
        Object.DestroyImmediate(baked);
    }
    static bool Female(string id) => id == "m_kimura" || id == "m_mori" || id == "c_inoue" || id == "c_yoshida" || id == "c_shimizu";

    static Transform Flag(Material pole, Material cloth)
    {
        var root = new GameObject("flag").transform;
        var p = Go("pole", Lathe(new[] { .016f, 0, .016f, 3.1f, 0f, 3.13f }, 12), pole, Vector3.zero); p.transform.SetParent(root, false); p.transform.localPosition = new Vector3(0, -.6f, 0);
        var f = Go("cloth", Cloth(1.15f, .77f), cloth, Vector3.zero); f.transform.SetParent(root, false); f.transform.localPosition = new Vector3(.016f, 2.07f, 0); f.transform.localRotation = Quaternion.Euler(0, 90, 0);
        f.AddComponent<Wave>(); return root;
    }
    static Transform Placard(Material board, Material stick)
    {
        var root = new GameObject("placard").transform;
        var b = Go("board", Round(new Vector3(.52f, .38f, .012f), .004f, 3), stick, Vector3.zero); b.transform.SetParent(root, false); b.transform.localPosition = new Vector3(0, .3f, 0);
        foreach (var s in new[] { 1, -1 }) { var q = Go("face", Quad(.5f, .37f), board, Vector3.zero); q.transform.SetParent(root, false); q.transform.localPosition = new Vector3(0, .3f, .007f * s); q.transform.localRotation = Quaternion.Euler(0, s > 0 ? 180 : 0, 0); }
        var st = Go("stick", Round(new Vector3(.025f, .75f, .02f), .006f, 2), stick, Vector3.zero); st.transform.SetParent(root, false); st.transform.localPosition = new Vector3(0, -.15f, -.02f);
        return root;
    }
    static Mesh Cloth(float w, float h)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int nx = 16, ny = 8;
        for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { v.Add(new Vector3(x / (float)nx * w, (y / (float)ny - .5f) * h, 0)); uv.Add(new Vector2(x / (float)nx, y / (float)ny)); }
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int i = y * (nx + 1) + x; t.AddRange(new[] { i, i + nx + 1, i + 1, i + 1, i + nx + 1, i + nx + 2 }); }
        return Make(v, uv, t);
    }
    static Mesh Tube(IList<Vector3> pts, float r, int sides = 5)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < pts.Count; i++)
        {
            var d = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized; var a = Vector3.Cross(d, Vector3.up).normalized; if (a.sqrMagnitude < .1f) a = Vector3.right; var b = Vector3.Cross(a, d);
            for (int s = 0; s <= sides; s++) { float ang = s * Mathf.PI * 2 / sides; v.Add(pts[i] + (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * r); uv.Add(Vector2.zero); }
        }
        for (int i = 0; i < pts.Count - 1; i++) for (int s = 0; s < sides; s++) { int k = i * (sides + 1) + s; t.AddRange(new[] { k, k + sides + 1, k + 1, k + 1, k + sides + 1, k + sides + 2 }); }
        return Make(v, uv, t);
    }
    static List<Vector3> Sag(Vector3 a, Vector3 b, float drop) { var l = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float k = i / 12f; l.Add(Vector3.Lerp(a, b, k) + Vector3.down * drop * 4 * k * (1 - k)); } return l; }

    // ---------- 거리 ----------
    static Material M(string key, Color c, float s, Texture2D tex = null, float tile = 1, Texture2D bump = null, float bs = 1) => Mat(key, c, s, 0, tex, bump, tile, bs);
    static Material GlowMat(string key, Texture2D tex, float k) { var m = Mat(key, Color.white, .3f, 0, tex); m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", Color.white * k); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; return m; }

    static void BuildStreet()
    {
        var asphaltN = Bump(512, (u, v) => N(u * 140, v * 140) * .7f + N(u * 400, v * 400) * .3f, 5);
        var asphalt = M("asphalt", Color.white, .22f, Tex(512, 512, (u, v) => { float g = .2f + .06f * N(u * 60, v * 60) + .05f * N(u * 300, v * 300) - (N(u * 7, v * 3) > .72f ? .05f : 0); return new Color(g, g, g * 1.02f); }), 18, asphaltN, .6f);
        var tiles = M("pave", Color.white, .18f, Tex(512, 512, (u, v) => { float gx = Frac(u * 8), gy = Frac(v * 16); bool joint = gx < .03f || gy < .06f; float g = joint ? .32f : .55f + .08f * N(Mathf.Floor(u * 8) * 3.1f, Mathf.Floor(v * 16) * 1.7f) + .03f * N(u * 120, v * 120); return new Color(g * 1.02f, g, g * .95f); }), 1, Bump(256, (u, v) => (Frac(u * 8) < .03f || Frac(v * 16) < .06f) ? 0 : 1, 2), .5f);
        var curb = M("curb", new Color(.6f, .6f, .58f), .15f); var yellow = M("tactile", new Color(.85f, .7f, .1f), .2f, null, 1, Bump(128, (u, v) => N(u * 30, v * 30) > .5f ? 1 : 0, 3), .5f);
        var white = M("paint", new Color(.9f, .9f, .88f), .3f); var rail = M("rail", new Color(.16f, .2f, .18f), .45f); var conc = M("conc", new Color(.58f, .57f, .55f), .15f, Tex(256, 256, (u, v) => { float g = .9f + .1f * N(u * 40, v * 40); return new Color(g, g, g); }), 2);
        var wireM = M("wire", new Color(.04f, .04f, .04f), .4f); var dark = M("darkmetal", new Color(.12f, .12f, .13f), .5f);
        var glass = M("windowglass", new Color(.12f, .15f, .18f), .92f); var frame = M("frame", new Color(.55f, .56f, .57f), .6f);
        var walls = new[] { new Color(.78f, .74f, .66f), new Color(.86f, .85f, .82f), new Color(.6f, .55f, .5f), new Color(.7f, .7f, .7f), new Color(.52f, .42f, .36f), new Color(.82f, .78f, .7f), new Color(.45f, .47f, .5f) }
            .Select((c, i) => M("wall" + i, c, .18f, Tex(256, 256, (u, v) => { bool j = Frac(u * 12) < .05f || Frac(v * 24) < .08f; float g = j ? .82f : .97f + .04f * N(u * 30 + i, v * 30); return new Color(g, g, g); }), 3)).ToArray();

        Go("road", Round(new Vector3(260, .2f, 10), .01f, 2), asphalt, new Vector3(0, -.1f, 0));
        foreach (int s in new[] { -1, 1 })
        {
            Go("walk", Round(new Vector3(260, .3f, 2.6f), .01f, 2), tiles, new Vector3(0, -.15f + .15f, s * 6.3f));
            Go("curb", Round(new Vector3(260, .22f, .18f), .02f, 3), curb, new Vector3(0, .04f, s * 5.09f));
            Go("tactile", Round(new Vector3(260, .01f, .3f), .002f, 2), yellow, new Vector3(0, .155f, s * 6.9f));
            Go("edge", Round(new Vector3(260, .005f, .15f), .001f, 2), white, new Vector3(0, .002f, s * 4.6f));
            // 가드레일: 하얀 기둥과 가로대
            for (float x = -120; x < 120; x += 2) { if (Mathf.Abs(x - 10) < 3) continue; Go("rail", Lathe(new[] { .03f, 0, .03f, .8f, 0f, .82f }, 8), rail, new Vector3(x, .15f, s * 5.45f)); }
            foreach (var y in new[] { .45f, .9f }) for (float x = -120; x < 118; x += 26) { float x1 = Mathf.Min(x + 26, 118); if (x < 13 && x1 > 7) { Go("rail", Tube(new[] { new Vector3(x, .15f + y, s * 5.45f), new Vector3(7, .15f + y, s * 5.45f) }, .025f, 6), rail, Vector3.zero); Go("rail", Tube(new[] { new Vector3(13, .15f + y, s * 5.45f), new Vector3(x1, .15f + y, s * 5.45f) }, .025f, 6), rail, Vector3.zero); } else Go("rail", Tube(new[] { new Vector3(x, .15f + y, s * 5.45f), new Vector3(x1, .15f + y, s * 5.45f) }, .025f, 6), rail, Vector3.zero); }
        }
        for (float x = -126; x < 126; x += 6) Go("center", Round(new Vector3(3, .005f, .15f), .001f, 2), white, new Vector3(x, .002f, 0));   // 중앙 점선
        for (float z = -4.4f; z < 4.5f; z += .9f) Go("zebra", Round(new Vector3(4, .005f, .45f), .001f, 2), white, new Vector3(10, .003f, z));   // 횡단보도

        // 건물: 1층은 가게, 위층은 창. 간판과 세로 간판이 붙는다
        var shopTex = Enumerable.Range(0, 16).Select(i => T2($"fascia_{i:00}")).ToArray(); var vert = Enumerable.Range(0, 10).Select(i => T2($"vert_{i:00}")).ToArray(); var posters = Enumerable.Range(0, 6).Select(i => T2($"poster_{i}")).ToArray();
        var inside = Enumerable.Range(0, 4).Select(i => GlowMat("shopin" + i, Tex(256, 128, (u, v) => { float sh = Frac(v * 5) < .1f ? .3f : 1; var c = Color.HSVToRGB(Frac(N(Mathf.Floor(u * 9) + i * 7, Mathf.Floor(v * 5)) * 3), .45f, .85f); return Color.Lerp(new Color(1, .93f, .8f), c, .5f) * sh * (.6f + .4f * N(u * 30, v * 10 + i)); }), .9f)).ToArray();
        int si = 0, vi = 0;
        foreach (int s in new[] { -1, 1 })
        {
            float x = -120;
            while (x < 120)
            {
                float w = Rf(6, 12), floors = srng.Next(3, 9), h = floors * 3.1f + .6f, front = s * 7.6f, depth = 12; var wall = Pick(walls); float cx = x + w / 2;
                var b = Go("building", Round(new Vector3(w - .1f, h, depth), .05f, 2), wall, new Vector3(cx, h / 2, front + s * depth / 2));
                // 1층 가게
                var shopGlass = Go("shopglass", Quad(w - 1, 2.6f), Pick(inside), new Vector3(cx, 1.45f, front + s * .02f), new Vector3(0, s > 0 ? 180 : 0, 0));
                var fasc = Go("fascia", Round(new Vector3(w - .8f, .9f, .12f), .02f, 2), M("fasciaM" + si, Color.white, .35f, shopTex[si % shopTex.Length]), new Vector3(cx, 3.25f, front - s * .06f), new Vector3(0, s > 0 ? 180 : 0, 0)); si++;
                if (srng.NextDouble() < .45) Go("awning", Round(new Vector3(w - 1, .06f, 1.1f), .02f, 2), M("awn" + si % 5, Color.HSVToRGB(Rf(0, 1), .55f, .6f), .3f), new Vector3(cx, 2.85f, front - s * .55f), new Vector3(s * -12, 0, 0));
                if (srng.NextDouble() < .5) Go("poster", Quad(.5f, .7f), M("posterM" + vi % 6, Color.white, .3f, posters[vi % 6]), new Vector3(cx + w / 2 - .6f, 1.4f, front - s * .03f), new Vector3(0, s > 0 ? 180 : 0, 0));
                // 위층 창, 실외기, 세로 간판
                for (int f = 1; f < floors; f++)
                    for (float wx = x + 1.2f; wx < x + w - 1.2f; wx += 2.4f)
                    {
                        var y = f * 3.1f + 1.7f;
                        Go("winframe", Round(new Vector3(1.6f, 1.5f, .08f), .02f, 2), frame, new Vector3(wx + .6f, y, front - s * .01f));
                        Go("window", Quad(1.45f, 1.35f), glass, new Vector3(wx + .6f, y, front - s * .055f), new Vector3(0, s > 0 ? 180 : 0, 0));
                        if (srng.NextDouble() < .12) Go("ac", Round(new Vector3(.8f, .55f, .3f), .03f, 3), M("acM", new Color(.82f, .82f, .8f), .3f), new Vector3(wx + .6f, y - 1.05f, front - s * .2f));
                    }
                if (srng.NextDouble() < .6)
                {
                    var vm = M("vertM" + vi % 10, Color.white, .35f, vert[vi % 10]); vi++; float vh = Mathf.Min(h - 4.5f, 6);
                    var vs = Go("vsign", Round(new Vector3(.16f, vh, .7f), .03f, 2), vm, new Vector3(x + Rf(.5f, w - .5f), 4.3f + vh / 2, front - s * .45f));
                    foreach (var side in new[] { 1, -1 }) { var q = Go("vface", Quad(.66f, vh - .1f), vm, Vector3.zero); q.transform.SetParent(vs.transform, true); q.transform.position = vs.transform.position + Vector3.right * side * .085f; q.transform.rotation = Quaternion.Euler(0, side * 90, 0); }
                }
                x += w;
            }
        }
        // 전봇대와 전선
        var poleTops = new List<Vector3>[2] { new List<Vector3>(), new List<Vector3>() };
        for (int s = 0; s < 2; s++) for (float x = -110 + s * 12; x < 110; x += 26)
        {
            float z = (s == 0 ? -1 : 1) * 5.75f; if (Mathf.Abs(x - 10) < 3) x += 4;
            Go("pole", Lathe(new[] { .19f, 0, .15f, 11.5f, 0f, 11.6f }, 14), conc, new Vector3(x, .15f, z));
            foreach (var y in new[] { 9.6f, 10.6f }) Go("arm", Round(new Vector3(1.6f, .1f, .1f), .02f, 2), conc, new Vector3(x, y, z), new Vector3(0, 90, 0));
            if (srng.NextDouble() < .5) Go("trans", Lathe(new[] { 0f, 0, .32f, 0, .32f, .9f, 0f, .95f }, 14), M("transM", new Color(.6f, .62f, .6f), .4f), new Vector3(x + .05f, 7.6f, z - Mathf.Sign(z) * .45f));
            poleTops[s].Add(new Vector3(x, 0, z));
            if (srng.NextDouble() < .35) Go("lamp", Round(new Vector3(.25f, .12f, 1.4f), .03f, 2), dark, new Vector3(x, 7.2f, z - Mathf.Sign(z) * .7f));
        }
        for (int s = 0; s < 2; s++) for (int i = 1; i < poleTops[s].Count; i++)
            foreach (var (dy, dz) in new[] { (9.6f, -.7f), (9.6f, .7f), (10.6f, -.6f), (10.6f, .6f), (8.4f, 0f) })
            { var a = poleTops[s][i - 1] + new Vector3(0, dy, dz); var b = poleTops[s][i] + new Vector3(0, dy, dz); var wgo = Go("wire", Tube(Sag(a, b, Rf(.35f, .7f)), .009f, 4), wireM, Vector3.zero); wgo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
        for (int i = 0; i < Mathf.Min(poleTops[0].Count, poleTops[1].Count); i += 2)
        { var a = poleTops[0][i] + new Vector3(0, 10.6f, 0); var b = poleTops[1][i] + new Vector3(0, 10.2f, 0); Go("wire", Tube(Sag(a, b, .5f), .01f, 4), wireM, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
        // 신호등, 표지, 자판기
        foreach (int s in new[] { -1, 1 }) { Go("sigpole", Lathe(new[] { .07f, 0, .07f, 4.6f, 0f, 4.7f }, 10), dark, new Vector3(13, .15f, s * 5.3f)); var head = Go("signal", Round(new Vector3(1.2f, .4f, .3f), .05f, 3), dark, new Vector3(12.5f, 4.5f, s * 4.9f)); for (int k = 0; k < 3; k++) Go("light", Disc(.11f), k == 2 ? GlowMat("red", Tex(4, 4, (u, v) => new Color(1, .15f, .1f)), 2.5f) : M("off", new Color(.15f, .15f, .14f), .6f), new Vector3(12.1f + k * .4f, 4.5f, s * 4.9f - s * .16f), new Vector3(s * 90, 0, 0)); }
        Go("roadsign", Quad(2.4f, .6f), M("roadsignM", Color.white, .4f, T2("road_sign")), new Vector3(-30, 5.2f, -5.75f), new Vector3(0, 180, 0));
        Go("stsign", Quad(1.6f, .4f), M("stsignM", Color.white, .4f, T2("station_sign")), new Vector3(16, 2.6f, -5.6f), new Vector3(0, 180, 0));
        var vend = GlowMat("vend", Tex(128, 256, (u, v) => { int col = (int)(u * 6), row = (int)(v * 8); bool can = Frac(u * 6) > .2f && Frac(u * 6) < .8f && Frac(v * 8) > .25f && Frac(v * 8) < .75f && v > .45f && v < .92f; return can ? Color.HSVToRGB(Frac(N(col, row) * 4), .7f, .9f) : v < .35f ? new Color(.15f, .15f, .16f) : new Color(.9f, .92f, .95f); }), .8f);
        foreach (var (x, s) in new[] { (-11f, -1), (-10.1f, -1), (3.5f, 1), (21f, -1) }) { var vm = Go("vending", Round(new Vector3(.9f, 1.83f, .75f), .03f, 3), M("vendBody", new Color(.85f, .1f, .12f), .4f), new Vector3(x, 1.065f, s * 7.15f)); Go("vendFront", Quad(.8f, 1.7f), vend, new Vector3(x, 1.07f, s * 7.15f - s * .38f), new Vector3(0, s > 0 ? 180 : 0, 0)); }
        var green = M("lampgreen", new Color(.12f, .25f, .2f), .45f); var globe = M("globe", new Color(.92f, .93f, .9f), .6f);
        var bark = M("bark", new Color(.3f, .25f, .2f), .1f, null, 1, Bump(128, (u, v) => N(u * 8, v * 40), 6), .8f);
        var leaves = Mat("leaves", Color.white, .05f, 0, T2("leaves")); leaves.SetFloat("_AlphaClip", 1); leaves.EnableKeyword("_ALPHATEST_ON"); leaves.SetFloat("_Cutoff", .5f); leaves.SetFloat("_Cull", 0);
        var leafCore = M("leafcore", new Color(.14f, .24f, .11f), .05f);
        foreach (int s in new[] { -1, 1 })
            for (float x = -100 + (s > 0 ? 7 : 0); x < 100; x += 14)
            {
                if (Mathf.Abs(x - 10) < 4) continue; float z = s * 6.95f;
                if (((int)(x / 14) & 1) == 0)   // 가로등
                {
                    Go("lamppost", Lathe(new[] { .09f, 0, .07f, 5.2f, 0f, 5.25f }, 12), green, new Vector3(x, .15f, z));
                    foreach (var dx in new[] { -.45f, .45f }) { Go("lamparm", Round(new Vector3(.5f, .05f, .05f), .02f, 2), green, new Vector3(x + dx * .5f, 5f, z)); Go("globe", Lathe(new[] { 0f, 0, .14f, .14f, .12f, .27f, 0f, .3f }, 14), globe, new Vector3(x + dx, 4.75f, z)); }
                }
                else   // 가로수
                {
                    Go("trunk", Lathe(new[] { .2f, 0, .15f, 2.6f, .08f, 4.8f, 0f, 5f }, 10), bark, new Vector3(x, .15f, z + s * .05f));
                    var c0 = new Vector3(x, 5.6f + Rf(-.3f, .5f), z - s * .3f); Sphere(leafCore, c0, 3.1f, .8f);
                    for (int n = 0; n < 9; n++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "leaves"; g.transform.position = c0 + new Vector3(Rf(-1.6f, 1.6f), Rf(-.8f, 1.2f), Rf(-1.4f, 1.4f)); g.transform.localScale = Vector3.one * Rf(1.6f, 2.4f); g.transform.rotation = Random.rotation; g.GetComponent<MeshRenderer>().sharedMaterial = leaves; }
                }
            }
        // 남쪽 신호등: 차도 위로 팔을 내고, 파란 도로 표지를 단다
        var signPole = Go("sigarm_pole", Lathe(new[] { .12f, 0, .1f, 6.4f, 0f, 6.5f }, 12), M("sigpoleM", new Color(.55f, .56f, .55f), .4f), new Vector3(14, .15f, -5.6f));
        Go("sigarm", Tube(new[] { new Vector3(14, 6.1f, -5.6f), new Vector3(14, 6.1f, -.8f) }, .07f, 8), M("sigpoleM", Color.white, .4f), Vector3.zero);
        Go("sigbox", Round(new Vector3(.32f, .42f, 1.25f), .05f, 3), dark, new Vector3(13.85f, 5.75f, -2.2f));
        for (int k = 0; k < 3; k++) Go("sigLamp", Disc(.12f), k == 0 ? GlowMat("go", Tex(4, 4, (u, v) => new Color(.1f, 1, .55f)), 2.5f) : M("off", new Color(.15f, .15f, .14f), .6f), new Vector3(13.68f, 5.75f, -2.6f + k * .4f), new Vector3(0, 0, 90));
        Go("bluesign", Quad(2.2f, .55f), M("roadsignM", Color.white, .4f, T2("road_sign")), new Vector3(13.9f, 6.65f, -3.9f), new Vector3(0, 90, 0));
        foreach (var (x, tex) in new[] { (-23f, "speed30"), (-22.2f, "noparking") })   // 기자 자리에서 시야를 가리지 않게 { Go("signpost", Lathe(new[] { .035f, 0, .035f, 2.6f, 0f, 2.62f }, 8), M("sigpoleM", Color.white, .4f), new Vector3(x, .15f, -5.3f)); var sm = Mat("sign_" + tex, Color.white, .4f, 0, T2(tex)); sm.SetFloat("_AlphaClip", 1); sm.EnableKeyword("_ALPHATEST_ON"); sm.SetFloat("_Cutoff", .5f); Go("sign", Quad(.6f, .6f), sm, new Vector3(x, 2.4f, -5.33f), new Vector3(0, 90, 0)); }
        // 동쪽 끝 철교(야마노테선)
        Go("bridge", Round(new Vector3(6, 1.4f, 40), .05f, 2), M("bridgeM", new Color(.42f, .38f, .33f), .3f), new Vector3(62, 6.6f, 0));
        Go("bridgeLine", Round(new Vector3(6.05f, .2f, 40.1f), .02f, 2), M("yamanote", new Color(.35f, .6f, .25f), .4f), new Vector3(62, 6.1f, 0));
        foreach (var z in new[] { -9f, 9f }) Go("pier", Round(new Vector3(2, 6, 1.2f), .05f, 2), conc, new Vector3(62, 3, z));
        // 경찰 버스
        var busM = M("bus", new Color(.82f, .84f, .86f), .5f); var busBlue = M("busBlue", new Color(.12f, .22f, .5f), .5f);
        foreach (var x in new[] { 30f, 43f }) { Go("bus", Round(new Vector3(10.5f, 2.6f, 2.45f), .25f, 4), busM, new Vector3(x, 1.75f, 3.3f)); Go("busStripe", Round(new Vector3(10.52f, .5f, 2.47f), .05f, 3), busBlue, new Vector3(x, 1.4f, 3.3f)); Go("busWin", Round(new Vector3(9.4f, .8f, 2.48f), .04f, 3), glass, new Vector3(x, 2.4f, 3.3f)); foreach (var wx in new[] { -3.6f, 3.6f }) foreach (var wz in new[] { -1.1f, 1.1f }) Go("wheel", Lathe(new[] { 0f, -.15f, .5f, -.15f, .5f, .15f, 0f, .15f }, 16), dark, new Vector3(x + wx, .5f, 3.3f + wz), new Vector3(90, 0, 0)); }
        // 하늘과 빛
        // 흐린 여름 오후: 하얀 하늘, 옅은 그림자, 습한 안개
        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "sky" }; sky.SetFloat("_SunSize", 0); sky.SetFloat("_AtmosphereThickness", .55f); sky.SetColor("_SkyTint", new Color(.86f, .87f, .88f)); sky.SetColor("_GroundColor", new Color(.75f, .75f, .74f)); sky.SetFloat("_Exposure", 2.1f); mats["sky"] = sky; RenderSettings.skybox = sky;
        var sunL = Lt("sun", LightType.Directional, Vector3.zero, new Vector3(62, -40, 0)); sunL.intensity = 1.15f; sunL.color = new Color(1, .98f, .95f); sunL.shadowStrength = .42f; RenderSettings.sun = sunL;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.92f, .94f, .97f); RenderSettings.ambientEquatorColor = new Color(.78f, .77f, .75f); RenderSettings.ambientGroundColor = new Color(.42f, .4f, .38f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 22; RenderSettings.fogEndDistance = 170; RenderSettings.fogColor = new Color(.86f, .87f, .88f);
        var probe = new GameObject("probe").AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake; probe.size = new Vector3(80, 30, 20); probe.transform.position = new Vector3(0, 4, 0); probe.resolution = 128;
    }

    /// 행진, 맞불 시위, 경찰, 구경꾼, 행인
    static (Walker heckler, Walker officer) BuildCrowd()
    {
        var M10 = new[] { "m_ueno", "m_ishii", "m_okada", "m_kudo", "m_fujii", "m_sato", "m_noda", "m_hara", "m_kimura", "m_mori" };
        var C7 = new[] { "c_aoki", "c_saito", "c_kato", "c_inoue", "c_yoshida", "c_shimizu", "c_ota" }; var P4 = new[] { "p_takagi", "p_yamada", "p_ono", "p_endo" };
        var used = new Dictionary<string, int>(); int Copy(string id) { used.TryGetValue(id, out var n); used[id] = n + 1; return n; }
        var poleM = M("flagpole", new Color(.75f, .72f, .65f), .4f); var flagM = M("flagjp", Color.white, .2f, T2("flag_jp")); flagM.SetFloat("_Cull", 0); var flagR = M("flagrs", Color.white, .2f, T2("flag_rs")); flagR.SetFloat("_Cull", 0);
        var stick = M("stick", new Color(.62f, .5f, .34f), .3f);
        var marchPath = new[] { new Vector3(-150, 0, 0), new Vector3(150, 0, 0) };
        Walker heckler = null, officer = null;
        // 행진: 6열, 어깨가 닿을 만큼 붙어 걷는다. 절반 넘게 깃발을 든다
        float[] lanes = { -4.25f, -3.62f, -2.99f, -2.36f, -1.73f, -1.1f }; int rows = 26, k = 0; const float front = 134, gap = .88f;   // 선두가 기자 가까이에서 출발한다(처음 기다림이 길었다)
        for (int r = 0; r < rows; r++) for (int l = 0; l < lanes.Length; l++)
        {
            if (r == 0 && (l == 0 || l == lanes.Length - 1)) continue;
            var id = M10[(r * 3 + l * 7 + r / 3) % M10.Length]; var w = Body(id, Vector3.zero, 90, Walker.Role.March, Copy(id));
            w.march = true; w.path = marchPath.Select(p => p + Vector3.forward * (lanes[l] + Rf(-.1f, .1f))).ToArray(); w.offset = front - r * gap + Rf(-.15f, .15f); Wear(w, "", srng.NextDouble() < .08);
            w.upper = Female(id) ? Cl("f_cheer_01", "f_cheer_02", "f_cheer_04", "f_gestic_talk_angry_01", "f_gestic_talk_excited_01") : Cl("m_cheer_01", "m_cheer_02", "m_cheer_03", "m_cheer_04", "m_gestic_talk_angry_01", "m_gestic_talk_angry_02", "m_gestic_talk_excited_01", "m_gestic_talk_excited_02");
            double roll = srng.NextDouble();
            if (roll < .55) { w.prop = Flag(poleM, srng.NextDouble() < .6 ? flagR : flagM); w.gripR = new Vector3(0, .42f, 0); w.gripL = new Vector3(0, .1f, 0); }
            else if (roll < .7) { w.prop = Placard(M("plm" + k % 4, Color.white, .2f, T2($"placard_march_{k % 4}")), stick); w.raise = true; w.gripR = new Vector3(.12f, -.12f, -.02f); w.gripL = new Vector3(-.12f, -.12f, -.02f); }
            if (r == 1 && l == 0) { heckler = w;   // 맨 앞줄 가장자리: 나올 때 앞에 아무도 없다
                if (w.prop) { Object.DestroyImmediate(w.prop.gameObject); w.prop = null; } w.scene = Cl("m_idle_neutral_03", "m_gestic_talk_angry_01", "m_gestic_talk_angry_02", "m_gestic_listen_deny_01", "m_idle_neutral_02");
                var hand = w.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
                if (hand != null) { var ph = Go("phone", Round(new Vector3(.072f, .148f, .009f), .006f, 3), M("phoneM", new Color(.05f, .05f, .06f), .8f), hand.position); ph.transform.SetParent(hand, true); ph.transform.localPosition += hand.InverseTransformVector(Vector3.down * .04f); ph.SetActive(false); w.phone = ph.transform; } }
            k++;
        }
        // 경찰: 대열 양옆을 따라 걷는다(노란 조끼), 북쪽 인도 앞에는 기동대가 늘어선다
        for (int i = 0; i < 26; i++)
        {
            bool south = i < 16; var id = P4[i % 4]; var w = Body(id, Vector3.zero, 90, Walker.Role.Escort, Copy(id)); w.march = true;
            w.path = marchPath.Select(p => p + Vector3.forward * ((south ? -4.85f : -.45f) + Rf(-.08f, .08f))).ToArray(); w.offset = front + 1.5f - (south ? i : i - 16) * (south ? 1.55f : 2.6f) + Rf(-.3f, .3f);
            w.stand = Cl("m_idle_neutral_01", "m_idle_neutral_03"); w.upper = Cl("m_moderate_01", "m_moderate_02", "m_wave_01"); Vest(w); if (i == 4) officer = w;
        }
        for (float x = -30; x < 16; x += Rf(1.1f, 1.6f)) { var id = P4[srng.Next(4)]; var w = Body(id, new Vector3(x, .15f, 5.25f), 180, Walker.Role.Police, Copy(id)); w.lookAt = new Vector3(x, 0, -3); w.stand = Cl("m_idle_neutral_01", "m_idle_neutral_03", "m_idle_waiting_01"); w.temper = .1f; Vest(w); }
        bool Blocked(float x, float z)
        {
            float s = Mathf.Sign(z), az = Mathf.Abs(z);
            if (az > 6.85f) return true;                                                        // 건물 벽
            foreach (var (vx, vs) in new[] { (-11f, -1), (-10.1f, -1), (3.5f, 1), (21f, -1) }) if (vs == s && Mathf.Abs(x - vx) < .8f && az > 6.55f) return true;   // 자판기
            float ox = s < 0 ? 0 : 7; if (az > 6.45f && Mathf.Abs(Mathf.Repeat(x + 100 - ox + .7f, 14) - .7f) < .7f) return true;   // 가로등·가로수
            float px = s < 0 ? -110 : -98; if (az < 6.3f && Mathf.Abs(Mathf.Repeat(x - px + .6f, 26) - .6f) < .6f) return true;     // 전봇대
            return false;
        }
        // 맞불 시위: 북쪽 인도에 두세 겹, 경찰과 가드레일 뒤
        int cp = 0;
        for (float x = -32; x < 18; x += Rf(.55f, .95f))
        {
            float cz = Rf(5.85f, 6.8f); if (Blocked(x, cz)) continue; var id = C7[cp++ % C7.Length]; var w = Body(id, new Vector3(x, .15f, cz), 180 + Rf(-25, 25), Walker.Role.Counter, Copy(id)); w.lookAt = new Vector3(x + Rf(-4, 4), 0, -2);
            w.stand = Female(id) ? Cl("f_idle_neutral_01", "f_idle_breathe_01", "f_idle_look_around_01") : Cl("m_idle_neutral_02", "m_idle_neutral_05", "m_idle_breathe_01");
            w.upper = Female(id) ? Cl("f_cheer_01", "f_cheer_03", "f_claphands_01", "f_gestic_talk_angry_01") : Cl("m_cheer_01", "m_cheer_05", "m_claphands_01", "m_claphands_02", "m_gestic_talk_angry_01");
            Wear(w, "", srng.NextDouble() < .08);
            if (srng.NextDouble() < .4) { w.prop = Placard(M("pcm" + cp % 4, Color.white, .2f, T2($"placard_counter_{cp % 4}")), stick); w.raise = true; w.gripR = new Vector3(.12f, -.12f, -.02f); w.gripL = new Vector3(-.12f, -.12f, -.02f); }
        }
        // 기자 쪽 인도: 구경꾼과 맞불 시위대가 붙어 서서 차도를 본다. 기자 자리(x -12~-1, 가드레일 쪽)만 비운다
        var near = C7.Concat(new[] { "m_hara", "m_kudo", "m_sato", "m_noda" }).ToArray(); int ni = 0;
        for (float x = -34; x < 14; x += Rf(.5f, .9f))
        {
            float z = Rf(-6.8f, -5.75f); if (x > -12.6f && x < -.4f && z > -6.4f) z = Rf(-6.8f, -6.5f); if (Blocked(x, z)) continue;
            var id = near[ni++ % near.Length]; bool snap = srng.NextDouble() < .3;
            var w = Body(id, new Vector3(x, .15f, z), Rf(-30, 30) + (x < -3 ? -25 : 25), snap ? Walker.Role.Bystander : Walker.Role.Counter, Copy(id)); w.lookAt = new Vector3(x - 4, 0, -2);
            w.stand = snap ? (Female(id) ? Cl("f_take_picture", "f_cell_phone_textmessage", "f_idle_look_around_01") : Cl("m_take_picture", "m_cell_phone_textmessage", "m_idle_look_around_02"))
                           : (Female(id) ? Cl("f_idle_neutral_01", "f_idle_breathe_01", "f_idle_look_around_01") : Cl("m_idle_neutral_02", "m_idle_breathe_01", "m_idle_look_around_01"));
            if (!snap) w.upper = Female(id) ? Cl("f_cheer_01", "f_claphands_01") : Cl("m_cheer_05", "m_claphands_01", "m_gestic_talk_angry_01");
            Wear(w, "", srng.NextDouble() < .08);
        }
        // 행인은 두지 않는다: 인도가 구경꾼으로 차 있어 그 사이를 뚫고 지나갔다
        return (heckler, officer);
    }

    [MenuItem("Tokyo/신오쿠보 장면 만들기")]
    public static void BuildStreetScene()
    {
        srng = new System.Random(2013);
        CrowdImport();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); mats.Clear(); vestMeshes.Clear(); vestMat = null;
        BuildStreet();
        var (heckler, officer) = BuildCrowd();
        var camGo = new GameObject("cam"); camGo.tag = "MainCamera"; var c = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>(); c.fieldOfView = 62; c.nearClipPlane = .05f; c.farClipPlane = 400; c.allowHDR = true;
        var cd = camGo.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.renderShadows = true;
        var v = new GameObject("vol").AddComponent<Volume>(); v.isGlobal = true; var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        prof.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES; var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.value = .3f; ca.contrast.value = 4; ca.saturation.value = -14; ca.colorFilter.value = new Color(.99f, .99f, 1);
        var bl = prof.Add<Bloom>(true); bl.intensity.value = .25f; bl.threshold.value = 1.2f; var vg = prof.Add<Vignette>(true); vg.intensity.value = .2f; var fg = prof.Add<FilmGrain>(true); fg.intensity.value = .12f;
        var ui = new GameObject("Reporter"); ui.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Resources/UI/Panel.asset");
        var rep = ui.AddComponent<Reporter>(); rep.cam = c; rep.heckler = heckler; rep.officer = officer;
        // 군중 키를 재서 기자 눈높이를 맞춘다
        var head = heckler.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head); rep.scale = 1; rep.eye = head != null ? head.position.y + .1f : 1.6f;
        Debug.Log($"STREET people {Object.FindObjectsByType<Walker>(FindObjectsSortMode.None).Length} headY {head?.position.y:F2} scale {rep.scale:F2}");
        if (!AssetDatabase.IsValidFolder(StreetSet)) AssetDatabase.CreateFolder("Assets/Settings", "Street3D");
        AssetDatabase.DeleteAsset(StreetSet + "/Street.asset"); AssetDatabase.DeleteAsset(StreetSet + "/StreetLook.asset");
        var store = ScriptableObject.CreateInstance<SceneStore>(); AssetDatabase.CreateAsset(store, StreetSet + "/Street.asset"); var seen = new HashSet<Object>();
        void Keep(Object o) { if (o == null || EditorUtility.IsPersistent(o) || !seen.Add(o)) return; if (string.IsNullOrEmpty(o.name)) o.name = o.GetType().Name; AssetDatabase.AddObjectToAsset(o, store); }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        { var mf = r.GetComponent<MeshFilter>(); if (mf) Keep(mf.sharedMesh); if (r is SkinnedMeshRenderer sk) Keep(sk.sharedMesh); foreach (var m in r.sharedMaterials) { if (m == null) continue; foreach (var n in m.GetTexturePropertyNames()) Keep(m.GetTexture(n)); Keep(m); } }
        Keep(sky);
        AssetDatabase.CreateAsset(prof, StreetSet + "/StreetLook.asset"); foreach (var comp in prof.components) { comp.name = comp.GetType().Name; AssetDatabase.AddObjectToAsset(comp, prof); } v.sharedProfile = prof;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), StreetScenePath);
    }
    static Material sky => mats.TryGetValue("sky", out var m) ? m : null;
}
