using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class TideglassAndroidBuild
{
    private const string Scene = "Assets/Tideglass.unity";
    private const string Score = "Assets/TideglassScore.wav";
    private const string SunforgeScore = "Assets/Resources/SunforgeScore.wav";
    private const string AuroraScore = "Assets/Resources/AuroraScore.wav";
    private const string MetroScore = "Assets/Resources/MetroScore.wav";

    [MenuItem("Build/Build Turn to the Beat APK")]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Switch the active build platform to Android first.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new BuildFailedException("Install Android Build Support for this Unity version.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) == null ||
            AssetDatabase.LoadAssetAtPath<AudioClip>(Score) == null ||
            AssetDatabase.LoadAssetAtPath<AudioClip>(SunforgeScore) == null ||
            AssetDatabase.LoadAssetAtPath<AudioClip>(AuroraScore) == null ||
            AssetDatabase.LoadAssetAtPath<AudioClip>(MetroScore) == null)
            throw new BuildFailedException("The game scene and all four scores must import before building.");

        string project = Path.GetDirectoryName(Application.dataPath);
        string output = Path.Combine(project, "Build", "Android", "Turn to the Beat.apk");
        string pending = Path.Combine(project, "Build", "Android", "Turn to the Beat.pending.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report;
        var target = NamedBuildTarget.Android;
        string previousProduct = PlayerSettings.productName;
        UIOrientation previousOrientation = PlayerSettings.defaultInterfaceOrientation;
        var previousEntry = PlayerSettings.Android.applicationEntry;
        bool previousAutoGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
        var previousGraphics = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        bool previousStripEngine = PlayerSettings.stripEngineCode;
        int previousVersionCode = PlayerSettings.Android.bundleVersionCode;
        string previousVersion = PlayerSettings.bundleVersion;
        bool previousBundle = EditorUserBuildSettings.buildAppBundle;
        bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        bool previousKeystore = PlayerSettings.Android.useCustomKeystore;
        try
        {
            PlayerSettings.productName = LanternRelay.GameTitle;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            // The scene creates its meshes, colliders, and renderers from scripts.
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.Android.bundleVersionCode = 5;
            PlayerSettings.bundleVersion = "1.4";
            PlayerSettings.SetApplicationIdentifier(target, "com.tideglass.rhythm");
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = pending,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
        }
        finally
        {
            PlayerSettings.productName = previousProduct;
            PlayerSettings.defaultInterfaceOrientation = previousOrientation;
            PlayerSettings.Android.applicationEntry = previousEntry;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, previousGraphics);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, previousAutoGraphics);
            PlayerSettings.stripEngineCode = previousStripEngine;
            PlayerSettings.Android.bundleVersionCode = previousVersionCode;
            PlayerSettings.bundleVersion = previousVersion;
            PlayerSettings.Android.useCustomKeystore = previousKeystore;
            EditorUserBuildSettings.buildAppBundle = previousBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
        }
        if (report.summary.result != BuildResult.Succeeded || !File.Exists(pending))
            throw new BuildFailedException($"Android build failed ({report.summary.totalErrors} errors).");
        if (File.Exists(output))
            File.Replace(pending, output, null);
        else
            File.Move(pending, output);
        Debug.Log($"Turn to the Beat APK built successfully at {output}");
    }
}
