using NUnit.Framework;

public class FactTests
{
    static FactStatus StatusOf(params Evidence[] list)
    {
        var f = new Fact();
        foreach (var e in list) f.Add(e);
        return f.Status;
    }

    [Test] public void 아무것도_없으면_모름() =>
        Assert.AreEqual(FactStatus.Unknown, StatusOf());

    [Test] public void 두_사람이_같은_사람에게_들었으면_미확인() =>
        Assert.AreEqual(FactStatus.Unconfirmed,
            StatusOf(new Evidence("모리타", "사사키"), new Evidence("하야시다", "사사키")));

    [Test] public void 최초_출처가_둘이면_확인() =>
        Assert.AreEqual(FactStatus.Confirmed,
            StatusOf(new Evidence("모리타", "모리타"), new Evidence("가와구치", "가와구치")));

    [Test] public void 출처를_모르는_소문은_여러_번_들어도_미확인() =>
        Assert.AreEqual(FactStatus.Unconfirmed,
            StatusOf(new Evidence("익명", null), new Evidence("박영수", null)));

    [Test] public void 일차_사료는_하나로_확인() =>
        Assert.AreEqual(FactStatus.Confirmed, StatusOf(new Evidence("국회도서관", "협정 원문", true)));
}
