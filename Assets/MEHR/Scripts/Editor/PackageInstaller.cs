using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Adds the packages the foundation needs, letting Unity pick the newest version that is
    /// compatible with the pinned editor instead of hard-coding versions that may not exist for
    /// 6000.0.85f2.
    ///
    /// Adding a package that contains scripts reloads the editor domain, which clears static
    /// state, so progress lives in a state file and <see cref="Resume"/> re-attaches the poll on
    /// every domain load. The editor exits by itself once the manifest holds every package.
    /// </summary>
    public static class PackageInstaller
    {
        public const string StateFile = "ci-out/package-install.state";
        public const string ReportFile = "ci-out/package-install.txt";

        private static readonly string[] PackageNames =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.xr.management",
            "com.unity.xr.openxr",
            "com.unity.xr.meta-openxr",
            "com.unity.cloud.gltfast"
        };

        private static List<AddRequest> requests;
        private static double deadline;
        private static bool polling;

        public static void Run()
        {
            Directory.CreateDirectory("ci-out");
            File.WriteAllText(StateFile, string.Join("\n", PackageNames));

            if (AllPackagesPresent())
            {
                Finish("all packages already present in Packages/manifest.json");
                return;
            }

            requests = new List<AddRequest>();
            for (int i = 0; i < PackageNames.Length; i++)
            {
                if (PackagePresent(PackageNames[i]))
                {
                    continue;
                }

                Debug.Log("[MEHR] requesting package " + PackageNames[i]);
                requests.Add(Client.Add(PackageNames[i]));
            }

            StartPolling();
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            if (!File.Exists(StateFile) || polling)
            {
                return;
            }

            if (AllPackagesPresent())
            {
                Finish("resumed after a domain reload: all packages are in the manifest");
                return;
            }

            Debug.Log("[MEHR] resuming package installation after a domain reload");
            StartPolling();
        }

        private static void StartPolling()
        {
            polling = true;
            deadline = EditorApplication.timeSinceStartup + 1200.0;
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            try
            {
                bool allCompleted = requests == null;
                if (!allCompleted)
                {
                    allCompleted = true;
                    for (int i = 0; i < requests.Count; i++)
                    {
                        if (!requests[i].IsCompleted)
                        {
                            allCompleted = false;
                            break;
                        }
                    }
                }

                bool timedOut = EditorApplication.timeSinceStartup > deadline;
                if (!allCompleted && !timedOut)
                {
                    return;
                }

                Finish(timedOut ? "timed out waiting for package requests" : "package requests completed");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[MEHR] package polling stopped: " + exception.Message);
                Finish("polling failed: " + exception.Message);
            }
        }

        private static void Finish(string reason)
        {
            polling = false;
            EditorApplication.update -= Poll;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("reason: " + reason);
            if (requests != null)
            {
                for (int i = 0; i < requests.Count; i++)
                {
                    AddRequest request = requests[i];
                    if (request.Status == StatusCode.Success)
                    {
                        sb.AppendLine("OK      " + request.Result.packageId);
                    }
                    else if (request.Status == StatusCode.Failure)
                    {
                        sb.AppendLine("FAILED  " + request.Error.message);
                    }
                    else
                    {
                        sb.AppendLine("PENDING " + i);
                    }
                }
            }

            for (int i = 0; i < PackageNames.Length; i++)
            {
                sb.AppendLine((PackagePresent(PackageNames[i]) ? "IN MANIFEST " : "MISSING     ") + PackageNames[i]);
            }

            bool success = AllPackagesPresent();
            sb.AppendLine("result: " + (success ? "PASS" : "FAIL"));

            Directory.CreateDirectory("ci-out");
            File.WriteAllText(ReportFile, sb.ToString());
            if (success)
            {
                File.Delete(StateFile);
            }

            Debug.Log("[MEHR] package installation finished\n" + sb.ToString());
            EditorApplication.Exit(success ? 0 : 2);
        }

        private static bool AllPackagesPresent()
        {
            for (int i = 0; i < PackageNames.Length; i++)
            {
                if (!PackagePresent(PackageNames[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool PackagePresent(string packageName)
        {
            const string manifestPath = "Packages/manifest.json";
            if (!File.Exists(manifestPath))
            {
                return false;
            }

            return File.ReadAllText(manifestPath).IndexOf("\"" + packageName + "\"", StringComparison.Ordinal) >= 0;
        }
    }
}
