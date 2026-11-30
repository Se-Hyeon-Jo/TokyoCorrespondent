using System.Collections.Generic;
using System.Linq;

/// 증거 하나: 누가 나에게 말했고, 그 말이 처음 어디서 나왔는가.
public class Evidence
{
    public readonly string From;       // 나에게 말한 사람
    public readonly string Origin;     // 최초 출처. 모르면 null
    public readonly bool IsDocument;   // 조약 원문 같은 1차 사료

    public Evidence(string from, string origin, bool isDocument = false)
    {
        From = from;
        Origin = origin;
        IsDocument = isDocument;
    }
}

public enum FactStatus { Unknown, Unconfirmed, Confirmed }

/// 기사에 쓸 사실 하나.
public class Fact
{
    readonly List<Evidence> evidence = new List<Evidence>();

    public void Add(Evidence e) => evidence.Add(e);

    /// 1차 사료가 있거나, 서로 다른 최초 출처가 두 곳 이상이면 확인된다.
    /// 최초 출처를 모르는 말은 몇 번을 들어도 확인에 쓰이지 않는다.
    public FactStatus Status
    {
        get
        {
            if (evidence.Count == 0) return FactStatus.Unknown;
            if (evidence.Any(e => e.IsDocument)) return FactStatus.Confirmed;
            int origins = evidence.Where(e => !string.IsNullOrEmpty(e.Origin))
                                  .Select(e => e.Origin).Distinct().Count();
            return origins >= 2 ? FactStatus.Confirmed : FactStatus.Unconfirmed;
        }
    }
}
