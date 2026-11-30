using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using UnityEngine.UIElements;

/// 인터뷰 화면. 규칙은 Interview가 정하고 여기서는 보여 주기만 한다.
[RequireComponent(typeof(UIDocument))]
public class InterviewScreen : MonoBehaviour
{
    static readonly Dictionary<string, Color> StanceColor = new Dictionary<string, Color>
    {
        ["압박"] = new Color32(230, 104, 88, 255), ["근거"] = new Color32(112, 170, 224, 255),
        ["공감"] = new Color32(120, 190, 150, 255), ["떠보기"] = new Color32(226, 172, 86, 255),
        ["침묵"] = new Color32(176, 182, 180, 255), ["거래"] = new Color32(196, 150, 220, 255),
    };

    public Stage stage;
    Interview iv;
    VisualElement root, side, notes, questions, noteList, end;
    Label line, tell, minutes;
    VisualElement patienceBar, tensionBar, trustBar;
    bool ending;
    VisualElement box;
    Coroutine typing;
    string fullLine = "";

    void Start()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        root.styleSheets.Add(Resources.Load<StyleSheet>("UI/interview"));
        var font = FontAsset.CreateFontAsset("Apple SD Gothic Neo", "Regular")
                   ?? FontAsset.CreateFontAsset("Malgun Gothic", "Regular"); // ponytail: 시스템 글꼴. 웹 빌드 전에 글꼴 파일을 넣어야 함
        if (font != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
#if !UNITY_WEBGL
        var pre = Environment.GetCommandLineArgs(); if (Array.IndexOf(pre, "-street") >= 0) { UnityEngine.SceneManagement.SceneManager.LoadScene(1); return; }
        int w = Array.IndexOf(pre, "-who");
        if (w >= 0 && Case.Current == null && Case.Met.Count == 0 && !demoDone) { Case.Current = pre[w + 1]; demoDone = true; stage.Enter(Case.Current); }
#endif
        if (Case.Current == null) { Menu(); DemoIf(); return; }
        iv = Case.Begin(Case.Current);
        Build();
        Say(iv.Data.opening, iv.Data.openingFace, "", "");
        Refresh();
        DemoIf();
    }
    static bool demoDone;
    void DemoIf()
    {
#if !UNITY_WEBGL
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-demo");
        int tour = Array.IndexOf(args, "-tour"); if (tour >= 0) { StartCoroutine(Tour(args[tour + 1])); return; }
        if (i >= 0 && iv != null) { film = Array.IndexOf(args, "-film") >= 0 ? args[i + 1] : null; if (film != null) { Time.captureFramerate = 24; stage.Check = true; } StartCoroutine(Demo(args[i + 1], args[i + 2].Split(','))); }
#endif
    }

    // ---------- 화면 짜기 ----------
    VisualElement El(VisualElement parent, string cls)
    {
        var e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.AddToClassList(cls);
        parent.Add(e);
        return e;
    }
    Label Text(VisualElement parent, string cls, string text = "")
    {
        var l = new Label(text) { pickingMode = PickingMode.Ignore };
        l.AddToClassList(cls);
        parent.Add(l);
        return l;
    }
    void Build()
    {
        root.Clear();
        root.AddToClassList("root");
        var hud = El(root, "hud");
        Text(hud, "place", iv.Data.place);
        Text(hud, "date", Case.Day + " " + iv.Data.time);
        minutes = Text(hud, "minutes");
        patienceBar = Bar(hud, "인내심", "bar-patience");
        tensionBar = Bar(hud, "긴장", "bar-tension");
        trustBar = Bar(hud, "신뢰", "bar-trust");

        box = El(root, "box");
        box.pickingMode = PickingMode.Position;
        box.RegisterCallback<ClickEvent>(_ => FinishTyping());
        var nameRow = El(box, "row");
        Text(nameRow, "name", iv.Data.name + " " + iv.Data.title);
        Text(nameRow, "role", iv.Data.role + " · 가상 인물");
        line = Text(box, "line");
        tell = Text(box, "tell");

        side = El(root, "side");
        Text(side, "side-title", "무엇을 물을까");
        var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
        scroll.AddToClassList("scroll");
        side.Add(scroll);
        questions = scroll.contentContainer;
        var leave = new Button(() => { iv.Leave(); Refresh(); }) { text = "인사하고 일어나기" };
        leave.AddToClassList("leave");
        side.Add(leave);

        notes = El(root, "notes");
        Text(notes, "notes-title", "취재 수첩");
        noteList = El(notes, "note-list");
        Text(root, "proto", "프로토타입 · 인물과 대화는 가상");
    }

    VisualElement Bar(VisualElement parent, string label, string cls)
    {
        Text(parent, "bar-label", label);
        var fill = El(El(parent, "bar"), "bar-fill");
        fill.AddToClassList(cls);
        return fill;
    }

    // ---------- 진행 ----------
    void Pick(string id)
    {
        if (typing != null) FinishTyping();
        if (id == "draft") stage.DraftShown = true;
        var a = iv.Ask(id);
        Say(a.line, a.face, a.tell, a.act);
        Refresh();
    }

    void Refresh()
    {
        minutes.text = $"남은 시간 {iv.Minutes}분";
        patienceBar.style.width = Length.Percent(iv.Patience);
        tensionBar.style.width = Length.Percent(iv.Tension);
        trustBar.style.width = Length.Percent(iv.Trust);
        stage.Tension = iv.Tension / 100f;

        questions.Clear();
        foreach (var group in iv.Available().GroupBy(q => q.stance))
        {
            var head = Text(questions, "stance", group.Key);
            head.style.color = StanceColor[group.Key];
            foreach (var q in group)
            {
                var b = new Button(() => Pick(q.id));
                b.AddToClassList("q");
                b.style.borderLeftColor = StanceColor[q.stance];
                Text(b, "q-text", q.text);
                if (!string.IsNullOrEmpty(q.hint)) Text(b, "q-hint", q.hint + $"  ·  {q.minutes}분");
                questions.Add(b);
            }
        }

        noteList.Clear();
        if (iv.Notes.Count == 0) Text(noteList, "note-empty", "아직 적을 만한 말을 듣지 못했다.");
        foreach (var n in iv.Notes) Card(noteList, n, iv.StatusOf(n.FactId) == FactStatus.Confirmed);
        foreach (var p in iv.Promises) Text(noteList, "promise", "약속  " + p);
        foreach (var p in iv.Leaks) Text(noteList, "promise", "넘긴 말  " + p);
        if (iv.Ended) StartCoroutine(ShowEnd());
    }

    void Card(VisualElement parent, Note n, bool ok)
    {
        var card = El(parent, "note");
        card.AddToClassList(ok ? "note-ok" : "note-no");
        Text(card, "note-text", n.Text);
        Text(card, "note-src", n.Opinion ? $"해석  ·  말한 사람 {n.From}" : $"{(ok ? "확인됨" : "미확인")}  ·  말한 사람 {n.From}  ·  최초 출처 {(string.IsNullOrEmpty(n.Origin) ? "모름" : n.Origin)}");
    }

    // ---------- 사람 고르기 ----------
    void Menu()
    {
        root.Clear(); root.AddToClassList("root");
        var left = El(root, "menu");
        Text(left, "menu-title", "누구를 만날까");
        Text(left, "menu-sub", Case.Met.Count >= Case.People.Length ? "네 사람을 모두 만났다. 조인은 6월 22일이다." : Case.Day + "  ·  하루에 한 사람을 만난다. 조인은 6월 22일이다.");
        foreach (var id in Case.People)
        {
            var d = Case.Load(id); bool met = Case.Met.Contains(id);
            var b = new Button(() => { Case.Current = id; Reload(); });
            b.AddToClassList("person"); b.SetEnabled(!met);
            var pic = El(b, "person-face"); pic.style.backgroundImage = Background.FromTexture2D(Resources.Load<Texture2D>("Art/face_" + id));
            var tx = El(b, "person-text");
            Text(tx, "person-name", d.name + " " + d.title); Text(tx, "person-role", d.role + "  ·  " + (met ? "이미 만났다" : d.time)); Text(tx, "person-blurb", d.blurb);
            left.Add(b);
        }
        var field = new Button(() => UnityEngine.SceneManagement.SceneManager.LoadScene(1)); field.AddToClassList("person");
        var ft = El(field, "person-text"); Text(ft, "person-name", "현장 취재 · 신오쿠보"); Text(ft, "person-role", "2013년 봄 · 혐한 시위와 맞불 시위"); Text(ft, "person-blurb", "시대가 다른 시험 장면이다. 행진을 취재하다 시비가 걸린다.");
        left.Add(field);
        var right = El(root, "book");
        Text(right, "menu-title", "취재 수첩");
        var sc = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; sc.AddToClassList("scroll"); right.Add(sc);
        var list = sc.contentContainer;
        if (Case.Notes.Count == 0) Text(list, "note-empty", "아직 아무도 만나지 않았다. 처음 나온 곳이 서로 다른 두 사람에게 들어야 확인된 사실이 된다.");
        foreach (var g in Case.Notes.GroupBy(n => n.FactId))
        {
            bool ok = Case.StatusOf(g.Key) == FactStatus.Confirmed; var card = El(list, "note"); card.AddToClassList(ok ? "note-ok" : "note-no");
            Text(card, "note-text", g.First().Text + (ok ? "  —  확인됨" : ""));
            foreach (var n in g) Text(card, "note-src", n.From + (n.Opinion ? "의 해석" : "  ·  최초 출처 " + (string.IsNullOrEmpty(n.Origin) ? "모름" : n.Origin)));
        }
        foreach (var p in Case.Promises) Text(list, "promise", "약속  " + p);
        foreach (var p in Case.Leaks) Text(list, "promise", "넘긴 말  " + p);
        if (Case.Met.Count > 0) { var again = new Button(() => { Case.Reset(); Reload(); }) { text = "처음부터 다시" }; again.AddToClassList("leave"); right.Add(again); }
        Text(root, "proto", "프로토타입 · 인물과 대화는 가상");
    }

    IEnumerator ShowEnd()
    {
        if (ending) yield break;
        ending = true;
        yield return new WaitUntil(() => typing == null && !stage.Busy);
        bool angry = iv.Patience <= 0 || iv.Trust <= 5;
        if (iv.EndLine != "" && iv.EndLine != fullLine)
        {
            yield return new WaitForSeconds(1.2f);
            Say(iv.EndLine, angry ? "angry" : "calm", "", "");
            yield return new WaitUntil(() => typing == null);
        }
        yield return new WaitForSeconds(iv.EndLine == "" ? .2f : 1.2f);
        box.AddToClassList("away-box");
        stage.Leave(angry);
        yield return new WaitUntil(() => stage.Gone);
        end = El(root, "end");
        end.pickingMode = PickingMode.Position;
        var card = El(end, "end-card");
        Text(card, "end-title", "인터뷰를 마쳤다");
        string how = iv.Patience <= 0 || iv.Trust <= 5 ? iv.Data.endBad : iv.Trust >= 35 ? iv.Data.endGood : iv.Data.endPlain;
        Text(card, "end-text", how);
        Text(card, "end-text", $"들은 말 {iv.Notes.Count}건 · 확인된 사실 {iv.Notes.Count(n => iv.StatusOf(n.FactId) == FactStatus.Confirmed)}건 · 지킬 약속 {iv.Promises.Count}건");
        if (iv.Notes.Any(n => string.IsNullOrEmpty(n.Origin)))
            Text(card, "end-hint", "최초 출처를 모르는 말이 있다. 누구에게 들은 말인지 알아내야 한다.");
        var next = new Button(() => { Case.Commit(iv); Reload(); }) { text = "수첩에 적고 다음 사람 고르기" };
        next.AddToClassList("again");
        card.Add(next);
        var again = new Button(Reload) { text = "이 인터뷰 다시 하기" };
        again.AddToClassList("again"); again.AddToClassList("again2");
        card.Add(again);
    }

    void Reload() => UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);

    void Say(string text, string faceId, string tellText, string act)
    {
        fullLine = text;
        tell.text = string.IsNullOrEmpty(tellText) ? "" : tellText;
        if (typing != null) StopCoroutine(typing);
        stage.React(faceId, act == "glasses" ? "" : act);
        typing = StartCoroutine(Type(faceId, act));
    }

    string afterFace, afterAct = "";
    IEnumerator Type(string faceId, string act)
    {
        afterFace = faceId; afterAct = act == "glasses" ? act : "";   // 말을 뱉고 나서 하는 동작
        tell.style.opacity = 0;
        line.text = "";
        if (act == "smoke") yield return new WaitForSeconds(2.4f);
        yield return new WaitUntil(() => !stage.MouthFull);   // 한 모금 마저 빨고 대답한다
        if (act == "door") yield return new WaitForSeconds(1.5f);     // 답하기 전에 하는 동작
        for (int n = 0; n <= fullLine.Length; n++)
        {
            line.text = fullLine.Substring(0, n);
            char c = n > 0 ? fullLine[n - 1] : ' ';
            stage.Talking = c != '…';
            stage.Speak(c);
            yield return new WaitForSeconds(c == '…' ? .5f : c == '.' || c == '?' || c == '!' ? .38f : c == ',' ? .24f : c == ' ' ? .05f : UnityEngine.Random.Range(.075f, .115f));
        }
        DoneTyping();
    }
    void FinishTyping()
    {
        if (typing == null) return;
        StopCoroutine(typing);
        line.text = fullLine;
        DoneTyping();
    }
    void DoneTyping()
    {
        typing = null;
        stage.Talking = false;
        if (afterAct != "") { stage.React(afterFace, afterAct); afterAct = ""; }
    }

    void Update()
    {
        if (iv == null) return;
        // 말하거나 움직이는 동안에는 질문 칸을 치우고 인물을 보여 준다
        bool ask = typing == null && !stage.Busy && !iv.Ended;
        side.EnableInClassList("away-right", !ask);
        notes.EnableInClassList("away-right", !ask);
        tell.style.opacity = typing == null && !stage.Busy ? 1 : 0;
        stage.FrameLeft = ask ? 1 : 0;
    }

    // 자동 점검: -tour 저장폴더. 사람 고르기 → 인터뷰 → 수첩 → 다음 사람을 실제 순서대로 돈다
    static readonly Dictionary<string, string[]> TourPlan = new Dictionary<string, string[]>
    { ["morita"] = new[] { "mood", "split" }, ["tanabe"] = new[] { "art2", "person" }, ["kawaguchi"] = new[] { "weather", "amount", "nameDirect" }, ["sasaki"] = new[] { "giveName", "giveSplit", "split" } };
    IEnumerator Tour(string dir)
    {
        yield return new WaitForSeconds(2f);
        if (iv == null)
        {
            yield return Shot(dir, "menu" + Case.Met.Count); yield return new WaitForSeconds(.5f);
            if (Case.Met.Count >= Case.People.Length) { foreach (var g in Case.Notes.GroupBy(n => n.FactId)) Debug.Log("TOUR " + g.Key + " " + Case.StatusOf(g.Key) + " " + string.Join(" / ", g.Select(n => n.From + "<" + n.Origin))); Application.Quit(); yield break; }
            Case.Current = Case.People[Case.Met.Count]; Reload(); yield break;
        }
        yield return Shot(dir, iv.Data.id + "_0");
        foreach (var q in TourPlan[iv.Data.id]) { Pick(q); yield return new WaitForSeconds(.6f); FinishTyping(); yield return new WaitUntil(() => !stage.Busy); }
        yield return new WaitForSeconds(1); yield return Shot(dir, iv.Data.id + "_1");
        iv.Leave(); Refresh(); yield return new WaitUntil(() => end != null); yield return new WaitForSeconds(.5f); yield return Shot(dir, iv.Data.id + "_end"); yield return new WaitForSeconds(.3f);
        Case.Commit(iv); Reload();
    }

    // 자동 시연: -demo 저장폴더 질문id,질문id,...
    IEnumerator Demo(string dir, string[] ids)
    {
        yield return new WaitForSeconds(2f);
        yield return Shot(dir, "0");
        yield return new WaitUntil(() => typing == null);
        for (int n = 0; n < ids.Length; n++)
        {
            yield return new WaitForSeconds(1.2f);
            yield return Shot(dir, n + "_ask");
            if (ids[n] == "wait") { yield return new WaitForSeconds(6); continue; }
            if (ids[n] == "leave") { iv.Leave(); Refresh(); } else Pick(ids[n]);
            for (int k = 1; k < 16 && !ending; k++) { yield return new WaitForSeconds(.45f); yield return Shot(dir, (n + 1) + "_" + ids[n] + "_" + k); if (typing == null && !stage.Busy) break; }
            yield return new WaitUntil(() => typing == null && !stage.Busy);
            if (iv.Ended) break;
        }
        for (int k = 0; iv.Ended && end == null && k < 40; k++) { yield return new WaitForSeconds(.2f); if (k % 2 == 0) yield return Shot(dir, "exit_" + k.ToString("00")); }
        yield return new WaitForSeconds(1); yield return Shot(dir, "end");
        Debug.Log("DEMO " + stage.Report + " fps " + frames / Time.timeSinceLevelLoad);
        Application.Quit();
    }
    int frames; string film;   // -film: 모든 장면을 24분의 1초마다 저장
    void LateUpdate() { frames++; if (film != null) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(film, "f" + frames.ToString("00000") + ".png")); }
    IEnumerator Shot(string dir, string name)
    {
        if (film != null) yield break;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
        yield return null;
    }
}
