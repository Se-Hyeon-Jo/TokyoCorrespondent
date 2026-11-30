using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// 게임이 저장한 그림들을 영상으로 묶는다: -frames 폴더 -out 파일
public static class Encode
{
    public static void Run()
    {
        var args = Environment.GetCommandLineArgs(); string dir = args[Array.IndexOf(args, "-frames") + 1], outp = args[Array.IndexOf(args, "-out") + 1];
        var fs = Directory.GetFiles(dir, "f*.png").OrderBy(f => f).ToArray(); var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); int n = 0; UnityEditor.Media.MediaEncoder enc = null; int W = 0, H = 0;
        foreach (var f in fs)
        {
            if (!t.LoadImage(File.ReadAllBytes(f)) || t.width < 64) continue;
            if (enc == null) { W = t.width; H = t.height; enc = new UnityEditor.Media.MediaEncoder(outp, new UnityEditor.Media.VideoTrackAttributes { frameRate = new UnityEditor.Media.MediaRational(24), width = (uint)W, height = (uint)H, bitRateMode = VideoBitrateMode.High }); }
            if (t.width != W || t.height != H) continue;
            var c = new Texture2D(W, H, TextureFormat.RGBA32, false); c.SetPixels32(t.GetPixels32()); c.Apply(); enc.AddFrame(c); UnityEngine.Object.DestroyImmediate(c); n++;
        }
        enc?.Dispose(); Debug.Log("ENCODE " + n + " " + W + "x" + H); EditorApplication.Exit(0);
    }
}
