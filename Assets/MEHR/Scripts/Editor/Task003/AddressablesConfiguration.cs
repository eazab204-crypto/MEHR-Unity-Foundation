using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MEHR.Core.Anatomy.Library;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// W1: the Addressables configuration, created and then verified. Groups follow the anatomical
    /// system so a system load is one bundle (docs/task-002/02 section 4.3); labels carry the
    /// system-region, region, depth layer, capability tier and scenario (section 4.2).
    ///
    /// Only the minimum useful configuration is created. The core group exists because it is always
    /// resident; an anatomy group appears when a record needs it, and the report says how a future
    /// group is added. No empty group is created to make the project look complete.
    /// </summary>
    public static class AddressablesConfiguration
    {
        public const string CoreGroupName = AnatomyAddressablesNames.CoreGroup;
        private const string StepName = "Addressables configuration";

        private static readonly string[] FixedLabels =
        {
            "layer:D0", "layer:D1", "layer:D2", "layer:D3", "layer:D4",
            "cap:T-static", "cap:T-interactive", "cap:T-manipulable"
        };

        public static StepResult Run()
        {
            AddressableAssetSettings settings;
            try
            {
                settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            }
            catch (Exception exception)
            {
                return new StepResult(StepName, Status.Fail,
                    "the Addressables settings could not be created: " + exception.GetType().Name + ": " + exception.Message);
            }

            if (settings == null)
            {
                return new StepResult(StepName, Status.Fail,
                    "AddressableAssetSettingsDefaultObject.GetSettings(true) returned null.");
            }

            List<string> problems = new List<string>();
            bool createdGroup = false;

            AddressableAssetGroup core = FindGroup(settings, CoreGroupName);
            if (core == null)
            {
                AddressableAssetGroup fallback = settings.DefaultGroup;
                if (fallback != null && fallback.entries != null && fallback.entries.Count == 0
                    && string.Equals(fallback.Name, "Default Local Group", StringComparison.Ordinal))
                {
                    fallback.Name = CoreGroupName;
                    core = fallback;
                }
                else
                {
                    core = settings.CreateGroup(CoreGroupName, true, false, false, null);
                }

                createdGroup = core != null;
                if (core == null)
                {
                    problems.Add("the core group " + CoreGroupName + " could not be created.");
                }
            }

            int addedLabels = 0;
            List<string> existing = settings.GetLabels();
            for (int i = 0; i < FixedLabels.Length; i++)
            {
                if (existing != null && existing.Contains(FixedLabels[i]))
                {
                    continue;
                }

                settings.AddLabel(FixedLabels[i], false);
                addedLabels++;
            }

            int groups = 0;
            for (int i = 0; i < settings.groups.Count; i++)
            {
                AddressableAssetGroup group = settings.groups[i];
                if (group == null)
                {
                    continue;
                }

                groups++;
                if (!AnatomyAddressablesNames.IsApprovedGroupName(group.Name))
                {
                    problems.Add("group '" + group.Name + "' is not an approved group name.");
                }
            }

            List<string> labels = settings.GetLabels();
            int labelCount = labels == null ? 0 : labels.Count;
            for (int i = 0; labels != null && i < labels.Count; i++)
            {
                if (!AnatomyAddressablesNames.IsApprovedLabel(labels[i]))
                {
                    problems.Add("label '" + labels[i] + "' is not an approved label.");
                }
            }

            AssetDatabase.SaveAssets();

            StringBuilder detail = new StringBuilder();
            detail.Append("settings ").Append(settings.name)
                .Append("; groups ").Append(groups.ToString(CultureInfo.InvariantCulture))
                .Append(" (").Append(CoreGroupName).Append(createdGroup ? " created" : " present").Append(")")
                .Append("; labels ").Append(labelCount.ToString(CultureInfo.InvariantCulture))
                .Append(" (").Append(addedLabels.ToString(CultureInfo.InvariantCulture)).Append(" added)")
                .Append("; naming ").Append(AnatomyAddressablesNames.Describe())
                .Append("; an anatomy group is added when a record needs it, by ").Append("AnatomyAddressablesNames.AnatomyGroup");

            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, detail + "; " + string.Join(" ", problems.ToArray()));
            }

            return new StepResult(StepName, Status.Pass, detail.ToString());
        }

        public static AddressableAssetGroup FindGroup(AddressableAssetSettings settings, string name)
        {
            if (settings == null || settings.groups == null)
            {
                return null;
            }

            for (int i = 0; i < settings.groups.Count; i++)
            {
                AddressableAssetGroup group = settings.groups[i];
                if (group != null && string.Equals(group.Name, name, StringComparison.Ordinal))
                {
                    return group;
                }
            }

            return null;
        }
    }
}
