using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuilds
{
    private const string Scene = "Assets/Scenes/GameScene.unity";
    private const string Menu = "Tools/Survival Arena/Release/";
    private const string Icon = "Assets/Presentation/MageIcon.png";

    [MenuItem(Menu + "Export iOS Release")]
    public static void IOS() => Build(BuildTarget.iOS, "Builds/iOS", BuildOptions.None);

    [MenuItem(Menu + "Export iOS Profiling")]
    public static void IOSProfiling() => Build(BuildTarget.iOS, "Builds/iOS-Profiling",
        BuildOptions.Development | BuildOptions.ConnectWithProfiler);

    [MenuItem(Menu + "Export iOS Simulator (Apple Silicon)")]
    public static void IOSSimulator()
    {
        var previousSdk = PlayerSettings.iOS.sdkVersion;
        var previousArchitecture = PlayerSettings.iOS.simulatorSdkArchitecture;
        try
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            Build(BuildTarget.iOS, "Builds/iOS-Simulator", BuildOptions.Development);
        }
        finally
        {
            PlayerSettings.iOS.simulatorSdkArchitecture = previousArchitecture;
            PlayerSettings.iOS.sdkVersion = previousSdk;
        }
    }

    [MenuItem(Menu + "Build Web Release")]
    public static void Web() => Build(BuildTarget.WebGL, "Builds/Web", BuildOptions.None);

    private static void Build(BuildTarget platform, string path, BuildOptions options)
    {
        if (EditorUserBuildSettings.activeBuildTarget != platform)
            throw new InvalidOperationException($"Switch to {platform} in File > Build Profiles first.");
        if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path == Scene))
            throw new InvalidOperationException("Enable GameScene in the global build scene list.");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { Scene }, locationPathName = path, target = platform, options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"{platform} export failed with {report.summary.totalErrors} errors.");
        Debug.Log($"Survival Arena export succeeded: {path}");
    }

    [MenuItem(Menu + "Apply v1.0.0 Settings")]
    public static void Configure()
    {
        var ios = NamedBuildTarget.iOS;
        PlayerSettings.productName = "Survival Arena";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(ios, "com.egebakalim.survivalarena");
        PlayerSettings.iOS.buildNumber = "1";
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetArchitecture(ios, 1); // ARM64 device player.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.WebGL.template = "PROJECT:Portrait";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.showDiagnostics = false;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
        if (!icon) throw new FileNotFoundException(Icon);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(ios))
        {
            var slots = PlayerSettings.GetPlatformIcons(ios, kind);
            foreach (var slot in slots) slot.SetTexture(icon);
            PlayerSettings.SetPlatformIcons(ios, kind, slots);
        }
        AssetDatabase.SaveAssets();
    }
}
