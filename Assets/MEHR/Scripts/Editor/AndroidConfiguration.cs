using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace MEHR.Foundation.Editor
{
    /// <summary>Player settings for a Meta Quest 3 (Android, ARM64, Vulkan, IL2CPP) build.</summary>
    public static class AndroidConfiguration
    {
        public const string ApplicationIdentifier = "com.mehr.foundation";
        public const string ProductName = "MEHR Foundation";
        public const string CompanyName = "MEHR";
        public const string BundleVersion = "0.1.0";

        public static StepResult Apply()
        {
            bool switched = true;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            if (!switched)
            {
                return new StepResult("Android player settings", Status.Fail,
                    "Could not switch the active build target to Android; Android Build Support is not installed for this editor.");
            }

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationIdentifier);
            PlayerSettings.bundleVersion = BundleVersion;
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);

            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            AssetDatabase.SaveAssets();

            string detail = string.Format(
                "target={0}; package={1}; ARM64 only; IL2CPP + .NET Standard; Vulkan only (GLES removed); minSdk={2}; targetSdk=Auto ({3}); Linear colour; landscape-left; engine code stripping on; managed stripping Low; IL2CPP Release.",
                EditorUserBuildSettings.activeBuildTarget,
                ApplicationIdentifier,
                PlayerSettings.Android.minSdkVersion,
                (int)PlayerSettings.Android.targetSdkVersion);

            return new StepResult("Android player settings", Status.Pass, detail);
        }
    }
}
