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
