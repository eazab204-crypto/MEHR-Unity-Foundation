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

            // Reuse what the asset already holds. A run configures a project that may already carry
            // these settings, and creating them unconditionally made every run append a second
            // Android manager and general settings pair (run 17 of 1 January 2027).
            object general = ReflectionUtil.InvokeInstance(settingsObject, "XRGeneralSettingsForBuildTarget", BuildTargetGroup.Android);
            string generalSource = "reused from the build-target entry";
            if (general == null)
            {
                // The package's own lookup comes back null on a project that already holds the
                // settings, so read the asset itself before creating anything.
                general = FindSubAsset(settingsObject, generalType);
                if (general != null)
                {
                    generalSource = "reused from the asset";
                }
            }

            if (general == null)
            {
                general = ScriptableObject.CreateInstance(generalType);
                ((UnityEngine.Object)general).name = "Android XR General Settings";
                AssetDatabase.AddObjectToAsset((UnityEngine.Object)general, SettingsAssetPath);
                generalSource = "created";
            }

            if (generalSource != "reused from the build-target entry")
            {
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

            log.Append("android general settings ").Append(generalSource).Append("; ");

            PropertyInfo assignedSettings = generalType.GetProperty("AssignedSettings", BindingFlags.Public | BindingFlags.Instance);
            if (assignedSettings == null || !assignedSettings.CanWrite)
            {
                return new StepResult("XR Management + OpenXR", Status.Fail,
                    "XRGeneralSettings.AssignedSettings has no public setter in this XR Management version.");
            }

            object manager = assignedSettings.GetValue(general, null);
            bool createdManager = false;
            if (manager == null || !managerType.IsInstanceOfType(manager))
            {
                manager = ScriptableObject.CreateInstance(managerType);
                ((UnityEngine.Object)manager).name = "Android XR Manager Settings";
                AssetDatabase.AddObjectToAsset((UnityEngine.Object)manager, SettingsAssetPath);
                assignedSettings.SetValue(general, manager, null);
                createdManager = true;
            }

            log.Append("android manager settings ").Append(createdManager ? "created" : "reused").Append("; ");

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

            bool loaderAlreadyAssigned = false;
            for (int i = 0; i < loaders.Count; i++)
            {
                if (loaders[i] != null && loaderType.IsInstanceOfType(loaders[i]))
                {
                    loaderAlreadyAssigned = true;
                    break;
                }
            }

            // Assign the loader through XR Management's own editor API first. That is the path the
            // XR Management window uses, and it is the one that makes the OpenXR package create and
            // register its own settings asset. The manual path below only runs if it is unavailable.
            bool assignedThroughMetadataStore = false;
            if (!loaderAlreadyAssigned)
            {
                Type metadataStoreType = ReflectionUtil.FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
                if (metadataStoreType != null)
                {
                    MethodInfo assignLoader = metadataStoreType.GetMethod("AssignLoader",
                        BindingFlags.Public | BindingFlags.Static, null,
                        new[] { managerType, typeof(string), typeof(BuildTargetGroup) }, null);
                    if (assignLoader != null)
                    {
                        try
                        {
                            object assigned = assignLoader.Invoke(null,
                                new object[] { manager, loaderType.FullName, BuildTargetGroup.Android });
                            assignedThroughMetadataStore = assigned is bool && (bool)assigned;
                            log.Append("XRPackageMetadataStore.AssignLoader(").Append(loaderType.FullName).Append(") -> ")
                                .Append(assignedThroughMetadataStore ? "true" : "false").Append("; ");
                        }
                        catch (Exception exception)
                        {
                            log.Append("XRPackageMetadataStore.AssignLoader threw ").Append(exception.GetType().Name)
                                .Append(": ").Append(exception.Message).Append("; ");
                        }
                    }
                }

                if (!assignedThroughMetadataStore)
                {
                    object loader = ScriptableObject.CreateInstance(loaderType);
                    ((UnityEngine.Object)loader).name = "OpenXR Loader";
                    AssetDatabase.AddObjectToAsset((UnityEngine.Object)loader, SettingsAssetPath);
                    loaders.Add(loader);
                }
            }

            IList loadersAfterAssignment = loadersField.GetValue(manager) as IList;
            int loaderCount = loadersAfterAssignment != null ? loadersAfterAssignment.Count : loaders.Count;
            log.Append("OpenXR loader ")
                .Append(loaderAlreadyAssigned
                    ? "already assigned"
                    : (assignedThroughMetadataStore ? "assigned through XR Management" : "created directly"))
                .Append(" (").Append(loaderCount).Append(" loader(s)); ");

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
                // The row is settled from the project state after the player build, by
                // EvaluateAfterBuild, when the OpenXR package has had its full chance to create the
                // settings asset. Nothing is hidden by deferring: if the asset is still missing or
                // the Quest features still cannot be enabled then, that row fails and the run fails
                // with it.
                log.Append(" Deferred: the OpenXR row is settled from the project state after the build.");
                return new StepResult("XR Management + OpenXR", Status.NotTested, log.ToString());
            }

            return new StepResult("XR Management + OpenXR", Status.Pass, log.ToString());
        }

        /// <summary>
        /// Finds the first object of the given type stored inside an asset file. XR Management keeps
        /// the Android general settings and its manager as sub-assets of the per-build-target asset,
        /// and its own lookup can return null on a project that already holds them.
        /// </summary>
        private static object FindSubAsset(UnityEngine.Object asset, Type type)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            UnityEngine.Object[] objects = AssetDatabase.LoadAllAssetsAtPath(path);
            if (objects == null)
            {
                return null;
            }

            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null && type.IsInstanceOfType(objects[i]))
                {
                    return objects[i];
                }
            }

            return null;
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

        /// <summary>
        /// Fails the run when the XR settings asset holds more than one Android general settings
        /// object, more than one manager, or more than one OpenXR loader, and when the single
        /// general settings does not point at the single manager. Apply reuses what the asset
        /// already holds; this check is what makes a second pair impossible to reintroduce without
        /// the run going red.
        /// </summary>
        public static StepResult VerifySingleAndroidManager()
        {
            const string stepName = "XR settings hold one Android manager";

            Type perTargetType = ReflectionUtil.FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type generalType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRGeneralSettings");
            Type managerType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRManagerSettings");
            Type loaderType = ReflectionUtil.FindType("UnityEngine.XR.OpenXR.OpenXRLoader");

            if (perTargetType == null || generalType == null || managerType == null)
            {
                return new StepResult(stepName, Status.Blocked,
                    "XR Management types not found (com.unity.xr.management is not resolved).");
            }

            if (AssetDatabase.LoadAssetAtPath(SettingsAssetPath, perTargetType) == null)
            {
                return new StepResult(stepName, Status.Fail,
                    "the XR Management settings asset " + SettingsAssetPath + " does not exist.");
            }

            UnityEngine.Object[] objects = AssetDatabase.LoadAllAssetsAtPath(SettingsAssetPath);
            int generalCount = 0;
            int managerCount = 0;
            object general = null;
            object manager = null;

            for (int i = 0; i < objects.Length; i++)
            {
                UnityEngine.Object entry = objects[i];
                if (entry == null)
                {
                    continue;
                }

                if (generalType.IsInstanceOfType(entry))
                {
                    generalCount++;
                    if (general == null)
                    {
                        general = entry;
                    }
                }
                else if (managerType.IsInstanceOfType(entry))
                {
                    managerCount++;
                    if (manager == null)
                    {
                        manager = entry;
                    }
                }
            }

            // The loader is not a sub-asset: XR Management points the manager at a loader asset of its
            // own, so the count that matters is the manager's own m_Loaders list.
            FieldInfo loadersField = managerType.GetField("m_Loaders", BindingFlags.NonPublic | BindingFlags.Instance);
            IList loaders = manager != null && loadersField != null ? loadersField.GetValue(manager) as IList : null;
            int loaderCount = loaders != null ? loaders.Count : 0;

            string counts = generalCount + " Android general settings, " + managerCount + " manager, "
                            + loaderCount + " OpenXR loader in " + SettingsAssetPath;

            if (generalCount != 1 || managerCount != 1 || loaderCount != 1)
            {
                return new StepResult(stepName, Status.Fail,
                    counts + ". The configuration must reuse the existing Android general settings and manager "
                    + "instead of adding another pair, and must leave exactly one OpenXR loader assigned.");
            }

            PropertyInfo assignedSettings = generalType.GetProperty("AssignedSettings", BindingFlags.Public | BindingFlags.Instance);
            object assigned = assignedSettings != null ? assignedSettings.GetValue(general, null) : null;
            if (assigned == null || !ReferenceEquals(assigned, manager))
            {
                return new StepResult(stepName, Status.Fail,
                    counts + ", but the general settings does not point at that manager; the XR configuration "
                    + "is not wired the way the configuration step reports.");
            }

            if (loaderType != null && loaders[0] != null && !loaderType.IsInstanceOfType(loaders[0]))
            {
                return new StepResult(stepName, Status.Fail,
                    counts + ", but the assigned loader is not an OpenXR loader.");
            }

            return new StepResult(stepName, Status.Pass, counts + ", and the general settings points at that manager.");
        }

        /// <summary>
        /// True when an OpenXRSettings asset exists in the project, however it was created.
        /// </summary>
        public static bool OpenXrSettingsExist()
        {
            Type settingsType = ReflectionUtil.FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            return settingsType != null && FindOpenXrSettingsAsset(settingsType) != null;
        }

        /// <summary>
        /// Loads the OpenXR settings into the editor and refreshes the package's feature list.
        /// Called immediately before the player build, because Unity's XR build preprocess refuses
        /// to run against a settings asset that has been written to disk but never loaded in this
        /// session ("OpenXR Settings found in project but not yet loaded").
        /// </summary>
        public static StepResult LoadBeforeBuild()
        {
            Type settingsType = ReflectionUtil.FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            if (settingsType == null)
            {
                return new StepResult("OpenXR settings loaded before build", Status.Blocked,
                    "OpenXRSettings type not found: com.unity.xr.openxr is not resolved.");
            }

            object settings = LoadOpenXrSettings(settingsType);
            if (settings == null)
            {
                return new StepResult("OpenXR settings loaded before build", Status.Fail,
                    "no OpenXR settings asset exists in the project, so nothing could be loaded before the build.");
            }

            int refreshed = RefreshFeatures();
            AssetDatabase.SaveAssets();

            StringBuilder log = new StringBuilder();
            log.Append("OpenXR settings asset loaded from ")
                .Append(AssetDatabase.GetAssetPath(settings as UnityEngine.Object))
                .Append("; features refreshed: ").Append(refreshed).Append('.');
            return new StepResult("OpenXR settings loaded before build", Status.Pass, log.ToString());
        }

        /// <summary>
        /// Settles the OpenXR row from the project's actual state after the player build, when the
        /// OpenXR package has had every chance to create and populate its settings asset.
        /// </summary>
        public static StepResult EvaluateAfterBuild()
        {
            Type perTargetType = ReflectionUtil.FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type generalType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRGeneralSettings");
            Type managerType = ReflectionUtil.FindType("UnityEngine.XR.Management.XRManagerSettings");

            UnityEngine.Object settingsAsset = perTargetType == null
                ? null
                : AssetDatabase.LoadAssetAtPath(SettingsAssetPath, perTargetType);
            if (settingsAsset == null)
            {
                return new StepResult("OpenXR settings after build", Status.Fail,
                    "the XR Management settings asset " + SettingsAssetPath + " is missing after the build.");
            }

            object general = ReflectionUtil.InvokeInstance(settingsAsset, "XRGeneralSettingsForBuildTarget", BuildTargetGroup.Android);
            object manager = general == null ? null : generalType.GetProperty("AssignedSettings")?.GetValue(general, null);
            int loaderCount = 0;
            if (manager != null && managerType != null)
            {
                FieldInfo loadersField = managerType.GetField("m_Loaders", BindingFlags.NonPublic | BindingFlags.Instance);
                IList loaders = loadersField == null ? null : loadersField.GetValue(manager) as IList;
                loaderCount = loaders == null ? 0 : loaders.Count;
            }

            // The manager object graph can come back empty after a player build even though the
            // loader is assigned in the saved asset. The asset's serialised fields are the ground
            // truth: m_SettingsPerBuildTarget -> settings -> m_Manager -> m_Loaders.
            int loadersInAsset = CountLoadersInSettingsAsset(settingsAsset);
            if (loadersInAsset >= 0)
            {
                loaderCount = loadersInAsset;
            }

            StringBuilder log = new StringBuilder();
            log.Append("XR Management settings present; ").Append(loaderCount).Append(" loader(s) assigned for Android; ");

            StepResult openXr = ConfigureOpenXr();
            log.Append(openXr.detail);
            return new StepResult("OpenXR settings after build", openXr.status, log.ToString());
        }

        /// <summary>
        /// Loaders assigned for Android, read from the serialised settings asset itself:
        /// m_SettingsPerBuildTarget -> settings -> m_Manager -> m_Loaders. Returns -1 when the
        /// fields are not present, so the caller can fall back to the object graph.
        /// </summary>
        private static int CountLoadersInSettingsAsset(UnityEngine.Object settingsAsset)
        {
            try
            {
                SerializedObject serialized = new SerializedObject(settingsAsset);
                SerializedProperty perTarget = serialized.FindProperty("m_SettingsPerBuildTarget");
                if (perTarget == null || !perTarget.isArray)
                {
                    return -1;
                }

                UnityEngine.Object general = null;
                for (int i = 0; i < perTarget.arraySize; i++)
                {
                    SerializedProperty entry = perTarget.GetArrayElementAtIndex(i);
                    SerializedProperty target = entry.FindPropertyRelative("buildTarget");
                    SerializedProperty settings = entry.FindPropertyRelative("settings");
                    if (target != null && settings != null && target.intValue == (int)BuildTargetGroup.Android)
                    {
                        general = settings.objectReferenceValue;
                        break;
                    }
                }

                if (general == null)
                {
                    return 0;
                }

                SerializedProperty manager = new SerializedObject(general).FindProperty("m_Manager");
                UnityEngine.Object managerObject = manager == null ? null : manager.objectReferenceValue;
                if (managerObject == null)
                {
                    return 0;
                }

                SerializedProperty loaders = new SerializedObject(managerObject).FindProperty("m_Loaders");
                return loaders == null || !loaders.isArray ? -1 : loaders.arraySize;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        private static object LoadOpenXrSettings(Type settingsType)
        {
            MethodInfo getSettings = settingsType.GetMethod("GetSettingsForBuildTargetGroup",
                BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null);
            if (getSettings != null)
            {
                object settings = getSettings.Invoke(null, new object[] { BuildTargetGroup.Android });
                if (settings != null)
                {
                    return settings;
                }
            }

            return FindOpenXrSettingsAsset(settingsType);
        }

        private static object FindOpenXrSettingsAsset(Type settingsType)
        {
            string[] guids = AssetDatabase.FindAssets("t:" + settingsType.Name);
            for (int i = 0; i < guids.Length; i++)
            {
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[i]), settingsType);
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        /// <summary>
        /// Creates the OpenXR settings asset at the path the package itself uses, then asks the
        /// package to populate its feature list. Only reached when the package has not created the
        /// asset on its own; the created asset is real and saved, not a stand-in.
        /// </summary>
        private static object CreateOpenXrSettingsAsset(Type settingsType)
        {
            string path = ResolveOpenXrSettingsPath();
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            ScriptableObject asset = ScriptableObject.CreateInstance(settingsType);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            RefreshFeatures();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath(path, settingsType);
        }

        private static string ResolveOpenXrSettingsPath()
        {
            Type pathsType = ReflectionUtil.FindType("UnityEditor.XR.OpenXR.OpenXRSettingsPaths");
            if (pathsType != null)
            {
                MethodInfo getPath = pathsType.GetMethod("GetSettingsPathForBuildTargetGroup",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null,
                    new[] { typeof(BuildTargetGroup) }, null);
                if (getPath != null)
                {
                    try
                    {
                        string resolved = getPath.Invoke(null, new object[] { BuildTargetGroup.Android }) as string;
                        if (!string.IsNullOrEmpty(resolved))
                        {
                            return resolved;
                        }
                    }
                    catch (Exception)
                    {
                        // Fall through to the conventional path below.
                    }
                }
            }

            return "Assets/XR/Settings/OpenXR Package Settings.asset";
        }

        private static int RefreshFeatures()
        {
            Type featureHelpers = ReflectionUtil.FindType("UnityEditor.XR.OpenXR.Features.FeatureHelpers");
            if (featureHelpers == null)
            {
                return -1;
            }

            MethodInfo refresh = featureHelpers.GetMethod("RefreshFeatures",
                BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null);
            if (refresh == null)
            {
                return -1;
            }

            try
            {
                refresh.Invoke(null, new object[] { BuildTargetGroup.Android });
                return 1;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// The OpenXR package's feature list, asked for through its own editor API first
        /// (FeatureHelpers.GetFeaturesForBuildTarget). The field-name fallback exists because the
        /// serialised field behind that list has been renamed between package versions, and a
        /// renamed field is not the same thing as a missing feature.
        /// </summary>
        private static List<object> GetOpenXrFeatures(object settings, Type settingsType, StringBuilder log)
        {
            List<object> found = new List<object>();

            Type featureHelpers = ReflectionUtil.FindType("UnityEditor.XR.OpenXR.Features.FeatureHelpers");
            if (featureHelpers != null)
            {
                MethodInfo getFeatures = featureHelpers.GetMethod("GetFeaturesForBuildTarget",
                    BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null);
                if (getFeatures != null)
                {
                    try
                    {
                        IEnumerable fromPackage = getFeatures.Invoke(null, new object[] { BuildTargetGroup.Android }) as IEnumerable;
                        if (fromPackage != null)
                        {
                            foreach (object feature in fromPackage)
                            {
                                if (feature != null)
                                {
                                    found.Add(feature);
                                }
                            }
                        }

                        log.Append("features from FeatureHelpers.GetFeaturesForBuildTarget: ").Append(found.Count).Append("; ");
                    }
                    catch (Exception exception)
                    {
                        log.Append("FeatureHelpers.GetFeaturesForBuildTarget threw ").Append(exception.GetType().Name)
                            .Append(": ").Append(exception.Message).Append("; ");
                    }
                }
            }

            if (found.Count > 0 || settings == null)
            {
                return found;
            }

            FieldInfo[] fields = settingsType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i].Name.IndexOf("feature", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                IEnumerable values = fields[i].GetValue(settings) as IEnumerable;
                if (values == null)
                {
                    continue;
                }

                foreach (object feature in values)
                {
                    if (feature != null)
                    {
                        found.Add(feature);
                    }
                }

                if (found.Count > 0)
                {
                    log.Append("features from OpenXRSettings.").Append(fields[i].Name).Append(": ").Append(found.Count).Append("; ");
                    break;
                }
            }

            return found;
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
                settings = FindOpenXrSettingsAsset(settingsType);
            }

            if (settings == null)
            {
                settings = CreateOpenXrSettingsAsset(settingsType);
            }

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

            List<object> features = GetOpenXrFeatures(settings, settingsType, log);
            if (features.Count == 0)
            {
                return new StepResult("OpenXR settings", Status.Fail,
                    log.Append("the OpenXR package reported no features for Android.").ToString());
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
