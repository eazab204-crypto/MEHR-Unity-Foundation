using System;
using System.Collections.Generic;
using System.Globalization;

namespace MEHR.Core.Anatomy.Library
{
    public enum AnatomyIssueSeverity
    {
        Warning = 0,
        Error = 1
    }

    /// <summary>
    /// Stable issue codes. They are part of the evidence: a report row names the code, so a failure
    /// can be looked up in docs/task-003/02 instead of being re-diagnosed from prose.
    /// </summary>
    public static class AnatomyIssueCodes
    {
        public const string FileUnreadable = "ANAT-FILE-UNREADABLE";
        public const string FileNotJson = "ANAT-FILE-NOT-JSON";
        public const string RootNotObject = "ANAT-ROOT-NOT-OBJECT";
        public const string SchemaVersionMissing = "ANAT-SCHEMA-VERSION-MISSING";
        public const string SchemaVersionUnsupported = "ANAT-SCHEMA-VERSION-UNSUPPORTED";
        public const string FieldMissing = "ANAT-FIELD-MISSING";
        public const string FieldWrongType = "ANAT-FIELD-WRONG-TYPE";
        public const string FieldUnknown = "ANAT-FIELD-UNKNOWN";
        public const string FieldEmpty = "ANAT-FIELD-EMPTY";
        public const string EnumInvalid = "ANAT-ENUM-INVALID";
        public const string IdentifierInvalid = "ANAT-ID-INVALID";
        public const string IdentifierKindWrong = "ANAT-ID-KIND-WRONG";
        public const string IdentifierNotInRegistry = "ANAT-ID-NOT-IN-REGISTRY";
        public const string IdentifierDuplicated = "ANAT-ID-DUPLICATED";
        public const string IdentifierPathMismatch = "ANAT-ID-PATH-MISMATCH";
        public const string IdentifierFileNameMismatch = "ANAT-ID-FILE-NAME-MISMATCH";
        public const string NameDisagreement = "ANAT-NAME-DISAGREEMENT";
        public const string RevisionInvalid = "ANAT-REVISION-INVALID";
        public const string ReferenceUnresolved = "ANAT-REF-UNRESOLVED";
        public const string ReferenceSelf = "ANAT-REF-SELF";
        public const string CycleDetected = "ANAT-CYCLE";
        public const string TierIncoherent = "ANAT-TIER-INCOHERENT";
        public const string SourceMissing = "ANAT-SOURCE-MISSING";
        public const string SourceLicence = "ANAT-SOURCE-LICENCE";
        public const string GeometryOriginInvalid = "ANAT-GEOMETRY-ORIGIN";
        public const string HashMismatch = "ANAT-HASH-MISMATCH";
        public const string HashWithoutAssets = "ANAT-HASH-WITHOUT-ASSETS";
        public const string IndexStale = "ANAT-INDEX-STALE";
        public const string DimensionUncited = "ANAT-DIMENSION-UNCITED";
        public const string LandmarkToleranceMissing = "ANAT-LANDMARK-TOLERANCE-MISSING";
        public const string ExampleRecordInLibrary = "ANAT-EXAMPLE-RECORD";
    }

    /// <summary>One validation finding: what is wrong, in which file, at which field.</summary>
    public sealed class AnatomyIssue
    {
        public string code;
        public string file;
        public string field;
        public string message;
        public AnatomyIssueSeverity severity;

        public AnatomyIssue(string code, string file, string field, string message, AnatomyIssueSeverity severity)
        {
            this.code = code;
            this.file = file;
            this.field = field;
            this.message = message;
            this.severity = severity;
        }

        public static AnatomyIssue Error(string code, string file, string field, string message)
        {
            return new AnatomyIssue(code, file, field, message, AnatomyIssueSeverity.Error);
        }

        public static AnatomyIssue Warning(string code, string file, string field, string message)
        {
            return new AnatomyIssue(code, file, field, message, AnatomyIssueSeverity.Warning);
        }

        public override string ToString()
        {
            return code + " " + (string.IsNullOrEmpty(file) ? "<library>" : file)
                   + (string.IsNullOrEmpty(field) ? string.Empty : " [" + field + "]")
                   + ": " + message;
        }

        public static int CountErrors(List<AnatomyIssue> issues)
        {
            int count = 0;
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].severity == AnatomyIssueSeverity.Error)
                {
                    count++;
                }
            }

            return count;
        }

        public static string Join(List<AnatomyIssue> issues, int maximum)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < issues.Count && parts.Count < maximum; i++)
            {
                parts.Add(issues[i].ToString());
            }

            if (issues.Count > maximum)
            {
                parts.Add("(" + (issues.Count - maximum).ToString(CultureInfo.InvariantCulture) + " more)");
            }

            return string.Join(" | ", parts.ToArray());
        }
    }
}
