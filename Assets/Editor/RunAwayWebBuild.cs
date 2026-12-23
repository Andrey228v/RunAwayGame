using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class RunAwayWebBuild
{
    [MenuItem("Tools/RunAway/Build Yandex test")]
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Select Web as the active platform first.");

        var template = PlayerSettings.WebGL.template;
        try
        {
            PlayerSettings.WebGL.template = "PROJECT:RunAway";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = BuildTarget.WebGL,
                locationPathName = Path.GetFullPath("Builds/YandexTest"),
                extraScriptingDefines = new[] { "RUNAWAY_WEB_TEST" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Web build " + report.summary.result);
        }
        finally
        {
            PlayerSettings.WebGL.template = template;
        }
    }
}