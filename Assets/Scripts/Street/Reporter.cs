using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

/// 신오쿠보 현장. 기자는 인도에서 둘러보고 사진을 찍는다. 행진 참가자 한 명이 시비를 건다.
/// 혐오 구호는 화면에 그대로 옮기지 않고 무엇을 외쳤는지만 적는다.
[RequireComponent(typeof(UIDocument))]
public class Reporter : MonoBehaviour
{
    public Camera cam;
    public Walker heckler, officer;            // 시비를 거는 사람, 말리러 오는 경찰
    public Vector2 walkX = new Vector2(-12, -1); public float walkZ = -5.85f, eye = 1.58f;
    public float scale = 1;                    // 군중 키에 맞춘 기자 키

    VisualElement root, side, notes, end; Label line, tell, clock; VisualElement questions, noteList;
    readonly List<string> log = new List<string>();
    float yaw = 262, pitch = 1, shake, bob; Vector3 pos; int photos, marchShots, faceShots; bool incident, choosing, done, cameraUp;
    string outcome = "";

    // 화면 설명. 행진 쪽 구호는 내용을 옮기지 않는다
    static readonly string[] Ambience = {
        "[행진] 확성기를 든 사람이 구호를 선창하고, 대열이 따라 외친다. 재일 한국인을 겨냥한 차별 구호다.",
        "[맞불 시위] 인도 쪽에서 \"차별 반대\"를 외치며 손팻말을 든다.",
        "[경찰] 대열 옆을 따라 걸으며 \"멈추지 말고 진행하세요\"라고 반복한다.",
        "[행진] 일장기와 손팻말을 높이 든다. 몇몇은 인도 쪽 가게를 향해 손가락질한다.",
        "[가게] 한국 식당 직원이 셔터를 반쯤 내리고 안에서 내다본다.",
        "[맞불 시위] 경찰 뒤에서 행진 쪽을 향해 \"돌아가라\"고 외친다." };

    void Start()
    {
        pos = new Vector3(-9, 0, walkZ); Walker.MarchSpeed = 1.3f;
        root = GetComponent<UIDocument>().rootVisualElement; root.styleSheets.Add(Resources.Load<StyleSheet>("UI/interview"));
        var font = FontAsset.CreateFontAsset("Apple SD Gothic Neo", "Regular") ?? FontAsset.CreateFontAsset("Malgun Gothic", "Regular");
        if (font != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        Build();
        Say("2013년 봄, 신오쿠보 오쿠보도리. 혐한 시위 행진이 이쪽으로 온다. 맞은편 인도에는 맞불 시위대가 모였다.", "마우스로 둘러보기 · A/D 인도 따라 이동 · 스페이스 또는 클릭으로 사진");
        Note("현장 도착. 경찰이 차도 양쪽을 따라 서 있다.");
        StartCoroutine(Narrate()); StartCoroutine(Watch());
#if !UNITY_WEBGL
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-street");
        if (i >= 0) StartCoroutine(Demo(a[i + 1], a.Length > i + 2 ? a[i + 2] : "badge", Array.IndexOf(a, "-film") >= 0));
#endif
    }

    // ---------- 화면 ----------
    VisualElement El(VisualElement p, string c) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList(c); p.Add(e); return e; }
    Label Text(VisualElement p, string c, string s = "") { var l = new Label(s) { pickingMode = PickingMode.Ignore }; l.AddToClassList(c); p.Add(l); return l; }
    void Build()
    {
        root.Clear(); root.AddToClassList("root"); root.AddToClassList("street");
        var hud = El(root, "hud"); Text(hud, "place", "신오쿠보 오쿠보도리"); Text(hud, "date", "2013년 봄 · 일요일 오후"); clock = Text(hud, "minutes", "");
        var box = El(root, "box"); var row = El(box, "row"); Text(row, "name", "현장"); Text(row, "role", "재구성한 가상 장면 · 인물은 가상");
        line = Text(box, "line"); tell = Text(box, "tell");
        side = El(root, "side"); Text(side, "side-title", "어떻게 할까"); var sc = new ScrollView { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; sc.AddToClassList("scroll"); side.Add(sc); questions = sc.contentContainer;
        side.AddToClassList("away-right");
        notes = El(root, "notes"); Text(notes, "notes-title", "취재 수첩"); noteList = El(notes, "note-list");
        Text(root, "proto", "프로토타입 · 2013년 신오쿠보 시위를 바탕으로 재구성한 장면");
    }
    void Say(string s, string sub = "") { line.text = s; tell.text = sub; tell.style.opacity = 1; }
    void Note(string s)
    {
        log.Add(s); noteList.Clear();
        foreach (var n in log.Skip(Math.Max(0, log.Count - 5))) { var c = El(noteList, "note"); c.AddToClassList("note-no"); Text(c, "note-text", n); }
    }
    readonly List<Action> picks = new List<Action>();
    void Choices(params (string text, string hint, Action act)[] l)
    {
        questions.Clear(); choosing = true; side.RemoveFromClassList("away-right"); picks.Clear();
        foreach (var (s, h, a) in l)
        {
            Action go = () => { if (!choosing) return; choosing = false; side.AddToClassList("away-right"); a(); }; picks.Add(go);
            var b = new Button(go); b.AddToClassList("q");
            Text(b, "q-text", s); if (h != "") Text(b, "q-hint", h); questions.Add(b);
        }
    }

    // ---------- 움직임 ----------
    bool freeze;
    void Update()
    {
        if (freeze) return; float dt = Time.deltaTime;
        var ms = Mouse.current; var kb = Keyboard.current;
        bool left = ms != null && ms.position.ReadValue().x < Screen.width * .62f;
        if (ms != null && !choosing && !done && (ms.rightButton.isPressed || ms.leftButton.isPressed && left))
        { var d = ms.delta.ReadValue() * .11f; yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -30, 35); }
        float move = kb == null ? 0 : (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        if (!incident || done) { pos.x = Mathf.Clamp(pos.x + move * 1.3f * dt, walkX.x, walkX.y); bob += Mathf.Abs(move) * dt * 9; }
        if (kb != null && kb.spaceKey.wasPressedThisFrame || ms != null && ms.leftButton.wasPressedThisFrame && left && !choosing) Snap();
        shake = Mathf.MoveTowards(shake, 0, dt * 1.5f);
        float sway = Mathf.Sin(Time.time * .6f) * .15f;
        cam.transform.position = pos + Vector3.up * (eye * scale + Mathf.Sin(bob) * .02f) + new Vector3(Mathf.Sin(Time.time * 37), Mathf.Cos(Time.time * 41), 0) * .02f * shake;
        cam.transform.rotation = Quaternion.Euler(pitch + sway * .3f, yaw + sway, Mathf.Sin(Time.time * 29) * 2 * shake);
        clock.text = $"사진 {photos}장";
    }

    /// 사진: 화면 가운데 있던 것을 수첩에 적는다
    void Snap()
    {
        if (done || cameraUp) return; photos++; StartCoroutine(Flash());
        var seen = FindObjectsByType<Walker>(FindObjectsSortMode.None).Where(w => Visible(w.transform.position + Vector3.up * 1.5f)).ToList();
        int m = seen.Count(w => w.role == Walker.Role.March), c = seen.Count(w => w.role == Walker.Role.Counter), p = seen.Count(w => w.role == Walker.Role.Police || w.role == Walker.Role.Escort);
        bool close = heckler != null && Visible(heckler.transform.position + Vector3.up * 1.6f) && (heckler.transform.position - pos).magnitude < 6;
        if (m > 0) marchShots++; if (close) faceShots++;
        var parts = new List<string>(); if (m > 0) parts.Add($"행진 참가자 {m}명"); if (c > 0) parts.Add($"맞불 시위대 {c}명"); if (p > 0) parts.Add($"경찰 {p}명");
        Note($"사진 {photos}: " + (parts.Count == 0 ? "가게와 거리" : string.Join(", ", parts)) + (close ? " · 얼굴이 크게 나옴" : ""));
    }
    bool Visible(Vector3 p) { var v = cam.WorldToViewportPoint(p); return v.z > 0 && v.z < 45 && v.x > .2f && v.x < .8f && v.y > .1f && v.y < .9f; }
    IEnumerator Flash() { cameraUp = true; var f = El(root, "flash"); f.style.position = Position.Absolute; f.style.left = 0; f.style.right = 0; f.style.top = 0; f.style.bottom = 0; f.style.backgroundColor = new Color(1, 1, 1, .55f); yield return new WaitForSeconds(.08f); f.RemoveFromHierarchy(); yield return new WaitForSeconds(.25f); cameraUp = false; }

    IEnumerator Narrate()
    {
        int k = 0; yield return new WaitForSeconds(2.5f);
        while (!incident) { Walker.Chant = 1; Say(Ambience[k++ % Ambience.Length], tell.text); yield return new WaitForSeconds(4.5f); Walker.Chant = 0; yield return new WaitForSeconds(3.5f); }
    }

    /// 행진을 가까이서 두 장 넘게 찍으면, 또는 한동안 지나면 시비가 시작된다
    IEnumerator Watch()
    {
        float t0 = Time.time;
        // 남자가 기자보다 5.5m 앞까지 왔을 때 나온다. 사진 장수를 기다리면 남자가 기자를 지나친 뒤 행진 속을 거슬러 걸어왔다
        // 첫 프레임에는 행진 자리가 아직 정해지지 않아(0,0) 곧바로 참이 됐다. 행진이 걷기 시작한 뒤부터 본다
        yield return new WaitUntil(() => heckler != null && Time.timeSinceLevelLoad > 1 && heckler.transform.position.x < pos.x && heckler.transform.position.x > pos.x - 5.5f);
        // 시비가 붙으면 행진이 잠시 멈춘다(뒤에서 오던 사람이 남자를 지나쳐 걷지 않게). 남자가 설 자리에 있던 경찰은 비켜 선다
        incident = true; Walker.Chant = 0; Walker.MarchSpeed = 0;
        heckler.march = false; heckler.speed = 1.6f; heckler.Goal = pos + (heckler.transform.position - pos).normalized * 1.05f; heckler.Goal = new Vector3(heckler.Goal.x, 0, walkZ + 1.05f); heckler.HasGoal = true;
        // 남자가 설 자리 근처와, 그 자리로 가는 마지막 2m 길목에 선 사람은 반걸음 옆 빈 차도로 비켜선다(칭찬받은 빌드의 방식).
        // 남자는 행진 선두보다 앞에 서므로 그쪽 차도는 비어 있다. 멀리 보내면 사람 틈에 끼어 떨었다
        Vector3 a0 = heckler.transform.position, a1 = heckler.Goal;
        foreach (var w in Walker.All)
        {
            if (w == heckler || w.role == Walker.Role.Counter || w.role == Walker.Role.Bystander) continue;
            Vector3 p = w.transform.position; bool nearGoal = Mathf.Abs(p.x - a1.x) < .8f && Mathf.Abs(p.z - a1.z) < .7f;
            Vector3 ab = a1 - a0; float k = Mathf.Clamp01(Vector3.Dot(p - a0, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); var q = a0 + ab * k; q.y = p.y;
            bool onPath = w.role == Walker.Role.Escort && (1 - k) * ab.magnitude < 2.2f && (p - q).magnitude < .7f;
            if (nearGoal || onPath) { w.Goal = p + new Vector3(Mathf.Sign(p.x - a1.x) * .5f, 0, .75f); w.speed = .9f; w.HasGoal = true; }
        }
        Say("행진하던 남자 한 명이 대열을 벗어나 곧장 이쪽으로 온다.", "");
        Note("행진 참가자 한 명이 대열을 벗어나 다가옴.");
        yield return new WaitUntil(() => !heckler.HasGoal);
        heckler.Busy = true; heckler.Anger = 1; Act(0, 1, 0); fist = StartCoroutine(Fist(2.6f));   // 멈춰 서서 주먹을 쥐고 카메라 쪽으로 흔들며 따진다(손을 털던 몸짓은 틱처럼 보였다)
        Face(heckler.transform, pos); yaw = Quaternion.LookRotation(heckler.transform.position - pos).eulerAngles.y; pitch = 4;
        Say("「おい、どこの記者だ。勝手に撮るな。」", "이봐, 어디 기자야. 함부로 찍지 마.");
        Note("남자: \"어디 기자냐, 함부로 찍지 마라\" (일본어)");
        yield return new WaitForSeconds(.8f);
        Choices(("기자증을 보여 주며 신분을 밝힌다", "「韓国の新聞社の記者です」", () => StartCoroutine(Badge())),
                ("카메라를 내리고 한 걸음 물러선다", "충돌을 피한다", () => StartCoroutine(StepBack())),
                ("눈을 피하지 않고 계속 찍는다", "얼굴 사진을 얻지만 위험하다", () => StartCoroutine(KeepShooting())),
                ("가까운 경찰을 부른다", "「すみません、お巡りさん」", () => StartCoroutine(CallPolice())));
    }
    void Face(Transform a, Vector3 b) { var d = b - a.position; d.y = 0; a.rotation = Quaternion.LookRotation(d); }

    IEnumerator Badge()
    {
        Say("「韓国の新聞社の記者です。取材中です。」", "한국 신문사 기자입니다. 취재 중입니다.");
        Note("신분을 밝힘."); yield return new WaitForSeconds(1.4f);
        Say("남자가 한국이라는 말에 목소리를 높이고, 카메라 쪽으로 손을 뻗는다.", "주변 행진 참가자 몇 명이 돌아본다.");
        StartCoroutine(ReachFor(CamAt(.22f, 0), 1.6f)); yield return new WaitForSeconds(.6f);   // 소리치며 카메라로 손을 뻗는다
        shake = 1; Note("남자가 \"한국\"이라는 말에 더 격해짐. 카메라로 손을 뻗음."); yield return new WaitForSeconds(1.2f);
        yield return Police("경찰이 둘 사이로 들어와 남자를 대열 쪽으로 돌려보낸다.");
        Finish("신분을 밝혔다.", "남자의 반응과 경찰의 개입을 직접 보고 들은 대로 적을 수 있다. 다만 남자의 이름과 소속은 모른다. 이 일을 기사에 쓰려면 경찰이나 주최 측의 설명을 따로 들어야 한다.");
    }
    IEnumerator StepBack()
    {
        cameraUp = true; pos.z -= .6f; fist = StartCoroutine(Fist(1.6f)); Say("카메라를 내리고 물러선다. 남자는 몇 마디를 더 던지고 대열로 돌아간다.", "「二度と撮るなよ」 — 다시는 찍지 마라.");
        Note("물러섬. 남자 대열로 복귀."); heckler.Busy = false; heckler.Anger = .3f; Back(); yield return new WaitForSeconds(3);
        cameraUp = false; Finish("충돌을 피했다.", "다친 사람도, 찍힌 얼굴도 없다. 대신 이 일은 기자 한 사람의 경험으로만 남는다. 같은 일을 겪은 사람이 더 있는지, 맞은편 맞불 시위대나 가게 사람에게 확인할 수 있다.");
    }
    IEnumerator KeepShooting()
    {
        Snap(); faceShots++; StopFist();
        Say("셔터를 누르자 남자가 폭발한다. 주머니에서 휴대전화를 꺼내 든다.", "「撮るなって言ってんだろ！」 — 찍지 말라고 했잖아!");
        var h = heckler.transform; if (heckler.phone != null) heckler.phone.gameObject.SetActive(true);
        // 던지기: 팔꿈치를 어깨 높이로 들어 뒤로 젖혔다가 → 앞으로 뻗고 → 몸 앞으로 내린다. 다른 팔 동작은 끈다(손목이 비틀렸다)
        yield return new WaitForSeconds(.35f);
        // 던질 때는 팔만이 아니라 몸 전체가 돈다: 젖히며 오른쪽으로 30° 비틀고, 던지며 왼쪽으로 15° 돌면서 한 걸음 내딛는다
        var q0 = h.rotation; Vector3 p0h = h.position, F0 = h.forward, U = Vector3.up;
        (Vector3 hand, Vector3 elbow) Key(float yaw, Vector3 at, int which)
        {
            var q = q0 * Quaternion.Euler(0, yaw, 0); Vector3 F = q * Vector3.forward, R = q * Vector3.right, sh = at + U * 1.42f + R * .18f;
            return which == 0 ? (sh + R * .17f + U * .2f - F * .15f, sh + R * .44f + U * .05f + F * .05f)   // 젖히기: 손은 귀 뒤, 팔꿈치는 어깨 높이 옆
                 : which == 1 ? (sh + R * .04f + U * .04f + F * .55f, sh + R * .26f - U * .04f + F * .24f)   // 놓기: 얼굴 높이 앞으로 쭉
                 : (sh - R * .2f - U * .38f + F * .38f, sh + R * .2f - U * .2f + F * .15f);                // 따라 내리기
        }
        var step = p0h + F0 * .22f;
        var keys = new[] { Key(22, p0h, 0), Key(-15, step, 1), Key(-8, step, 2) };
        heckler.Reach = keys[0].hand; heckler.ReachHint = keys[0].elbow; heckler.Shrug = 1;   // 던지는 쪽 어깨를 든다(처져 보였다)
        for (float k = 0; k < 1; k += Time.deltaTime / .45f) { float e = Mathf.SmoothStep(0, 1, k); heckler.ReachW = k; h.rotation = q0 * Quaternion.Euler(0, 22 * e, 0); yield return null; }
        heckler.ReachW = 1; h.rotation = q0 * Quaternion.Euler(0, 22, 0); yield return new WaitForSeconds(.2f);
        for (float k = 0; k < 1; k += Time.deltaTime / .16f)
        {
            float e = k * k; heckler.Reach = Vector3.Lerp(keys[0].hand, keys[1].hand, e); heckler.ReachHint = Vector3.Lerp(keys[0].elbow, keys[1].elbow, e);
            h.rotation = q0 * Quaternion.Euler(0, Mathf.Lerp(22, -15, Mathf.SmoothStep(0, 1, k)), 0); h.position = Vector3.Lerp(p0h, step, Mathf.SmoothStep(0, 1, k)); yield return null;
        }
        heckler.Reach = keys[1].hand; heckler.ReachHint = keys[1].elbow; h.rotation = q0 * Quaternion.Euler(0, -15, 0); h.position = step;
        StartCoroutine(Settle(q0));
        StartCoroutine(FollowThrough(keys[1], keys[2]));
        var target = CamAt(.14f, -.02f);
        if (heckler.phone != null)
        {
            var ph = heckler.phone; ph.SetParent(null); Vector3 p0 = ph.position; var spin = UnityEngine.Random.onUnitSphere * 1400;
            for (float t = 0; t < .2f; t += Time.deltaTime) { float k = t / .2f; ph.position = Vector3.Lerp(p0, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .07f; ph.Rotate(spin * Time.deltaTime); yield return null; }
        }
        Crack(); shake = 1.8f; StartCoroutine(Drop());
        Say("휴대전화가 카메라에 맞는다. 렌즈에 금이 가고, 주변 사람들이 소리를 지른다.", "");
        Note("남자가 휴대전화를 카메라에 던짐. 렌즈가 깨짐. 얼굴 사진은 확보."); yield return new WaitForSeconds(1.3f);
        yield return Police("경찰 두 명이 달려와 남자를 붙잡아 떼어 낸다. 한 명이 기자에게도 물러서라고 한다.");
        Finish("얼굴 사진을 얻었다. 렌즈는 깨졌다.", "남자의 얼굴과 행동은 사진으로 남았다. 하지만 시위 참가자의 얼굴을 그대로 싣는 것은 별개의 문제다. 신문사 기준과 초상권을 따져야 한다. 휴대전화를 던져 카메라를 부순 일은 경찰에 피해 신고를 할 수 있고, 신고 기록은 기사의 근거가 된다.");
    }
    /// 던진 뒤 몸이 정면으로 돌아온다
    IEnumerator Settle(Quaternion q0)
    {
        var h = heckler.transform; var from = h.rotation; yield return new WaitForSeconds(.25f);
        for (float k = 0; k < 1; k += Time.deltaTime / .6f) { h.rotation = Quaternion.Slerp(from, q0, Mathf.SmoothStep(0, 1, k)); yield return null; }
    }
    /// 던진 뒤 팔이 몸 앞으로 내려오고, 천천히 풀린다
    IEnumerator FollowThrough((Vector3 hand, Vector3 elbow) a, (Vector3 hand, Vector3 elbow) b)
    {
        for (float k = 0; k < 1; k += Time.deltaTime / .3f) { float e = Mathf.SmoothStep(0, 1, k); heckler.Reach = Vector3.Lerp(a.hand, b.hand, e); heckler.ReachHint = Vector3.Lerp(a.elbow, b.elbow, e); yield return null; }
        for (float k = 1; k > 0; k -= Time.deltaTime / .7f) { heckler.ReachW = k; yield return null; }
        heckler.ReachW = 0; heckler.ReachHint = Vector3.zero; heckler.Shrug = 0;
    }
    /// 렌즈에 금이 간 화면. 글 상자보다 아래에 깐다
    void Crack()
    {
        var tex = Resources.Load<Texture2D>("UI/crack"); if (tex == null) return;
        var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.position = Position.Absolute; c.style.left = 0; c.style.right = 0; c.style.top = 0; c.style.bottom = 0;
        c.style.backgroundImage = new StyleBackground(tex); root.Insert(0, c);
        var f = El(root, "flash"); f.style.position = Position.Absolute; f.style.left = 0; f.style.right = 0; f.style.top = 0; f.style.bottom = 0; f.style.backgroundColor = new Color(1, 1, 1, .35f);
        f.schedule.Execute(() => f.RemoveFromHierarchy()).StartingIn(70);
    }
    /// 튕겨 나간 휴대전화가 바닥에 떨어진다
    IEnumerator Drop()
    {
        var ph = heckler.phone; if (ph == null) yield break; var v = new Vector3(UnityEngine.Random.Range(-.6f, .6f), .8f, 0) + (heckler.transform.position - ph.position).normalized * .9f;
        while (ph.position.y > .17f) { v += Vector3.down * 9.8f * Time.deltaTime; ph.position += v * Time.deltaTime; ph.Rotate(new Vector3(400, 250, 90) * Time.deltaTime); yield return null; }
        ph.position = new Vector3(ph.position.x, .165f, ph.position.z); ph.rotation = Quaternion.Euler(90, UnityEngine.Random.Range(0, 360), 0);
    }
    IEnumerator CallPolice()
    {
        fist = StartCoroutine(Fist(2f)); Say("「すみません、お巡りさん！」", "저기요, 경찰관님!"); yield return Police("경찰이 다가와 남자를 대열로 돌려보내고, 기자에게 차도에서 떨어져 달라고 한다.");
        Finish("경찰을 불렀다.", "충돌은 커지지 않았다. 경찰이 현장을 어떻게 관리했는지는 기록으로 남는다. 경찰에게 오늘 행진 신고 인원과 충돌 건수를 물어 두면 기사의 사실 부분을 채울 수 있다.");
    }
    IEnumerator Police(string s)
    {
        // 남자와 가장 가까운 경찰 두 명이 온다. 한 명은 기자와 남자 사이로, 한 명은 남자 옆(차도 쪽)으로
        var hp = heckler.transform.position;
        var near = Walker.All.Where(w => w.role == Walker.Role.Escort && !w.Busy).OrderBy(w => (w.transform.position - hp).sqrMagnitude).Take(2).ToList();
        if (near.Count > 0) officer = near[0];
        // 경찰은 대개 뒤(서쪽)에서 온다. 남자의 차도 쪽과 뒤쪽에 선다(앞쪽 자리를 주면 남자 몸을 지나 갔다)
        var goals = new[] { hp + new Vector3(-.1f, 0, .7f), hp + new Vector3(-.62f, 0, .02f) };
        if (near.Count == 2 && (near[0].transform.position - goals[1]).magnitude + (near[1].transform.position - goals[0]).magnitude < (near[0].transform.position - goals[0]).magnitude + (near[1].transform.position - goals[1]).magnitude)
            near.Reverse();   // 각자 가까운 자리로(길이 엇갈리면 서로 겹쳤다)
        for (int i = 0; i < near.Count; i++) { var w = near[i]; w.march = false; w.speed = 2.6f; w.Goal = new Vector3(goals[i].x, 0, goals[i].z); w.HasGoal = true; }
        float t0 = Time.time; yield return new WaitUntil(() => near.All(w => !w.HasGoal) || Time.time - t0 > 3);
        foreach (var w in near) { w.HasGoal = false; w.march = true; w.speed = 1; Face(w.transform, hp); }
        StopFist(); heckler.ReachW = 0; Act(4, 3, .55f); Face(heckler.transform, officer != null ? officer.transform.position : pos);   // 경찰 쪽으로 돌아서 손사래를 친다
        Say(s, ""); Note(s); heckler.Anger = .5f; yield return new WaitForSeconds(1.1f);
        // 경찰 둘이 양옆에 붙어 남자를 대열 앞쪽 빈 차도로 데리고 나간다(대열 속으로 돌려보내면 사람들 사이를 비집다 겹쳤다)
        heckler.Busy = false; heckler.march = false; heckler.ReachW = 0; heckler.speed = 1.0f;
        var hp2 = heckler.transform.position; Vector3 bestDir = Vector3.right; float bestClear = -1;
        foreach (var deg in new[] { 0f, 20, -20, 40, 60, 80, 100 })   // 0 = 행진 방향(앞), 양수 = 차도 가운데 쪽
        {
            var dir = Quaternion.Euler(0, -deg, 0) * Vector3.right; Vector3 s0 = hp2 + dir * .5f, s1 = hp2 + dir * 3.2f; if (Mathf.Abs(s1.z) > 5f) continue;
            float clear = 9; foreach (var w in Walker.All) { if (w == heckler || near.Contains(w)) continue; clear = Mathf.Min(clear, SegDist(w.transform.position, s0, s1)); }
            if (clear > bestClear + .05f) { bestClear = clear; bestDir = dir; }
        }
        var away = hp2 + bestDir * 3.2f; heckler.Goal = away; heckler.HasGoal = true; var side = Vector3.Cross(Vector3.up, bestDir);
        foreach (var w in Walker.All)   // 그래도 길에 걸리는 경찰은 옆으로 비켜선다
            if (w != heckler && !near.Contains(w) && w.role == Walker.Role.Escort && SegDist(w.transform.position, hp2, away + bestDir * .6f) < .8f)
            { float sg = Mathf.Sign(Vector3.Dot(w.transform.position - hp2, side)); if (sg == 0) sg = 1; w.Goal = w.transform.position + side * sg * .9f; w.speed = 1; w.HasGoal = true; }
        Debug.Log($"STREET exit dir {bestDir} clear {bestClear:F2}");
        // 양옆에 붙어 같이 걷는다. 각자 지금 서 있는 쪽을 맡는다(반대쪽을 맡으면 남자 쪽으로 파고들어 겹쳤다)
        var sides = near.Select(w => Vector3.Dot(w.transform.position - hp2, side)).ToList();
        for (int i = 0; i < near.Count; i++)
        {
            float sg = near.Count == 2 ? (sides[i] >= sides[1 - i] ? 1 : -1) : Mathf.Sign(sides[i] == 0 ? 1 : sides[i]);
            var w = near[i]; w.march = false; w.speed = 1.0f; w.Goal = away + side * (.6f * sg) - bestDir * .15f; w.HasGoal = true;
        }
        yield return new WaitForSeconds(2f);
    }
    // 남자는 비워 둔 제 자리로 걸어 돌아간다. 행진은 장면이 끝날 때까지 멈춰 둔다(다시 걸리면 서 있는 경찰과 겹쳤다)
    // 물러서기에서만 쓴다: 남자가 비워 둔 제 자리로 걸어 돌아간다
    void Back() { heckler.ReachW = 0; heckler.Busy = false; heckler.march = true; heckler.Anger = .2f; heckler.speed = 1.1f; heckler.Goal = heckler.Slot(); heckler.HasGoal = true; }
    static float SegDist(Vector3 p, Vector3 a, Vector3 b) { p.y = a.y = b.y = 0; var ab = b - a; float k = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); return (p - (a + ab * k)).magnitude; }
    void Act(int body, int arms, float w) { var c = heckler.scene; if (c != null && c.Length > 4) heckler.Act(c[body], c[arms], w); }
    /// 카메라 앞(앞으로 f, 위아래 y) 자리
    Vector3 CamAt(float f, float y) => cam.transform.position + cam.transform.forward * f + Vector3.up * y;
    /// 주먹을 쥐고 카메라 쪽으로 천천히 흔든다
    Coroutine fist; void StopFist() { if (fist != null) StopCoroutine(fist); fist = null; heckler.ReachHint = Vector3.zero; }
    IEnumerator Fist(float hold)
    {
        var h = heckler.transform; float t0 = Time.time;
        IEnumerator Run(float from, float to, float dur)
        {
            for (float k = 0; k < 1; k += Time.deltaTime / dur)
            {
                float t = Time.time - t0; Vector3 F = h.forward, R = h.right, U = Vector3.up;
                heckler.Reach = h.position + U * (1.38f + Mathf.Sin(t * 5.5f) * .05f) + F * .42f + R * .14f; heckler.ReachHint = h.position + U * 1.05f + R * .5f;
                heckler.ReachW = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, k)) * .9f; yield return null;
            }
        }
        yield return Run(0, 1, .4f); yield return Run(1, 1, hold); yield return Run(1, 0, .5f);
        heckler.ReachW = 0; heckler.ReachHint = Vector3.zero;
    }
    /// 남자가 오른손을 뻗었다가 거둔다
    IEnumerator ReachFor(Vector3 at, float hold)
    {
        StopFist();
        heckler.Reach = at;
        for (float k = 0; k < 1; k += Time.deltaTime / .45f) { heckler.ReachW = k; yield return null; }
        heckler.ReachW = 1; yield return new WaitForSeconds(hold);
        for (float k = 1; k > 0; k -= Time.deltaTime / .6f) { heckler.ReachW = Mathf.Min(heckler.ReachW, k); yield return null; }
        heckler.ReachW = 0;
    }

    void Finish(string head, string body)
    {
        done = true; outcome = head;
        end = El(root, "end"); end.pickingMode = PickingMode.Position; var c = El(end, "end-card");
        Text(c, "end-title", head); Text(c, "end-text", body);
        Text(c, "end-text", $"사진 {photos}장 · 행진을 찍은 사진 {marchShots}장 · 얼굴이 크게 나온 사진 {faceShots}장");
        Text(c, "end-hint", "본 것(사실)과 느낀 것(인상)을 나눠 적자. 구호의 내용은 그대로 옮기지 않고, 누가 무엇을 외쳤는지로 적는다.");
        var again = new Button(() => UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex)) { text = "다시 하기" }; again.AddToClassList("again"); c.Add(again);
        var back = new Button(() => UnityEngine.SceneManagement.SceneManager.LoadScene(0)) { text = "취재 수첩으로" }; back.AddToClassList("again"); back.AddToClassList("again2"); c.Add(back);
    }

    // ---------- 자동 시연: -street 폴더 선택 [-film] ----------
    IEnumerator Demo(string dir, string pick, bool film)
    {
        int n = 0; void Shot(string s) { Debug.Log($"SHOT {s} t {Time.time:F1} heckler {heckler?.transform.position}"); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, s + ".png")); }
        if (film) { Time.captureFramerate = 24; StartCoroutine(Film(dir)); }
        StartCoroutine(Trace());
        float t0 = Time.time; float Yaw(float a) => yaw = a;
        if (!film)   // 점검: 깃발 든 사람 가슴 앞 1m에서 손을 찍는다
        {
            yield return new WaitForSeconds(3f); freeze = true;
            var fw = Walker.All.Where(w => w.prop != null && w.prop.name == "flag").OrderBy(w => (w.transform.position - cam.transform.position).sqrMagnitude).First();
            var ft = fw.transform; cam.transform.position = ft.position + ft.forward * 1.0f + ft.right * .35f + Vector3.up * 1.25f; cam.transform.LookAt(ft.position + Vector3.up * 1.05f);
            yield return null; Shot("flagcheck"); yield return null; yield return null; freeze = false;
        }
        while (!incident && Time.time - t0 < 70)
        {
            // 천천히 둘러보다 행진이 가까이 오면 찍는다
            float k = Time.time - t0; yaw = 262 + Mathf.Sin(k * .3f) * 28; pitch = 1 + Mathf.Sin(k * .4f) * 2;
            if (heckler != null && (heckler.transform.position - pos).magnitude < 14 && k > 8 && (int)(k * 10) % 25 == 0) { yaw = Quaternion.LookRotation(heckler.transform.position - pos).eulerAngles.y; Snap(); }
            if (!film && (int)(k * 10) % 30 == 0) Shot($"s{n++:00}");
            yield return null;
        }
        yield return new WaitUntil(() => choosing); if (!film) Shot("choice"); yield return new WaitForSeconds(1);
        int idx = Array.IndexOf(new[] { "badge", "back", "shoot", "police" }, pick); picks[Mathf.Max(0, idx)]();

        yield return new WaitUntil(() => done); yield return new WaitForSeconds(2); if (!film) Shot("end");
        Debug.Log($"STREET badmix {Walker.BadMix}"); Debug.Log($"STREET outcome {outcome} photos {photos} march {marchShots} face {faceShots} fps {Time.frameCount / Time.time:F0}");
        yield return new WaitForSeconds(film ? 1 : .5f); Application.Quit();
    }
    /// 점검용 기록: 시비가 시작되면 0.25초마다 남자·경찰 둘의 자리와, 35cm 안으로 겹친 사람 수
    IEnumerator Trace()
    {
        yield return new WaitUntil(() => incident);
        while (!done)
        {
            var key = new List<Walker> { heckler }; key.AddRange(Walker.All.Where(w => w.role == Walker.Role.Escort && w.HasGoal));
            var sb = new System.Text.StringBuilder($"STREET trace t {Time.time:F2}");
            foreach (var k in key) { int over = Walker.All.Count(o => o != k && Vector3.Distance(Flat(o.transform.position), Flat(k.transform.position)) < .35f); sb.Append($" | {k.name} {k.transform.position.x:F2},{k.transform.position.z:F2} goal {k.HasGoal} over {over}"); }
            Debug.Log(sb.ToString()); yield return new WaitForSeconds(.25f);
        }
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    IEnumerator Film(string dir) { int f = 0; while (true) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f{++f:00000}.png")); } }
}
