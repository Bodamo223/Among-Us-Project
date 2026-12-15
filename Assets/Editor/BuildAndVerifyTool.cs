using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Registers all four scenes in Build Settings and builds the Windows Standalone player.
/// </summary>
public static class BuildAndVerifyTool
{
    private static readonly string[] RequiredScenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity"
    };

    [MenuItem("AmongUs/Rebuild All Assets Prefabs And Scenes")]
    public static void RebuildAllAssetsPrefabsAndScenes()
    {
        T12AssetAndLevel1Builder.BuildT12();
        T13SceneAndPrefabBuilder.BuildT13();
        T14AndT15LevelBuilder.BuildLevel2();
        T14AndT15LevelBuilder.BuildLevel3();
        RegisterAllFourScenes();
        Debug.Log("BuildAndVerifyTool: Rebuilt all assets, prefabs, and scenes successfully.");
    }

    [MenuItem("AmongUs/Register All 4 Scenes")]
    public static void RegisterAllFourScenes()
    {
        EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[RequiredScenes.Length];
        for (int i = 0; i < RequiredScenes.Length; i++)
        {
            scenes[i] = new EditorBuildSettingsScene(RequiredScenes[i], true);
        }

        EditorBuildSettings.scenes = scenes;
        AssetDatabase.SaveAssets();
        Debug.Log("BuildAndVerifyTool: Registered all 4 scenes in EditorBuildSettings.");
    }

    [MenuItem("AmongUs/Build Windows Standalone")]
    public static void BuildWindowsStandalone()
    {
        RegisterAllFourScenes();

        string buildDir = Path.GetFullPath("Builds");
        if (!Directory.Exists(buildDir))
        {
            Directory.CreateDirectory(buildDir);
        }

        string outputPath = Path.Combine(buildDir, "AmongUs.exe");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = RequiredScenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("BuildAndVerifyTool: Windows build failed with result " + report.summary.result);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            return;
        }

        Debug.Log("BuildAndVerifyTool: Windows standalone build succeeded at " + outputPath
            + " (" + report.summary.totalSize + " bytes).");
    }
}
