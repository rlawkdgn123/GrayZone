using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Processes a one-shot Windows player build request written to Library/GrayZoneBuildRequest.txt.
/// This lets an already-open editor build the project without opening a second Unity instance.
/// </summary>
[InitializeOnLoad]
public static class RequestedPlayerBuild
{
    private const string RequestFileName = "GrayZoneBuildRequest.txt";
    private const string ResultFileName = "build-result.txt";

    private static bool s_checkQueued;
    private static bool s_building;

    static RequestedPlayerBuild()
    {
        QueueRequestCheck();
    }

    [MenuItem("GrayZone/Build/Process Pending Windows Build")]
    public static void QueueRequestCheck()
    {
        if (s_checkQueued)
        {
            return;
        }

        s_checkQueued = true;
        EditorApplication.delayCall += TryProcessRequest;
    }

    /// <summary>Entry point for a headless Windows build.</summary>
    public static void BuildWindows64FromCommandLine()
    {
        string outputPath = GetCommandLineArgument("-buildOutput");
        string requestedVersion = GetCommandLineArgument("-buildVersion");
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Missing required -buildOutput argument.");
        }

        string requestPath = ResolveRequestPath();
        Directory.CreateDirectory(Path.GetDirectoryName(requestPath)!);
        File.WriteAllLines(requestPath, new[] { outputPath, requestedVersion });
        TryProcessRequest();

        string resultPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outputPath))!, ResultFileName);
        if (!File.Exists(resultPath)
            || !File.ReadAllText(resultPath).StartsWith("result=Succeeded", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Windows player build did not succeed. See {resultPath}.");
        }
    }

    private static void TryProcessRequest()
    {
        s_checkQueued = false;
        string requestPath = ResolveRequestPath();
        if (s_building || !File.Exists(requestPath))
        {
            return;
        }

        if (EditorApplication.isCompiling
            || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            QueueRequestCheck();
            return;
        }

        string[] requestLines = File.ReadAllLines(requestPath);
        string outputPath = requestLines.Length > 0 ? requestLines[0].Trim() : string.Empty;
        string requestedVersion = requestLines.Length > 1 ? requestLines[1].Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            File.Delete(requestPath);
            Debug.LogError("[RequestedPlayerBuild] Build request did not contain an output path.");
            return;
        }

        outputPath = Path.GetFullPath(outputPath);
        string outputDirectory = Path.GetDirectoryName(outputPath)!;
        Directory.CreateDirectory(outputDirectory);
        File.Delete(requestPath);

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        string resultPath = Path.Combine(outputDirectory, ResultFileName);
        s_building = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(requestedVersion))
            {
                PlayerSettings.bundleVersion = requestedVersion;
            }

            AssetDatabase.SaveAssets();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            BuildSummary summary = report.summary;
            string result = string.Join(
                Environment.NewLine,
                $"result={summary.result}",
                $"version={PlayerSettings.bundleVersion}",
                $"output={summary.outputPath}",
                $"errors={summary.totalErrors}",
                $"warnings={summary.totalWarnings}",
                $"size={summary.totalSize}",
                $"duration={summary.totalTime}");
            File.WriteAllText(resultPath, result);

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[RequestedPlayerBuild] Windows build succeeded: {summary.outputPath}");
            }
            else
            {
                Debug.LogError($"[RequestedPlayerBuild] Windows build failed: {summary.result}");
            }
        }
        catch (Exception exception)
        {
            File.WriteAllText(
                resultPath,
                $"result=Exception{Environment.NewLine}version={PlayerSettings.bundleVersion}{Environment.NewLine}{exception}");
            Debug.LogException(exception);
        }
        finally
        {
            s_building = false;
        }
    }

    private static string ResolveRequestPath()
    {
        return Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Library", RequestFileName);
    }

    private static string GetCommandLineArgument(string name)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length - 1; i++)
        {
            if (string.Equals(arguments[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return arguments[i + 1];
            }
        }

        return string.Empty;
    }
}
