using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Moves;

/// 3D 찻집 무대. 인물의 표정, 동작, 카메라를 맡는다. 무엇을 할지는 InterviewScreen이 정한다.
public class Stage : MonoBehaviour
{
    /// 대사 파일의 act에 쓸 수 있는 동작과 걸리는 시간(초)
    public static readonly Dictionary<string, float> Acts = new Dictionary<string, float>
    { ["glasses"] = 2.6f, ["cup"] = 5.1f, ["drop"] = 6.2f, ["away"] = 2f, ["door"] = 2.2f, ["pause"] = 2f, ["hat"] = 2.4f, ["smoke"] = 3.6f };

    public GameObject actorGo;
    /// 인물 한 명의 몸. 안경과 모자는 없을 수 있다
    [System.Serializable] public class Cast { public string id; public GameObject body; public Transform glasses, brim; public Take[] takes; public bool smokes; }
    public Transform cig, cigTip, cigPaper, cigChar, ashtray, saucer, tableCig, tableEmber; public ParticleSystem wisp, breath; public ParticleSystem haze, flake, faint; public Transform smudge, ashBit, cigAsh; public Vector3 ashHome, smokeAsh;
    /// 담배를 입에 문 동안에는 말하지 않는다
    public bool MouthFull => drag > .35f && drag < 2.25f;
    public Cast[] cast; Cast who;
    public Transform cup, chair, pool, drop, draft;
    public GameObject coffeeIn;
    public AnimationClip up, walk;
    // 실제 사람의 동작 기록에서 컵이나 얼굴에 부딪히지 않는 구간만 골라 둔 것
    [System.Serializable] public class Take { public AnimationClip clip; public float start, end; public string kind; }
    public Camera cam;
    public Volume vol;
    public ReflectionProbe probe;
    public PhysicsMaterial slick;
    public Vector3 seat, cupHome;

    public bool Talking;
    public float Tension;        // 0~1
    public float FrameLeft;      // 0이면 인물이 가운데, 1이면 질문 칸만큼 왼쪽
    public bool DraftShown;
    public bool Busy => act != "" && T < Acts[act];
    public bool Gone => leaveAt >= 0 && Time.time - leaveAt > (angryExit || hurry ? 4.6f : 5.1f);

    Actor a; Puppet pup; Vector3 gl0; Quaternion gr0; DepthOfField dof;
    string face = "calm", act = "", shot = "wide";
    float actAt, shotAt, leaveAt = -1, spillAt = -1, talkW, frame, poolR, nextBlink = 2, blinkAt = -9, draftW;
    bool angryExit; Rigidbody rb, chairRb; Vector3 chair0;
    readonly Dictionary<string, float> now = new Dictionary<string, float>();
    readonly List<(Transform t, Vector3 v)> drops = new List<(Transform, Vector3)>();
    float T => (Time.time - actAt) * tempo;   // 같은 동작도 할 때마다 빠르기가 조금 다르다
    float tempo = 1;

    static readonly Dictionary<string, (string, float)[]> Faces = new Dictionary<string, (string, float)[]>
    {
        ["calm"] = new[] { ("BrowInnerUp", .12f) },
        ["soft"] = new[] { ("BrowInnerUp", .3f), ("MouthSmile", .45f), ("EyeSquint", .15f) },
        ["annoyed"] = new[] { ("BrowDown", .65f), ("MouthFrown", .35f), ("EyeSquint", .3f), ("MouthPress", .4f) },
        ["angry"] = new[] { ("BrowDown", 1f), ("MouthFrown", .8f), ("NoseSneer", .5f), ("EyeSquint", .4f) },
        ["worried"] = new[] { ("BrowInnerUp", .9f), ("MouthPress", .5f), ("MouthFrown", .3f) },
        ["nervous"] = new[] { ("BrowInnerUp", 1f), ("MouthPress", .7f), ("MouthFrown", .2f) },
        ["side"] = new[] { ("BrowInnerUp", .25f), ("MouthPress", .5f), ("EyeSquint", .25f) },
        ["wide"] = new[] { ("EyeWide", .9f), ("BrowInnerUp", .5f) },
    };

    readonly (string s, Vector3 p, Quaternion q, Vector3 e)[] hold = new (string, Vector3, Quaternion, Vector3)[2]; readonly Dictionary<Transform, Quaternion> fingers = new Dictionary<Transform, Quaternion>(), trunk = new Dictionary<Transform, Quaternion>();
    void Awake()
    {
        a = actorGo.AddComponent<Actor>(); a.Init(); chair0 = chair.position;
        vol.profile.TryGet(out dof);
        Physics.defaultContactOffset = .002f;
        foreach (var c in cast) c.body.SetActive(false);
        if (Case.Current != null) Enter(Case.Current);
    }
    /// 이 사람을 자리에 앉힌다. 동작을 재생하기 전에 한 번만 부른다
    public void Enter(string id)
    {
        who = System.Array.Find(cast, c => c.id == id); who.body.SetActive(true);
        pup = new Puppet(who.body, a, 1.09f) { TableY = .7525f, TableXZ = new Vector4(-.46f, .46f, -.11f, .61f) };
        if (who.glasses) { gl0 = who.glasses.localPosition; gr0 = who.glasses.localRotation; }
        cur = Pickup("still"); curT = cur.start + 1;
        // 포갠 손의 자리를 기억해 둔다. 무언가 할 때 말고는 손이 여기서 움직이지 않는다
        var basis = System.Array.Find(who.takes, x => x.kind == "still"); basis.clip.SampleAnimation(actorGo, basis.start + 1); Place(seat, 180); var pv = a.Bone("Pelvis").position; actorGo.transform.position += new Vector3(.05f - pv.x, 0, .9f - pv.z);
        for (int i = 0; i < 2; i++) { var s = i == 0 ? "L" : "R"; hold[i] = (s, a.Bone(s + " Hand").position, a.Bone(s + " Hand").rotation, a.Bone(s + " Forearm").position); }
        foreach (var b in a.Bones) if (b.Key.Contains(" Finger")) fingers[b.Value] = b.Value.localRotation; else if (b.Key.EndsWith(" Pelvis") || b.Key.Contains(" Spine") || b.Key.EndsWith(" Clavicle")) trunk[b.Value] = b.Value.localRotation;
        tip = cigTip.GetComponent<MeshRenderer>().material; ashGlow = cigAsh.GetComponent<MeshRenderer>().material; nextDrag = Time.time + 5.5f; nextTap = Time.time + 12;
        if (!who.smokes) return;
        cupHome = new Vector3(-.13f, .76f, .29f); saucer.position = new Vector3(-.13f, .753f, .29f); ashtray.position = smokeAsh; tableCig.gameObject.SetActive(false); tableEmber.gameObject.SetActive(false); cig.gameObject.SetActive(true);
        pup.FindLips(); Debug.Log("CIG " + pup.Fit(.0033f));
    }
    void Start() => probe.RenderProbe();

    public void React(string faceId, string actId)
    {
        face = faceId != null && Faces.ContainsKey(faceId) ? faceId : "calm";
        string shown = !string.IsNullOrEmpty(actId) && Acts.ContainsKey(actId) ? actId : "";
        if (spillAt >= 0 && (shown == "cup" || shown == "drop")) shown = "";   // 컵을 이미 떨궜다
        act = shown; actAt = Time.time; tempo = Random.Range(.9f, 1.12f);
        if (act == "hat" && Time.time - dragAt < 3f) actAt = dragAt + 3f;   // 담배를 내린 뒤에 모자를 만진다
        nextTake = Mathf.Min(nextTake, Time.time + (act == "" ? Random.Range(.4f, 1.6f) : 0)); leanKick = face == "angry" ? 5 : face == "annoyed" ? -3 : face == "wide" ? -5 : face == "soft" ? -2 : 2;
        Cut(act == "glasses" || act == "hat" ? "glasses" : act == "cup" ? "cup" : act == "drop" ? "hand" : act == "away" || face == "side" ? "profile"
            : face == "calm" || face == "annoyed" ? "wide" : "close");
    }
    public void Leave(bool angry)
    {
        if (leaveAt >= 0 || downAt >= 0 || leaving) return;
        if (who.smokes) { leaving = true; downAt = Time.time; up0 = smokeFace.z; dragAt = tapAt = -9; angryExit = angry; face = angry ? "angry" : "annoyed"; act = ""; return; }   // 마지막 한 모금을 깊게 빨고, 눌러 끄고 급히 나간다
        Go(angry);
    }
    void Go(bool angry) { leaveAt = Time.time; angryExit = angry; face = angry ? "angry" : "calm"; act = ""; Cut("exit"); }
    void Cut(string s) { if (s == shot) return; shot = s; shotAt = Time.time; }

    void LateUpdate()
    {
        if (who == null) { Empty(); return; }
        float t = Time.time, dt = Mathf.Min(Time.deltaTime, .05f), at = T, st = leaveAt < 0 ? -1 : t - leaveAt;
        if (downAt >= 0 && leaveAt < 0)
        {
            float q = t - downAt; Cut(q < 1.55f ? "close" : "ash");
            if (q > 3.45f) { Go(angryExit); hurry = true; st = 0; }
        }
        if (act != "" && at > Acts[act] + .3f) { if (act == "drop" || act == "cup") Cut("close"); act = ""; }
        if (act == "drop" && at > 2.6f && at < 6) Cut("spill");
        float Ease(float from, float to, float speed) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-dt * speed));
        bool A(string n) => act == n;

        // ---- 몸: 동작 기록을 이어 붙인다 ----
        var glasses = who.glasses; if (glasses) { glasses.localPosition = gl0; glasses.localRotation = gr0; }
        Body(t, dt);
        Breathe(t, dt, st);
        if (st >= 0) Exit(st);
        else Gaze(t, dt, at);
        if (st < 0) seated = Grab(a);
        Look(t, dt, at);

        // ---- 안경을 고쳐 쓴다 ----
        float gw = A("glasses") && glasses ? Bell(.15f, .85f, 1.65f, 2.35f, at) : 0;
        if (gw > 0)
        {
            Vector3 f = a.FaceForward, u = a.FaceUp; HoldGlasses(a, glasses, gw);
            float p = Bell(.8f, 1.05f, 1.35f, 1.65f, at); glasses.position += u * (.0055f * p) - f * (.003f * p);
        }
        // ---- 모자챙을 만진다 ----
        float bw = A("hat") && who.brim ? Bell(.1f, .75f, 1.5f, 2.2f, at) : 0;
        if (bw > 0) { Vector3 f = a.FaceForward, u = a.FaceUp, r = -Vector3.Cross(u, f).normalized; if (Vector3.Dot(a.Bone("R UpperArm").position - a.Bone("Head").position, r) < 0) r = -r; a.Pinch("R", who.brim.position, r * .75f - u - f * .1f, u - r * .35f - f * .2f, -f * .6f - r * .6f, .4f, bw); gw = bw; }
        // ---- 찻잔 ----
        float cr = 0, lift = 0, lift2 = 0; var cupPos = cupHome;
        if (st < 0 && A("cup"))
        {
            cr = Bell(.3f, 1.1f, 4.2f, 5f, at); lift = Bell(1.2f, 2.2f, 2.9f, 3.8f, at);
            cupPos += new Vector3(-.03f - .02f * Mathf.Sin(lift * 3.14f), .2f, .12f) * lift + new Vector3(Mathf.PerlinNoise(t, 1) - .5f, Mathf.PerlinNoise(t, 3) - .5f, 0) * (.012f * lift);
        }
        if (st < 0 && A("drop"))
        {
            cr = Bell(.9f, 1.7f, 4.8f, 5.6f, at); lift2 = S(1.8f, 2.8f, at);
            cupPos += new Vector3(-.03f, .13f, .06f) * lift2; float sh = S(1.6f, 2.7f, at) * .006f; cupPos += new Vector3(Mathf.Sin(t * 61), Mathf.Sin(t * 73 + 1), Mathf.Sin(t * 53 + 2)) * sh;
        }
        rest = Ease(rest, st < 0 && who.smokes ? 1 - bw : 0, 5); float put = Mathf.Max(cr, rest);
        if (put > .01f && st < .2f)   // 남은 오른손은 책상에 내려놓는다
        {
            var h = a.Bone("R Hand"); var hq = h.rotation; a.Reach("R", h.position + new Vector3(-.05f, -.06f, -.02f) * Mathf.SmoothStep(0, 1, put), a.Bone("R Forearm").position - a.Bone("R UpperArm").position, 1);
            h.rotation = Quaternion.AngleAxis(55 * Mathf.SmoothStep(0, 1, put), (a.Bone("R Finger2").position - h.position).normalized) * hq;
        }
        bool carry = false;
        if (cr > 0)
        {
            HoldCup(a, (rb == null ? cupPos : cupHome + new Vector3(-.03f, .13f, .06f) + new Vector3(.03f, .1f, .1f) * S(3.0f, 3.35f, at)) + Vector3.up * (.14f * cr * (1 - cr)), cr);
            carry = rb == null && cr > .97f && Mathf.Max(lift, lift2) > .01f;
            if (carry) cupPos = GripAt(a) - CupYaw * Hole;   // 손이 컵을 들고 간다
        }
        if (rb == null) cup.SetPositionAndRotation(cupPos, CupYaw * Quaternion.Euler(lift2 * Mathf.Sin(t * 40) * 3, 0, lift2 * Mathf.Sin(t * 47) * 3));

        float stand = S(1f, 2.1f, Rise(st));
        if (Rise(st) > 1.3f) pup.TableY = -1;
        pup.Calm = act == "" && st < 0 && downAt < 0 && t - settled > 1.2f; if (act != "") settled = t;
        pup.Sync(1 - S(.3f, 1.5f, Rise(st)), stand, 0, gw, dt);
        Smoke(t, dt, st);
        if (carry) cup.position += pup.Grip - GripAt(a);
        if (rb == null && A("drop") && at >= 2.95f) Spill(t);
        Liquid(t, dt);
        pup.Bake();
        if (Check) Measure(t, dt);

        draftW = Ease(draftW, DraftShown ? 1 : 0, 4); draft.gameObject.SetActive(draftW > .01f);
        draft.position = Vector3.Lerp(new Vector3(-.12f, .78f, -.5f), new Vector3(.02f, .7545f, .2f), draftW);
        Shoot(t, dt, st);
    }

    // ---------- 앉은 몸 ----------
    Take cur, prev; float curT, prevT, fade = 1, nextTake, lean, leanV, leanKick, sway, swayV;
    Take Pickup(string kind)
    {
        var l = new List<Take>(); foreach (var x in who.takes) if (x.kind == kind && x != cur) l.Add(x);
        if (l.Count == 0) foreach (var x in who.takes) if (x.kind == "still") l.Add(x);
        return l[Random.Range(0, l.Count)];
    }
    void Body(float t, float dt)
    {
        curT += dt; prevT += dt; fade = Mathf.Min(1, fade + dt / 1.1f);
        bool quiet = act != "" && act != "pause" && act != "away" || drag > 0 && drag < 3.2f;            // 손으로 뭔가 하는 동안은 앉은 자세를 잔잔하게 둔다
        bool late = curT > cur.end - 1.1f, want = t > nextTake && (!quiet || cur.kind != "still");
        if (fade >= 1 && (late || want))
        {
            string kind = quiet ? "still" : Random.value < Tension * .8f ? "nervous" : Talking ? (Random.value < .6f ? "talk" : "still") : Random.value < .5f ? "still" : "talk";
            prev = cur; prevT = curT; cur = Pickup(kind); curT = cur.start + Random.value * Mathf.Max(0, cur.end - cur.start - 5) * .6f; fade = 0; nextTake = t + Random.Range(4f, 9f);
        }
        if (fade < 1 && prev != null)
        {
            prev.clip.SampleAnimation(actorGo, Mathf.Min(prevT, prev.clip.length)); Place(seat, 180); var p = Grab(a);
            cur.clip.SampleAnimation(actorGo, curT); Place(seat, 180); Mix(p, Grab(a), Mathf.SmoothStep(0, 1, fade));
        }
        else { cur.clip.SampleAnimation(actorGo, curT); Place(seat, 180); }
        foreach (var b in trunk) b.Key.localRotation = Quaternion.Slerp(b.Value, b.Key.localRotation, .5f);
        // 기록마다 앉은 자리가 조금씩 달라서 골반을 의자에 맞춘다
        var pel = a.Bone("Pelvis").position; actorGo.transform.position += new Vector3(.05f - pel.x, 0, .9f - pel.z);
    }
    /// 손은 책상에 둔 채 몸통만 숨쉬고, 다가오고, 물러난다
    void Breathe(float t, float dt, float st)
    {
        if (st >= 0) return;
        var keep = hold; foreach (var b in fingers) b.Key.localRotation = b.Value;
        float reach = act == "cup" ? Bell(.1f, .9f, 4.1f, 5f, T) * 4 : act == "drop" ? Bell(.6f, 1.5f, 2.9f, 3.2f, T) * 4 - Bell(3f, 3.25f, 4.6f, 6, T) * 7 : act == "glasses" || act == "hat" ? Bell(0, .7f, 1.6f, 2.4f, T) * 3 : 0;
        leanKick = Mathf.Lerp(leanKick, 0, 1 - Mathf.Exp(-dt * .35f));
        float goal = leanKick + reach + (downAt >= 0 ? S(1.3f, 2f, t - downAt) * 13 : 0) + Tension * 2.5f + (Mathf.PerlinNoise(t * .13f, 2) - .5f) * 5 + talkW * (Mathf.PerlinNoise(t * 1.1f, 6) - .45f) * 4;
        lean = Mathf.SmoothDamp(lean, goal, ref leanV, .42f); sway = Mathf.SmoothDamp(sway, (Mathf.PerlinNoise(t * .17f, 8) - .5f) * 5 + (act == "cup" || act == "drop" ? Bell(.2f, 1, 4, 5, T) * -2.5f : 0), ref swayV, .6f);
        float breath = Mathf.Sin(t * (1.5f + Tension * 1.3f)) * (.5f + Tension * .5f);
        Vector3 r = actorGo.transform.right, f = actorGo.transform.forward;
        foreach (var (b, w) in new[] { ("Spine", .45f), ("Spine1", .35f), ("Spine2", .2f) }) a.Bone(b).rotation = Quaternion.AngleAxis(lean * w, r) * Quaternion.AngleAxis(sway * w, f) * a.Bone(b).rotation;
        a.Bone("Spine2").rotation = Quaternion.AngleAxis(-breath * .6f, r) * a.Bone("Spine2").rotation;
        a.Bone("Neck").rotation = Quaternion.AngleAxis(-lean * .45f + breath * .4f, r) * Quaternion.AngleAxis(-sway * .5f, f) * a.Bone("Neck").rotation;
        foreach (var k in keep)
        {
            var sh = a.Bone(k.s + " UpperArm").position;
            a.Reach(k.s, k.p, k.e - sh, 1); a.Bone(k.s + " Hand").rotation = k.q;
        }
    }

    // ---------- 시선 ----------
    Vector3 headTo = new Vector3(-.15f, 1.27f, -1.2f), headV; Vector2 eyeGoal, eyeNow; float nextGlance, glanceEnd, nod, nodV, nodKick; bool glancing; float awayNow, doorNow, downNow;
    void Gaze(float t, float dt, float at)
    {
        bool shy = face == "side" || act == "away";
        // 눈을 맞추다가 가끔 딴 데를 본다. 긴장하거나 생각하며 말할 때 더 자주 본다
        if (t > nextGlance)
        {
            glancing = Random.value < (Talking ? .45f : .2f) + (face == "nervous" || face == "worried" ? .25f : 0);
            float side = Random.value < .6f ? -1 : 1;
            eyeGoal = glancing ? new Vector2(side * Random.Range(.35f, .75f), Random.Range(-.5f, .15f)) : new Vector2(Random.Range(-.07f, .07f), Random.Range(-.06f, .06f));
            nextGlance = t + (glancing ? Random.Range(.5f, 1.5f) : Random.Range(.7f, 2.8f)); if (Random.value < .35f) nextBlink = Mathf.Min(nextBlink, t);
        }
        Vector2 g = eyeGoal;
        doorNow = act == "door" ? Bell(0, .25f, 1.3f, 1.7f, at) : 0; downNow = act == "cup" ? Bell(.15f, .4f, 3.9f, 4.3f, at) : act == "drop" ? Mathf.Max(Bell(.7f, 1f, 1.9f, 2.2f, at), S(3, 3.2f, at)) : 0; awayNow = shy ? 1 : 0;
        if (shy) g = new Vector2(-.8f + (eyeGoal.x * .2f), -.05f); if (doorNow > .1f) g = new Vector2(.85f * doorNow, 0); if (downNow > .1f) g = new Vector2(.15f, -.75f * downNow);
        eyeNow = Vector2.Lerp(eyeNow, g, 1 - Mathf.Exp(-dt * 26));            // 눈이 먼저 빠르게 가고
        var want = new Vector3(-.15f, 1.27f, -1.2f);
        want += new Vector3(g.x * .55f, g.y * .22f, 0);
        want = Vector3.Lerp(want, new Vector3(-3f, 1.35f, .6f), awayNow * .9f); want = Vector3.Lerp(want, new Vector3(3f, 1.35f, .3f), doorNow * .9f); want = Vector3.Lerp(want, new Vector3(.2f, .8f, .3f), downNow * .55f);
        headTo = Vector3.SmoothDamp(headTo, want, ref headV, Mathf.Lerp(.42f, .24f, Mathf.Max(doorNow, awayNow)));   // 고개는 늦게 따라간다
        float turn = Mathf.Clamp01(Mathf.Abs(headTo.x + .15f) / 1.5f);
        a.LookAt(headTo, Mathf.Lerp(.45f + turn * .25f, .85f, smokeFace.z), a.FaceForward);   // 담배를 물 때는 고개를 덜 돌린다
        // 말끝에서 고개를 끄덕이고, 말할 때 조금씩 흔들린다
        nodV += (-nod * 60 - nodV * 9 + nodKick * 60) * dt; nodKick = Mathf.Lerp(nodKick, 0, 1 - Mathf.Exp(-dt * 12)); nod += nodV * dt;
        float worry = face == "worried" ? 5 : face == "nervous" ? 3 : face == "angry" ? -2 : 0; worryNow = Mathf.Lerp(worryNow, worry, 1 - Mathf.Exp(-dt * 2));
        Vector3 r = actorGo.transform.right, f = actorGo.transform.forward, u = Vector3.up; var head = a.Bone("Head");
        float shake = act == "" && face == "annoyed" ? Mathf.Sin(t * 7) * 2.2f * talkW : 0;
        head.rotation = Quaternion.AngleAxis(nod + worryNow + smokeFace.z * 4 - smokeFace.y * 5 + talkW * (Mathf.PerlinNoise(t * 2.3f, 1) - .5f) * 6, r) * Quaternion.AngleAxis((Mathf.PerlinNoise(t * .5f, 4) - .5f) * 5 + talkW * (Mathf.PerlinNoise(t * 1.6f, 11) - .5f) * 5, f) * Quaternion.AngleAxis(shake + talkW * (Mathf.PerlinNoise(t * 1.3f, 15) - .5f) * 6, u) * head.rotation;
    }
    float worryNow;

    // ---------- 얼굴 ----------
    float open, wide, round, shut; Vector4 mouth; float mouthAt, brow;
    /// 지금 말하는 글자. 모음으로 입 모양을, 받침과 첫소리로 입술 닫기를 정한다
    public void Speak(char c)
    {
        if (c == '.' || c == '?' || c == '!') { nodKick = Random.Range(3f, 6f); mouth = Vector4.zero; return; }
        if (c == ',' || c == '…' || c == ' ') { if (c != ' ') mouth = Vector4.zero; if (c == ' ' && Random.value < .3f) { nodKick = Random.Range(1f, 3f); brow = Random.Range(.1f, .35f); } return; }
        if (c < 0xAC00 || c > 0xD7A3) return;
        int k = c - 0xAC00, first = k / 588, vowel = k % 588 / 28, last = k % 28;
        float v = Random.Range(.8f, 1.15f);
        //  ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ
        mouth = new Vector4(Open[vowel] * v, Wide[vowel] * v, Rnd[vowel] * v, first == 6 || first == 7 || first == 8 || first == 17 || last == 16 || last == 17 ? 1 : 0);
        mouthAt = Time.time;
    }
    static readonly float[] Open = { .55f, .42f, .5f, .4f, .42f, .34f, .4f, .32f, .25f, .45f, .4f, .3f, .24f, .16f, .34f, .3f, .2f, .16f, .14f, .16f, .18f };
    static readonly float[] Wide = { .2f, .5f, .2f, .5f, .1f, .5f, .1f, .5f, 0, .1f, .2f, .1f, 0, 0, 0, .2f, .3f, 0, .5f, .6f, .75f };
    static readonly float[] Rnd = { 0, 0, 0, 0, .1f, 0, .1f, 0, .8f, .4f, .3f, .6f, .8f, .95f, .6f, .5f, .6f, .95f, 0, 0, 0 };
    void Look(float t, float dt, float at)
    {
        float Ease(float from, float to, float speed) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-dt * speed));
        a.ClearFace();
        talkW = Ease(talkW, Talking ? 1 : 0, 6);
        if (t > nextBlink) { blinkAt = t; nextBlink = t + (Random.value < .15f ? .28f : Random.Range(1.4f, 5f) * (1.2f - Tension * .6f)); }   // 긴장할수록 자주, 가끔 두 번 깜빡인다
        a.Face("EyeBlink", Bell(0, .06f, .08f, .2f, t - blinkAt));
        foreach (var k in new List<string>(now.Keys)) now[k] = Ease(now[k], 0, 4.5f);
        foreach (var (k, v) in Faces[face]) { now.TryGetValue(k, out var o); now[k] = o + v * (1 - Mathf.Exp(-dt * 4.5f)) * Mathf.Lerp(.75f, 1.2f, Mathf.PerlinNoise(t * .6f, k.Length * 3.1f)); }
        brow = Ease(brow, 0, 3);
        foreach (var kv in now) a.Face(kv.Key, kv.Key == "MouthPress" ? kv.Value * (1 - talkW) * (1 - Mathf.Clamp01(smokeFace.z + smokeFace.y)) : kv.Key == "MouthFrown" || kv.Key == "MouthSmile" ? kv.Value * (1 - talkW * .6f) * (1 - Mathf.Clamp01(smokeFace.z + smokeFace.y) * .85f) : kv.Key == "BrowInnerUp" ? Mathf.Min(1, kv.Value + brow) : kv.Value);
        // 글자 앞부분에 입술을 닫고(ㅁㅂㅍ), 그다음 모음 모양으로 벌린다
        float into = t - mouthAt; bool rest = !Talking || into > .3f; float closed = mouth.w > 0 && into < .05f ? 1 : 0;
        open = Ease(open, rest ? 0 : mouth.x * (1 - closed), 20); wide = Ease(wide, rest ? 0 : mouth.y * (1 - closed), 14); round = Ease(round, rest ? 0 : mouth.z * (1 - closed), 14); shut = Ease(shut, closed * talkW, 24);
        a.Face("JawOpen", open); a.Face("MouthStretch", wide); a.Face("MouthFunnel", round); a.Face("MouthPress", shut * .7f);
        if (act == "drop") a.Face("EyeWide", Bell(2.95f, 3.1f, 4.2f, 4.8f, at) * .9f);
        if (who.smokes) { float suck = Mathf.Min(1, smokeFace.x), bl = smokeFace.y * (1 - talkW * .7f); a.Face("MouthPucker", Mathf.Max(suck * .95f, bl * .75f)); a.Face("JawOpen", bl * .2f + suck * .05f); a.Face("EyeSquint", suck * .6f); a.Face("BrowDown", suck * .35f); }
        a.Eyes(eyeNow.x, eyeNow.y - smokeFace.z * .28f - (face == "worried" ? .12f : 0));
    }

    void Place(Vector3 p, float yaw) => actorGo.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));

    /// 일어나 돌아서 문으로 걸어 나간다. 화가 났으면 의자를 밀친다
    float settled;
    Moves.Pose seated;
    /// 일어나는 동작의 시각. 천천히 시작한다. 1초까지 의자에서 몸을 돌리고 2.2초에 다 선다
    float Rise(float st) => st < 0 ? 0 : (angryExit ? 1.25f : hurry ? 1.15f : 1f) * (st - .22f * (1 - Mathf.Exp(-st / .22f)));
    const float StepAt = 1.9f;      // 이때 오른발을 내딛는 중이라 멈추지 않고 걸음으로 잇는다
    float cyc = -1, walkV, zWas; Vector3 path;
    void Exit(float st)
    {
        float ut = Rise(st); var pIdle = seated ?? Grab(a); var bip = a.Bones["Bip01"];
        up.SampleAnimation(actorGo, Mathf.Min(ut, up.length - .05f)); Place(seat, 180); var pu = Grab(a); Mix(pIdle, pu, S(0, .75f, st));
        float wt = 0, yaw = 90;
        if (ut > StepAt)
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); wt = exitW += dt; yaw = 90 + 18 * S(.5f, 2f, wt);
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var from = Grab(a); Vector3 fp = bip.position; Quaternion fq = bip.rotation;
            bool first = cyc < 0; if (first) { cyc = .72f; path = new Vector3(fp.x, 0, fp.z); walkV = .42f; }
            walkV = Mathf.Lerp(.42f, angryExit ? 1.08f : hurry ? 1.02f : .86f, S(0, 1.5f, wt)); if (!first) cyc += dt * walkV;   // 걸음은 서서히 빨라진다
            float loops = Mathf.Floor(cyc / walk.length); walk.SampleAnimation(actorGo, cyc - loops * walk.length); Place(Vector3.zero, yaw);
            float z = Vector3.Dot(bip.position, dir), total = z + 1.5f * loops; if (!first) path += dir * (total - zWas); zWas = total;
            actorGo.transform.position = path - dir * z;
            var to = Grab(a); Vector3 tp = bip.position; Quaternion tq = bip.rotation; float k = S(0, .75f, wt);
            Mix(from, to, k); bip.position = Vector3.Lerp(fp, tp, k); bip.rotation = Quaternion.Slerp(fq, tq, k);
        }
        // 다 일어선 뒤에도 앞으로 숙인 몸이 걸으면서 천천히 펴진다
        float lean2 = S(1.5f, 1.95f, ut) * (hurry || angryExit ? 13 : 9) * (1 - (hurry || angryExit ? .62f : .8f) * S(.2f, 2.2f, wt)); var ax = Vector3.Cross(Vector3.up, Quaternion.Euler(0, yaw, 0) * Vector3.forward);
        foreach (var (b, w) in new[] { ("Spine", .5f), ("Spine1", .35f), ("Spine2", .15f), ("Neck", -.55f) }) a.Bone(b).rotation = Quaternion.AngleAxis(lean2 * w, ax) * a.Bone(b).rotation;
        if (!angryExit) chair.position = chair0 + Vector3.forward * (.3f * S(.75f, 1.9f, ut));
        else if (chairRb == null && ut > 1.2f)
        {
            chairAt = Time.time; chairRb = chair.gameObject.AddComponent<Rigidbody>(); chairRb.mass = 5; chairRb.centerOfMass = new Vector3(0, .42f, .04f);
            chairRb.AddForceAtPosition(new Vector3(-1.5f, 1.5f, 12.5f), chair.TransformPoint(new Vector3(0, .82f, .2f)), ForceMode.Impulse);
            if (rb != null) { rb.AddForce(new Vector3(-.05f, .3f, -.12f), ForceMode.Impulse); rb.AddTorque(new Vector3(.02f, .01f, .03f), ForceMode.Impulse); }
        }
        if (Check) Debug.Log($"EXIT st {st:F2} ut {ut:F2} pelvis {a.Bone("Pelvis").position:F2} walk {walkV:F2}");
    }
    float exitW, chairAt = -9;

    void Spill(float t)
    {
        var mc = cup.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMaterial = slick;
        rb = cup.gameObject.AddComponent<Rigidbody>(); rb.mass = .2f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.maxAngularVelocity = 30; rb.linearVelocity = new Vector3(-.22f, .1f, -.5f); rb.angularVelocity = new Vector3(-7, 2, 5);
        coffeeIn.SetActive(false); spillAt = t;
        for (int i = 0; i < 150; i++)
        {
            float s = Random.Range(.0025f, .0085f), f = Random.Range(.3f, 1);
            var g = Instantiate(drop, cup.position + new Vector3(Random.Range(-.03f, .03f), .055f + Random.Range(-.01f, .02f), Random.Range(-.03f, .03f)), Quaternion.identity);
            g.gameObject.SetActive(true); g.localScale = Vector3.one * s;
            drops.Add((g, new Vector3(Random.Range(-.35f, .15f), Random.Range(.1f, .55f), Random.Range(-.75f, -.1f)) * f));
        }
    }
    void Liquid(float t, float dt)
    {
        for (int i = drops.Count - 1; i >= 0; i--)
        {
            var (tr, v) = drops[i]; v += Vector3.down * 9.8f * dt; tr.position += v * dt;
            float sp = Mathf.Clamp(v.magnitude * .55f, 1, 2.6f), b0 = tr.localScale.x; tr.up = v.normalized; tr.localScale = new Vector3(b0, b0 * sp, b0);
            if (tr.position.y < .756f)
            {
                bool onTable = Mathf.Abs(tr.position.x) < .45f && tr.position.z > -.1f && tr.position.z < .6f;
                if (onTable) { tr.position = new Vector3(tr.position.x, .7535f, tr.position.z); tr.rotation = Quaternion.identity; tr.localScale = new Vector3(b0 * Random.Range(1.6f, 3f), .0016f, b0 * Random.Range(1.6f, 3f)); }
                else Destroy(tr.gameObject);
                drops.RemoveAt(i); continue;
            }
            drops[i] = (tr, v);
        }
        if (spillAt < 0 || t < spillAt + .18f) return;
        pool.gameObject.SetActive(true); poolR = Mathf.Lerp(poolR, 1, dt * 1.7f); pool.localScale = new Vector3(poolR, 1, poolR);
    }

    /// 확인용: 손이 책상에 들어간 깊이와 갑자기 튀는 움직임을 잰다
    public bool Check; readonly Dictionary<string, (Vector3 p, Vector3 v)> was = new Dictionary<string, (Vector3, Vector3)>(); float worst, idleL, idleR, idleT; int jumps, n;
    public string Report => $"frames {n} worst depth {worst * 1000:F1}mm jumps {jumps} idle hands {idleL / Mathf.Max(.1f, idleT) * 1000:F0}/{idleR / Mathf.Max(.1f, idleT) * 1000:F0} mm/s";
    void Measure(float t, float dt)
    {
        n++; if (leaveAt < 0 && n % 3 == 0) { float d = pup.Depth(); if (d > .006f) Debug.Log($"DEPTH {t:F1} {d * 1000:F1}mm {pup.DepthAt} act {act} take {cur.kind}"); worst = Mathf.Max(worst, d); }
        foreach (var b in new[] { "head", "hand_l", "hand_r", "lowerarm_l", "lowerarm_r" })
        {
            var p = pup.B[b].position;
            if (was.TryGetValue(b, out var w)) { var v = (p - w.p) / dt; float acc = (v - w.v).magnitude / dt; if (act == "" && leaveAt < 0 && downAt < 0 && drag < 0 && tapW < .02f && b.StartsWith("hand") && n > 60) { if (v.magnitude > .04f) Debug.Log($"IDLE {t:F1} {b} {v * 1000} mm/s at {p:F3} face {face} tension {Tension:F2} lean {lean:F1} fade {fade:F2}"); if (b == "hand_l") idleL += v.magnitude * dt; else idleR += v.magnitude * dt; idleT += dt / 2; }
            if (n > 5 && acc > 45) { jumps++; Debug.Log($"JUMP {t:F2} {b} speed {v.magnitude:F2} acc {acc:F0} act {act} at {T:F2} fade {fade:F2} leave {leaveAt:F1}"); } was[b] = (p, v); }
            else was[b] = (p, Vector3.zero);
        }
    }

    /// 아무도 없는 찻집. 사람을 고르는 동안 보인다
    void Empty()
    {
        float t = Time.time; Wisp(tableEmber.position, .4f, Time.deltaTime); draft.gameObject.SetActive(false);
        cam.transform.position = new Vector3(-.2f + Mathf.Sin(t * .12f) * .12f, 1.26f, -1.25f); cam.transform.LookAt(new Vector3(.03f, 1.1f, .85f)); cam.fieldOfView = 44;
        if (dof != null) { dof.focusDistance.value = 1.7f; dof.focalLength.value = 60; dof.aperture.value = 5; }
    }
    // ---------- 담배 ----------
    /// 담배 든 손의 자세: 담배 자리, 손가락 방향, 엄지 방향, 손가락을 만 정도
    public static readonly (Vector3, Vector3, Vector3, float)[] Rests = {
        (new Vector3(.155f, .815f, .42f), new Vector3(-.9f, 0, -.42f), new Vector3(-.3f, .75f, .55f), 1f),      // 탁자에 두고 가만히
        (new Vector3(.15f, .83f, .40f), new Vector3(-.88f, -.1f, -.44f), new Vector3(-.35f, .7f, .55f), 1f) };  // 재떨이 위에서 재를 턺
    Material tip, ashGlow; float drag = -1, dragAt = -9, nextDrag, tapAt = -9, downAt = -1, rest, glow; bool laid;
    void Smoke(float t, float dt, float st)
    {
        if (!who.smokes) { Wisp(tableEmber.position, .4f, dt); return; }
        // 듣고 있을 때 한 모금. 대답 대신 피우는 동작도 같은 것을 쓴다
        bool free = !Talking && act == "" && !leaving && leaveAt < 0;
        if (act == "smoke" && T < .1f && t - dragAt > 3.5f) { dragAt = t; nextDrag = t + Random.Range(10f, 17f); }
        bool tapping = t - tapAt < 3.8f;
        if (free && t > nextDrag && !tapping) { dragAt = t; if (Check) Debug.Log($"DRAG frame {n} end {pup.CigEnd * 1000:F1}"); nextDrag = t + Random.Range(13f, 20f); nextTap = Mathf.Max(nextTap, t + Random.Range(4.4f, 6f)); }
        if (t > nextTap && t - dragAt > 4.2f && free) { tapAt = t; Cut("wide"); nextTap = t + Random.Range(9f, 14f); nextDrag = Mathf.Max(nextDrag, t + 4.5f); }
        drag = t - dragAt; if (drag > 6) drag = -1;
        float up = drag < 0 ? 0 : Bell(0, 1.05f, 2.0f, 3.2f, drag), pull = drag < 0 ? 0 : Bell(1.1f, 1.45f, 1.85f, 2.1f, drag), blow = drag < 0 ? 0 : Bell(2.35f, 2.55f, 3.4f, 4f, drag);
        // 재 털기: 재떨이 위로 옮겨 검지로 두 번 가볍게 건드린다. 그 밖에는 손을 움직이지 않는다
        float q = t - tapAt, beat = 0; tapW = Mathf.SmoothDamp(tapW, q < 2.25f && !leaving && act == "" ? 1 : 0, ref tapV, .24f);
        foreach (var b in new[] { 1.3f, 1.68f }) { beat = Mathf.Max(beat, Bell(b - .11f, b, b + .03f, b + .17f, q)); if (q >= b && q - dt < b && tapW > .6f && t - knockAt > .15f) { knockAt = t; if (Check) Debug.Log($"TAP frame {n} end {pup.CigEnd * 1000:F1}"); flake.transform.position = AshEnd; flake.Emit(4); DropAsh(); } }
        Ashes(t, dt);
        float tap = tapW, knock = Mathf.Exp(-(t - knockAt) * 16) * Mathf.Cos((t - knockAt) * 42);
        // 나갈 때: 급히 물고 깊게 빤 다음, 집어 쥐고 수직으로 눌러 비벼 끈다
        float e = downAt < 0 ? -1 : t - downAt, down = e < 0 ? 0 : S(1.5f, 2.05f, e), pinch = e < 0 ? 0 : S(1.55f, 1.95f, e), press = e < 0 ? 0 : S(2.08f, 2.28f, e), rub = e < 0 ? 0 : Bell(2.25f, 2.4f, 3.1f, 3.3f, e), let = e < 0 ? 0 : S(3.3f, 4.3f, e);
        if (e >= 0) { up = Mathf.Max(S(0, .5f, e) * (1 - S(1.5f, 2f, e)), up0 * (1 - S(1.5f, 2f, e))); pull = Bell(.5f, .75f, 1.4f, 1.6f, e) * 1.5f; blow = Bell(2.15f, 2.4f, 3.5f, 4.15f, e) * 1.5f; tap *= 1 - up; beat = knock = 0; }
        var (rp, rf, rt, rc) = Rests[0]; var (ap, af, aT, ac) = Rests[1];
        Vector3 restAt = rp, ashAt = smokeAsh + new Vector3(.004f, .056f, .004f) - pup.TapDir * pup.CigEnd;   // 담배 끝이 재떨이 위에 온다
        float turn = Mathf.Sin(e * 17) * rub, crush = 1 - .5f * press - .08f * rub;
        var stubAt = smokeAsh + new Vector3(-.004f, 0, .008f) + new Vector3(Mathf.Cos(e * 13), 0, Mathf.Sin(e * 13)) * (.0075f * rub);
        Vector3 place = Vector3.Lerp(restAt, ashAt, tap); place = Vector3.Lerp(place, stubAt + Vector3.up * (.0125f + (pup.CigEnd + .016f) * crush + .03f * (1 - press)), down);
        pup.IndexTap = Bell(.4f, 1.1f, 1.95f, 2.65f, q) * (1 - up) * (leaving ? 0 : 1); pup.IndexTouch = beat; pup.CigCurl = Mathf.Lerp(1, 0, up); pup.CigTilt = Mathf.Lerp(.12f, .22f, up);
        Vector3 fw = pup.Forward, uu = pup.Up, lf = -Vector3.Cross(uu, fw).normalized; if (lf.x < 0) lf = -lf;   // 그 사람의 왼쪽
        Vector3 mouth = pup.Lips + fw * .0035f + lf * .006f;
        // 입으로 갈 때는 몸에서 먼 쪽으로 둥글게 간다
        Vector3 goal = Vector3.Lerp(place, mouth, up) + (new Vector3(.05f, 0, -.07f)) * (4 * up * (1 - up) * .5f);
        float along = Mathf.Lerp(0, -.0255f, up); 
        Vector3 f0 = rf.normalized, t0 = rt.normalized, f2 = af.normalized, t2 = aT.normalized;
        Puppet.HandFor(fw * .62f + lf * .78f - uu * .1f, uu * .62f + fw * .5f - lf * .5f, out var f1, out var t1);      // 입에 물 때. 담배 옆면이 보인다
        float low = tap; Vector3 f = Vector3.Slerp(Vector3.Slerp(f0, f2, low), f1, up), th = Vector3.Slerp(Vector3.Slerp(t0, t2, low), t1, up);
        // 비벼 끄는 손: 손가락이 아래를 향하고 손목이 위에 있다. 좌우로 비튼다
        var f3 = Quaternion.AngleAxis(turn * 16, Vector3.up) * new Vector3(-.22f, -.86f, -.45f); var t3 = Quaternion.AngleAxis(turn * 22, Vector3.up) * new Vector3(-.95f, .1f, .25f);
        f = Vector3.Slerp(f, f3.normalized, down); th = Vector3.Slerp(th, t3.normalized, down);
        pup.Smoke(goal, along, f, th, Vector3.Slerp(Vector3.Slerp(new Vector3(.85f, -.4f, .35f).normalized, new Vector3(.6f, -1, -.05f).normalized, up), new Vector3(.95f, .25f, .35f).normalized, down), 1 - let, dt, pinch, e < 0 && up < .01f && tap < .01f);
        if (!laid)
        {
            var held = pup.Bent(Puppet.TapBend * Mathf.InverseLerp(.8f, 1, pup.IndexTouch) * pup.IndexTap + knock * 1.6f * tap); var stub = Quaternion.AngleAxis(turn * 24, Vector3.up) * Quaternion.FromToRotation(Vector3.up, new Vector3(.05f + .1f * turn, -1, .04f).normalized);
            cig.rotation = Quaternion.Slerp(held, stub, pinch); cig.localScale = new Vector3(1 + .12f * press, crush, 1 + .12f * press);
            cig.position = Vector3.Lerp(pup.HeldAt, pup.PinchAt - cig.rotation * Vector3.down * 0 + cig.rotation * Vector3.up * (.016f * crush), pinch);
            if (let > .02f) { laid = true; laidP = cig.position; laidQ = cig.rotation; laidAt = t; }
        }
        else { float k = S(0, .3f, t - laidAt); cig.position = Vector3.Lerp(laidP, smokeAsh + new Vector3(-.002f, .0165f, .006f), k); cig.rotation = Quaternion.Slerp(laidQ, Quaternion.FromToRotation(Vector3.up, new Vector3(.8f, -.28f, .5f).normalized), k); }
        bool dead = e > 2.35f; if (smudge) { smudge.gameObject.SetActive(e > 2.3f); smudge.position = smokeAsh + new Vector3(-.004f, .0115f, .008f); smudge.localScale = Vector3.one * Mathf.Clamp01((e - 2.3f) * 1.2f + .2f); }
        // 빨면 불이 붉게 살아나고 그만큼 종이가 타서 짧아진다. 가만히 있어도 아주 천천히 탄다
        glow = Mathf.Lerp(glow, dead ? 0 : .5f + Mathf.Min(1, pull) * 1.15f + Mathf.PerlinNoise(t * 2.2f, 4) * .22f, 1 - Mathf.Exp(-dt * (dead ? 6 : 7)));
        float burn = dead || laid ? 0 : Mathf.Min(dt * (.00012f + pull * .0055f), pup.CigEnd - Puppet.CigShort); pup.CigEnd -= burn; ashLen = Mathf.Min(.008f, ashLen + burn * .8f);
        float end = pup.CigEnd; cigPaper.localScale = new Vector3(1, end + .012f, 1); cigChar.localPosition = new Vector3(0, end, 0); cigTip.localPosition = new Vector3(0, end + .0007f, 0); cigAsh.localPosition = new Vector3(0, end + .0024f, 0);
        tip.SetColor("_EmissionColor", new Color(1, .055f, .008f) * (2f * glow)); ashGlow.SetColor("_EmissionColor", new Color(1, .06f, .01f) * (.42f * Mathf.Max(0, glow - .6f)));
        // 연기는 담배 끝을 따라간다. 재떨이에서는 털어 낸 재의 희미한 연기만 난다
        Wisp(Ember, e > 2.3f ? Mathf.Max(0, .5f - (e - 2.3f) * .22f) : Mathf.Max(0, 1 - pull), dt);
        faint.transform.position = smokeAsh + Vector3.up * .014f; var fe = faint.emission; fe.rateOverTime = e > 2.3f ? 9 : t - knockAt < 6 && knockAt > 0 ? 7 : 0;
        // 내뿜는 연기
        if (blow > 0) { breath.transform.position = pup.Lips + fw * .012f; breath.transform.rotation = Quaternion.LookRotation((fw - lf * .35f - uu * .12f).normalized, Vector3.up); }
        var em = breath.emission; em.rateOverTime = blow * 300; var hz = haze.emission; hz.rateOverTime = blow * 9; haze.transform.SetPositionAndRotation(breath.transform.position + breath.transform.forward * .16f, breath.transform.rotation);
        smokeFace = new Vector3(Mathf.Max(up * .55f * (e >= 0 ? 1 : S(.8f, 1.2f, drag)), pull), Mathf.Min(1, blow), up);
    }
    bool hurry; float up0, tapW, tapV, knockAt = -9, nextTap = 9; Vector3 laidP; Quaternion laidQ; float laidAt; Vector3 smokeFace; bool leaving;
    // ---------- 재 ----------
    readonly List<(Transform t, Vector3 v, float spin)> bitsOfAsh = new List<(Transform, Vector3, float)>(); float ashLen = .003f;
    Vector3 AshEnd => cig.TransformPoint(new Vector3(0, pup.CigEnd + .0024f + ashLen * .7f, 0));
    /// 두드린 자리에서 회색 재가 몇 조각 떨어진다
    void DropAsh()
    {
        int n = Random.Range(3, 5); ashLen = Mathf.Max(.0012f, ashLen - .0034f);
        for (int i = 0; i < n; i++)
        {
            float s = Random.Range(.0012f, i == 0 ? .0032f : .0021f); var g = Instantiate(ashBit, AshEnd + Random.insideUnitSphere * .0012f, Random.rotation); g.gameObject.SetActive(true);
            g.localScale = new Vector3(s, s * .6f, s * Random.Range(.8f, 1.5f)); bitsOfAsh.Add((g, new Vector3(Random.Range(-.03f, .03f), Random.Range(-.05f, 0), Random.Range(-.03f, .03f)), Random.Range(-200f, 200f)));
        }
    }
    void Ashes(float t, float dt)
    {
        cigAsh.localScale = new Vector3(1, ashLen / .0045f, 1);
        for (int i = bitsOfAsh.Count - 1; i >= 0; i--)   // 재는 가벼워서 천천히 떨어진다
        {
            var (g, v, sp) = bitsOfAsh[i]; v += Vector3.down * 2.6f * dt; v *= Mathf.Exp(-dt * 2.2f); v += new Vector3(Mathf.Sin(t * 9 + i * 2), 0, Mathf.Cos(t * 8 + i * 3)) * (.06f * dt); g.position += v * dt; g.Rotate(sp * dt, sp * .7f * dt, 0);
            bool tray = new Vector2(g.position.x - smokeAsh.x, g.position.z - smokeAsh.z).magnitude < .055f; float floor = tray ? smokeAsh.y + .0125f : .7535f;
            if (g.position.y < floor) { g.position = new Vector3(g.position.x, floor, g.position.z); bitsOfAsh.RemoveAt(i); } else bitsOfAsh[i] = (g, v, sp);
        }
    }
    Vector3 Ember => cig.TransformPoint(new Vector3(0, pup.CigEnd + .0015f, 0)); Vector3 wispAt; ParticleSystem.Particle[] bits;
    void Wisp(Vector3 p, float k, float dt)
    {
        float speed = (p - wispAt).magnitude / Mathf.Max(dt, .001f); if ((p - wispAt).magnitude > .5f) speed = 0; wispAt = p;
        wisp.transform.position = p; var em = wisp.emission; em.rateOverTime = 90 * k / (1 + speed * 2.5f);
        if (speed < .06f) return;
        // 담배가 자리를 옮기면 먼저 나온 연기는 빨리 흩어진다
        if (bits == null) bits = new ParticleSystem.Particle[wisp.main.maxParticles]; int n = wisp.GetParticles(bits); float cut = dt * Mathf.Min(6, speed * 14);
        for (int i = 0; i < n; i++) if ((bits[i].position - p).sqrMagnitude > .0016f) bits[i].remainingLifetime -= cut; wisp.SetParticles(bits, n);
    }

    void Shoot(float t, float dt, float st)
    {
        var hd = pup.EyeMid - pup.Up * .05f; float k = Mathf.Min(1, (t - shotAt) / 9), fov, ap = 5.6f, back = 1.6f, shake = 0; Vector3 cp, look;
        switch (shot)
        {
            case "glasses": cp = new Vector3(-.3f, 1.3f, -.02f); look = hd; fov = 34; break;
            case "close": cp = new Vector3(-.24f, 1.28f, -.04f + .05f * k); look = hd + Vector3.down * .02f; fov = 33; break;
            case "cup": cp = new Vector3(.5f - .06f * k, 1.2f, -.18f); look = new Vector3(.1f, 1.06f, .72f); fov = 43; break;
            case "profile": cp = new Vector3(-.08f, 1.29f, -.06f); look = hd + new Vector3(-.03f, .02f, 0); fov = 33; break;
            case "hand": cp = new Vector3(-.2f, 1.16f, -.3f + .06f * k); look = new Vector3(.1f, 1.06f, .72f); fov = 43; break;
            case "ash": cp = new Vector3(-.34f, 1.08f, -.22f); look = new Vector3(.08f, .93f, .45f); fov = 42; break;
            case "spill": cp = new Vector3(-.36f, 1.02f, -.16f); look = new Vector3(.1f, .86f, .42f); fov = 42; break;
            case "exit":
                float e = S(0, 3.2f, st); cp = new Vector3(-.2f + .25f * e, 1.2f + .12f * e, -.85f - .28f * e);
                look = Vector3.Lerp(new Vector3(.05f, 1.1f, .8f), new Vector3(Mathf.Clamp(hd.x * .55f, -.1f, .75f), 1.14f, .9f), e); fov = 47; ap = 8; back = 1; if (angryExit) shake = Bell(0, .04f, .08f, .5f, t - chairAt); break;
            default: cp = new Vector3(-.28f + .1f * k, 1.24f, -.72f + .1f * k); look = new Vector3(.04f, who.smokes ? 1.0f : 1.09f, .85f); fov = who.smokes ? 40 : 38; break;
        }
        cp = look + (cp - look) * back; fov = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) / back);
        cam.transform.position = cp + new Vector3(Mathf.PerlinNoise(t * .7f, 0) - .5f, Mathf.PerlinNoise(t * .7f, 5) - .5f, 0) * .008f + new Vector3(Mathf.Sin(t * 90), Mathf.Cos(t * 77), 0) * .012f * shake;
        cam.transform.LookAt(look); cam.fieldOfView = fov;
        // 오른쪽 질문 칸과 아래 대사 칸을 피해 인물을 왼쪽 위로 옮긴다
        frame = Mathf.Lerp(frame, st >= 0 ? 0 : FrameLeft, 1 - Mathf.Exp(-dt * 4)); float lowBox = shot == "exit" ? 0 : .07f;
        float tan = Mathf.Tan(fov * Mathf.Deg2Rad / 2); cam.transform.rotation *= Quaternion.Euler(Mathf.Atan(tan * 2 * lowBox) * Mathf.Rad2Deg, Mathf.Atan(tan * cam.aspect * 2 * .15f * frame) * Mathf.Rad2Deg, 0);
        if (dof == null) return;
        dof.focusDistance.value = Vector3.Distance(cp, shot == "spill" ? cup.position : shot == "ash" ? smokeAsh + Vector3.up * .05f : shot == "exit" ? look : hd); dof.aperture.value = ap; dof.focalLength.value = shot == "exit" ? 60 : 85;
    }
}
