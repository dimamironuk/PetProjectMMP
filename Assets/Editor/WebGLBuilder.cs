#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WebGLBuilder
{
    private const string OutputFolder = "Builds/WebGL";
    private const string ResultFile = "Library/claude_tmp/build_result.txt";

    [MenuItem("Circus Rebels/Build WebGL")]
    public static void Build()
    {
        Directory.CreateDirectory("Library/claude_tmp");
        File.WriteAllText(ResultFile, "STARTED\n");

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputFolder,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        string text = $"RESULT: {summary.result}\nERRORS: {summary.totalErrors}\nSIZE: {summary.totalSize}\nTIME: {summary.totalTime}\nSCENES: {string.Join(", ", scenes)}\n";
        foreach (BuildStep step in report.steps)
            foreach (BuildStepMessage message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception)
                    text += "ERROR: " + message.content + "\n";

        File.WriteAllText(ResultFile, text);
        Debug.Log("[WebGLBuilder] " + text);
    }
}
#endif
