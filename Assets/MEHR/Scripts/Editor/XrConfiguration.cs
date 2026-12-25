using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Builds the XR Management settings for Android and assigns the OpenXR loader, then
    /// enables the Quest-side OpenXR features. Everything here goes through reflection
    /// because the XR packages expose no stable public editor API for it.
    /// </summary>
    public static class XrConfiguration
    {
        public const string XrSettingsDirectory = "Assets/XR";
        public const string SettingsAssetPath = XrSettingsDirectory + "/XRGeneralSettingsPerBuildTarget.asset";

        public static StepResult Apply()
        {
            StringBuilder log = new StringBuilder();

            Type perTargetType = ReflectionUtil.FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type generalType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRGeneralSettings");
            Type managerType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRManagerSettings");
            Type loaderType = ReflectionUtil.FindType("UnityEngine.XR.OpenXR.OpenXRLoader");

            if (perTargetType == null || generalType == null || managerType == null)
            {
                return new StepResult("XR Management + OpenXR", Status.Blocked,
                    "XR Management types not found (com.unity.xr.management is not resolved). Missing: " +
                    (perTargetType == null ? "XRGeneralSettingsPerBuildTarget " : string.Empty) +
                    (generalType == null ? "XRGeneralSettings " : string.Empty) +
                    (managerType == null ? "XRManagerSettings " : string.Empty));
            }

            if (loaderType == null)
            {
                return new StepResult("XR Management + OpenXR", Status.Blocked,
                    "OpenXRLoader type not found: com.unity.xr.openxr is not resolved.");
            }

            Directory.CreateDirectory(XrSettingsDirectory);

            UnityEngine.Object settingsObject = AssetDatabase.LoadAssetAtPath(SettingsAssetPath, perTargetType);
            bool createdSettingsAsset = false;
            if (settingsObject == null)
            {
                settingsObject = ScriptableObject.CreateInstance(perTargetType);
                AssetDatabase.CreateAsset(settingsObject, SettingsAssetPath);
                createdSettingsAsset = true;
            }

            log.Append("settings asset ").Append(SettingsAssetPath).Append(createdSettingsAsset ? " (created)" : " (existing)").Append("; ");

            object general = ReflectionUtil.InvokeInstance(settingsObject, "XRGeneralSettingsForBuildTarget", BuildTargetGroup.Android);
            bool createdGeneral = false;
            if (general == null)
            {
                general = ScriptableObject.CreateInstance(generalType);
                ((UnityEngine.Object)general).name = "Android XR General Settings";
                AssetDatabase.AddObjectToAsset((UnityEngine.Object)general, SettingsAssetPath);
                createdGeneral = true;

                MethodInfo setForTarget = perTargetType.GetMethod("SetSettingsForBuildTarget",
                    BindingFlags.Public | BindingFlags.Instance, null,
                    new[] { typeof(BuildTargetGroup), generalType }, null);
                if (setForTarget == null)
                {
                    return new StepResult("XR Management + OpenXR", Status.Fail,
                        "XRGeneralSettingsForBuildTarget returned null and SetSettingsForBuildTarget(BuildTargetGroup, XRGeneralSettings) was not found; loader assignment not possible through reflection.");
                }

                setForTarget.Invoke(settingsObject, new object[] { BuildTargetGroup.Android, general });
            }

            log.Append("android general settings ").Append(createdGeneral ? "created" : "reused").Append("; ");

            object manager = ScriptableObject.CreateInstance(managerType);
            ((UnityEngine.Object)manager).name = "Android XR Manager Settings";
            AssetDatabase.AddObjectToAsset((UnityEngine.Object)manager, SettingsAssetPath);

            PropertyInfo assignedSettings = generalType.GetProperty("AssignedSettings", BindingFlags.Public | BindingFlags.Instance);
            if (assignedSettings == null || !assignedSettings.CanWrite)
            {
                return new StepResult("XR Management + OpenXR", Status.Fail,
                    "XRGeneralSettings.AssignedSettings has no public setter in this XR Management version.");
            }

            assignedSettings.SetValue(general, manager, null);

            object loader = ScriptableObject.CreateInstance(loaderType);
            ((UnityEngine.Object)loader).name = "OpenXR Loader";
            AssetDatabase.AddObjectToAsset((UnityEngine.Object)loader, SettingsAssetPath);

            FieldInfo loadersField = managerType.GetField("m_Loaders", BindingFlags.NonPublic | BindingFlags.Instance);
            if (loadersField == null)
            {
                return new StepResult("XR Management + OpenXR", Status.Fail,
                    "XRManagerSettings.m_Loaders field not found; cannot attach the OpenXR loader in this package version.");
            }

            IList loaders = loadersField.GetValue(manager) as IList;
            if (loaders == null)
            {
                loaders = Activator.CreateInstance(loadersField.FieldType) as IList;
                loadersField.SetValue(manager, loaders);
            }

            loaders.Add(loader);
            log.Append("OpenXR loader attached (").Append(loaders.Count).Append(" loader(s)); ");

            string settingsKey = FindSettingsKey(generalType, perTargetType);
            MethodInfo addConfig = typeof(EditorBuildSettings).GetMethod("AddConfigObject",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(string), typeof(UnityEngine.Object), typeof(bool) }, null);
            if (addConfig != null)
            {
                addConfig.Invoke(null, new object[] { settingsKey, settingsObject, true });
                log.Append("registered EditorBuildSettings config '").Append(settingsKey).Append("'; ");
            }

            EditorUtility.SetDirty(settingsObject);
            AssetDatabase.SaveAssets();

            StepResult openXr = ConfigureOpenXr();
            log.Append(openXr.detail);

            if (openXr.status != Status.Pass)
            {
                return new StepResult("XR Management + OpenXR", openXr.status, log.ToString());
            }

            return new StepResult("XR Management + OpenXR", Status.Pass, log.ToString());
        }

        private static string FindSettingsKey(params Type[] types)
        {
            for (int t = 0; t < types.Length; t++)
            {
                FieldInfo[] fields = types[t].GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (!fields[i].IsLiteral || fields[i].FieldType != typeof(string))
                    {
                        continue;
                    }

                    string value = fields[i].GetRawConstantValue() as string;
                    if (!string.IsNullOrEmpty(value) && value.IndexOf("settings", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return value;
                    }
                }
            }

            return "com.unity.xr.management.loader_settings";
        }

        private static StepResult ConfigureOpenXr()
        {
            Type settingsType = ReflectionUtil.FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            if (settingsType == null)
            {
                return new StepResult("OpenXR settings", Status.Blocked, "OpenXRSettings type not found.");
            }

            MethodInfo getSettings = settingsType.GetMethod("GetSettingsForBuildTargetGroup",
                BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null);
            if (getSettings == null)
            {
                return new StepResult("OpenXR settings", Status.Fail, "OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup) not found.");
            }

            object settings = getSettings.Invoke(null, new object[] { BuildTargetGroup.Android });
            if (settings == null)
            {
                return new StepResult("OpenXR settings", Status.Fail, "OpenXR settings for Android could not be created.");
            }

            StringBuilder log = new StringBuilder();
            log.Append("OpenXR settings asset for Android resolved; ");

            PropertyInfo renderMode = settingsType.GetProperty("renderMode", BindingFlags.Public | BindingFlags.Instance);
            if (renderMode != null && renderMode.PropertyType.IsEnum)
            {
                try
                {
                    object singlePass = Enum.Parse(renderMode.PropertyType, "SinglePassInstanced");
                    renderMode.SetValue(settings, singlePass, null);
                    log.Append("renderMode=SinglePassInstanced; ");
                }
                catch (Exception exception)
                {
                    log.Append("renderMode not set (").Append(exception.Message).Append("); ");
                }
            }
            else
            {
                log.Append("renderMode property not found; ");
            }

            FieldInfo featuresField = settingsType.GetField("features", BindingFlags.Public | BindingFlags.Instance);
            if (featuresField == null)
            {
                return new StepResult("OpenXR settings", Status.Fail, log.Append("features field not found on OpenXRSettings.").ToString());
            }

            IEnumerable features = featuresField.GetValue(settings) as IEnumerable;
            if (features == null)
            {
                return new StepResult("OpenXR settings", Status.Fail, log.Append("features collection is empty or null.").ToString());
            }

            int enabledCount = 0;
            StringBuilder enabledNames = new StringBuilder();
            StringBuilder disabledNames = new StringBuilder();
            int total = 0;

            foreach (object feature in features)
            {
                if (feature == null)
                {
                    continue;
                }

                total++;
                Type featureType = feature.GetType();
                string name = featureType.Name;
                bool wanted = name.IndexOf("MetaQuest", StringComparison.OrdinalIgnoreCase) >= 0
                              || name.IndexOf("OculusTouch", StringComparison.OrdinalIgnoreCase) >= 0
                              || name.IndexOf("MetaQuestTouch", StringComparison.OrdinalIgnoreCase) >= 0;

                if (name.IndexOf("MockRuntime", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    wanted = false;
                }

                PropertyInfo enabled = featureType.GetProperty("enabled", BindingFlags.Public | BindingFlags.Instance);
                if (enabled == null || !enabled.CanWrite)
                {
                    continue;
                }

                enabled.SetValue(feature, wanted, null);
                if (wanted)
                {
                    enabledCount++;
                    enabledNames.Append(name).Append(' ');
                }
                else if (name.IndexOf("Quest", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    disabledNames.Append(name).Append(' ');
                }
            }

            EditorUtility.SetDirty(settings as UnityEngine.Object);
            AssetDatabase.SaveAssets();

            log.Append(total).Append(" feature(s) present; enabled ").Append(enabledCount).Append(": ")
                .Append(enabledNames.ToString().Trim()).Append('.');

            if (disabledNames.Length > 0)
            {
                log.Append(" Quest-related features left disabled: ").Append(disabledNames.ToString().Trim()).Append('.');
            }

            if (enabledCount == 0)
            {
                return new StepResult("OpenXR settings", Status.Fail,
                    log.Append(" No Quest-specific OpenXR feature was enabled: com.unity.xr.meta-openxr may not be resolved.").ToString());
            }

            return new StepResult("OpenXR settings", Status.Pass, log.ToString());
        }
    }
}
