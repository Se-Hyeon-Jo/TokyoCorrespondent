using System;
using System.Collections.Generic;
using System.Linq;

// 대사 파일(JSON) 구조. 내용은 Resources/Data에 있고 코드는 규칙만 안다.
[Serializable] public class InterviewData
{
    public string id, name, title, role, place, time, blurb, opening, openingFace, walkout, timeout, endBad, endGood, endPlain;
    public int patience, tension, trust, minutes;
    public FactInfo[] facts;
    public Question[] questions;
}

[Serializable] public class FactInfo { public string id, text; }

[Serializable] public class Question
{
    public string id, stance, text, hint;
    public string[] needs;      // 모두 맞아야 선택지에 나온다
    public bool repeat;         // true면 여러 번 물을 수 있다
    public int minutes;
    public Answer[] answers;    // 위에서부터 처음 맞는 대답을 한다
}

[Serializable] public class Answer
{
    public string[] when;
    public string line, face, tell;
    public string act;            // 대답하며 하는 동작. 쓸 수 있는 값은 Stage.Acts
    public int patience, tension, trust;
    public string learn, origin;  // 알게 된 사실과 최초 출처(모르면 비움)
    public string originOf;       // 이미 들은 사실의 출처를 알게 됨
    public bool opinion;          // 사실이 아니라 해석. 확인에 쓰이지 않는다
    public string fix;            // 앞서 만난 사람 말의 출처가 바뀐다. 사람:사실:진짜 출처
    public string leak;           // 상대에게 넘긴 이야기
    public bool lie;              // 이용자에게는 보이지 않는다
    public string promise;
    public string[] flags;
    public bool end;
}

public class Note
{
    public string FactId, Text, From, Origin;
    public bool Lie, Opinion;
    public Evidence ToEvidence() => new Evidence(From, Opinion ? null : Origin);
}

public class Interview
{
    public readonly InterviewData Data;
    public int Patience, Tension, Trust, Minutes;
    public string Tell = "";
    public bool Ended;
    public string EndLine = "";
    string last = "";   // 바로 앞에 물은 질문
    public readonly List<Note> Notes = new List<Note>();
    public readonly List<string> Promises = new List<string>(), Leaks = new List<string>();
    public readonly List<string[]> Fixes = new List<string[]>();   // {사람, 사실, 진짜 출처}

    readonly HashSet<string> asked = new HashSet<string>();
    readonly HashSet<string> flags = new HashSet<string>();
    readonly Dictionary<string, List<Evidence>> earlier;

    /// earlier: 이 인터뷰 전에 이미 모은 증거.
    public Interview(InterviewData data, Dictionary<string, List<Evidence>> earlier = null)
    {
        Data = data;
        this.earlier = earlier ?? new Dictionary<string, List<Evidence>>();
        Patience = data.patience; Tension = data.tension; Trust = data.trust; Minutes = data.minutes;
    }

    public List<Question> Available() => Ended ? new List<Question>() :
        Data.questions.Where(q => (q.repeat || !asked.Contains(q.id)) && All(q.needs)).ToList();

    public Answer Ask(string id)
    {
        if (Ended) throw new InvalidOperationException("끝난 인터뷰");
        var q = Available().FirstOrDefault(x => x.id == id)
                ?? throw new ArgumentException("지금 물을 수 없는 질문: " + id);
        var a = q.answers.First(x => All(x.when));

        asked.Add(q.id);
        last = q.id;
        Minutes = Math.Max(0, Minutes - q.minutes);
        Patience = Clamp(Patience + a.patience);
        Tension = Clamp(Tension + a.tension);
        Trust = Clamp(Trust + a.trust);
        Tell = a.tell ?? "";
        foreach (var f in a.flags ?? new string[0]) flags.Add(f);
        if (!string.IsNullOrEmpty(a.promise)) Promises.Add(a.promise);
        if (!string.IsNullOrEmpty(a.leak)) Leaks.Add(a.leak);
        if (!string.IsNullOrEmpty(a.fix)) Fixes.Add(a.fix.Split(':'));
        if (!string.IsNullOrEmpty(a.learn) && !Notes.Any(n => n.FactId == a.learn))
            Notes.Add(new Note { FactId = a.learn, Text = Data.facts.First(f => f.id == a.learn).text,
                                 From = Data.name, Origin = a.origin, Lie = a.lie, Opinion = a.opinion });
        if (!string.IsNullOrEmpty(a.originOf))
            foreach (var n in Notes.Where(n => n.FactId == a.originOf)) n.Origin = a.origin;

        if (a.end) { Ended = true; EndLine = a.line; }
        else if (Patience <= 0) { Ended = true; EndLine = Data.walkout; }
        else if (Minutes <= 0) { Ended = true; EndLine = Data.timeout; }
        return a;
    }

    public void Leave() { Ended = true; EndLine = ""; }

    public FactStatus StatusOf(string factId)
    {
        var fact = new Fact();
        if (earlier.TryGetValue(factId, out var list)) foreach (var e in list) fact.Add(Fixed(factId, e));
        foreach (var n in Notes.Where(n => n.FactId == factId)) fact.Add(n.ToEvidence());
        return fact.Status;
    }

    Evidence Fixed(string factId, Evidence e)
    {
        var f = Fixes.LastOrDefault(x => x[0] == e.From && x[1] == factId);
        return f == null ? e : new Evidence(e.From, f[2], e.IsDocument);
    }

    // known:x(앞서 들었거나 지금 들음)  from:사람:x(앞서 그 사람에게 들음)
    // 조건: asked:x  last:x(바로 앞 질문)  flag:x  learned:x  tell  patience>=40  tension>=60  trust>=20  앞에 !를 붙이면 반대
    bool All(string[] conds) => conds == null || conds.All(Check);

    bool Check(string c)
    {
        if (c.StartsWith("!")) return !Check(c.Substring(1));
        if (c == "tell") return Tell != "";
        int colon = c.IndexOf(':');
        if (colon > 0)
        {
            string key = c.Substring(0, colon), v = c.Substring(colon + 1);
            switch (key)
            {
                case "asked": return asked.Contains(v);
                case "last": return last == v;
                case "flag": return flags.Contains(v);
                case "learned": return Notes.Any(n => n.FactId == v);
                case "known": return Notes.Any(n => n.FactId == v) || earlier.ContainsKey(v);
                case "from": var s = v.Split(':'); return earlier.TryGetValue(s[1], out var had) && had.Any(e => e.From == s[0]);
            }
        }
        int op = c.IndexOf(">=", StringComparison.Ordinal);
        if (op > 0)
        {
            int v = int.Parse(c.Substring(op + 2));
            switch (c.Substring(0, op))
            {
                case "patience": return Patience >= v;
                case "tension": return Tension >= v;
                case "trust": return Trust >= v;
                case "minutes": return Minutes >= v;
            }
        }
        throw new ArgumentException("알 수 없는 조건: " + c);
    }

    static int Clamp(int v) => Math.Max(0, Math.Min(100, v));
}
