using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// 한 사건의 취재. 인터뷰가 끝날 때마다 들은 말이 여기에 쌓인다.
public static class Case
{
    public static readonly string[] People = { "morita", "tanabe", "kawaguchi", "sasaki" };
    public static string Current;                    // 지금 만나는 사람. 없으면 사람을 고르는 중
    public static readonly List<string> Met = new List<string>(), Promises = new List<string>(), Leaks = new List<string>();
    public static readonly List<Note> Notes = new List<Note>();

    public static InterviewData Load(string id) => JsonUtility.FromJson<InterviewData>(Resources.Load<TextAsset>("Data/interview_" + id).text);

    public static Dictionary<string, List<Evidence>> Evidence() =>
        Notes.GroupBy(n => n.FactId).ToDictionary(g => g.Key, g => g.Select(n => n.ToEvidence()).ToList());

    public static Interview Begin(string id) { Current = id; return new Interview(Load(id), Evidence()); }

    /// 인터뷰를 마치고 기록한다.
    public static void Commit(Interview iv)
    {
        foreach (var f in iv.Fixes) foreach (var n in Notes.Where(n => n.From == f[0] && n.FactId == f[1])) n.Origin = f[2];
        Notes.AddRange(iv.Notes); Promises.AddRange(iv.Promises); Leaks.AddRange(iv.Leaks); Met.Add(iv.Data.id); Current = null;
    }

    public static FactStatus StatusOf(string factId)
    {
        var f = new Fact(); foreach (var n in Notes.Where(n => n.FactId == factId)) f.Add(n.ToEvidence()); return f.Status;
    }

    /// 하루에 한 사람을 만난다. 6월 17일 목요일부터.
    public static string Day => "1965.6." + (17 + Met.Count) + " " + new[] { "목", "금", "토", "일", "월" }[Mathf.Min(Met.Count, 4)] + "요일";

    public static void Reset() { Current = null; Met.Clear(); Promises.Clear(); Leaks.Clear(); Notes.Clear(); }
}
