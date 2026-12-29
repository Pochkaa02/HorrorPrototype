using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
public static class EpisodeBuild
{
    public static void Run()
    {
        string root=System.Environment.GetEnvironmentVariable("HOUSE_EPISODE_OUTPUT");
        if(string.IsNullOrEmpty(root))root=Path.GetFullPath("Builds/Linux");
        Directory.CreateDirectory(root);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/DeskIntro.unity","Assets/Scenes/CedarCreek.unity"},locationPathName=Path.Combine(root,"HouseIntro.x86_64"),target=BuildTarget.StandaloneLinux64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded){Debug.LogError("EPISODE_BUILD_FAILED: "+report.summary.result);EditorApplication.Exit(1);return;}
        Debug.Log("EPISODE_LINUX_BUILD_PASSED: "+root);
        HouseCleaningCheck.Run();
    }
}
