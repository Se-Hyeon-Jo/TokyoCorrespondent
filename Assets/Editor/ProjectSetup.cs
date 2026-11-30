using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

/// 장면과 빌드를 코드로 만든다. 메뉴 Tokyo에서도 실행할 수 있다.
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Interview.unity";

    [MenuItem("Tokyo/인터뷰 장면 다시 만들기")]
    public static void CreateInterviewScene()
    {
        const string theme = "Assets/Resources/UI/Theme.tss", panel = "Assets/Resources/UI/Panel.asset";
        if (!System.IO.File.Exists(theme))
        {
            System.IO.File.WriteAllText(theme, "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(theme);
        }
        var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(panel);
        if (ps == null)
        {
            ps = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(ps, panel);
        }
        ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(theme);
        ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        ps.referenceResolution = new Vector2Int(1920, 1080);
        ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        ps.match = 0.5f;
        EditorUtility.SetDirty(ps);

        foreach (var id in Case.People)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Art/face_" + id + ".png");
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport(); }
        }
        var stage = LookMock.BuildGame();
        var go = new GameObject("InterviewScreen");
        go.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(panel);   // 새 장면을 열면 앞의 참조가 풀린다
        go.AddComponent<InterviewScreen>().stage = stage;
        var s = EditorSceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(s, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "TokyoCorrespondent";
        PlayerSettings.companyName = "YumeMinseung";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tokyo/맥용으로 빌드")]
    /// 웹(WebGL) 빌드: Build/Web. GitHub Pages는 .gz 파일에 압축 머리글을 안 붙여서, 브라우저가 직접 푸는 방식(decompressionFallback)으로 만든다.
    /// PC 브라우저용(텍스처 DXT). 배치 모드에서는 -buildTarget WebGL 로 띄워야 다시 들여오기를 한 번만 한다
    [MenuItem("Tokyo/웹으로 빌드")]
    public static void BuildWeb()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.DXT;   // PC 브라우저용
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.initialMemorySize = 512; PlayerSettings.WebGL.maximumMemorySize = 4096;
        WebSizes();
        CreateInterviewScene();
        LookMock.BuildStreetScene();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene("Assets/Scenes/Street.unity", true) };
        var r = BuildPipeline.BuildPlayer(new[] { ScenePath, "Assets/Scenes/Street.unity" }, "Build/Web", BuildTarget.WebGL, BuildOptions.None);
        Debug.Log("BUILD " + r.summary.result + " " + r.summary.totalErrors + " size " + r.summary.totalSize / 1000000 + "MB");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.totalErrors == 0 ? 0 : 1);
    }
    /// 웹판 화질은 맥용과 같아야 한다(최종 제출을 웹으로 한다). 예전에 웹용으로 낮춰 둔 텍스처 크기·모델 압축을 되돌린다.
    /// 쓰지 않는 메시 정보 빼기(stripUnusedMeshComponents)는 화질과 상관없어 켜 둔다
    static void WebSizes()
    {
        foreach (var dir in new[] { "Assets/Crowd", "Assets/Street" })
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter; if (ti == null) continue;
                var o = ti.GetPlatformTextureSettings("WebGL"); if (!o.overridden) continue;
                o.overridden = false; ti.SetPlatformTextureSettings(o); ti.SaveAndReimport();
            }
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Crowd" }))
        { var mi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as ModelImporter; if (mi != null && mi.meshCompression != ModelImporterMeshCompression.Off) { mi.meshCompression = ModelImporterMeshCompression.Off; mi.SaveAndReimport(); } }
        PlayerSettings.stripUnusedMeshComponents = true;
    }
    public static void BuildMac()
    {
        CreateInterviewScene();
        LookMock.BuildStreetScene();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene("Assets/Scenes/Street.unity", true) };
        var r = BuildPipeline.BuildPlayer(new[] { ScenePath, "Assets/Scenes/Street.unity" }, "Build/TokyoCorrespondent.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log("BUILD " + r.summary.result + " " + r.summary.totalErrors);
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.totalErrors == 0 ? 0 : 1);
    }
}
