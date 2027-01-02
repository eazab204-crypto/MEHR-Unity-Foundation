using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MEHR.Core.Anatomy.Library;

namespace MEHR.Foundation.Editor
{
    /// <summary>One assertion result, in the shape the owner asked for: identifier, name, status,
    /// expected, actual, failure reason, and the context it ran in.</summary>
    public sealed class Task003Check
    {
        public string id;
        public string name;
        public string status;
        public string expected;
        public string actual;
        public string failure;
        public string context;

        public bool IsFailure
        {
            get { return status == Task003TestReport.FailStatus; }
        }
    }

    /// <summary>
    /// The machine-readable test report. It is deliberately not NUnit XML and does not claim to be:
    /// the project has no test framework package and no asmdef, so the report is this project's own
    /// format, written by the checks themselves. A check that did not run is SKIP, never PASS.
    /// </summary>
    public static class Task003TestReport
    {
        public const string PassStatus = "PASS";
        public const string FailStatus = "FAIL";
        public const string SkipStatus = "SKIP";

        private static readonly List<Task003Check> checks = new List<Task003Check>();
        private static string context = string.Empty;

        public static List<Task003Check> Checks
        {
            get { return checks; }
        }

        public static void Reset(string runContext)
        {
            checks.Clear();
            context = runContext;
        }

        public static void Pass(string id, string name, string expected, string actual)
        {
            Add(id, name, PassStatus, expected, actual, string.Empty);
        }

        public static void Fail(string id, string name, string expected, string actual, string failure)
        {
            Add(id, name, FailStatus, expected, actual, failure);
        }

        public static void Skip(string id, string name, string expected, string reason)
        {
            Add(id, name, SkipStatus, expected, string.Empty, reason);
        }

        private static void Add(string id, string name, string status, string expected, string actual, string failure)
        {
            Task003Check check = new Task003Check();
            check.id = id;
            check.name = name;
            check.status = status;
            check.expected = expected;
            check.actual = actual;
            check.failure = failure;
            check.context = context;
            checks.Add(check);
        }

        public static int Count(string status)
        {
            int count = 0;
            for (int i = 0; i < checks.Count; i++)
            {
                if (checks[i].status == status)
                {
                    count++;
                }
            }

            return count;
        }

        public static int Failures
        {
            get { return Count(FailStatus); }
        }

        public static string Summary()
        {
            return checks.Count.ToString(CultureInfo.InvariantCulture) + " check(s): "
                   + Count(PassStatus).ToString(CultureInfo.InvariantCulture) + " PASS, "
                   + Count(FailStatus).ToString(CultureInfo.InvariantCulture) + " FAIL, "
                   + Count(SkipStatus).ToString(CultureInfo.InvariantCulture) + " SKIP";
        }

        public static string WriteJson(string outputDirectory)
        {
            if (!Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            JsonValue root = JsonValue.NewObject(0, 0);
            root.Add("task", JsonValue.NewString("TASK 003"));
            root.Add("stage", JsonValue.NewString("stage B"));
            root.Add("generatedAtUtc", JsonValue.NewString(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)));
            root.Add("context", JsonValue.NewString(context));
            root.Add("framework", JsonValue.NewString("MEHR in-editor assertion suites; not NUnit, no NUnit XML"));
            root.Add("totals", Totals());

            JsonValue list = JsonValue.NewArray(0, 0);
            for (int i = 0; i < checks.Count; i++)
            {
                Task003Check check = checks[i];
                JsonValue item = JsonValue.NewObject(0, 0);
                item.Add("id", JsonValue.NewString(check.id));
                item.Add("name", JsonValue.NewString(check.name));
                item.Add("status", JsonValue.NewString(check.status));
                item.Add("expected", JsonValue.NewString(check.expected));
                item.Add("actual", JsonValue.NewString(check.actual));
                item.Add("failure", JsonValue.NewString(check.failure));
                item.Add("context", JsonValue.NewString(check.context));
                list.Add(item);
            }

            root.Add("checks", list);

            string path = Path.Combine(outputDirectory, "task-003-test-report.json");
            File.WriteAllText(path, JsonWriter.Write(root), new UTF8Encoding(false));
            return path;
        }

        private static JsonValue Totals()
        {
            JsonValue totals = JsonValue.NewObject(0, 0);
            totals.Add("checks", JsonValue.NewNumber(checks.Count));
            totals.Add("pass", JsonValue.NewNumber(Count(PassStatus)));
            totals.Add("fail", JsonValue.NewNumber(Count(FailStatus)));
            totals.Add("skip", JsonValue.NewNumber(Count(SkipStatus)));
            return totals;
        }

        public static string WriteMarkdown(string outputDirectory)
        {
            if (!Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("# Task 003 assertion results");
            builder.AppendLine();
            builder.AppendLine("- " + Summary());
            builder.AppendLine("- Context: " + context);
            builder.AppendLine();
            builder.AppendLine("| Check | Name | Status | Expected | Actual |");
            builder.AppendLine("| --- | --- | --- | --- | --- |");
            for (int i = 0; i < checks.Count; i++)
            {
                Task003Check check = checks[i];
                builder.AppendLine("| " + check.id + " | " + check.name + " | " + check.status + " | "
                                   + Escape(check.expected) + " | " + Escape(check.actual) + " |");
            }

            List<string> failures = new List<string>();
            for (int i = 0; i < checks.Count; i++)
            {
                if (checks[i].IsFailure)
                {
                    failures.Add("- " + checks[i].id + ": " + checks[i].failure);
                }
            }

            if (failures.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("## Failures");
                for (int i = 0; i < failures.Count; i++)
                {
                    builder.AppendLine(failures[i]);
                }
            }

            string path = Path.Combine(outputDirectory, "task-003-test-report.md");
            File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
            return path;
        }

        private static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace("|", "/").Replace("\n", " ").Replace("\r", " ");
        }
    }
}
