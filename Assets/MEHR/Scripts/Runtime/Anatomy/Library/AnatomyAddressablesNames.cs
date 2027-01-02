using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// The group and label naming of docs/task-002/02 sections 4.2 and 4.3, in one place. Groups
    /// follow the anatomical system so a system load is one bundle; labels carry the system-region,
    /// the region, the depth layer, the capability tier and, for scenario-only content, the
    /// scenario. A name that this class does not produce is not an approved name.
    /// </summary>
    public static class AnatomyAddressablesNames
    {
        public const string CoreGroup = "mehr.core";
        public const string AnatomyGroupPrefix = "mehr.anat.";
        public const string AssemblyGroupPrefix = "mehr.asm.";
        public const string EnvironmentGroup = "mehr.env.or";
        public const string ScenarioGroupPrefix = "mehr.scen.";

        public const string SystemRegionLabelPrefix = "sys:";
        public const string RegionLabelPrefix = "reg:";
        public const string LayerLabelPrefix = "layer:";
        public const string CapabilityLabelPrefix = "cap:";
        public const string ScenarioLabelPrefix = "scen:";

        /// <summary>Addressables creates this label itself and the settings cannot be saved without
        /// it. It is the one label in the configuration that this project does not own.</summary>
        public const string BuiltInDefaultLabel = "default";

        /// <summary>The group for one anatomical system and region, for example mehr.anat.gi-abd.</summary>
        public static string AnatomyGroup(string systemCode, string regionCode)
        {
            Require(systemCode, "systemCode");
            Require(regionCode, "regionCode");
            return AnatomyGroupPrefix + systemCode.ToLowerInvariant() + "-" + regionCode.ToLowerInvariant();
        }

        public static string AssemblyGroup(string systemCode, string regionCode)
        {
            Require(systemCode, "systemCode");
            Require(regionCode, "regionCode");
            return AssemblyGroupPrefix + systemCode.ToLowerInvariant() + "-" + regionCode.ToLowerInvariant();
        }

        public static string ScenarioGroup(string scenarioCode)
        {
            Require(scenarioCode, "scenarioCode");
            return ScenarioGroupPrefix + scenarioCode.ToLowerInvariant();
        }

        public static string SystemRegionLabel(string systemCode, string regionCode)
        {
            Require(systemCode, "systemCode");
            Require(regionCode, "regionCode");
            return SystemRegionLabelPrefix + systemCode + "-" + regionCode;
        }

        public static string RegionLabel(string regionCode)
        {
            Require(regionCode, "regionCode");
            return RegionLabelPrefix + regionCode;
        }

        public static string LayerLabel(DepthLayer layer)
        {
            string code = AnatomyVocabulary.DepthLayerCode(layer);
            if (string.IsNullOrEmpty(code))
            {
                throw new ArgumentException("The depth layer is not one of D0 to D4.", "layer");
            }

            return LayerLabelPrefix + code;
        }

        public static string CapabilityLabel(CapabilityTier tier)
        {
            string code = AnatomyVocabulary.TierCode(tier);
            if (string.IsNullOrEmpty(code))
            {
                throw new ArgumentException("The capability tier is not a documented tier.", "tier");
            }

            return CapabilityLabelPrefix + code;
        }

        public static string ScenarioLabel(string scenarioId)
        {
            Require(scenarioId, "scenarioId");
            return ScenarioLabelPrefix + scenarioId;
        }

        /// <summary>Every label a structure record contributes, in a fixed order so a diff of the
        /// generated configuration is readable.</summary>
        public static List<string> LabelsFor(AnatomyRecord record, string scenarioId)
        {
            List<string> labels = new List<string>();
            if (record == null)
            {
                return labels;
            }

            AnatomicalId parsed;
            if (AnatomicalId.TryParse(record.anatomicalId, out parsed))
            {
                if (!string.IsNullOrEmpty(parsed.SystemCode) && !string.IsNullOrEmpty(parsed.RegionCode))
                {
                    labels.Add(SystemRegionLabel(parsed.SystemCode, parsed.RegionCode));
                }

                if (!string.IsNullOrEmpty(parsed.RegionCode))
                {
                    labels.Add(RegionLabel(parsed.RegionCode));
                }
            }

            if (record.classification.depthLayer != DepthLayer.Unknown)
            {
                labels.Add(LayerLabel(record.classification.depthLayer));
            }

            if (record.capability.tier != CapabilityTier.Unknown)
            {
                labels.Add(CapabilityLabel(record.capability.tier));
            }

            if (!string.IsNullOrEmpty(scenarioId))
            {
                labels.Add(ScenarioLabel(scenarioId));
            }

            labels.Sort(StringComparer.Ordinal);
            return labels;
        }

        /// <summary>The group a structure record belongs to, from its own identifier.</summary>
        public static string GroupFor(AnatomyRecord record)
        {
            if (record == null)
            {
                return CoreGroup;
            }

            AnatomicalId parsed;
            if (!AnatomicalId.TryParse(record.anatomicalId, out parsed))
            {
                return CoreGroup;
            }

            if (parsed.IsStructure)
            {
                return AnatomyGroup(parsed.SystemCode, parsed.RegionCode);
            }

            if (parsed.Kind == AnatomicalIdKind.Assembly
                && !string.IsNullOrEmpty(parsed.SystemCode) && !string.IsNullOrEmpty(parsed.RegionCode))
            {
                return AssemblyGroup(parsed.SystemCode, parsed.RegionCode);
            }

            if (parsed.Kind == AnatomicalIdKind.Environment)
            {
                return EnvironmentGroup;
            }

            if (parsed.Kind == AnatomicalIdKind.Scenario)
            {
                return ScenarioGroup(parsed.StructureCode.Replace('-', '_'));
            }

            return CoreGroup;
        }

        /// <summary>The approved group names for a set of records plus the core, assembly and
        /// environment groups Task 002 names. Nothing else may be created.</summary>
        public static List<string> ApprovedGroups(IEnumerable<AnatomyRecord> records, IEnumerable<string> scenarioGroups)
        {
            List<string> groups = new List<string>();
            groups.Add(CoreGroup);
            groups.Add(EnvironmentGroup);

            if (records != null)
            {
                foreach (AnatomyRecord record in records)
                {
                    string group = GroupFor(record);
                    if (!groups.Contains(group))
                    {
                        groups.Add(group);
                    }
                }
            }

            if (scenarioGroups != null)
            {
                foreach (string group in scenarioGroups)
                {
                    if (!string.IsNullOrEmpty(group) && !groups.Contains(group))
                    {
                        groups.Add(group);
                    }
                }
            }

            groups.Sort(StringComparer.Ordinal);
            return groups;
        }

        public static bool IsApprovedGroupName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            return name == CoreGroup
                   || name == EnvironmentGroup
                   || name.StartsWith(AnatomyGroupPrefix, StringComparison.Ordinal)
                   || name.StartsWith(AssemblyGroupPrefix, StringComparison.Ordinal)
                   || name.StartsWith(ScenarioGroupPrefix, StringComparison.Ordinal);
        }

        public static bool IsApprovedLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return false;
            }

            if (label == BuiltInDefaultLabel)
            {
                return true;
            }

            return label.StartsWith(SystemRegionLabelPrefix, StringComparison.Ordinal)
                   || label.StartsWith(RegionLabelPrefix, StringComparison.Ordinal)
                   || label.StartsWith(LayerLabelPrefix, StringComparison.Ordinal)
                   || label.StartsWith(CapabilityLabelPrefix, StringComparison.Ordinal)
                   || label.StartsWith(ScenarioLabelPrefix, StringComparison.Ordinal);
        }

        private static void Require(string value, string name)
        {
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException(name + " is required.", name);
            }
        }

        /// <summary>A readable dump of the naming rules, used in the CI report so the evidence shows
        /// the rule rather than only its result.</summary>
        public static string Describe()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("groups: ").Append(CoreGroup).Append(", ").Append(AnatomyGroupPrefix)
                .Append("<sys>-<reg>, ").Append(AssemblyGroupPrefix).Append("<sys>-<reg>, ")
                .Append(EnvironmentGroup).Append(", ").Append(ScenarioGroupPrefix).Append("<scenario>");
            builder.Append("; labels: ").Append(SystemRegionLabelPrefix).Append("<SYS>-<REG>, ")
                .Append(RegionLabelPrefix).Append("<REG>, ").Append(LayerLabelPrefix).Append("D0-D4, ")
                .Append(CapabilityLabelPrefix).Append("T-static|T-interactive|T-manipulable, ")
                .Append(ScenarioLabelPrefix).Append("<scenario id>");
            return builder.ToString();
        }
    }
}
