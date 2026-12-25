using System;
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

        public string revision = "0.1.0";

        [TextArea(2, 6)]
        public string notes;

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
