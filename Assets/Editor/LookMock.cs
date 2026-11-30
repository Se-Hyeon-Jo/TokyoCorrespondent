using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Moves;

/// 3D 찻집을 코드로 만들고 분위기별 시안을 그림으로 저장한다. 게임에는 들어가지 않는다.
public static partial class LookMock
{
    const int W = 1920, H = 1080;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static System.Random rng;

    [MenuItem("Tokyo/분위기 시안 뽑기")]
    public static void Run()
    {
        var oldDefault = GraphicsSettings.defaultRenderPipeline;
        var oldQ = QualitySettings.renderPipeline;
        try
        {
            SetupPipeline();
            System.IO.Directory.CreateDirectory("Mock");
            ImportSettings();
            Film26();
        }
        finally
        {
            GraphicsSettings.defaultRenderPipeline = oldDefault;
            QualitySettings.renderPipeline = oldQ;
        }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    // ---------- 인물 ----------
    const string RB = "Assets/ThirdParty/Rocketbox/";
    static void ImportSettings()
    {
        {
            var hi = (TextureImporter)AssetImporter.GetAtPath("Assets/Mock/m008_hair.png");
            if (hi.textureCompression != TextureImporterCompression.Uncompressed) { hi.alphaSource = TextureImporterAlphaSource.FromInput; hi.alphaIsTransparency = true; hi.mipMapsPreserveCoverage = true; hi.alphaTestReferenceValue = .35f; hi.textureCompression = TextureImporterCompression.Uncompressed; hi.SaveAndReimport(); }
        }
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { RB + "Avatars" }))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
            bool n = ti.assetPath.Contains("_normal"), spec = ti.assetPath.Contains("_specular");
            var want = n ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType == want && ti.maxTextureSize == 2048 && ti.sRGBTexture == !(n || spec)) continue;
            ti.textureType = want; ti.sRGBTexture = !(n || spec); ti.maxTextureSize = 2048; ti.alphaIsTransparency = ti.assetPath.Contains("opacity");
            ti.SaveAndReimport();
        }
    }
    static Texture2D T(string dir, string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Textures/" + n + ".tga");

    public static Actor Person(string id, string tex, Vector3 pos, float yaw)
    {
        string dir = RB + "Avatars/Professions/" + id;
        var go = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/Export/" + id + "_facial.fbx"));
        go.name = id;
        var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.updateWhenOffscreen = true;
        var list = smr.sharedMaterials;
        for (int i = 0; i < list.Length; i++)
        {
            bool body = list[i].name.Contains("body"), op = list[i].name.Contains("opacity");
            string part = op ? "opacity" : body ? "body" : "head";
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", T(dir, tex + "_" + part + "_color"));
            var bump = T(dir, tex + "_" + part + "_normal");
            if (bump) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", 1); }
            m.SetFloat("_Smoothness", body ? .18f : op ? .2f : .17f);
            var spec = op ? null : T(dir, tex + "_" + part + "_specular");
            if (spec) { m.SetFloat("_WorkflowMode", 0); m.EnableKeyword("_SPECULAR_SETUP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetTexture("_SpecGlossMap", spec); m.SetFloat("_Smoothness", body ? .2f : .32f); m.SetFloat("_EnvironmentReflections", body ? 1 : 0); if (!body) m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
            if (op) { m.SetColor("_BaseColor", new Color(.9f, .88f, .86f)); m.SetFloat("_Smoothness", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); m.SetFloat("_EnvironmentReflections", 0); }
            if (op) { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", .35f); m.SetFloat("_Cull", 0); m.renderQueue = 2450; }
            if (op)
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mock/" + tex + "_hair.png")); m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP");
                m.SetFloat("_AlphaToMask", 1); m.SetOverrideTag("RenderType", "TransparentCutout"); UnityEditor.BaseShaderGUI.SetupMaterialBlendMode(m); m.SetFloat("_Cull", 0);
                Debug.Log("MOCK hair " + m.GetTexture("_BaseMap") + " kw " + string.Join(",", m.shaderKeywords) + " q " + m.renderQueue);
            }
            list[i] = m;
        }
        smr.sharedMaterials = list;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var a = go.AddComponent<Actor>();
        a.Init();
        return a;
    }
    static AnimationClip Clip(string n)
    {
        foreach (var g in AssetDatabase.FindAssets(n, new[] { RB + "Animations" }))
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                if (o is AnimationClip c && !c.name.StartsWith("__")) return c;
        throw new Exception("clip " + n);
    }

    // ---------- 동작 영상 ----------
    static readonly string[] Idle = { "m_sit_table_idle_neutral_01" };
    const float EarY = .008f, EarZ = -.084f;   // 눈 기준 귀 윗부분
    static Transform Glasses(Actor a)
    {
        var smr = a.GetComponentInChildren<SkinnedMeshRenderer>(); var bm = new Mesh(); smr.BakeMesh(bm, true);
        var mx = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, smr.transform.lossyScale); var vs = bm.vertices; for (int i = 0; i < vs.Length; i++) vs[i] = mx.MultiplyPoint3x4(vs[i]);
        return Glasses(a.Bone("Head"), a.Bone("LEye").position, a.Bone("REye").position, a.FaceForward, a.FaceUp, vs, EarY, EarZ);
    }
    static Transform Glasses(Transform h, Vector3 lEye, Vector3 rEye, Vector3 f, Vector3 u, Vector3[] vs, float earY0, float earZ0)
    {
        Vector3 right = Vector3.Cross(u, f).normalized, mid = (lEye + rEye) / 2; var mx = Matrix4x4.identity;
        float bridge = 0, brow = 0, cheek = 0, earW = 0;
        foreach (var v0 in vs)
        {
            var d = mx.MultiplyPoint3x4(v0) - mid; float x = Mathf.Abs(Vector3.Dot(d, right)), y = Vector3.Dot(d, u), z = Vector3.Dot(d, f);
            if (z > .1f || z < -.14f) continue;
            if (x < .007f && Mathf.Abs(y) < .008f) bridge = Mathf.Max(bridge, z);
            if (x > .012f && x < .05f && y > .006f && y < .024f) brow = Mathf.Max(brow, z);
            if (x > .012f && x < .05f && y > -.026f && y < -.008f) cheek = Mathf.Max(cheek, z);
            if (z < -.05f && z > -.1f && Mathf.Abs(y) < .02f) earW = Mathf.Max(earW, x);
        }
        // 옆머리 폭과 귀 위치. 귀는 옆머리보다 갑자기 튀어나온 곳이다
        float Side(float z0, float y0)
        {
            float w = 0; foreach (var v0 in vs) { var d = mx.MultiplyPoint3x4(v0) - mid; float x = Mathf.Abs(Vector3.Dot(d, right)), y = Vector3.Dot(d, u), z = Vector3.Dot(d, f); if (Mathf.Abs(z - z0) < .011f && Mathf.Abs(y - y0) < .012f) w = Mathf.Max(w, x); }
            return w;
        }
        for (float zz = -.02f; zz > -.14f; zz -= .012f) Debug.Log("MOCK ear z " + zz.ToString("F3") + " y+.03 " + Side(zz, .03f).ToString("F3") + " y+.01 " + Side(zz, .01f).ToString("F3") + " y-.01 " + Side(zz, -.01f).ToString("F3") + " y-.03 " + Side(zz, -.03f).ToString("F3"));
        float front = bridge + .0006f, half = Mathf.Abs(Vector3.Dot(rEye - lEye, right)) / 2 + .001f, headW = Mathf.Max(earW - .012f, .062f);
        Debug.Log("MOCK glasses bridge " + bridge + " brow " + brow + " cheek " + cheek + " ear " + earW + " half " + half);
        var root = new GameObject("glasses").transform;
        root.SetPositionAndRotation(mid + f * front - u * .0055f, Quaternion.LookRotation(Quaternion.AngleAxis(6, right) * f, Quaternion.AngleAxis(6, right) * u));
        var black = Mat("horn", new Color(.014f, .011f, .009f), .7f);
        for (int s = -1; s <= 1; s += 2)
        {
            var ring = Go("ring", RingMesh(.0212f, .0146f, .0019f), black, Vector3.zero); ring.transform.SetParent(root, false); ring.transform.localPosition = new Vector3(s * half, 0, 0); ring.transform.localRotation = Quaternion.Euler(0, s * 9f, 0);
            float ey = earY0, ez = earZ0;
            Vector3 L(float z, float y, float add) => new Vector3(s * (Mathf.Max(Side(z, y), Side(z + .006f, y)) + add), y + .0085f, z - front);
            Vector3 p0 = new Vector3(s * (half + .0222f), .0105f, -.0035f), pm = L(-.028f, Mathf.Lerp(.002f, ey + .003f, .33f), .0024f), pn = L(-.056f, Mathf.Lerp(.002f, ey + .003f, .66f), .0024f), p1 = L(ez, ey + .003f, .0012f);
            p1.x = s * Mathf.Min(Mathf.Abs(p1.x), Mathf.Abs(pn.x) + .0025f);   // 귓바퀴 바깥이 아니라 머리와 귀 사이를 지난다
            Vector3 p2 = p1 + new Vector3(-s * .003f, -.006f, -.012f), p3 = p2 + new Vector3(-s * .004f, -.024f, -.007f);
            foreach (var (q0, q1) in new[] { (p0, pm), (pm, pn), (pn, p1), (p1, p2), (p2, p3) })
            { var tmp = Go("temple", Round(new Vector3(.0026f, .0042f, (q1 - q0).magnitude + .002f), .0012f, 3), black, Vector3.zero); tmp.transform.SetParent(root, false); tmp.transform.localPosition = (q0 + q1) / 2; tmp.transform.localRotation = Quaternion.LookRotation(q1 - q0); }
        }
        var br = Go("bridge", Round(new Vector3(half * 2 - .043f, .0034f, .0034f), .0015f, 3), black, Vector3.zero); br.transform.SetParent(root, false); br.transform.localPosition = new Vector3(0, .004f, .0008f);
        foreach (int s in new[] { -1, 1 }) { var pad = Go("pad", Round(new Vector3(.002f, .007f, .004f), .001f, 3), black, Vector3.zero); pad.transform.SetParent(root, false); pad.transform.localPosition = new Vector3(s * (half - .0225f), -.004f, -.0035f); pad.transform.localRotation = Quaternion.Euler(0, s * 28, s * 12); }
        root.SetParent(h, true);
        return root;
    }
    static Mesh RingMesh(float rx, float ry, float th)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int a = 48, b = 8;
        for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++)
        {
            float x = i * Mathf.PI * 2 / a, y = j * Mathf.PI * 2 / b; float cx = Mathf.Cos(x), cy = Mathf.Sin(x);
            var c = new Vector3(Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), .62f) * rx, Mathf.Sign(cy) * Mathf.Pow(Mathf.Abs(cy), .62f) * ry, 0);
            float thick = cy > .3f ? th * 1.35f : th;
            v.Add(c + c.normalized * (Mathf.Cos(y) * thick) + Vector3.forward * (Mathf.Sin(y) * thick)); uv.Add(Vector2.zero);
        }
        for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { int k = i * (b + 1) + j; t.AddRange(new[] { k, k + 1, k + b + 1, k + 1, k + b + 2, k + b + 1 }); }
        return Make(v, uv, t);
    }

    static void Film26()
    {
        Build(false); Night();
        FaceLights();
        // 붙박이 소파 대신 의자처럼 등받이를 낮춘다
        var a = Person("Business_Male_02", "m008", Vector3.zero, 180); a.GetComponentInChildren<SkinnedMeshRenderer>().enabled = false; var pup = Pup("kawaguchi", a, 1.09f);
        var idle = Clip("m_sit_table_idle_neutral_01"); var nerv = Clip("m_sit_table_idle_nervous_01"); var up = Clip("m_sit_stand_up_table_left"); var walk = Clip("m_walk_neutral");
        idle.SampleAnimation(a.gameObject, 3);
        var seat = new Vector3(.05f, 0, .9f) - new Vector3(a.Bone("Pelvis").position.x, 0, a.Bone("Pelvis").position.z);
        a.transform.position = seat;
        var glassMat = mats["glass"]; glassMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); glassMat.SetFloat("_SpecularHighlights", 0);
        a.LookAt(new Vector3(-.1f, 1.3f, -1.2f), .5f, a.FaceForward); pup.Sync(1, 0); var glasses = Wear(pup); var gl0 = glasses.localPosition; var gr0 = glasses.localRotation;

        // 앞사람 컵: 물리 대상
        GameObject cup = null; float best = 9;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "cup") { float d = Mathf.Abs(r.transform.position.z - .48f); if (d < best) { best = d; cup = r.gameObject; } }
        var cupHome = new Vector3(.24f, .76f, .44f); cup.transform.position = cupHome; cup.transform.rotation = CupYaw;
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "saucer" && r.transform.position.z > .4f) r.transform.position = new Vector3(.24f, .753f, .44f);
        var coffeeIn = cup.transform.Find("coffee").gameObject;
        var tcol = GameObject.Find("table").AddComponent<BoxCollider>(); GameObject.Find("floor").AddComponent<BoxCollider>();
        var slick = new PhysicsMaterial { bounciness = .22f, dynamicFriction = .28f, staticFriction = .3f, bounceCombine = PhysicsMaterialCombine.Maximum }; tcol.sharedMaterial = slick;
        Rigidbody rb = null, chairRb = null;
        foreach (var n in new[] { "wall", "under" }) foreach (var r0 in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r0.name == n) r0.gameObject.AddComponent<BoxCollider>();
        var liquid = Mat("liquid", new Color(.12f, .05f, .02f), .82f);
        var dropsL = new List<(Transform t, Vector3 v)>(); Transform pool = null; float poolR = 0; float spilled = -1;
        Physics.simulationMode = SimulationMode.Script;

        const int FW = 1280, FH = 720, FPS = 24;
        var rt = new RenderTexture(FW, FH, 32, RenderTextureFormat.ARGB32); var tex = new Texture2D(FW, FH, TextureFormat.RGBA32, false);
        cam.targetTexture = rt;
        vol.profile.TryGet<DepthOfField>(out var dof);
        foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) p.RenderProbe();

        // 장면 시각표(초)
        const float T1 = 4.5f, T2 = 9f, T3 = 15f, T4 = 20f, T5 = 26.5f, END = 30.8f;
        float cupHold = 0; Vector3 handPrev = Vector3.zero;
        string[] shotAt = { "1.8", "7.3", "11.6", "17.6", "22.7", "24.2", "27.2", "27.6", "28.0", "28.3", "28.7", "30.0" };
        int shotI = 0;
        var attr = new UnityEditor.Media.VideoTrackAttributes { frameRate = new UnityEditor.Media.MediaRational(FPS), width = FW, height = FH, includeAlpha = false, bitRateMode = VideoBitrateMode.High };
        using (var enc = new UnityEditor.Media.MediaEncoder("Mock/acting.mp4", attr))
        for (int fr = 0; fr < END * FPS; fr++)
        {
            float t = fr / (float)FPS, dt = 1f / FPS;
            glasses.localPosition = gl0; glasses.localRotation = gr0;
            idle.SampleAnimation(a.gameObject, 3 + t * .8f); a.transform.position = seat; a.transform.rotation = Quaternion.Euler(0, 180, 0);
            var pIdle = Grab(a);
            float nw = Mathf.Max(Bell(T4 + .4f, T4 + 2f, T5 - .5f, T5, t), 0);
            if (nw > 0) { nerv.SampleAnimation(a.gameObject, 5 + t * .9f); var pn = Grab(a); Mix(pIdle, pn, nw * .8f); pIdle = Grab(a); }
            // 의자를 밀치고 일어나, 돌아서 문으로 걸어 나간다
            float st = t - T5 - .5f; const float upEnd = 2.5f, upSpeed = 2.0f;
            if (st > 0)
            {
                float ut = Mathf.Min(st * upSpeed, upEnd);
                up.SampleAnimation(a.gameObject, ut); a.transform.SetPositionAndRotation(seat, Quaternion.Euler(0, 180, 0));
                var pu = Grab(a); Mix(pIdle, pu, S(0, .3f, st));
                float wt = st - (upEnd / upSpeed - .28f);
                if (wt > 0)
                {
                    var bip = a.Bones["Bip01"];
                    up.SampleAnimation(a.gameObject, upEnd); a.transform.SetPositionAndRotation(seat, Quaternion.Euler(0, 180, 0)); Vector3 endPos = bip.position;
                    up.SampleAnimation(a.gameObject, ut); a.transform.SetPositionAndRotation(seat, Quaternion.Euler(0, 180, 0));
                    var from = Grab(a); Vector3 fp = bip.position; Quaternion fq = bip.rotation;
                    float yaw = 90 + 18 * S(.2f, 1.4f, wt), cyc = wt * 1.12f, loops = Mathf.Floor(cyc / walk.length);
                    walk.SampleAnimation(a.gameObject, cyc - loops * walk.length);
                    var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    a.transform.SetPositionAndRotation(new Vector3(endPos.x, 0, endPos.z) + dir * (1.5f * loops), Quaternion.Euler(0, yaw, 0));
                    var to = Grab(a); Vector3 tp = bip.position; Quaternion tq = bip.rotation;
                    float k = S(0, .34f, wt); Mix(from, to, k);
                    bip.position = Vector3.Lerp(fp, tp, k); bip.rotation = Quaternion.Slerp(fq, tq, k);
                }
                if (chairRb == null && st > .38f)
                {
                    chairRb = chair.AddComponent<Rigidbody>(); chairRb.mass = 5; chairRb.centerOfMass = new Vector3(0, .42f, .04f);
                    chairRb.AddForceAtPosition(new Vector3(-1.5f, 1.5f, 12.5f), chair.transform.TransformPoint(new Vector3(0, .82f, .2f)), ForceMode.Impulse);
                }
            }

            // ---- 표정 ----
            a.ClearFace();
            float blinkT = (t * .37f + Mathf.Sin(t * .7f) * .12f) % 1; float rate = t > T4 && t < T5 ? (t * 1.4f) % 1 : blinkT;
            a.Face("EyeBlink", rate < .05f ? 1 : 0);
            bool speak = (t > .6f && t < 3.6f) || (t > T1 + .2f && t < T1 + 1.6f) || (t > T2 + 4.4f && t < T2 + 5.7f) || (t > T3 + 2.6f && t < T3 + 4.4f) || (t > T4 + .6f && t < T4 + 2.4f) || (t > T5 && t < T5 + 1.1f);
            if (speak)
            {
                float k = Mathf.Abs(Mathf.Sin(t * 13.1f)) * Mathf.PerlinNoise(t * 5, 1) * 1.5f;
                a.Face("JawOpen", Mathf.Clamp01(k * .42f)); a.Face("MouthFunnel", Mathf.Clamp01(Mathf.PerlinNoise(t * 7, 8) * .45f * k)); a.Face("MouthStretch", Mathf.PerlinNoise(t * 6, 4) * .25f);
            }
            float worry = Mathf.Max(Bell(T1 + 1.2f, T1 + 1.8f, T2 - .4f, T2, t), Bell(T4, T4 + .6f, T5 - .4f, T5, t)), anger = S(T5 - .2f, T5 + .3f, t), evade = Bell(T3 + .3f, T3 + .8f, T4 - .8f, T4 - .2f, t);
            a.Face("BrowInnerUp", Mathf.Max(worry * .9f, .12f * (1 - anger))); float lips = speak ? 0 : 1; a.Face("MouthPress", (worry * .5f + evade * .4f) * lips); a.Face("MouthFrown", (worry * .3f + anger * .7f) * Mathf.Max(lips, .25f));
            a.Face("BrowDown", anger); a.Face("NoseSneer", anger * .55f); a.Face("EyeSquint", anger * .45f + evade * .25f); a.Face("EyeWide", Bell(T4 + 2.95f, T4 + 3.1f, T4 + 4.2f, T4 + 4.8f, t) * .9f);
            float stress = Bell(T4, T4 + 1, T5 - 1, T5, t); a.Face("JawForward", anger * .3f);
            // ---- 시선 ----
            float ex = 0, ey = 0, hx = 0; 
            if (t > T3) { ex = -evade * .85f; hx = evade; }
            if (t > T2 && t < T3) ey = -Bell(T2 + .6f, T2 + 1, T2 + 4, T2 + 4.4f, t) * .6f;
            ey += -worry * .25f; a.Eyes(ex + Mathf.PerlinNoise(t * 1.3f, 3) * .12f - .06f, ey);
            if (st < 0)
            {
                var head = a.Bone("Head"); Vector3 tgt = Vector3.Lerp(cam.transform.position, new Vector3(-3f, 1.35f, .6f), hx * .9f);
                a.LookAt(tgt, .35f + hx * .35f, a.FaceForward);
                if (worry > 0) head.rotation = Quaternion.AngleAxis(worry * 7, a.transform.right) * head.rotation;
            }
            // ---- 안경을 고쳐 쓴다 ----
            float gw = Bell(T1 + 1.7f, T1 + 2.4f, T1 + 3.2f, T1 + 3.9f, t);
            if (gw > 0)
            {
                Vector3 f = a.FaceForward, u = a.FaceUp;
                HoldGlasses(a, glasses, gw);
                float push = Bell(T1 + 2.35f, T1 + 2.6f, T1 + 2.9f, T1 + 3.2f, t); glasses.position += u * (.0055f * push) - f * (.003f * push);
            }
            // ---- 찻잔을 들었다가 마시지 않고 내려놓는다 ----
            float cr = Bell(T2 + .3f, T2 + 1.1f, T2 + 4.2f, T2 + 5f, t), lift = Bell(T2 + 1.2f, T2 + 2.2f, T2 + 2.9f, T2 + 3.8f, t);
            if (cr > 0 && st < 0) a.Pinch("R", new Vector3(-.08f, .768f, .42f), new Vector3(-.7f, -1, .2f), new Vector3(.75f, -.12f, -.65f), new Vector3(.4f, .5f, -.2f), .25f, cr, "R Hand");
            // ---- 컵을 떨군다 ----
            if (t > T4 && st < 0) a.Pinch("R", new Vector3(-.1f, .768f, .4f), new Vector3(-.7f, -1, .2f), new Vector3(.7f, -.12f, -.7f), new Vector3(.4f, .5f, -.2f), .3f + .25f * S(T4 + 2.6f, T4 + 3.2f, t), Bell(T4 + .2f, T4 + 1f, T5 - .5f, T5, t), "R Hand");
            float cr2 = Bell(T4 + .9f, T4 + 1.7f, T5 - .1f, T5 + .4f, t), lift2 = S(T4 + 1.8f, T4 + 2.8f, t);
            Vector3 cupPos = cupHome;
            if (t < T4) cupPos += new Vector3(-.03f, .2f, .12f) * lift;
            else if (t < T4 + 2.95f) { cupPos += new Vector3(-.03f, .13f, .06f) * lift2; float sh = S(T4 + 1.6f, T4 + 2.7f, t) * .006f; cupPos += new Vector3(Mathf.Sin(t * 61), Mathf.Sin(t * 73 + 1), Mathf.Sin(t * 53 + 2)) * sh; }
            float hw = Mathf.Max(cr, cr2);
            if (hw > 0 && st < 0)
            {
                HoldCup(a, rb == null ? cupPos : cupHome + new Vector3(-.03f, .13f, .06f) + new Vector3(.03f, .1f, .1f) * S(T4 + 3.0f, T4 + 3.35f, t), hw);
                if (rb == null && hw > .97f && Mathf.Max(lift, lift2) > .01f) cupPos = GripAt(a) - CupYaw * Hole; // 손이 컵을 들고 간다
            }
            if (rb == null) { cup.transform.position = cupPos; cup.transform.rotation = CupYaw * Quaternion.Euler(lift2 * Mathf.Sin(t * 40) * 3, 0, lift2 * Mathf.Sin(t * 47) * 3); }
            if (rb == null && t >= T4 + 2.95f)
            {
                var mc = cup.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMaterial = slick;
                rb = cup.AddComponent<Rigidbody>(); rb.mass = .2f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearVelocity = new Vector3(-.22f, .1f, -.5f); rb.angularVelocity = new Vector3(-7, 2, 5); rb.maxAngularVelocity = 30;
                coffeeIn.SetActive(false); spilled = t;
                for (int i = 0; i < 150; i++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
                    float s = R(.0025f, .0085f); g.transform.localScale = Vector3.one * s; g.transform.position = cup.transform.position + new Vector3(R(-.03f, .03f), .055f + R(-.01f, .02f), R(-.03f, .03f)); g.GetComponent<MeshRenderer>().sharedMaterial = liquid;
                    float f = R(.3f, 1); dropsL.Add((g.transform, new Vector3(R(-.35f, .15f), R(.1f, .55f), R(-.75f, -.1f)) * f));
                }
            }
            if (t > T5 + .3f && t < T5 + .3f + dt * 1.5f && rb != null) { rb.AddForce(new Vector3(-.05f, .3f, -.12f), ForceMode.Impulse); rb.AddTorque(new Vector3(.02f, .01f, .03f), ForceMode.Impulse); } // 탁자를 친다
            for (int s = 0; s < 4; s++) Physics.Simulate(dt / 4);
            for (int i = dropsL.Count - 1; i >= 0; i--)
            {
                var (tr, v) = dropsL[i]; v += Vector3.down * 9.8f * dt; tr.position += v * dt; float sp = Mathf.Clamp(v.magnitude * .55f, 1, 2.6f); float b0 = tr.localScale.x; tr.up = v.normalized; tr.localScale = new Vector3(b0, b0 * sp, b0);
                if (tr.position.y < .756f)
                {
                    bool onTable = Mathf.Abs(tr.position.x) < .45f && tr.position.z > -.1f && tr.position.z < .6f;
                    if (onTable) { tr.position = new Vector3(tr.position.x, .7535f, tr.position.z); tr.rotation = Quaternion.identity; tr.localScale = new Vector3(b0 * R(1.6f, 3f), .0016f, b0 * R(1.6f, 3f)); } else UnityEngine.Object.DestroyImmediate(tr.gameObject);
                    dropsL.RemoveAt(i); continue;
                }
                dropsL[i] = (tr, v);
            }
            if (spilled >= 0)
            {
                if (pool == null && t > spilled + .18f) { pool = Go("pool", BlobMesh(), liquid, new Vector3(.13f, .7532f, .3f)).transform; }
                if (pool != null) { poolR = Mathf.Lerp(poolR, 1, dt * 1.7f); pool.localScale = new Vector3(poolR, 1, poolR); }
            }
            // 화나서 몸을 내밀 때 화면 흔들림
            float jolt = Bell(T5 + .28f, T5 + .33f, T5 + .36f, T5 + .8f, t);

            // ---- 카메라 ----
            var hd = pup.EyeMid - pup.Up * .05f; Vector3 cp, look; float fov, fd, ap = 5.6f;
            if (t < T1) { float k = t / T1; cp = new Vector3(-.28f + .1f * k, 1.24f, -.72f + .1f * k); look = new Vector3(.04f, 1.1f, .85f); fov = 38; }
            else if (t < T2) { cp = new Vector3(-.3f, 1.3f, -.02f); look = hd + new Vector3(.0f, .0f, 0); fov = 33; }
            else if (t < T3) { float k = (t - T2) / (T3 - T2); cp = new Vector3(.5f - .06f * k, 1.2f, -.18f); look = new Vector3(.1f, .99f, .72f); fov = 40; }
            else if (t < T4) { cp = new Vector3(-.08f, 1.29f, -.06f); look = hd + new Vector3(-.03f, .02f, 0); fov = 30; }
            else if (t < T4 + 2.6f) { float k = (t - T4) / 2.6f; cp = new Vector3(-.2f, 1.16f, -.3f + .06f * k); look = new Vector3(.1f, 1.02f, .72f); fov = 38; }
            else if (t < T5) { float k = (t - T4 - 2.6f) / 4f; cp = new Vector3(-.36f, 1.02f, -.16f); look = new Vector3(.1f, .84f, .42f); fov = 40; }
            else { float k = S(T5, T5 + 2.2f, t); cp = new Vector3(-.2f + .25f * k, 1.2f + .12f * k, -.85f - .28f * k); look = Vector3.Lerp(new Vector3(.05f, 1.1f, .8f), new Vector3(Mathf.Clamp(hd.x * .55f, -.1f, .75f), 1.14f, .9f), k); fov = 47; ap = 8; }
            if (t < T5) { const float back = 1.6f; cp = look + (cp - look) * back; fov = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) / back); }
            cam.transform.position = cp + new Vector3(Mathf.PerlinNoise(t * .7f, 0) - .5f, Mathf.PerlinNoise(t * .7f, 5) - .5f, 0) * .008f + new Vector3(Mathf.Sin(t * 90), Mathf.Cos(t * 77), 0) * .012f * jolt;
            cam.transform.LookAt(look); cam.fieldOfView = fov;
            fd = (t >= T4 + 2.6f && t < T5) ? Vector3.Distance(cp, rb != null ? rb.position : cupPos) : Vector3.Distance(cp, st > 0 ? look : hd);
            dof.focusDistance.value = fd; dof.aperture.value = ap; dof.focalLength.value = t < T5 ? 85 : 60;
            float stand = S(0, 1.2f, st);
            pup.Sync(1 - S(0, .5f, st), stand, 0, gw);
            if (rb == null && hw > .97f && Mathf.Max(lift, lift2) > .01f) cup.transform.position += pup.Grip - GripAt(a);
            pup.Bake();
            cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, FW, FH), 0, 0); tex.Apply();
            enc.AddFrame(tex);
            if (shotI < shotAt.Length && t >= float.Parse(shotAt[shotI], System.Globalization.CultureInfo.InvariantCulture)) { System.IO.File.WriteAllBytes("Mock/act" + shotI + ".png", tex.EncodeToPNG()); shotI++; }
        }
        cam.targetTexture = null; RenderTexture.active = null; Physics.simulationMode = SimulationMode.FixedUpdate;
        Debug.Log("MOCK film done");
    }
    public static void ProbeRun()
    {
        SetupPipeline(); System.IO.Directory.CreateDirectory("Mock"); ImportSettings();
        Build(false); Day(); lamp.intensity = 2; sun.intensity = .6f; win.intensity = 30; GameObject.Find("shade").SetActive(false);
        vol.profile.TryGet<DepthOfField>(out var d); d.active = false;
        var a = Person("Business_Male_02", "m008", Vector3.zero, 180); var idle = Clip("m_sit_table_idle_neutral_01");
        void Sit() { a.transform.position = Vector3.zero; idle.SampleAnimation(a.gameObject, 3); a.transform.rotation = Quaternion.Euler(0, 180, 0); a.transform.position = new Vector3(.05f, 0, .9f) - new Vector3(a.Bone("Pelvis").position.x, 0, a.Bone("Pelvis").position.z); }
        Sit();
        var gl = Glasses(a);
        var smr = a.GetComponentInChildren<SkinnedMeshRenderer>(); smr.enabled = false; var m = new Mesh { indexFormat = IndexFormat.UInt32 }; var g = Go("b", m, null, Vector3.zero); g.GetComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
        void Bake() { smr.BakeMesh(m, true); m.RecalculateBounds(); g.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); }
        GameObject cup = null; foreach (var r0 in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r0.name == "cup" && r0.transform.position.z > .3f) cup = r0.gameObject;
        void V(string n, Vector3 from, Vector3 to, float fov) { cam.transform.position = from; cam.transform.LookAt(to); cam.fieldOfView = fov; Save(n); }
        Bake(); var e = gl.position;
        V("pr0", e + new Vector3(.02f, .01f, -.55f), e, 26); V("pr1", e + new Vector3(-.55f, .02f, -.03f), e + new Vector3(0, 0, .04f), 26); V("pr2", e + new Vector3(.36f, .05f, -.4f), e, 26);
        HoldGlasses(a, gl, 1); Bake(); Debug.Log("MOCK wrist glasses " + a.WristAngle("R"));
        V("pr3", e + new Vector3(0, .02f, -.95f), e + new Vector3(0, -.1f, 0), 36); V("pr4", e + new Vector3(-.75f, .0f, -.5f), e + new Vector3(0, -.1f, 0), 36);
        Sit(); var cp = new Vector3(.22f, .93f, .52f); HoldCup(a, cp, 1); cup.transform.SetPositionAndRotation(GripAt(a) - CupYaw * Hole, CupYaw); Bake(); Debug.Log("MOCK wrist cup " + a.WristAngle("L"));
        V("pr5", new Vector3(.1f, 1.2f, -.35f), new Vector3(.12f, .98f, .7f), 40); V("pr6", new Vector3(.95f, 1.1f, .2f), new Vector3(.18f, .97f, .6f), 34); V("pr7", cup.transform.position + new Vector3(.12f, .13f, -.32f), cup.transform.position + new Vector3(.03f, .03f, 0), 34);
    }
    // ---------- MPFB 인물 ----------

    static Puppet Pup(string id, Actor a, float scale)
    {
        var go = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/" + id + "/" + id + ".fbx")); go.name = id;
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterials = Mats(id, r.name);
        return new Puppet(go, a, scale);
    }
    static Transform Wear(Puppet p)
    {
        p.Bake(); var l = new List<Vector3>();
        foreach (var (r, m, g) in p.Parts) if (r.name == "body") foreach (var v in m.vertices) l.Add(g.transform.TransformPoint(v));
        return Glasses(p.B["head"], p.EyeL, p.EyeR, p.Forward, p.Up, l.ToArray(), PEarY, PEarZ);
    }
    static Material[] Mats(string id, string n)
    {
        string dir = (AssetDatabase.IsValidFolder("Assets/Crowd/" + id) ? "Assets/Crowd/" : "Assets/Characters/") + id + "/"; bool hair = n.Contains("short") || n.StartsWith("bob") || n.StartsWith("long0") || n.StartsWith("ponytail") || n.StartsWith("braid"), fine = n.Contains("eyebrow") || n.Contains("eyelash"), eye = n.StartsWith("eye_"), skin = n == "body";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + (eye ? "eye" : n) + ".png");
        Material New(float smooth) { var x = new Material(Shader.Find("Universal Render Pipeline/Lit")); x.SetTexture("_BaseMap", tex); x.SetFloat("_Smoothness", smooth); return x; }
        void NoSpec(Material x) { x.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); x.SetFloat("_SpecularHighlights", 0); x.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); x.SetFloat("_EnvironmentReflections", 0); }
        void Clip(Material x, float c) { x.SetFloat("_AlphaClip", 1); x.EnableKeyword("_ALPHATEST_ON"); x.SetFloat("_Cutoff", c); x.SetFloat("_Cull", 0); x.renderQueue = 2450; }
        void Blend(Material x) { x.SetFloat("_Surface", 1); x.SetFloat("_ZWrite", 0); x.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); x.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); x.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); x.SetFloat("_Cull", 0); x.renderQueue = 3000; }
        if (hair) // 안쪽은 또렷하게, 가장자리는 부드럽게 두 번 그린다
        { var c = New(.38f); Clip(c, .8f); c.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); c.SetFloat("_EnvironmentReflections", 0); c.SetColor("_BaseColor", new Color(1.5f, 1.4f, 1.3f)); var b = New(.2f); Blend(b); NoSpec(b); b.SetColor("_BaseColor", new Color(1.5f, 1.4f, 1.3f)); return new[] { c, b }; }
        if (fine) { var b = New(0); Blend(b); NoSpec(b); bool lash = n.Contains("eyelash"); b.SetColor("_BaseColor", id == "tanabe" && !lash ? new Color(.5f, .47f, .44f, .9f) : lash ? new Color(.03f, .025f, .02f, .8f) : new Color(.3f, .26f, .23f, .95f)); return new[] { b }; }
        if (eye) { var c = New(.62f); Clip(c, .5f); c.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); c.SetFloat("_EnvironmentReflections", 0); c.SetColor("_BaseColor", new Color(.72f, .7f, .68f)); c.SetFloat("_Cull", 2); return new[] { c }; }
        var m = New(skin ? .3f : n.Contains("shoes") ? .5f : .08f);
        if (n.Contains("fedora")) m.SetFloat("_Cull", 0);
        if (n.Contains("teeth")) { NoSpec(m); m.SetColor("_BaseColor", new Color(.42f, .38f, .35f)); }
        if (skin) { m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); m.SetFloat("_EnvironmentReflections", 0); }
        return new[] { m };
    }
    const float PEarY = -.01f, PEarZ = -.088f;
    static void FaceLights()
    {
        foreach (var n in new[] { "shade", "cord" }) GameObject.Find(n).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        lamp.transform.position = new Vector3(.12f, 1.95f, -.05f); lamp.intensity = .85f; lamp.spotAngle = 150; lamp.color = new Color(1, .9f, .8f); lamp.shadowStrength = .35f; win.intensity = 12;
        fill.transform.position = new Vector3(-.9f, 1.5f, -.7f); fill.intensity = .75f; fill.color = new Color(1, .9f, .82f);
        foreach (var (pos, it, rg, cl) in new[] { (new Vector3(1.0f, 1.2f, -.45f), .85f, 5f, new Color(1, .88f, .78f)), (new Vector3(.1f, .95f, -.55f), .3f, 4f, new Color(1, .8f, .66f)) }) { var l = Lt("f", LightType.Point, pos, default); l.range = rg; l.shadows = LightShadows.None; l.intensity = it; l.color = cl; }
        // 뒤에서 어깨와 머리 윤곽을 살린다
        var rim = Lt("rim", LightType.Spot, new Vector3(.95f, 1.75f, 1.7f), new Vector3(24, 226, 0)); rim.spotAngle = 60; rim.range = 4; rim.intensity = 5; rim.color = new Color(1, .7f, .5f); rim.shadows = LightShadows.None;
    }
    static void TexSettings()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Characters", "Assets/Crowd" })) { var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)); if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = .4f; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); } }
    }
    /// 네 명의 얼굴과 표정을 한 장씩 찍는다
    public static void CastRun()
    {
        SetupPipeline(); System.IO.Directory.CreateDirectory("Mock"); ImportSettings(); TexSettings();
        foreach (var id in new[] { "kawaguchi", "morita", "tanabe", "sasaki" })
        {
            Build(false); Night(); FaceLights();
            var a = Person("Business_Male_02", "m008", Vector3.zero, 180); a.GetComponentInChildren<SkinnedMeshRenderer>().enabled = false;
            var pup = Pup(id, a, 1.09f);
            Clip("m_sit_table_idle_neutral_01").SampleAnimation(a.gameObject, 3); a.transform.position = new Vector3(.05f, 0, .9f) - new Vector3(a.Bone("Pelvis").position.x, 0, a.Bone("Pelvis").position.z);
            a.LookAt(new Vector3(-.1f, 1.3f, -1.2f), .7f, a.FaceForward);
            pup.Sync(1, 0); if (id == "kawaguchi" || id == "tanabe") Wear(pup);
            vol.profile.TryGet<DepthOfField>(out var d); d.active = false;
            void V(string n, Vector3 from, Vector3 to, float fov) { pup.Bake(); cam.transform.position = from; cam.transform.LookAt(to); cam.fieldOfView = fov; Save(n); }
            void Relax() { a.ClearFace(); a.Face("BrowInnerUp", .12f); }
            Relax(); var e = pup.EyeMid;
            Debug.Log("MOCK " + id + " eye " + e + " fwd " + pup.Forward);
            V("c0_" + id, new Vector3(-.25f, 1.28f, -1.5f), new Vector3(.05f, 1.02f, .85f), 26);
            V("c1_" + id, e + new Vector3(-.1f, .02f, -1.6f), e - Vector3.up * .03f, 13);
            V("c2_" + id, e + new Vector3(-1.3f, .05f, -.6f), e + new Vector3(0, -.03f, .05f), 14);
            Relax(); a.Face("BrowDown", 1); a.Face("MouthFrown", .8f); a.Face("NoseSneer", .5f); a.Face("EyeSquint", .4f); V("c3_" + id, e + new Vector3(-.1f, .02f, -1.6f), e - Vector3.up * .03f, 13);
            a.ClearFace(); a.Face("BrowInnerUp", 1); a.Face("MouthPress", .6f); a.Eyes(-.8f, -.1f); V("c4_" + id, e + new Vector3(-.1f, .02f, -1.6f), e - Vector3.up * .03f, 13);
            a.ClearFace(); a.Face("JawOpen", .6f); a.Face("EyeWide", .5f); V("c5_" + id, e + new Vector3(-.1f, .02f, -1.6f), e - Vector3.up * .03f, 13);
            a.ClearFace(); a.Face("EyeBlink", 1); V("c6_" + id, e + new Vector3(-.1f, .02f, -1.6f), e - Vector3.up * .03f, 13);
        }
    }
    /// 앉은 동작들을 새 몸에 입혀 책상을 파고드는지 본다
    public static void ClipsRun()
    {
        SetupPipeline(); System.IO.Directory.CreateDirectory("Mock"); ImportSettings(); TexSettings();
        Build(false); Night(); FaceLights(); vol.profile.TryGet<DepthOfField>(out var d); d.active = false;
        var a = Person("Business_Male_02", "m008", Vector3.zero, 180); a.GetComponentInChildren<SkinnedMeshRenderer>().enabled = false; var pup = Pup("kawaguchi", a, 1.09f);
        pup.TableXZ = new Vector4(-.46f, .46f, -.11f, .61f);
        Wear(pup);
        foreach (var n in new[] { "m_sit_table_idle_neutral_01", "m_sit_table_breathe_01", "m_sit_table_idle_waiting_01", "m_sit_table_idle_look_around", "m_sit_table_idle_nervous_01", "m_sit_table_idle_touch_face", "m_sit_table_gestic_thoughtful", "m_sit_table_gestic_shrug_01" })
        {
            var c = Clip(n); c.SampleAnimation(a.gameObject, .5f); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
            var pel = a.Bone("Pelvis").position; var off = new Vector3(.05f, 0, .9f) - new Vector3(pel.x, 0, pel.z); float w0 = 0, w1 = 0; string wa = "";
            for (int i = 0; i < 60; i++)
            {
                foreach (var on in new[] { false, true }) { pup.TableY = on ? .7525f : -1; c.SampleAnimation(a.gameObject, c.length * i / 60f); a.transform.SetPositionAndRotation(off, Quaternion.Euler(0, 180, 0)); pup.Sync(1, 0); pup.TableY = .7525f; pup.Bake(); if (on) { float q = pup.Depth(); if (q > w1) { w1 = q; wa = pup.DepthAt + " at " + i + " handL " + pup.B["hand_l"].position.ToString("F3") + " handR " + pup.B["hand_r"].position.ToString("F3"); } } else w0 = Mathf.Max(w0, pup.Depth()); }
                if (i % 12 == 5) { cam.transform.position = new Vector3(-.5f, 1.35f, -1.3f); cam.transform.LookAt(new Vector3(.05f, .98f, .7f)); cam.fieldOfView = 30; Save("k_" + n + "_" + i / 12); }
            }
            Debug.Log("MOCK clip " + n + " len " + c.length.ToString("F1") + " pelvis " + pel + " depth mm before " + (w0 * 1000).ToString("F1") + " after " + (w1 * 1000).ToString("F1") + " | " + wa);
        }
    }
    static Mesh BlobMesh()
    {
        var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { Vector2.zero }; var t = new List<int>();
        for (int i = 0; i <= 96; i++) { float a = i * Mathf.PI * 2 / 96, r = .085f * (.75f + .7f * N(Mathf.Cos(a) * 1.4f, Mathf.Sin(a) * 1.4f) + .12f * N(Mathf.Cos(a) * 6, Mathf.Sin(a) * 6)); v.Add(new Vector3(Mathf.Cos(a) * r * 1.15f, 0, Mathf.Sin(a) * r * 1.5f)); uv.Add(Vector2.zero); if (i > 0) t.AddRange(new[] { 0, i + 1, i }); }
        return Make(v, uv, t);
    }

    static void Save(string name)
    {
        foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) p.RenderProbe();
        var rt = new RenderTexture(W, H, 32, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        for (int i = 0; i < 4; i++) cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
        System.IO.File.WriteAllBytes("Mock/" + name + ".png", t.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
    }

    static void SetupPipeline(string dir = "Assets/Settings/Mock3D")
    {
        var data = ScriptableObject.CreateInstance<UniversalRendererData>();
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Settings", System.IO.Path.GetFileName(dir));
        AssetDatabase.CreateAsset(data, dir + "/Renderer3D.asset");
        data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        var ssaoType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
        if (ssaoType != null)
        {
            var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
            f.name = "SSAO";
            AssetDatabase.AddObjectToAsset(f, data);
            data.rendererFeatures.Add(f);
            var so0 = new SerializedObject(f);
            Set(so0, "m_Settings.Intensity", 1.6f); Set(so0, "m_Settings.Radius", .12f);
            so0.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(data);
        var rp = UniversalRenderPipelineAsset.Create(data);
        AssetDatabase.CreateAsset(rp, dir + "/URP3D.asset");
        var so = new SerializedObject(rp);
        Set(so, "m_AdditionalLightShadowsSupported", true); Set(so, "m_SoftShadowsSupported", true); Set(so, "m_SupportsHDR", true);
        Set(so, "m_AdditionalLightsShadowmapResolution", 4096); Set(so, "m_MainLightShadowmapResolution", 4096);
        Set(so, "m_AdditionalLightsPerObjectLimit", 8); Set(so, "m_MSAA", 4); Set(so, "m_ShadowDistance", 14f); Set(so, "m_RequireDepthTexture", true);
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        GraphicsSettings.defaultRenderPipeline = rp;
        QualitySettings.renderPipeline = rp;
    }
    static void Set(SerializedObject so, string p, object v)
    {
        var s = so.FindProperty(p);
        if (s == null) { Debug.Log("MOCK no property " + p); return; }
        if (v is bool b) s.boolValue = b; else if (v is float f) s.floatValue = f; else s.intValue = (int)v;
    }

    // ---------- 재질 ----------
    static Material Mat(string key, Color c, float smooth, float metal = 0, Texture2D tex = null, Texture2D bump = null, float tile = 1, float bumpScale = 1)
    {
        if (mats.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (tex) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tile); }
        if (bump) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", bumpScale); }
        return mats[key] = m;
    }
    static Material Glow(string key, Color c, Texture2D tex = null)
    {
        var m = Mat(key, Color.black, .2f);
        m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetColor("_EmissionColor", c);
        if (tex) m.SetTexture("_EmissionMap", tex);
        return m;
    }
    static Material Clear(string key, Color c, float smooth, Texture2D bump = null)
    {
        var m = Mat(key, c, smooth, 0, null, bump);
        m.SetFloat("_Surface", 1); m.SetFloat("_ZWrite", 0);
        m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        return m;
    }
    static Texture2D Tex(int w, int h, Func<float, float, Color> f, bool linear = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x / (float)w, y / (float)h);
        t.SetPixels(px); t.Apply();
        return t;
    }
    static float N(float x, float y) => Mathf.PerlinNoise(x + 100, y + 100);
    static float WoodH(float u, float v) => .55f * N(u * 60 + N(u * 3, v * 2) * 5, v * 3) + .3f * N(u * 160, v * 7) + .15f * N(u * 8, v * 1.5f);
    static Texture2D Wood(Color a, Color b) => Tex(1024, 1024, (u, v) => Color.Lerp(a, b, Mathf.SmoothStep(.2f, .8f, WoodH(u, v))));
    static Texture2D Bump(int s, Func<float, float, float> h, float k) => Tex(s, s, (u, v) =>
    {
        float e = 1f / s, dx = (h(u - e, v) - h(u + e, v)) * k, dy = (h(u, v - e) - h(u, v + e)) * k;
        var n = new Vector3(dx, dy, 1).normalized;
        return new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, n.x * .5f + .5f);
    }, true);

    // ---------- 모양 ----------
    static GameObject Go(string n, Mesh m, Material mat, Vector3 p, Vector3 r = default, Vector3? s = null)
    {
        var g = new GameObject(n);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(r));
        g.transform.localScale = s ?? Vector3.one;
        return g;
    }
    static Mesh Lathe(float[] rz, int seg = 64) // r,y,r,y...
    {
        int n = rz.Length / 2; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < n; i++) for (int s = 0; s <= seg; s++)
            { float a = s * Mathf.PI * 2 / seg; v.Add(new Vector3(Mathf.Cos(a) * rz[i * 2], rz[i * 2 + 1], Mathf.Sin(a) * rz[i * 2])); uv.Add(new Vector2(s / (float)seg, i / (float)n)); }
        for (int i = 0; i < n - 1; i++) for (int s = 0; s < seg; s++)
            { int a = i * (seg + 1) + s, b = a + seg + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        return Make(v, uv, t);
    }
    static Mesh Make(List<Vector3> v, List<Vector2> uv, List<int> t)
    {
        var m = new Mesh { indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }
    static Mesh Round(Vector3 size, float r, int n = 12) // 모서리가 둥근 상자
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var half = size / 2; r = Mathf.Min(r, half.x, Mathf.Min(half.y, half.z));
        Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var d in dirs)
        {
            var a = Mathf.Abs(d.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, d); var b = Vector3.Cross(d, a); int o = v.Count;
            for (int y = 0; y <= n; y++) for (int x = 0; x <= n; x++)
            {
                float fx = Mathf.Pow(Mathf.Abs(x / (float)n * 2 - 1), .45f) * Mathf.Sign(x / (float)n * 2 - 1), fy = Mathf.Pow(Mathf.Abs(y / (float)n * 2 - 1), .45f) * Mathf.Sign(y / (float)n * 2 - 1);
                var p = Vector3.Scale(d + a * fx + b * fy, half);
                var q = new Vector3(Mathf.Clamp(p.x, -half.x + r, half.x - r), Mathf.Clamp(p.y, -half.y + r, half.y - r), Mathf.Clamp(p.z, -half.z + r, half.z - r));
                v.Add(q + (p - q).normalized * r);
                uv.Add(new Vector2(Vector3.Dot(p, a), Vector3.Dot(p, b)));
            }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { int i = o + y * (n + 1) + x; t.AddRange(new[] { i, i + 1, i + n + 1, i + 1, i + n + 2, i + n + 1 }); }
        }
        return Make(v, uv, t);
    }
    static Mesh Quad(float w, float h)
    {
        return Make(new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2) },
            new List<Vector2> { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, new List<int> { 0, 2, 1, 1, 2, 3 });
    }
    static Mesh Curtain()
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int nx = 160, ny = 30;
        for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++)
        { float u = x / (float)nx, w = y / (float)ny; v.Add(new Vector3((u - .5f) * Mathf.Lerp(.62f, .48f, Mathf.Sin(w * 3.1f)), w * 2.15f, Mathf.Sin(u * 46 + w * 1.2f) * .035f + Mathf.Sin(u * 17 + w) * .02f)); uv.Add(new Vector2(u, w)); }
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int i = y * (nx + 1) + x; t.AddRange(new[] { i, i + nx + 1, i + 1, i + 1, i + nx + 1, i + nx + 2 }); }
        return Make(v, uv, t);
    }

    // ---------- 장면 ----------
    static Light lamp, win, fill, sun;
    static Camera cam;
    static Volume vol;
    static Material city;

    static void Build(bool falls)
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        mats.Clear(); rng = new System.Random(5);
        var woodN = Bump(1024, WoodH, 18);
        var wall = Mat("wall", Color.white, .42f, 0, Wood(new Color(.09f, .045f, .022f), new Color(.24f, .13f, .066f)), woodN, 2, .1f);
        var table = Mat("table", Color.white, .72f, 0, Wood(new Color(.11f, .045f, .018f), new Color(.32f, .16f, .075f)), woodN, 2.4f, .045f);
        var leatherN = Bump(512, (u, v) => N(u * 70, v * 70) * .6f + N(u * 160, v * 160) * .4f, 9);
        var leather = Mat("leather", new Color(.26f, .034f, .026f), .5f, 0, null, leatherN, 3, .16f);
        leather.SetTextureScale("_BaseMap", Vector2.one * 5);
        var cloth = Mat("cloth", new Color(.36f, .06f, .05f), .08f, 0, null, Bump(256, (u, v) => N(u * 120, v * 120), 5), 4, .6f);
        cloth.SetFloat("_Cull", 0);
        var brass = Mat("brass", new Color(.78f, .55f, .25f), .78f, 1);
        var china = Mat("china", new Color(.86f, .84f, .78f), .86f);
        var dark = Mat("dark", new Color(.02f, .018f, .016f), .5f);

        Go("floor", Round(new Vector3(8, .1f, 8), .01f, 2), table, new Vector3(0, -.05f, 0));
        Go("ceil", Round(new Vector3(8, .1f, 8), .01f, 2), dark, new Vector3(0, 2.85f, 0));
        for (int i = 0; i < 2; i++) // 창 양옆 벽
            Go("wall", Round(new Vector3(2.4f, 2.9f, .12f), .01f, 2), wall, new Vector3(i == 0 ? -2.75f : 2.75f, 1.4f, 2.05f));
        Go("under", Round(new Vector3(3.2f, .92f, .12f), .01f, 2), wall, new Vector3(0, .46f, 2.05f));
        Go("over", Round(new Vector3(3.2f, .5f, .12f), .01f, 2), wall, new Vector3(0, 2.6f, 2.05f));
        Go("side", Round(new Vector3(.12f, 2.9f, 6), .01f, 2), wall, new Vector3(3.1f, 1.4f, 0));
        for (int i = 0; i < 24; i++)
        {
            float x = -3.9f + i * .16f; if (x > -1.65f) break;
            Go("slat", Round(new Vector3(.012f, 2.9f, .02f), .004f, 2), dark, new Vector3(x, 1.4f, 1.985f));
            Go("slat", Round(new Vector3(.012f, 2.9f, .02f), .004f, 2), dark, new Vector3(-x, 1.4f, 1.985f));
        }
        // 창틀, 유리, 빗방울, 도시
        foreach (var x in new[] { -1.55f, -.52f, .52f, 1.55f }) Go("bar", Round(new Vector3(.07f, 1.5f, .09f), .015f, 4), table, new Vector3(x, 1.63f, 2.0f));
        foreach (var y in new[] { .92f, 1.95f, 2.36f }) Go("bar", Round(new Vector3(3.2f, y < 1 ? .1f : .055f, y < 1 ? .24f : .08f), .015f, 4), table, new Vector3(0, y, y < 1 ? 1.94f : 2.0f));
        var drops = Bump(1024, DropH, 60);
        Go("glass", Quad(3.2f, 1.6f), Clear("glass", new Color(.35f, .42f, .46f, .1f), .96f, drops), new Vector3(0, 1.64f, 2.04f));
        var drop = Clear("drop", new Color(.65f, .72f, .78f, .28f), .98f);
        for (int i = 0; i < 420; i++)
        {
            float s = .003f + (float)Math.Pow(rng.NextDouble(), 4) * .012f;
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.transform.position = new Vector3(R(-1.5f, 1.5f), R(.98f, 2.3f), 2.025f); g.transform.localScale = new Vector3(s, s * R(1, 2.4f), s * .5f);
            g.GetComponent<MeshRenderer>().sharedMaterial = drop;
        }
        city = Glow("city", Color.white, CityTex());
        Go("city", Quad(9, 4.5f), city, new Vector3(0, 1.75f, 4.2f));
        foreach (var x in new[] { -1.75f, 1.75f }) Go("curtain", Curtain(), cloth, new Vector3(x, .62f, 1.9f), default, new Vector3(1.1f, 1, 1.2f));
        Go("rod", Lathe(new[] { 0f, -2.1f, .014f, -2.1f, .014f, 2.1f, 0f, 2.1f }, 16), brass, new Vector3(0, 2.72f, 1.9f), new Vector3(0, 0, 90));
        // 맞은편 좌석
        Chair(table, leather, brass);
        // 탁자
        Go("table", Round(new Vector3(.92f, .04f, .72f), .018f), table, new Vector3(0, .7325f, .25f));
        Go("leg", Lathe(new[] { .26f, 0, .25f, .03f, .05f, .07f, .045f, .7f, .16f, .72f }), brass, new Vector3(0, 0, .28f));
        // 등
        Go("shade", Lathe(new[] { .03f, .2f, .055f, .2f, .07f, .17f, .16f, .1f, .205f, .0f, .2f, .0f, .155f, .095f, .065f, .16f, .0f, .185f }), Mat("shade", new Color(.33f, .05f, .035f), .75f), new Vector3(.34f, 1.66f, .62f));
        Go("cord", Lathe(new[] { .005f, 0, .005f, 1.2f }, 8), dark, new Vector3(.34f, 1.85f, .62f));
        Sphere(Glow("bulb", new Color(1f, .74f, .42f) * 16), new Vector3(.34f, 1.72f, .62f), .075f);
        // 소품
        var cupMesh = Lathe(new[] { 0f, .004f, .024f, 0f, .026f, .006f, .036f, .02f, .043f, .045f, .046f, .066f, .0445f, .066f, .041f, .045f, .034f, .022f, .02f, .012f, 0f, .011f });
        var saucer = Lathe(new[] { 0f, 0f, .035f, 0f, .05f, .006f, .076f, .016f, .0765f, .018f, .05f, .0095f, .03f, .006f, 0f, .006f });
        var coffee = Mat("coffee", new Color(.1f, .038f, .013f), .93f);
        var handle = Torus(.0245f, .0038f);
        void Cup(Vector3 p, Vector3 r, bool full)
        {
            var g = Go("cup", cupMesh, china, p, r);
            var h = Go("handle", handle, china, Vector3.zero); h.transform.SetParent(g.transform, false); h.transform.localPosition = new Vector3(.0585f, .037f, 0); h.transform.localRotation = Quaternion.identity;
            if (full) { var c = Go("coffee", Lathe(new[] { 0f, 0f, .043f, 0f }), coffee, Vector3.zero, default, new Vector3(1, 1, 1)); c.transform.SetParent(g.transform, false); c.transform.localPosition = new Vector3(0, .055f, 0); c.GetComponent<MeshFilter>().sharedMesh = Disc(.0425f); }
        }
        Go("saucer", saucer, china, new Vector3(-.08f, .753f, .02f)); Cup(new Vector3(-.08f, .76f, .02f), new Vector3(0, -35, 0), true);
        Go("saucer", saucer, china, new Vector3(.22f, .753f, .48f));
        if (!falls) Cup(new Vector3(.22f, .76f, .48f), new Vector3(0, 200, 0), true);
        else
        {
            Cup(new Vector3(.13f, .815f, .3f), new Vector3(58, 30, 48), false);
            for (int i = 0; i < 90; i++)
            {
                float t = (float)rng.NextDouble(), s = R(.002f, .011f) * (1.1f - t * .6f);
                Sphere(coffee, new Vector3(.13f - t * .2f + R(-.04f, .04f) * t, .83f + Mathf.Sin(t * 2.6f) * .06f - t * t * .07f + R(-.02f, .03f) * t, .3f - t * .17f + R(-.04f, .04f)), s, R(1, 2.2f));
            }
            for (int i = 0; i < 26; i++) { float a = R(0, 6.28f), d = R(0, .15f); var g = Go("pool", Disc(R(.008f, .045f)), coffee, new Vector3(-.06f + Mathf.Cos(a) * d, .7535f, .13f + Mathf.Sin(a) * d * .6f)); g.transform.localScale = new Vector3(R(.8f, 1.5f), 1, R(.7f, 1.2f)); }
            Go("pool", Disc(.1f), coffee, new Vector3(-.05f, .7533f, .14f), default, new Vector3(.9f, 1, .55f));
        }
        Go("ash", Lathe(new[] { 0f, 0f, .06f, 0f, .068f, .012f, .07f, .026f, .062f, .027f, .056f, .012f, 0f, .009f }), Mat("ashtray", new Color(.42f, .33f, .24f), .4f), new Vector3(.34f, .753f, .14f));
        Go("cig", Lathe(new[] { 0f, 0f, .004f, 0f, .004f, .055f, 0f, .055f }, 16), china, new Vector3(.29f, .782f, .14f), new Vector3(0, 0, -72));
        Sphere(Glow("ember", new Color(1, .25f, .05f) * 5), new Vector3(.289f, .782f, .14f), .0085f);
        var paper = Mat("paper", Color.white, .15f, 0, PaperTex());
        Go("note", Round(new Vector3(.17f, .012f, .23f), .004f, 4), dark, new Vector3(-.3f, .759f, .12f), new Vector3(0, 14, 0));
        var pg = Go("page", Quad(.155f, .215f), paper, new Vector3(-.3f, .7662f, .12f), new Vector3(90, 14, 0));
        Go("pen", Lathe(new[] { 0f, 0f, .0015f, .0f, .0045f, .02f, .0055f, .06f, .0055f, .12f, .004f, .135f, 0f, .136f }, 24), Mat("pen", new Color(.01f, .012f, .02f), .9f), new Vector3(-.23f, .772f, .06f), new Vector3(90, 28, 0));
        Go("hat", Lathe(new[] { .0f, .098f, .03f, .104f, .06f, .105f, .085f, .09f, .098f, .02f, .1f, .004f, .165f, .0f, .168f, .006f, .1f, .012f }), Mat("felt", new Color(.06f, .055f, .05f), .06f), new Vector3(.62f, .965f, 1.96f), new Vector3(0, 30, 0));
        Go("frame", Round(new Vector3(.5f, .64f, .04f), .012f, 4), table, new Vector3(2.2f, 1.75f, 1.97f));
        Go("pic", Quad(.4f, .54f), Mat("pic", Color.white, .2f, 0, Tex(128, 160, (u, v) => v > .55f + N(u * 5, 0) * .2f ? new Color(.45f, .38f, .28f) : new Color(.14f, .17f, .14f) * (1 + N(u * 20, v * 20)))), new Vector3(2.2f, 1.75f, 1.945f));

        lamp = Lt("lamp", LightType.Spot, new Vector3(.34f, 1.72f, .62f), new Vector3(90, 0, 0)); lamp.spotAngle = 128; lamp.innerSpotAngle = 50; lamp.range = 5;
        win = Lt("win", LightType.Spot, new Vector3(-.4f, 2.2f, 3.6f), new Vector3(28, 176, 0)); win.spotAngle = 100; win.range = 9;
        fill = Lt("fill", LightType.Point, new Vector3(-1.6f, 1.7f, -1.4f), default); fill.range = 5; fill.shadows = LightShadows.None;
        sun = Lt("sun", LightType.Directional, Vector3.zero, new Vector3(34, 206, 0)); sun.enabled = false;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        var probe = new GameObject("probe").AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.resolution = 256; probe.size = new Vector3(9, 6, 9); probe.transform.position = new Vector3(0, 1.3f, .1f);

        cam = new GameObject("cam").AddComponent<Camera>();
        cam.transform.position = falls ? new Vector3(-.28f, 1.1f, -.36f) : new Vector3(-.12f, 1.19f, -.95f);
        cam.transform.LookAt(falls ? new Vector3(.1f, .8f, .32f) : new Vector3(.06f, 1.12f, 1.1f));
        cam.fieldOfView = falls ? 40 : 46; cam.nearClipPlane = .03f; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        var cd = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High;
        vol = new GameObject("vol").AddComponent<Volume>(); vol.isGlobal = true; vol.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var tm = vol.profile.Add<Tonemapping>(true); tm.mode.value = TonemappingMode.ACES;
        var dof = vol.profile.Add<DepthOfField>(true); dof.mode.value = DepthOfFieldMode.Bokeh; dof.focusDistance.value = falls ? .72f : 1.95f; dof.focalLength.value = falls ? 62 : 70; dof.aperture.value = falls ? 5.6f : 3.6f;
    }

    static GameObject chair;
    static void Chair(Material wood, Material leather, Material brass)
    {
        chair = new GameObject("chair"); chair.transform.position = new Vector3(.05f, 0, .97f);
        void Part(Mesh m, Material mt, Vector3 p, Vector3 e = default) { var g = Go("part", m, mt, Vector3.zero); g.transform.SetParent(chair.transform, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(e); }
        Part(Round(new Vector3(.46f, .075f, .44f), .035f), leather, new Vector3(0, .465f, 0)); Part(Round(new Vector3(.47f, .04f, .45f), .012f, 4), wood, new Vector3(0, .425f, 0));
        foreach (var x in new[] { -.2f, .2f }) { Part(Round(new Vector3(.036f, .43f, .036f), .01f, 4), wood, new Vector3(x, .215f, -.19f)); Part(Round(new Vector3(.036f, .96f, .036f), .01f, 4), wood, new Vector3(x, .475f, .215f), new Vector3(5, 0, 0)); }
        Part(Round(new Vector3(.4f, .28f, .055f), .026f), leather, new Vector3(0, .76f, .235f), new Vector3(5, 0, 0)); Part(Round(new Vector3(.44f, .05f, .04f), .014f, 4), wood, new Vector3(0, .945f, .255f), new Vector3(5, 0, 0));
        Part(Round(new Vector3(.4f, .03f, .025f), .008f, 3), wood, new Vector3(0, .2f, .2f)); Part(Round(new Vector3(.4f, .03f, .025f), .008f, 3), wood, new Vector3(0, .24f, -.19f));
        foreach (var (c, s) in new[] { (new Vector3(0, .24f, 0), new Vector3(.44f, .48f, .42f)), (new Vector3(0, .73f, .235f), new Vector3(.44f, .48f, .05f)) }) { var b = chair.AddComponent<BoxCollider>(); b.center = c; b.size = s; }
    }
    static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static void Sphere(Material m, Vector3 p, float s, float stretch = 1)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.transform.position = p; g.transform.localScale = new Vector3(s, s * stretch, s);
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
        if (m.IsKeywordEnabled("_EMISSION")) r.shadowCastingMode = ShadowCastingMode.Off;
    }
    static Light Lt(string n, LightType t, Vector3 p, Vector3 r)
    {
        var l = new GameObject(n).AddComponent<Light>(); l.type = t; l.transform.SetPositionAndRotation(p, Quaternion.Euler(r));
        l.shadows = LightShadows.Soft; l.shadowBias = .02f; l.shadowNormalBias = .2f; l.shadowNearPlane = .12f; return l;
    }
    static Mesh Disc(float r)
    {
        var v = new List<Vector3> { Vector3.zero }; var uv = new List<Vector2> { Vector2.zero }; var t = new List<int>();
        for (int i = 0; i <= 48; i++) { float a = i * Mathf.PI * 2 / 48; v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); uv.Add(Vector2.zero); if (i > 0) t.AddRange(new[] { 0, i + 1, i }); }
        return Make(v, uv, t);
    }
    static Mesh Torus(float R, float r)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int a = 32, b = 12;
        for (int i = 0; i <= a; i++) for (int j = 0; j <= b; j++) { float x = i * Mathf.PI * 2 / a, y = j * Mathf.PI * 2 / b; v.Add(new Vector3((R + r * Mathf.Cos(y)) * Mathf.Cos(x) * .8f, (R + r * Mathf.Cos(y)) * Mathf.Sin(x), r * Mathf.Sin(y))); uv.Add(Vector2.zero); }
        for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { int k = i * (b + 1) + j; t.AddRange(new[] { k, k + b + 1, k + 1, k + 1, k + b + 1, k + b + 2 }); }
        return Make(v, uv, t);
    }
    static float DropH(float u, float v)
    {
        float h = 0; float gx = u * 34, gy = v * 17; int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy);
        for (int x = ix - 1; x <= ix + 1; x++) for (int y = iy - 1; y <= iy + 1; y++)
        {
            float a = Frac(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5f), b = Frac(Mathf.Sin(x * 269.5f + y * 183.3f) * 43758.5f);
            float d = new Vector2(gx - x - a, (gy - y - b) * .8f).magnitude, r = .1f + .22f * a * b; h = Mathf.Max(h, Mathf.Clamp01(1 - d / r));
        }
        return Mathf.Sqrt(h) * .06f;
    }
    static float Frac(float f) => f - Mathf.Floor(f);
    static Texture2D CityTex()
    {
        var r = new System.Random(11); var hs = new float[64]; for (int i = 0; i < 64; i++) hs[i] = .22f + (float)r.NextDouble() * .34f;
        var cols = new[] { new Color(1, .72f, .36f), new Color(1, .84f, .6f), new Color(.7f, .85f, 1), new Color(1, .3f, .2f) };
        return Tex(2048, 1024, (u, v) =>
        {
            int b = (int)(u * 40) % 64; float h = hs[b]; var sky = Color.Lerp(new Color(.05f, .05f, .07f), new Color(.012f, .018f, .035f), v);
            if (v > h) return sky;
            float wx = Frac(u * 240), wy = Frac(v * 90); int id = (int)(u * 240) * 7919 + (int)(v * 90) * 104729;
            float rnd = Frac(Mathf.Sin(id % 10007) * 43758.5f);
            if (wx > .3f && wx < .72f && wy > .3f && wy < .75f && rnd > .74f) return cols[(int)(rnd * 1000) % 3] * (.5f + rnd);
            if (b % 9 == 4 && v > h - .12f && v < h - .02f && Frac(u * 40) > .3f && Frac(u * 40) < .6f) return b % 2 == 0 ? new Color(1, .16f, .1f) : new Color(.2f, .75f, .9f);
            return new Color(.014f, .016f, .022f);
        });
    }
    static Texture2D PaperTex() => Tex(512, 700, (u, v) =>
    {
        float row = Frac(v * 22), c = .86f - N(u * 30, v * 30) * .06f; var k = new Color(c, c * .96f, c * .86f);
        if (row > .93f) return k * .82f;
        bool ink = v > .18f && v < .94f && u > .1f && u < .55f + .35f * N(Mathf.Floor(v * 22) * 3.7f, 1) && row > .28f && row < .28f + .5f * N(u * 70, Mathf.Floor(v * 22) * 9) && N(u * 110, v * 60 + 7) > .48f;
        return ink ? new Color(.06f, .07f, .16f) : k;
    });

    // ---------- 분위기 ----------
    static void Amb(Color a, Color b, Color c, Color fog, float d) { RenderSettings.ambientSkyColor = a; RenderSettings.ambientEquatorColor = b; RenderSettings.ambientGroundColor = c; RenderSettings.fogColor = fog; RenderSettings.fogDensity = d; }
    static ColorAdjustments Grade(float exp, float con, float sat, Color filter)
    {
        var c = vol.profile.Add<ColorAdjustments>(true); c.postExposure.value = exp; c.contrast.value = con; c.saturation.value = sat; c.colorFilter.value = filter;
        return c;
    }
    static void Fx(float bloom, float vig, float grain)
    {
        var b = vol.profile.Add<Bloom>(true); b.intensity.value = bloom; b.threshold.value = 1.1f; b.scatter.value = .68f;
        var v = vol.profile.Add<Vignette>(true); v.intensity.value = vig; v.smoothness.value = .5f;
        var g = vol.profile.Add<FilmGrain>(true); g.type.value = FilmGrainLookup.Medium3; g.intensity.value = grain; g.response.value = .6f;
    }
    static void Night()
    {
        lamp.color = new Color(1, .7f, .4f); lamp.intensity = 20; win.color = new Color(.4f, .55f, .9f); win.intensity = 26; fill.color = new Color(1, .72f, .52f); fill.intensity = 3.2f;
        Amb(new Color(.16f, .19f, .27f), new Color(.2f, .155f, .125f), new Color(.1f, .075f, .06f), new Color(.05f, .042f, .04f), .03f);
        city.SetColor("_EmissionColor", Color.white * 5f); Grade(.9f, 4, 4, Color.white); Fx(.9f, .26f, .16f);
    }
    static void Noir()
    {
        lamp.color = Color.white; lamp.intensity = 30; win.color = Color.white; win.intensity = 150; win.transform.SetPositionAndRotation(new Vector3(-2.2f, 2.5f, 4.0f), Quaternion.Euler(26, 148, 0)); fill.intensity = .9f;
        Amb(Color.white * .07f, Color.white * .06f, Color.white * .03f, Color.white * .05f, .07f);
        city.SetColor("_EmissionColor", Color.white * 4.5f); Grade(.9f, 24, -100, Color.white); Fx(1.0f, .36f, .5f);
    }
    static void Film()
    {
        lamp.color = new Color(1, .78f, .5f); lamp.intensity = 18; win.color = new Color(.45f, .8f, .8f); win.intensity = 34; fill.color = new Color(1, .75f, .5f); fill.intensity = 6f;
        Amb(new Color(.26f, .33f, .33f), new Color(.36f, .28f, .2f), new Color(.2f, .14f, .09f), new Color(.08f, .06f, .045f), .02f);
        city.SetColor("_EmissionColor", new Color(.9f, 1, .9f) * 4.5f); Grade(.75f, -10, -14, new Color(1, .95f, .84f)); Fx(1.0f, .32f, .5f);
        var s = vol.profile.Add<SplitToning>(true); s.shadows.value = new Color(.35f, .5f, .5f); s.highlights.value = new Color(.6f, .5f, .35f);
        var l = vol.profile.Add<LiftGammaGain>(true); l.lift.value = new Vector4(1.02f, 1, .96f, -.02f);
    }
    static void Day()
    {
        lamp.intensity = 5f; lamp.color = new Color(1, .8f, .6f); win.color = new Color(.85f, .93f, 1); win.intensity = 120; fill.color = new Color(.9f, .95f, 1); fill.intensity = 14f;
        sun.enabled = true; sun.color = new Color(1, .93f, .82f); sun.intensity = 2.2f; sun.transform.rotation = Quaternion.Euler(30, 208, 0);
        Amb(new Color(1.1f, 1.2f, 1.3f), new Color(.95f, .9f, .85f), new Color(.5f, .44f, .4f), new Color(.6f, .62f, .64f), .05f);
        city.SetTexture("_EmissionMap", Tex(512, 256, (u, v) => { float h = .3f + .25f * N(Mathf.Floor(u * 22) * 3.1f, 2); var c = v > h ? Color.Lerp(new Color(.8f, .82f, .84f), new Color(.6f, .7f, .8f), v) : new Color(.42f, .44f, .46f) * (.8f + .3f * N(Mathf.Floor(u * 22), 9)); if (v < h && Frac(u * 130) > .4f && Frac(v * 46) > .5f) c *= .7f; return c; }));
        city.SetColor("_EmissionColor", Color.white * 3f); Grade(.35f, 2, -4, Color.white); Fx(.7f, .16f, .12f);
    }

    static void Shot(string name, Action look, bool falls)
    {
        Build(falls); look();
        foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) p.RenderProbe();
        var rt = new RenderTexture(W, H, 32, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
        cam.targetTexture = rt;
        for (int i = 0; i < 4; i++) cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
        System.IO.File.WriteAllBytes("Mock/" + name + ".png", t.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        Debug.Log("MOCK saved " + name);
    }
}
public static class Probe
{
    public static void Run() { LookMock.ProbeRun(); UnityEditor.EditorApplication.Exit(0); }
}
public static class CastShots { public static void Run() { LookMock.CastRun(); UnityEditor.EditorApplication.Exit(0); } }
public static class Clips { public static void Run() { LookMock.ClipsRun(); UnityEditor.EditorApplication.Exit(0); } }
public static class Hand { public static void Run() { LookMock.HandRun(); UnityEditor.EditorApplication.Exit(0); } }
