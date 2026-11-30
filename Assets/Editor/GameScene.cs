using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Moves;

/// 찻집과 인물을 게임 장면으로 만든다.
public static partial class LookMock
{
    const string GameDir = "Assets/Settings/Game3D";
    public static Stage BuildGame()
    {
        SetupPipeline(GameDir); ImportSettings(); TexSettings();
        var models = new List<string> { RB + "Avatars/Professions/Business_Male_02/Export/Business_Male_02_facial.fbx" }; foreach (var id in Case.People) models.Add("Assets/Characters/" + id + "/" + id + ".fbx");
        foreach (var p in models)
        { var mi = (ModelImporter)AssetImporter.GetAtPath(p); if (!mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); } }
        foreach (var n in new[] { "m_sit_table_idle_neutral_01", "m_sit_table_idle_nervous_01", "m_sit_table_idle_waiting_01", "m_sit_table_idle_look_around", "m_sit_table_breathe_01", "m_sit_stand_up_table_left", "m_walk_neutral" })   // 앱에서 바로 재생하려면 Legacy여야 한다
            foreach (var g in AssetDatabase.FindAssets(n, new[] { RB + "Animations" })) { var mi = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)); if (mi.animationType != ModelImporterAnimationType.Legacy) { mi.animationType = ModelImporterAnimationType.Legacy; mi.SaveAndReimport(); } }
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = (RenderPipelineAsset)GraphicsSettings.defaultRenderPipeline; QualitySettings.realtimeReflectionProbes = true; QualitySettings.vSyncCount = 1; }

        Build(false); Night(); FaceLights();
        mats["glass"].EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); mats["glass"].SetFloat("_SpecularHighlights", 0);
        cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>();
        var st = new GameObject("Stage").AddComponent<Stage>();
        st.cam = cam; st.vol = vol; st.probe = UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>(); st.chair = chair.transform;
        var idle = Clip("m_sit_table_idle_neutral_01"); st.up = Clip("m_sit_stand_up_table_left"); st.walk = Clip("m_walk_neutral");

        // 안경 자리와 쓸 수 있는 동작은 앉은 자세에서 재고, 실제로 쓸 몸은 처음 자세 그대로 둔다
        var cast = new List<Stage.Cast>(); st.cupHome = new Vector3(.24f, .76f, .44f);
        foreach (var id in Case.People)
        {
            var c = new Stage.Cast { id = id, smokes = id == "sasaki" };
            var a = Person("Business_Male_02", "m008", Vector3.zero, 180); var pup = Pup(id, a, 1.09f);
            idle.SampleAnimation(a.gameObject, 3); st.seat = new Vector3(.05f, 0, .9f) - new Vector3(a.Bone("Pelvis").position.x, 0, a.Bone("Pelvis").position.z); a.transform.position = st.seat;
            a.LookAt(new Vector3(-.1f, 1.3f, -1.2f), .5f, a.FaceForward); pup.Sync(1, 0); pup.Bake();
            Vector3 gp = default, gs = default, bp = default; var gr = Quaternion.identity; var head = pup.B["head"];
            if (id == "kawaguchi" || id == "tanabe") { c.glasses = Wear(pup); gp = c.glasses.localPosition; gs = c.glasses.localScale; gr = c.glasses.localRotation; c.glasses.SetParent(null); }
            foreach (var (r, m, g) in pup.Parts) if (r.name.Contains("fedora"))   // 챙의 오른쪽 앞 끝
            {
                Vector3 right = -Vector3.Cross(pup.Up, pup.Forward).normalized, best = default; if (Vector3.Dot(a.Bone("R UpperArm").position - head.position, right) < 0) right = -right; float top = -9;
                foreach (var v in m.vertices) { var w = g.transform.TransformPoint(v); float q = Vector3.Dot(w - head.position, pup.Forward * .75f + right * .65f - pup.Up * .3f); if (q > top) { top = q; best = w; } }
                bp = head.InverseTransformPoint(best); c.brim = new GameObject("brim").transform;
            }
            c.takes = Takes(a, pup, st.cupHome);
            foreach (var part in pup.Parts) UnityEngine.Object.DestroyImmediate(part.g);
            UnityEngine.Object.DestroyImmediate(pup.Go); UnityEngine.Object.DestroyImmediate(a.gameObject);
            c.body = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/" + id + "/" + id + ".fbx")); c.body.name = id;
            foreach (var r in c.body.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterials = Mats(id, r.name); r.enabled = false; }
            foreach (var x in c.body.GetComponentsInChildren<Transform>()) if (x.name == "head")
            {
                if (c.glasses) { c.glasses.SetParent(x, false); c.glasses.localPosition = gp; c.glasses.localRotation = gr; c.glasses.localScale = gs; }
                if (c.brim) { c.brim.SetParent(x, false); c.brim.localPosition = bp; }
            }
            cast.Add(c);
        }
        st.cast = cast.ToArray();

        st.actorGo = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RB + "Avatars/Professions/Business_Male_02/Export/Business_Male_02_facial.fbx"));
        st.actorGo.name = "motion"; st.actorGo.transform.rotation = Quaternion.Euler(0, 180, 0);
        foreach (var r in st.actorGo.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterials = new[] { mats["dark"] }; r.enabled = false; }
        // 물건
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.name == "cup" && r.transform.position.z > .3f) st.cup = r.transform;
            if (r.name == "saucer" && r.transform.position.z > .3f) r.transform.position = new Vector3(.24f, .753f, .44f);
            if (r.name == "wall" || r.name == "under" || r.name == "floor") r.gameObject.AddComponent<BoxCollider>();
        }
        st.cup.SetPositionAndRotation(st.cupHome, CupYaw); st.coffeeIn = st.cup.Find("coffee").gameObject;
        st.slick = new PhysicsMaterial("slick") { bounciness = .22f, dynamicFriction = .28f, staticFriction = .3f, bounceCombine = PhysicsMaterialCombine.Maximum };
        GameObject.Find("table").AddComponent<BoxCollider>().sharedMaterial = st.slick;
        foreach (var c in UnityEngine.Object.FindObjectsByType<SphereCollider>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(c);
        var liquid = Mat("liquid", new Color(.12f, .05f, .02f), .82f);
        st.pool = Go("pool", BlobMesh(), liquid, new Vector3(.13f, .7532f, .3f)).transform; st.pool.gameObject.SetActive(false);
        var dr = GameObject.CreatePrimitive(PrimitiveType.Sphere); dr.name = "drop"; UnityEngine.Object.DestroyImmediate(dr.GetComponent<Collider>()); dr.GetComponent<MeshRenderer>().sharedMaterial = liquid; dr.SetActive(false); st.drop = dr.transform;
        st.draft = Go("draft", Quad(.15f, .21f), mats["paper"], new Vector3(0, .7545f, .2f), new Vector3(90, 188, 0)).transform; st.draft.gameObject.SetActive(false);

        Smoking(st);
        vol.sharedProfile = vol.profile; Store(st, vol.sharedProfile);
        return st;
    }

    /// 담배, 재떨이, 연기
    static void Smoking(Stage st)
    {
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.name == "ash") { st.ashtray = r.transform; st.ashHome = r.transform.position; }
            if (r.name == "cig") st.tableCig = r.transform;
            if (r.name == "saucer" && r.transform.position.z > .3f) st.saucer = r.transform;
            if (r.sharedMaterial == mats["ember"]) { r.name = "ember"; st.tableEmber = r.transform; }
        }
        st.smokeAsh = new Vector3(.1f, .753f, .34f);
        // 재떨이에 쌓인 재와 묵은 꽁초
        var ashTex = Tex(256, 256, (u, v) => { float g = .34f + .3f * N(u * 22, v * 22) + .22f * (N(u * 70, v * 70) - .5f); return new Color(g, g * .98f, g * .95f); });
        var ashMat = Mat("ashpile", Color.white, .03f, 0, ashTex, Bump(256, (u, v) => N(u * 45, v * 45) * .6f + N(u * 110, v * 110) * .4f, 14), 1, 1.1f);
        void Put(GameObject g, Vector3 p, Vector3 e) { g.transform.SetParent(st.ashtray, false); g.transform.localPosition = p; g.transform.localRotation = Quaternion.Euler(e); }
        var one = GameObject.CreatePrimitive(PrimitiveType.Sphere); one.name = "ashbit1"; UnityEngine.Object.DestroyImmediate(one.GetComponent<Collider>()); one.GetComponent<MeshRenderer>().sharedMaterial = Mat("ashfall", new Color(.62f, .61f, .59f), .03f); one.SetActive(false); st.ashBit = one.transform;
        Put(Go("ashpile", AshMesh(.034f, .0075f, 3), ashMat, Vector3.zero), new Vector3(.013f, .0085f, -.012f), Vector3.zero);
        Put(Go("ashpile", AshMesh(.02f, .0045f, 9), ashMat, Vector3.zero), new Vector3(-.024f, .0088f, -.02f), Vector3.zero);
        for (int i = 0; i < 46; i++) { float a = R(0, 6.28f), d = Mathf.Sqrt(R(0, 1)) * .046f, s = R(.0006f, .0021f); var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = "ashbit"; UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<MeshRenderer>().sharedMaterial = ashMat; Put(g, new Vector3(Mathf.Cos(a) * d, .0098f + s * .3f, Mathf.Sin(a) * d), new Vector3(R(0, 90), R(0, 360), 0)); g.transform.localScale = new Vector3(s, s * .55f, s * R(1, 1.9f)); }
        foreach (var (p, e) in new[] { (new Vector3(.03f, .0165f, .012f), new Vector3(8, 40, 82)), (new Vector3(.006f, .0175f, -.03f), new Vector3(-6, 160, 80)) })
        {
            var s = new GameObject("oldstub"); Put(s, p, e); void Piece(float from, float to, float r0, Material mt) { var g = Go("bit", Lathe(new[] { 0f, from, r0, from, r0 * .95f, to, 0f, to }, 16), mt, Vector3.zero); g.transform.SetParent(s.transform, false); }
            Piece(-.013f, .005f, .0041f, Mat("filter", new Color(.62f, .4f, .2f), .2f)); Piece(.005f, .0125f, .0043f, Mat("cigpaper", new Color(.85f, .84f, .8f), .12f)); Piece(.0125f, .0145f, .0038f, Mat("char", new Color(.04f, .037f, .035f), .05f));
        }
        var root = new GameObject("cigHand").transform;
        GameObject Part(string n, float from, float to, float r0, Material m) { var g = Go(n, Lathe(new[] { 0f, from, r0, from, r0, to, 0f, to }, 20), m, Vector3.zero); g.transform.SetParent(root, false); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; return g; }
        Part("filter", -.03f, -.012f, .0041f, Mat("filter", new Color(.62f, .4f, .2f), .2f)); st.cigPaper = Part("paper", 0, 1, .004f, Mat("cigpaper", new Color(.85f, .84f, .8f), .12f)).transform; st.cigPaper.localPosition = new Vector3(0, -.012f, 0); st.cigChar = Part("charring", -.0006f, .0008f, .00406f, Mat("char", new Color(.04f, .037f, .035f), .05f)).transform; st.cigAsh = Part("ashend", 0, .0045f, .0037f, Mat("cigash", Color.white, .04f, 0, Tex(64, 64, (u, v) => { float g = .3f + .35f * N(u * 14, v * 14); return new Color(g, g * .98f, g * .95f); }))).transform; mats["cigash"].EnableKeyword("_EMISSION"); mats["cigash"].globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; mats["cigash"].SetColor("_EmissionColor", Color.black);
        st.cigTip = Part("tip", 0, .002f, .00402f, Glow("cigember", new Color(1, .13f, .02f) * 2)).transform; st.cigTip.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; st.cig = root; root.gameObject.SetActive(false);

        var puff = Tex(128, 128, (u, v) => { float d = new Vector2(u - .5f, v - .5f).magnitude * 2; float k = Mathf.Clamp01(1 - d); k = k * k * k * (.6f + .6f * N(u * 3, v * 3)); return new Color(1, 1, 1, Mathf.Clamp01(k)); }); puff.wrapMode = TextureWrapMode.Clamp;
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "smoke" }; m.SetTexture("_BaseMap", puff); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3100;
        ParticleSystem New(string n, float life, float speed, float size, float grow, float alpha, float angle, float rise, float noise, int max)
        {
            var p = new GameObject(n).AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mn = p.main; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.startLifetime = new ParticleSystem.MinMaxCurve(life * .8f, life * 1.2f); mn.startSpeed = new ParticleSystem.MinMaxCurve(speed * .75f, speed * 1.2f); mn.startSize = new ParticleSystem.MinMaxCurve(size * .8f, size * 1.2f); mn.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); mn.gravityModifier = rise; mn.maxParticles = max; mn.startColor = new Color(.74f, .73f, .74f, 1); mn.playOnAwake = true; mn.loop = true;
            var e = p.emission; e.rateOverTime = 0; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = .0015f;
            var so = p.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1 / grow, 1, 1)); mn.startSizeMultiplier = size * grow;
            var co = p.colorOverLifetime; co.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(Mathf.Min(1, alpha * 2.2f), 0), new GradientAlphaKey(alpha, .12f), new GradientAlphaKey(alpha * .4f, .5f), new GradientAlphaKey(0, 1) }); co.color = g;
            var no = p.noise; no.enabled = true; no.strength = noise; no.frequency = 2.2f; no.scrollSpeed = .35f; no.octaveCount = 2; var li = p.limitVelocityOverLifetime; li.enabled = true; li.dampen = .06f; li.limit = .12f; var ro = p.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortMode = ParticleSystemSortMode.OldestInFront; r.maxParticleSize = 2; p.Play(); return p;
        }
        st.wisp = New("wisp", 3f, .085f, .011f, 8f, .075f, 1.2f, -.013f, .022f, 500); st.wisp.transform.rotation = Quaternion.Euler(-90, 0, 0);
        st.breath = New("breath", 3.4f, .5f, .026f, 12, .085f, 9, -.006f, .045f, 1600);
        st.haze = New("haze", 7f, .16f, .09f, 5f, .05f, 24, -.004f, .04f, 160);
        st.faint = New("faint", 2.6f, .05f, .014f, 5f, .022f, 5, -.01f, .02f, 60); st.faint.transform.rotation = Quaternion.Euler(-90, 0, 0);
        st.flake = New("flake", .55f, .03f, .004f, 2f, .3f, 35, .1f, .015f, 40); st.flake.transform.rotation = Quaternion.Euler(90, 0, 0);
        st.smudge = Go("smudge", Disc(.016f), mats["cigash"], Vector3.zero).transform; st.smudge.gameObject.SetActive(false);
    }

    /// 울퉁불퉁한 재 무더기
    static Mesh AshMesh(float radius, float height, float seed)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int rings = 14, seg = 48;
        for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++)
        {
            float q = i / (float)rings, a = k % seg * Mathf.PI * 2 / seg, c = Mathf.Cos(a), s = Mathf.Sin(a), rr = radius * q * (.75f + .5f * N(c * 1.3f + seed, s * 1.3f));
            float h = height * Mathf.Pow(Mathf.Max(0, 1 - q), .8f) * (.45f + 1.1f * N(c * q * 3 + seed, s * q * 3)) + height * .35f * (N(c * q * 11 + seed, s * q * 11) - .45f) * (1 - q);
            v.Add(new Vector3(c * rr, Mathf.Max(0, h), s * rr)); uv.Add(new Vector2(.5f + c * q * .5f, .5f + s * q * .5f));
        }
        for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int o = i * (seg + 1) + k; t.AddRange(new[] { o, o + 1, o + seg + 1, o + 1, o + seg + 2, o + seg + 1 }); }
        return Make(v, uv, t);
    }

    /// 동작 기록을 0.2초마다 새 몸에 입혀 보고, 컵·얼굴·책상에 부딪히지 않는 구간만 남긴다
    static Stage.Take[] Takes(Actor a, Puppet pup, Vector3 cup)
    {
        var all = new List<Stage.Take>(); pup.TableY = .7525f; pup.TableXZ = new Vector4(-.46f, .46f, -.11f, .61f);
        foreach (var (n, kind) in new[] { ("m_sit_table_breathe_01", "still"), ("m_sit_table_idle_neutral_01", "still"), ("m_sit_table_idle_neutral_01", "talk"), ("m_sit_table_idle_nervous_01", "nervous") })
        {
            var c = Clip(n); float from = -1; string why = ""; const float step = .2f;
            void End(float t) { if (from >= 0 && t - from > 3.6f) all.Add(new Stage.Take { clip = c, start = from, end = t, kind = kind }); from = -1; }
            for (float t = 0; t < c.length - .1f; t += step)
            {
                c.SampleAnimation(a.gameObject, t); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0)); var pel = a.Bone("Pelvis").position; a.transform.position = new Vector3(.05f - pel.x, 0, .9f - pel.z);
                pup.Sync(1, 0); pup.Bake(); bool ok = true;
                foreach (var b in pup.B) { var q = b.Value.position; bool hand = b.Key.StartsWith("hand_") || b.Key.StartsWith("index_") || b.Key.StartsWith("middle_") || b.Key.StartsWith("ring_") || b.Key.StartsWith("pinky_") || b.Key.StartsWith("thumb_") || b.Key.StartsWith("lowerarm_"); if (!hand) continue; if (!b.Key.StartsWith("lowerarm") && q.y > 1.0f) { ok = false; why += "f"; break; } if (q.y < .9f && new Vector2(q.x - cup.x, q.z - cup.z).magnitude < .082f) { ok = false; why += "c"; break; } }
                if (ok && kind == "still" && (pup.B["hand_l"].position - pup.B["hand_r"].position).magnitude > .34f) ok = false;
                if (ok && (pup.B["hand_l"].position.x > cup.x + .03f || pup.B["hand_l"].position.x > cup.x - .045f && pup.B["hand_l"].position.z < .6f)) { ok = false; why += "c"; }   // 컵 건너편. 이어 붙일 때 손이 컵을 지나게 된다
                if (ok && pup.Forward.y < -.42f) { ok = false; why += "h"; }   // 고개를 너무 숙인 구간
                if (ok && pup.Depth() > .016f) { ok = false; why += "d"; }
                if (ok && from < 0) from = t; if (!ok) End(t);
            }
            End(c.length - .1f);
            int C(char x) { int k = 0; foreach (var y in why) if (y == x) k++; return k; }
            Debug.Log("MOCK takes " + n + " " + kind + " cut: face " + C('f') + " cup " + C('c') + " table " + C('d'));
        }
        foreach (var x in all) Debug.Log("MOCK take " + x.kind + " " + x.clip.name + " " + x.start.ToString("F1") + "-" + x.end.ToString("F1"));
        return all.ToArray();
    }

    /// 코드로 만든 것들을 파일에 담아 장면이 기억하게 한다
    static void Store(Stage st, VolumeProfile profile)
    {
        const string path = GameDir + "/Cafe.asset";
        AssetDatabase.DeleteAsset(path); AssetDatabase.DeleteAsset(GameDir + "/CafeLook.asset");
        var store = ScriptableObject.CreateInstance<SceneStore>(); AssetDatabase.CreateAsset(store, path);
        var seen = new HashSet<Object>();
        void Keep(Object o) { if (o == null || EditorUtility.IsPersistent(o) || !seen.Add(o)) return; if (string.IsNullOrEmpty(o.name)) o.name = o.GetType().Name; AssetDatabase.AddObjectToAsset(o, store); }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf) Keep(mf.sharedMesh);
            foreach (var m in r.sharedMaterials) { if (m == null) continue; foreach (var n in m.GetTexturePropertyNames()) Keep(m.GetTexture(n)); Keep(m); }
        }
        Keep(st.slick);
        AssetDatabase.CreateAsset(profile, GameDir + "/CafeLook.asset");
        foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
        AssetDatabase.SaveAssets();
    }
}
