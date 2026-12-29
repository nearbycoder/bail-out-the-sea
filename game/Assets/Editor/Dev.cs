using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>The player the test scripts drive: set up, build next to the old one, swap. tools/dev.sh</summary>
public static class Dev
{
    public static void Run()
    {
        Kit.EditorTools.Setup.Run(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.CoreCLR); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.enableFrameTimingStats = true;
        string root = Path.GetFullPath(Application.dataPath + "/../../.."), made = root + "/dev.new", to = root + "/dev"; if (Directory.Exists(made)) Directory.Delete(made, true);
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Sea.unity" }, target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone, locationPathName = made + "/Bail.x86_64", options = BuildOptions.None });
        Debug.Log($"BUILD dev {r.summary.result} {r.summary.totalSize / 1048576} MB {r.summary.totalTime.TotalSeconds:0} s"); if (r.summary.result != BuildResult.Succeeded) { EditorApplication.Exit(3); return; }
        if (Directory.Exists(to)) Directory.Delete(to, true); Directory.Move(made, to);
    }
}
