using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Adds the packages the foundation needs, letting Unity choose the newest version
    /// compatible with the pinned editor instead of hard-coding versions that may not
    /// exist for 6000.0.85f2. Run with -executeMethod and no -quit: the editor keeps
    /// pumping its update loop until every request completes, then exits.
    /// </summary>
    public static class PackageInstaller
    {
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
        private static string reportPath;

        public static void Run()
        {
            string root = Directory.GetCurrentDirectory();
            string outDir = Path.Combine(root, "ci-out");
            Directory.CreateDirectory(outDir);
            reportPath = Path.Combine(outDir, "package-install.txt");

            requests = new List<AddRequest>();
            for (int i = 0; i < PackageNames.Length; i++)
            {
                Debug.Log("[MEHR] requesting package " + PackageNames[i]);
                requests.Add(Client.Add(PackageNames[i]));
            }

            deadline = EditorApplication.timeSinceStartup + 1500.0;
            EditorApplication.update += Poll;
            Debug.Log("[MEHR] package installation started");
        }

        private static void Poll()
        {
            bool allCompleted = true;
            for (int i = 0; i < requests.Count; i++)
            {
                if (!requests[i].IsCompleted)
                {
                    allCompleted = false;
                    break;
                }
            }

            bool timedOut = EditorApplication.timeSinceStartup > deadline;
            if (!allCompleted && !timedOut)
            {
                return;
            }

            EditorApplication.update -= Poll;

            StringBuilder sb = new StringBuilder();
            bool success = allCompleted;
            for (int i = 0; i < requests.Count; i++)
            {
                AddRequest request = requests[i];
                if (request.Status == StatusCode.Success)
                {
                    sb.AppendLine("OK      " + request.Result.packageId);
                }
                else if (request.Status == StatusCode.Failure)
                {
                    sb.AppendLine("FAILED  " + PackageNames[i] + " -> " + request.Error.message);
                    success = false;
                }
                else
                {
                    sb.AppendLine("PENDING " + PackageNames[i]);
                    success = false;
                }
            }

            if (timedOut)
            {
                sb.AppendLine("TIMEOUT after 1500 s");
            }

            File.WriteAllText(reportPath, sb.ToString());
            Debug.Log("[MEHR] package installation finished\n" + sb.ToString());
            EditorApplication.Exit(success ? 0 : 2);
        }
    }
}
