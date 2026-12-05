using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
public static class EpisodeBuild
{
    [MenuItem("Mother House/Build Windows Beta")]
    public static void WindowsBeta()
    {
        string root = System.Environment.GetEnvironmentVariable("HOUSE_EPISODE_OUTPUT");
        if (string.IsNullOrEmpty(root)) root = Path.GetFullPath("Builds/WindowsBeta");
        Directory.CreateDirectory(root);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] {"Assets/Scenes/Prologue.unity", "Assets/Scenes/MotherHouse.unity"},
            locationPathName = Path.Combine(root, "MotherHouse.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new UnityEditor.Build.BuildFailedException("Windows Beta build failed " + report.summary.result);
        Debug.Log("MOTHER_HOUSE_WINDOWS_BETA " + report.summary.totalSize + " bytes, " + root);
    }

    public static void Run()
    {
        string root=System.Environment.GetEnvironmentVariable("HOUSE_EPISODE_OUTPUT");
        if(string.IsNullOrEmpty(root))root=Path.GetFullPath("Builds/Linux");
        Directory.CreateDirectory(root);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Prologue.unity","Assets/Scenes/MotherHouse.unity"},locationPathName=Path.Combine(root,"MotherHouse.x86_64"),target=BuildTarget.StandaloneLinux64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded){Debug.LogError("EPISODE_BUILD_FAILED: "+report.summary.result);EditorApplication.Exit(1);return;}
        Debug.Log("EPISODE_LINUX_BUILD_PASSED: "+root);
        HouseCleaningCheck.Run();
    }
}
