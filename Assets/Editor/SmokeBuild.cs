using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

public static class SmokeBuild
{
    [MenuItem("SWADE/Собрать проверочную версию")]
    public static void Build()
    {
        Directory.CreateDirectory("Builds/Smoke");
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity" },
            "Builds/Smoke/SWADe.exe", BuildTarget.StandaloneWindows64, BuildOptions.Development);
        if (result.summary.result != BuildResult.Succeeded)
            throw new System.Exception(result.summary.result.ToString());
    }
}
