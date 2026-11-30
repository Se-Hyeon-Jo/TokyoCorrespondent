using UnityEngine;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

/// 화면 글꼴. 게임에 넣은 Noto Sans KR(OFL)을 쓴다 — 웹에는 시스템 글꼴이 없어서 한글이 안 나왔다
public static class KoreanFont
{
    static FontAsset cached;
    public static FontAsset Get()
    {
        if (cached != null) return cached;
        var ttf = Resources.Load<Font>("Fonts/NotoSansKR");
        cached = ttf != null ? FontAsset.CreateFontAsset(ttf) : null;
        if (cached == null) cached = FontAsset.CreateFontAsset("Apple SD Gothic Neo", "Regular") ?? FontAsset.CreateFontAsset("Malgun Gothic", "Regular");
        return cached;
    }
}
