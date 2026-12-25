using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    public static class Status
    {
        public const string Pass = "PASS";
        public const string Fail = "FAIL";
        public const string Blocked = "BLOCKED";
        public const string NotTested = "NOT TESTED";
    }

    [Serializable]
    public class StepResult
    {
        public string name;
        public string status;
        public string detail;

        public StepResult(string name, string status, string detail)
        {
            this.name = name;
            this.status = status;
            this.detail = detail;
        }
    }

    [Serializable]
    public class ValidationRow
    {
        public string check;
        public string status;
        public string evidence;

        public ValidationRow(string check, string status, string evidence)
        {
            this.check = check;
            this.status = status;
            this.evidence = evidence;
        }
    }

    [Serializable]
    public class FoundationReport
    {
        public string conventionId = "MEHR-CS-1";
        public string generatedAtUtc;
        public string unityVersion;
        public string unityRevision;
        public string runtimePlatform;
        public string projectPath;
        public string activeBuildTarget;
        public List<string> packages = new List<string>();
        public List<StepResult> steps = new List<StepResult>();
        public List<ValidationRow> validation = new List<ValidationRow>();
        public List<string> notes = new List<string>();

        public string OverallStatus
        {
            get
            {
                bool blocked = false;
                for (int i = 0; i < steps.Count; i++)
                {
                    if (steps[i].status == Status.Fail)
                    {
                        return Status.Fail;
                    }

                    if (steps[i].status == Status.Blocked)
                    {
                        blocked = true;
                    }
                }

                return blocked ? Status.Blocked : Status.Pass;
            }
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this, true);
        }

        public string ToMarkdown()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# MEHR Task 001 - Unity foundation run report");
            sb.AppendLine();
            sb.AppendLine("- Generated (UTC): " + generatedAtUtc);
            sb.AppendLine("- Unity editor: " + unityVersion + " (revision " + unityRevision + ")");
            sb.AppendLine("- Active build target: " + activeBuildTarget);
            sb.AppendLine("- Project path: " + projectPath);
            sb.AppendLine("- Coordinate convention: " + conventionId);
            sb.AppendLine("- Overall: **" + OverallStatus + "**");
            sb.AppendLine();
            sb.AppendLine("## Resolved packages");
            sb.AppendLine();
            for (int i = 0; i < packages.Count; i++)
            {
                sb.AppendLine("- " + packages[i]);
            }

            sb.AppendLine();
            sb.AppendLine("## Steps");
            sb.AppendLine();
            sb.AppendLine("| Step | Status | Detail |");
            sb.AppendLine("| --- | --- | --- |");
            for (int i = 0; i < steps.Count; i++)
            {
                sb.AppendLine("| " + Escape(steps[i].name) + " | " + steps[i].status + " | " + Escape(steps[i].detail) + " |");
            }

            sb.AppendLine();
            sb.AppendLine("## Validation");
            sb.AppendLine();
            sb.AppendLine("| Check | Status | Evidence |");
            sb.AppendLine("| --- | --- | --- |");
            for (int i = 0; i < validation.Count; i++)
            {
                sb.AppendLine("| " + Escape(validation[i].check) + " | " + validation[i].status + " | " + Escape(validation[i].evidence) + " |");
            }

            if (notes.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## Notes");
                sb.AppendLine();
                for (int i = 0; i < notes.Count; i++)
                {
                    sb.AppendLine("- " + notes[i]);
                }
            }

            return sb.ToString();
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }

        public void WriteTo(string directory)
        {
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(Path.Combine(directory, "foundation-report.json"), ToJson());
            File.WriteAllText(Path.Combine(directory, "foundation-report.md"), ToMarkdown());
        }
    }
}
