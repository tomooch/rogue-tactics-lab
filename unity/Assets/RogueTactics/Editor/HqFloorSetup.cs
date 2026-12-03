using System;
using System.IO;
using System.Linq;
using RogueTactics.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueTactics.Editor
{
    public static class HqFloorSetup
    {
        public const string ScenePath="Assets/RogueTactics/Scenes/HqExploration.unity";
        [MenuItem("Tools/Rogue Tactics/Create Connected Exploration Floor")]
        public static void Configure()
        {
            AssetDatabase.Refresh();
            var baseline="Assets/RogueTactics/Scenes/MobileG1.unity";var bytes=File.ReadAllBytes(baseline);
            var scene=EditorSceneManager.OpenScene(baseline,OpenSceneMode.Single);
            var view=UnityEngine.Object.FindFirstObjectByType<MobileG1View>();view.ExplorationEnabled=true;
            // Exploration art may evolve without rewriting the frozen G1 scene.
            view.ReferenceParts=ReferencePartsImport.Load("Assets/RogueTactics/Art/MobileG1/Private/ReferenceParts/",out var reference);
            view.ReferenceEnvironment=reference;
            EditorSceneManager.SaveScene(scene,ScenePath);
            if(!EditorBuildSettings.scenes.Any(s=>s.path==ScenePath))EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
            if(!bytes.SequenceEqual(File.ReadAllBytes(baseline)))throw new InvalidOperationException("Exploration setup changed the frozen G1 scene");
            AssetDatabase.SaveAssets();Debug.Log("HQ_EXPLORATION_CONFIGURED "+Application.unityVersion);
        }
        public static void BuildMacPreview()
        {
            var result=UnityEditor.BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=Path.GetFullPath("../build/Exploration.app"),target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});
            if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Exploration preview build failed");
        }
        public static void BuildAndroidDevelopmentApk()
        {
            var appBundle=EditorUserBuildSettings.buildAppBundle;
            var exportProject=EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var customKeystore=PlayerSettings.Android.useCustomKeystore;
            try
            {
                EditorUserBuildSettings.buildAppBundle=false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                PlayerSettings.Android.useCustomKeystore=false;
                var destination=Path.GetFullPath("../build/RogueTacticsLab-qa.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes=new[]{ScenePath},
                    locationPathName=destination,
                    target=BuildTarget.Android,
                    options=BuildOptions.Development
                });
                if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new InvalidOperationException($"Android QA APK build ended with {result.summary.result}");
                Debug.Log($"ROGUE_ANDROID_QA_APK_COMPLETE {result.summary.totalSize}");
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore=customKeystore;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=exportProject;
                EditorUserBuildSettings.buildAppBundle=appBundle;
            }
        }
        /// <summary>The product flow (exploration) for a physical iPhone. Signing is applied by xcodebuild or by
        /// MobileIosSigning's ROGUE_IOS_* variables, never stored here.</summary>
        public static void ExportIos()
        {
            var sdk=PlayerSettings.iOS.sdkVersion;
            var backend=PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS);
            try
            {
#if UNITY_IOS
                MobileIosSigning.PrepareIosIcons();
#endif
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
                PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;
                var output=Path.GetFullPath("../build/ios-floor");
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.iOS,options=BuildOptions.None});
                if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Exploration iOS export failed");
#if UNITY_IOS
                MobileIosSigning.ConfigureExport(output);
#endif
                Debug.Log("HQ_FLOOR_IOS_EXPORT_COMPLETE");
            }
            finally{PlayerSettings.iOS.sdkVersion=sdk;PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS,backend);}
        }
        public static void ExportIosSimulator()
        {
            var sdk=PlayerSettings.iOS.sdkVersion;var architecture=PlayerSettings.iOS.simulatorSdkArchitecture;
            var backend=PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS);
            try
            {
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS,ScriptingImplementation.IL2CPP);
                PlayerSettings.iOS.sdkVersion=iOSSdkVersion.SimulatorSDK;
                PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=Path.GetFullPath("../build/ios-floor-simulator"),target=BuildTarget.iOS,options=BuildOptions.Development});
                if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Exploration Simulator export failed");
                Debug.Log("HQ_FLOOR_IOS_SIM_EXPORT_COMPLETE");
            }
            finally
            {PlayerSettings.iOS.sdkVersion=sdk;PlayerSettings.iOS.simulatorSdkArchitecture=architecture;PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS,backend);}
        }
    }
}
