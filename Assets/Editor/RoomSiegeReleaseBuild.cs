#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RoomSiegeReleaseBuild
{
    public const string Output="Builds/RoomSiege-Comfort-2026-11-19.apk";
    [MenuItem("RoomSiege/Build Spatial Polish APK")]
    public static void Build()
    {
        var export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
        var development=EditorUserBuildSettings.development;
        var debugging=EditorUserBuildSettings.allowDebugging;
        var profiler=EditorUserBuildSettings.connectProfiler;
        try
        {
            if(JsonUtility.FromJson<Access>(Resources.Load<TextAsset>("RoomSiegePlaytest").text).unlockAllContent)
                throw new InvalidOperationException("Disable the playtest unlock before building the purchase edition.");
            RoomSiege.UI.Editor.RoomSiegeBranding.Prepare();
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;EditorUserBuildSettings.development=false;
            EditorUserBuildSettings.allowDebugging=false;EditorUserBuildSettings.connectProfiler=false;
            Directory.CreateDirectory("Builds");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Scenes/RoomSiege_Start.unity"},target=BuildTarget.Android,
                locationPathName=Output,options=BuildOptions.None
            });
            File.WriteAllText("Builds/comfort-build-result.txt",$"{report.summary.result}\nErrors: {report.summary.totalErrors}\nSize: {report.summary.totalSize}\nUnity: {Application.unityVersion}\nPackage: {PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)}\nVersion: {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode})\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("RoomSiege APK build failed: "+report.summary.result);
            Debug.Log("[RoomSiege] Spatial polish APK ready: "+Output);
        }
        finally
        {
            EditorUserBuildSettings.exportAsGoogleAndroidProject=export;EditorUserBuildSettings.development=development;
            EditorUserBuildSettings.allowDebugging=debugging;EditorUserBuildSettings.connectProfiler=profiler;
        }
    }
    [Serializable] private sealed class Access {public bool unlockAllContent;}
}
#endif
