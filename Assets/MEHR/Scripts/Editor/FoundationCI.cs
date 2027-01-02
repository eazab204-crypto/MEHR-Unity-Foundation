using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Single entry point for the CI foundation run: configures URP, XR and the Android
    /// player, builds the foundation scene, validates the Blender interchange asset and
    /// the data contracts, then produces the Android player. Every step records its own
    /// status so one failing step does not hide the others.
    /// </summary>
    public static class FoundationCI
    {
        public const string ScenePath = "Assets/MEHR/Scenes/MEHR_Foundation.unity";
        public const string OutputDirectory = "ci-out";
        public const string InputDirectory = "ci-in";
        public const string ApkPath = "Build/MEHR-Foundation-Android.apk";

        private static FoundationReport report;

        public static void Run()
        {
            report = new FoundationReport();
            report.generatedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            report.unityVersion = Application.unityVersion;
            report.unityRevision = ReadProjectRevision();
            report.runtimePlatform = Application.platform.ToString();
            report.projectPath = Directory.GetCurrentDirectory();
            report.activeBuildTarget = EditorUserBuildSettings.activeBuildTarget.ToString();

            Directory.CreateDirectory(OutputDirectory);
            Directory.CreateDirectory(InputDirectory);

            CollectPackages();

            report.steps.Add(UrpConfiguration.Apply());
            report.steps.Add(XrConfiguration.Apply());
            report.steps.Add(XrConfiguration.VerifySingleAndroidManager());
            report.steps.Add(AndroidConfiguration.Apply());
            report.steps.Add(CreateFoundationScene());
            report.steps.Add(AxisInterchangeValidation.Validate(OutputDirectory));
            report.steps.Add(SelfChecks.Run(report.validation));
            report.steps.Add(AnatomyLayoutCheck.Run());
            // Task 003 is additive: the Task 001 steps above are untouched, and these run after
            // them so a Task 003 failure cannot mask a Task 001 result.
            report.steps.Add(AnatomyLibraryCheck.Run(report.validation));
            report.steps.Add(Task003Suites());
            report.steps.Add(SnapshotEffectiveSettings());
            report.steps.Add(ReadBlenderReport());

            // Load the XR settings into this editor session before the build: Unity's XR build
            // preprocess refuses to run against a settings asset that was written to disk but never
            // loaded here, and asks for a rebuild instead.
            report.steps.Add(XrConfiguration.LoadBeforeBuild());
            report.steps.Add(AddressablesConfiguration.Run());
            // Stage C: one labelled fixture, registered through the naming rules, loaded and
            // released through the real Addressables loader before the content build packs it.
            report.steps.Add(AnatomyFixtureContent.Run());
            report.steps.Add(AnatomyRuntimeLoadingCheck.Run());
            report.steps.Add(AddressablesContentBuild.Run());
            // Stage D: the GLB the anatomy job exported is imported here and checked, or reported as
            // not tested when the anatomy job did not run. It is never reported as a pass by default.
            report.steps.Add(AnatomyImportValidation.Run());

            // Write the report before the build so a build crash still leaves evidence.
            report.WriteTo(OutputDirectory);

            report.steps.Add(BuildApk());
            report.steps.Add(XrConfiguration.EvaluateAfterBuild());
            AddValidationRows();
            report.WriteTo(OutputDirectory);

            Debug.Log("[MEHR] foundation run finished with status " + report.OverallStatus);
            EditorApplication.Exit(report.OverallStatus == Status.Fail ? 1 : 0);
        }

        /// <summary>
        /// The Task 003 assertion suites, plus the machine-readable report they produce. A single
        /// failing assertion fails the step, which fails the run through the existing exit code.
        /// </summary>
        private static StepResult Task003Suites()
        {
            Task003TestReport.Reset("unity " + Application.unityVersion + "; platform " + Application.platform
                                    + "; batch mode; project " + Directory.GetCurrentDirectory());
            Task003SelfChecks.Run();

            string jsonPath = Task003TestReport.WriteJson(OutputDirectory);
            string markdownPath = Task003TestReport.WriteMarkdown(OutputDirectory);

            report.validation.Add(new ValidationRow("Task 003 assertions",
                Task003TestReport.Failures == 0 ? Status.Pass : Status.Fail,
                Task003TestReport.Summary() + "; see " + jsonPath + " and " + markdownPath));

            return new StepResult("Task 003 assertions",
                Task003TestReport.Failures == 0 ? Status.Pass : Status.Fail,
                Task003TestReport.Summary() + "; machine-readable report at " + jsonPath);
        }

        private static void CollectPackages()
        {
            // Fully qualified: UnityEditor.PackageManager.PackageInfo collides with the older
            // UnityEditor.PackageInfo when both namespaces are imported (CS0104).
            UnityEditor.PackageManager.PackageInfo[] packages =
                UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            List<string> lines = new List<string>();
            for (int i = 0; i < packages.Length; i++)
            {
                if (packages[i].source == UnityEditor.PackageManager.PackageSource.BuiltIn)
                {
                    continue;
                }

                lines.Add(packages[i].name + "@" + packages[i].version);
            }

            lines.Sort(StringComparer.Ordinal);
            report.packages.AddRange(lines);
        }

        private static string ReadProjectRevision()
        {
            string path = Path.Combine("ProjectSettings", "ProjectVersion.txt");
            if (!File.Exists(path))
            {
                return "unknown";
            }

            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("m_EditorVersionWithRevision:", StringComparison.Ordinal))
                {
                    return lines[i].Substring(lines[i].IndexOf(':') + 1).Trim();
                }
            }

            return "unknown";
        }

        private static StepResult CreateFoundationScene()
        {
            Directory.CreateDirectory("Assets/MEHR/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new GameObject("MEHR_Foundation_Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 1.2f, -1.6f);
            cameraObject.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;

            GameObject lightObject = new GameObject("MEHR_Foundation_KeyLight");
            Light key = lightObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Canonical origin of MEHR-CS-1, kept as an empty so the axis convention is
            // visible in the hierarchy of every scene built on this foundation.
            GameObject anchor = new GameObject("MEHR_CanonicalOrigin");
            anchor.transform.position = Vector3.zero;
            anchor.transform.rotation = Quaternion.identity;

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            if (!saved)
            {
                return new StepResult("Foundation scene", Status.Fail, "EditorSceneManager.SaveScene returned false for " + ScenePath + ".");
            }

            return new StepResult("Foundation scene", Status.Pass,
                ScenePath + " created with camera, key light and MEHR_CanonicalOrigin at (0,0,0); added as the only enabled build scene.");
        }

        private static StepResult SnapshotEffectiveSettings()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"unityVersion\": \"" + Application.unityVersion + "\",");
                sb.AppendLine("  \"productName\": \"" + PlayerSettings.productName + "\",");
                sb.AppendLine("  \"companyName\": \"" + PlayerSettings.companyName + "\",");
                sb.AppendLine("  \"applicationIdentifier\": \"" + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) + "\",");
                sb.AppendLine("  \"bundleVersion\": \"" + PlayerSettings.bundleVersion + "\",");
                sb.AppendLine("  \"bundleVersionCode\": " + PlayerSettings.Android.bundleVersionCode + ",");
                sb.AppendLine("  \"scriptingBackend\": \"" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) + "\",");
                sb.AppendLine("  \"apiCompatibilityLevel\": \"" + PlayerSettings.GetApiCompatibilityLevel(NamedBuildTarget.Android) + "\",");
                sb.AppendLine("  \"targetArchitectures\": \"" + PlayerSettings.Android.targetArchitectures + "\",");
                sb.AppendLine("  \"minSdkVersion\": \"" + PlayerSettings.Android.minSdkVersion + "\",");
                sb.AppendLine("  \"targetSdkVersion\": \"" + PlayerSettings.Android.targetSdkVersion + "\",");
                sb.AppendLine("  \"graphicsAPIs\": \"" + string.Join(",", Array.ConvertAll(PlayerSettings.GetGraphicsAPIs(BuildTarget.Android), delegate(GraphicsDeviceType api) { return api.ToString(); })) + "\",");
                sb.AppendLine("  \"useDefaultGraphicsAPIs\": " + (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) ? "true" : "false") + ",");
                sb.AppendLine("  \"colorSpace\": \"" + PlayerSettings.colorSpace + "\",");
                sb.AppendLine("  \"orientation\": \"" + PlayerSettings.defaultInterfaceOrientation + "\",");
                sb.AppendLine("  \"managedStrippingLevel\": \"" + PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Android) + "\",");
                sb.AppendLine("  \"il2CppCompilerConfiguration\": \"" + PlayerSettings.GetIl2CppCompilerConfiguration(NamedBuildTarget.Android) + "\",");
                sb.AppendLine("  \"gpuSkinning\": " + (PlayerSettings.gpuSkinning ? "true" : "false") + ",");
                sb.AppendLine("  \"stripEngineCode\": " + (PlayerSettings.stripEngineCode ? "true" : "false") + ",");
                sb.AppendLine("  \"defaultRenderPipeline\": \"" + (GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "none") + "\",");
                sb.AppendLine("  \"qualityLevels\": " + QualitySettings.names.Length + ",");
                sb.AppendLine("  \"buildScenes\": \"" + string.Join(";", Array.ConvertAll(EditorBuildSettings.scenes, delegate(EditorBuildSettingsScene s) { return s.path; })) + "\"");
                sb.AppendLine("}");

                File.WriteAllText(Path.Combine(OutputDirectory, "effective-settings.json"), sb.ToString());
                return new StepResult("Effective settings snapshot", Status.Pass,
                    "ci-out/effective-settings.json written from the live editor APIs (not from the source files).");
            }
            catch (Exception exception)
            {
                return new StepResult("Effective settings snapshot", Status.Fail, exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static StepResult ReadBlenderReport()
        {
            string path = Path.Combine(InputDirectory, "blender-report.json");
            if (!File.Exists(path))
            {
                return new StepResult("Blender headless pipeline", Status.Blocked,
                    "ci-in/blender-report.json not present: the Blender job did not hand over its report.");
            }

            string text = File.ReadAllText(path);
            report.notes.Add("Blender job report: " + text.Replace("\r", " ").Replace("\n", " "));

            bool ok = text.IndexOf("\"status\": \"PASS\"", StringComparison.OrdinalIgnoreCase) >= 0
                      || text.IndexOf("\"status\":\"PASS\"", StringComparison.OrdinalIgnoreCase) >= 0;

            return new StepResult("Blender headless pipeline", ok ? Status.Pass : Status.Fail,
                "Report received from the Blender job; see ci-out/blender-report.json and the job log for the headless run.");
        }

        private static StepResult BuildApk()
        {
            StepResult first = BuildOnce();
            if (first.status == Status.Pass)
            {
                return first;
            }

            // Unity's own message when the XR preprocess runs before the settings have loaded:
            // "OpenXR Settings found in project but not yet loaded. Please build again." That is a
            // documented second pass, so it is taken exactly once, and both attempts are recorded.
            if (first.detail.IndexOf("not yet loaded", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return first;
            }

            AssetDatabase.Refresh();
            StepResult second = BuildOnce();
            return new StepResult("Android APK build", second.status,
                "attempt 1 failed (" + first.detail + ") because Unity asked for a rebuild; attempt 2: " + second.detail);
        }

        private static StepResult BuildOnce()
        {
            try
            {
                Directory.CreateDirectory("Build");
                BuildPlayerOptions options = new BuildPlayerOptions();
                options.scenes = new[] { ScenePath };
                options.locationPathName = ApkPath;
                options.target = BuildTarget.Android;
                options.targetGroup = BuildTargetGroup.Android;
                options.options = BuildOptions.None;

                BuildReport buildReport = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = buildReport.summary;
                bool ok = summary.result == BuildResult.Succeeded;

                // Two different numbers, both reported, because they are not the same quantity:
                // the APK file a headset installs, and Unity's own total for the build.
                long apkBytes = File.Exists(ApkPath) ? new FileInfo(ApkPath).Length : 0;
                BuildFile[] listedFiles = buildReport.GetFiles();
                long listedFilesBytes = 0;
                for (int f = 0; f < listedFiles.Length; f++)
                {
                    listedFilesBytes += (long)listedFiles[f].size;
                }

                StringBuilder detail = new StringBuilder();
                detail.Append("result=").Append(summary.result)
                    .Append("; apk=").Append(ApkPath).Append(" (").Append(apkBytes.ToString("N0")).Append(" bytes on disk)")
                    .Append("; unityBuildTotalSize=").Append(summary.totalSize.ToString("N0")).Append(" bytes (BuildSummary.totalSize)")
                    .Append("; unityListedFiles=").Append(listedFiles.Length).Append(" totalling ").Append(listedFilesBytes.ToString("N0")).Append(" bytes")
                    .Append("; output=").Append(summary.outputPath)
                    .Append("; duration=").Append(summary.totalTime.TotalSeconds.ToString("F1")).Append(" s")
                    .Append("; errors=").Append(summary.totalErrors)
                    .Append("; warnings=").Append(summary.totalWarnings);

                if (!ok)
                {
                    int reported = 0;
                    for (int i = 0; i < buildReport.steps.Length && reported < 8; i++)
                    {
                        BuildStep step = buildReport.steps[i];
                        for (int m = 0; m < step.messages.Length && reported < 8; m++)
                        {
                            if (step.messages[m].type == LogType.Error || step.messages[m].type == LogType.Exception)
                            {
                                detail.Append(" | ").Append(step.name).Append(": ").Append(step.messages[m].content.Replace("\n", " "));
                                reported++;
                            }
                        }
                    }
                }

                return new StepResult("Android APK build", ok ? Status.Pass : Status.Fail, detail.ToString());
            }
            catch (Exception exception)
            {
                return new StepResult("Android APK build", Status.Fail, exception.GetType().Name + ": " + exception.Message);
            }
        }

        private static void AddValidationRows()
        {
            report.validation.Insert(0, new ValidationRow("Unity project",
                Directory.Exists("Assets") && File.Exists(Path.Combine("ProjectSettings", "ProjectVersion.txt")) ? Status.Pass : Status.Fail,
                "Assets/ present, ProjectSettings/ProjectVersion.txt present, project opened by the editor in batch mode."));

            report.validation.Insert(1, new ValidationRow("Unity version",
                Application.unityVersion == "6000.0.85f2" ? Status.Pass : Status.Fail,
                "Application.unityVersion = " + Application.unityVersion + "; " + report.unityRevision));

            int packageCount = report.packages.Count;
            report.validation.Insert(2, new ValidationRow("Package configuration",
                packageCount > 0 ? Status.Pass : Status.Fail,
                packageCount + " non-builtin package(s) resolved; see the packages list in foundation-report.json."));

            StepResult android = FindStep("Android player settings");
            report.validation.Insert(3, new ValidationRow("Android configuration", android.status, android.detail));

            // The OpenXR row is settled from the project's state after the build, when the OpenXR
            // package has created and populated its settings asset. The earlier step is only used
            // when the after-build evaluation did not run at all.
            StepResult xr = FindStep("OpenXR settings after build");
            if (xr.status == Status.NotTested)
            {
                StepResult early = FindStep("XR Management + OpenXR");
                xr = new StepResult("OpenXR", early.status, early.detail + " | after build: " + xr.detail);
            }

            report.validation.Insert(4, new ValidationRow("OpenXR", xr.status, xr.detail));

            StepResult axis = FindStep("Blender to Unity interchange");
            report.validation.Insert(5, new ValidationRow("Export/import pipeline", axis.status, axis.detail));

            StepResult build = FindStep("Android APK build");
            report.validation.Insert(6, new ValidationRow("Android build", build.status, build.detail));
        }

        private static StepResult FindStep(string name)
        {
            for (int i = 0; i < report.steps.Count; i++)
            {
                if (report.steps[i].name == name)
                {
                    return report.steps[i];
                }
            }

            return new StepResult(name, Status.NotTested, "step did not run");
        }
    }
}
