using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Julkaisuversiot Unityn ylävalikosta: BallGame -> ...
// Valmiit versiot tulevat projektin Builds-kansioon.
public static class BuildGame
{
    private const string GameName = "BallGame";
    private const string WebFolder = "Builds/Web";
    private const string WebZip = "Builds/BallGame-Web.zip";
    private const string WindowsFile = "Builds/Windows/BallGame.exe";

    [MenuItem("BallGame/Tee selainversio ja kokeile")]
    private static void BuildWeb()
    {
        // Gzip + varapurku toimii kaikilla palvelimilla ilman erityisasetuksia
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.template = "PROJECT:BallGame"; // Assets/WebGLTemplates/BallGame
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        // AutoRunPlayer avaa valmiin pelin selaimeen
        if (Build(BuildTargetGroup.WebGL, BuildTarget.WebGL, WebFolder, BuildOptions.AutoRunPlayer))
        {
            ZipWriter.Create(WebFolder, WebZip);
            EditorUtility.RevealInFinder(WebZip);
            Debug.Log("Selainversio valmis. Julkaistava tiedosto: " + Path.GetFullPath(WebZip));
        }
    }

    [MenuItem("BallGame/Tee Windows-versio")]
    private static void BuildWindows()
    {
        if (Build(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, WindowsFile, BuildOptions.None))
        {
            EditorUtility.RevealInFinder(WindowsFile);
            Debug.Log("Windows-versio valmis: " + Path.GetFullPath(WindowsFile));
        }
    }

    private static bool Build(BuildTargetGroup group, BuildTarget target, string path, BuildOptions options)
    {
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
        {
            EditorUtility.DisplayDialog(GameName,
                "Unitystä puuttuu tämän version tukipaketti (" + target + ").\n\n" +
                "Asenna se: Unity Hub -> Installs -> version " + Application.unityVersion +
                " ratas -> Add modules -> Web Build Support tai Windows Build Support. " +
                "Käynnistä Unity sen jälkeen uudelleen.", "OK");
            return false;
        }

        PlayerSettings.productName = GameName;
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png");
        if (icon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { icon }, IconKind.Any);
        }

        BuildPlayerOptions buildOptions = new BuildPlayerOptions();
        buildOptions.scenes = new string[] { "Assets/Scenes/SampleScene.unity" };
        buildOptions.locationPathName = path;
        buildOptions.targetGroup = group;
        buildOptions.target = target;
        buildOptions.options = options;

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Version teko ei onnistunut. Katso virheet Consolesta tämän viestin yläpuolelta.");
            return false;
        }

        return true;
    }
}
