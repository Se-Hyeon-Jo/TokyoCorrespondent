using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class InterviewTests
{
    static InterviewData Load(string id = "kawaguchi") => Case.Load(id);

    static Interview Play(params string[] ids)
    {
        var iv = new Interview(Load(), new Dictionary<string, List<Evidence>>
            { ["split"] = new List<Evidence> { new Evidence("모리타", "모리타") } });
        foreach (var id in ids) iv.Ask(id);
        return iv;
    }

    [Test] public void 처음부터_정면으로_물으면_얻는_게_없다()
    {
        var iv = Play("nameDirect");
        Assert.IsEmpty(iv.Notes);
        Assert.Less(iv.Trust, 15);
    }

    [Test] public void 같은_질문도_분위기를_풀고_물으면_말실수를_한다() =>
        Assert.IsTrue(Play("weather", "amount", "nameDirect").Notes.Any(n => n.FactId == "name"));

    [Test] public void 신뢰가_낮으면_출처를_속이고_거짓으로_확인된_것처럼_보인다()
    {
        var iv = Play("amount", "nameDirect", "person", "draft", "splitWho");
        Assert.AreEqual("외무성 여러 사람", iv.Notes.First(n => n.FactId == "split").Origin);
        Assert.AreEqual(FactStatus.Confirmed, iv.StatusOf("split"));
        Assert.AreNotEqual("", iv.Tell);
    }

    [Test] public void 거짓말을_짚으면_둘_다_모리타에게_나온_말이라_미확인이_된다()
    {
        var iv = Play("amount", "nameDirect", "person", "draft", "splitWho");
        iv.Ask("splitAgain");
        Assert.AreEqual(FactStatus.Unconfirmed, iv.StatusOf("split"));
    }

    [Test] public void 눈치채고_짚는_질문은_바로_다음에만_나온다()
    {
        var iv = Play("amount", "person");
        Assert.IsTrue(iv.Available().Any(q => q.id == "tellPerson"));
        iv.Ask("draft");
        Assert.IsFalse(iv.Available().Any(q => q.id == "tellPerson"));
    }

    [Test] public void 약속하면_기록에_남는다() => Assert.AreEqual(1, Play("amount", "promise").Promises.Count);

    [Test] public void 몰아붙이면_자리를_뜬다() => Assert.IsTrue(Play("amount", "blame").Ended);

    [Test] public void 끝난_뒤에는_물을_수_없다() =>
        Assert.Throws<InvalidOperationException>(() => Play("amount", "blame", "silence"));

    static Interview With(string id, params (string fact, string from, string origin)[] had) => new Interview(Load(id),
        had.GroupBy(h => h.fact).ToDictionary(g => g.Key, g => g.Select(h => new Evidence(h.from, h.origin)).ToList()));

    [Test] public void 모든_대사가_끝까지_돌고_조건에_오타가_없다([ValueSource(typeof(Case), nameof(Case.People))] string id)
    {
        var rng = new System.Random(7);
        for (int i = 0; i < 1500; i++)
        {
            var iv = i % 2 == 0 ? new Interview(Load(id)) : With(id, ("split", "모리타", "모리타"), ("split", "가와구치", "외무성 여러 사람"), ("name", "가와구치", "가와구치"), ("party", "모리타", ""), ("extra", "모리타", ""));
            for (int n = 0; n < 60 && !iv.Ended; n++)
            {
                var qs = iv.Available();
                Assert.IsNotEmpty(qs);
                iv.Ask(qs[rng.Next(qs.Count)].id);
            }
            Assert.IsTrue(iv.Ended);
        }
    }

    [Test] public void 모든_질문과_대답에_한_번은_닿을_수_있다([ValueSource(typeof(Case), nameof(Case.People))] string id)
    {
        var rng = new System.Random(3); var seen = new HashSet<string>(); var data = Load(id);
        for (int i = 0; i < 6000; i++)
        {
            var iv = i % 3 == 0 ? new Interview(data) : With(id, ("split", "모리타", "모리타"), ("split", "가와구치", "외무성 여러 사람"), ("name", "가와구치", "가와구치"), ("party", "모리타", ""), ("extra", "모리타", ""));
            while (!iv.Ended) { var qs = iv.Available().Where(q => q.id != "blame" || rng.Next(12) == 0).ToList(); if (qs.Count == 0) break; var q = qs[rng.Next(qs.Count)]; var a = iv.Ask(q.id); seen.Add(q.id + "/" + Array.IndexOf(q.answers, a)); }
        }
        var never = data.questions.SelectMany(q => q.answers.Select((a, n) => q.id + "/" + n)).Where(k => !seen.Contains(k)).ToList();
        Assert.IsEmpty(never, string.Join(" ", never));
    }

    [Test] public void 모든_질문의_마지막_대답에는_조건이_없다([ValueSource(typeof(Case), nameof(Case.People))] string id)
    {
        foreach (var q in Load(id).questions)
            Assert.IsTrue(q.answers.Last().when == null || q.answers.Last().when.Length == 0, q.id);
    }

    [Test] public void 대사에_적은_동작은_그_사람이_할_수_있는_것이다([ValueSource(typeof(Case), nameof(Case.People))] string id)
    {
        foreach (var a in Load(id).questions.SelectMany(q => q.answers).Where(x => !string.IsNullOrEmpty(x.act)))
        {
            Assert.IsTrue(Stage.Acts.ContainsKey(a.act), a.act);
            if (a.act == "glasses") Assert.Contains(id, new[] { "kawaguchi", "tanabe" });
            if (a.act == "smoke") Assert.AreEqual("sasaki", id);
            if (id == "sasaki") Assert.IsFalse(a.act == "cup" || a.act == "drop", "담배 든 손으로 컵을 들 수 없다");
            if (a.act == "hat") Assert.AreEqual("sasaki", id);
        }
    }

    [Test] public void 같은_사실은_누구에게_들어도_같은_문장이다()
    {
        foreach (var g in Case.People.SelectMany(p => Load(p).facts).GroupBy(f => f.id)) Assert.AreEqual(1, g.Select(f => f.text).Distinct().Count(), g.Key);
    }

    [Test] public void 해석은_두_사람에게_들어도_확인되지_않는다()
    {
        var iv = With("tanabe", ("person", "가와구치", "가와구치")); iv.Ask("art2"); iv.Ask("person");
        Assert.AreEqual(FactStatus.Unconfirmed, iv.StatusOf("person"));
    }

    [Test] public void 모리타와_가와구치는_서로에게_들은_말이라_확인되지_않는다()
    {
        var iv = With("morita", ("split", "가와구치", "외무성 여러 사람")); foreach (var q in new[] { "mood", "split", "splitWho" }) iv.Ask(q);
        Assert.AreEqual(FactStatus.Confirmed, iv.StatusOf("split"));     // 거짓으로 확인된 것처럼 보인다
        iv.Ask("kawa");
        Assert.AreEqual(FactStatus.Unconfirmed, iv.StatusOf("split"));   // 짚으면 드러난다
    }

    [Test] public void 사사키는_하나를_주어야_하나를_준다()
    {
        var iv = With("sasaki", ("name", "가와구치", "가와구치"), ("split", "모리타", "모리타")); iv.Ask("split"); Assert.IsEmpty(iv.Notes);
        iv = With("sasaki", ("name", "가와구치", "가와구치"), ("split", "모리타", "모리타")); iv.Ask("giveName"); iv.Ask("split");
        Assert.AreEqual(FactStatus.Confirmed, iv.StatusOf("split")); Assert.AreEqual(1, iv.Leaks.Count);
    }

    [Test] public void 사사키가_같은_사람에게_들은_말은_확인되지_않는다()
    {
        var iv = With("sasaki", ("name", "가와구치", "가와구치")); foreach (var q in new[] { "talk", "giveName" }) iv.Ask(q);
        Assert.IsFalse(iv.Available().Any(q => q.id == "nameWho"));
        iv.Ask("nameAsk"); iv.Ask("nameWho");
        Assert.AreEqual(FactStatus.Unconfirmed, iv.StatusOf("name"));
    }

    [Test] public void 소문은_누구에게_들어도_확인되지_않는다()
    {
        Case.Reset();
        var m = new Interview(Case.Load("morita")); m.Ask("mood"); m.Ask("rumor"); Case.Commit(m);
        var s = Case.Begin("sasaki"); s.Ask("giveRumor"); Case.Commit(s);
        Assert.AreEqual(FactStatus.Unconfirmed, Case.StatusOf("extra")); Assert.AreEqual(2, Case.Met.Count);
        Case.Reset();
    }
}
