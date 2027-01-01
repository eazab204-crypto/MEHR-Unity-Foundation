using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// The data contract every anatomical asset carries. It is deliberately separate
    /// from the Unity transform hierarchy: relationships between structures are
    /// anatomical (parent structure, system, region), not parenting in the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "MEHR/Anatomy/Asset Metadata", fileName = "MEHR_AssetMetadata")]
    public class AnatomicalAssetMetadata : ScriptableObject
    {
        [Serializable]
        public struct LodRecord
        {
            public int index;
            public string assetPath;
            public int triangleCount;
            public float screenRelativeTransitionHeight;
        }

        [Serializable]
        public struct SourceRecord
        {
            public string provider;
            public string url;
            public string licence;
            public string licenceVersion;
            public string attribution;
            public string retrievedOn;
            public bool allowsCommercialUse;
            public bool shareAlike;
        }

        [Tooltip("Stable identifier, format MEHR-{SYS}-{REG}-{STRUCTURE}-{VARIANT}.")]
        public string anatomicalId;

        [Tooltip("Standard English anatomical name used in the UI and in reports.")]
        public string standardName;

        [Tooltip("Latin (Terminologia Anatomica) name where one exists.")]
        public string latinName;

        public AnatomicalCategory category = AnatomicalCategory.Unclassified;

        [Tooltip("Identifier of the anatomical parent structure, not a Unity transform parent.")]
        public string parentAnatomicalId;

        [Tooltip("Spatial relationships that matter surgically, in plain language.")]
        public string[] spatialRelations = new string[0];

        public SourceRecord[] sources = new SourceRecord[0];

        public ValidationStatus validationStatus = ValidationStatus.Unverified;

        public LodRecord[] lods = new LodRecord[0];

        [Tooltip("Surgical states this structure supports, for example intact, incised, resected.")]
        public string[] surgicalStates = new string[0];

        [Tooltip("Record revision. Accepts the Task 002 integer form (\"1\") and the dotted form (\"0.1.0\").")]
        public string revision = "0.1.0";

        [TextArea(2, 6)]
        public string notes;

        private static readonly Regex IntegerRevision = new Regex(
            @"^[0-9]{1,9}$", RegexOptions.CultureInvariant);

        private static readonly Regex DottedRevision = new Regex(
            @"^[0-9]{1,9}(?:\.[0-9]{1,9}){1,3}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// True for either revision form the documents use: the Task 002 metadata schema records
        /// an integer ("1"), and Task 001 records a dotted version ("0.1.0"). Both are accepted so
        /// a record written under either schema validates without being rewritten.
        /// </summary>
        public static bool IsValidRevision(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            string trimmed = value.Trim();
            return IntegerRevision.IsMatch(trimmed) || DottedRevision.IsMatch(trimmed);
        }

        public bool HasValidRevision
        {
            get { return IsValidRevision(revision); }
        }

        /// <summary>
        /// The revision as an integer. Only the integer form has one: a dotted revision such as
        /// "0.1.0" returns false rather than inventing a number for it.
        /// </summary>
        public bool TryGetRevisionNumber(out int number)
        {
            number = 0;
            if (string.IsNullOrEmpty(revision))
            {
                return false;
            }

            string trimmed = revision.Trim();
            return IntegerRevision.IsMatch(trimmed)
                   && int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out number);
        }

        public bool HasValidId
        {
            get
            {
                AnatomicalId parsed;
                return AnatomicalId.TryParse(anatomicalId, out parsed);
            }
        }

        public int Lod0TriangleCount
        {
            get
            {
                for (int i = 0; i < lods.Length; i++)
                {
                    if (lods[i].index == 0)
                    {
                        return lods[i].triangleCount;
                    }
                }

                return 0;
            }
        }

        public bool HasCommercialLicence
        {
            get
            {
                if (sources == null || sources.Length == 0)
                {
                    return false;
                }

                for (int i = 0; i < sources.Length; i++)
                {
                    if (!sources[i].allowsCommercialUse)
                    {
                        return false;
                    }
                }

                return true;
            }
        }
    }
}
