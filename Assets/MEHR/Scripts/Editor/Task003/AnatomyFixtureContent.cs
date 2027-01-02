using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MEHR.Core.Anatomy;
using MEHR.Core.Anatomy.Library;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// The one piece of content Stage C needs: a labelled, non-clinical fixture that stands in for a
    /// structure so the loading path can be exercised for real. It is a cube. It is not anatomy, it
    /// carries no measurement, it is not in the record tree and it is not in the identifier
    /// registry, and the address it carries is the address a real structure will carry, which is
    /// the whole point of it.
    ///
    /// The registration uses the naming rules rather than typed strings: the group and the labels
    /// come from AnatomyAddressablesNames, so the fixture cannot drift from the scheme.
    /// </summary>
    public static class AnatomyFixtureContent
    {
        public const string FixtureFolder = "Assets/MEHR/Anatomy/Fixtures";
        public const string FixturePrefabPath = "Assets/MEHR/Anatomy/Fixtures/MEHR_TestFixture_Appendix.prefab";
        public const string FixtureIdentifier = "MEHR-GI-ABD-APPENDIX-00";
        private const string FixtureRecordPath = "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json";
        private const string StepName = "Anatomy fixture content and addressable registration";

        public static StepResult Run()
        {
            List<string> problems = new List<string>();
            AnatomyRecord record = LoadFixtureRecord(problems);
            if (record == null)
            {
                return new StepResult(StepName, Status.Fail, string.Join(" ", problems.ToArray()));
            }

            bool created = EnsurePrefab(problems);
            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, string.Join(" ", problems.ToArray()));
            }

            AddressableAssetSettings settings;
            try
            {
                settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            }
            catch (Exception exception)
            {
                return new StepResult(StepName, Status.Fail,
                    "the Addressables settings could not be opened: " + exception.GetType().Name + ": " + exception.Message);
            }

            if (settings == null)
            {
                return new StepResult(StepName, Status.Fail, "no Addressables settings exist.");
            }

            string guid = AssetDatabase.AssetPathToGUID(FixturePrefabPath);
            if (string.IsNullOrEmpty(guid))
            {
                return new StepResult(StepName, Status.Fail,
                    "the fixture prefab has no asset GUID; the import did not produce one.");
            }

            string groupName = AnatomyAddressablesNames.GroupFor(record);
            AddressableAssetGroup group = AddressablesConfiguration.FindGroup(settings, groupName);
            bool groupCreated = false;
            if (group == null)
            {
                // The schemas are not optional. A group created without them packs nothing and the
                // content build silently leaves it out, which is how this step first failed: the
                // build reported success with zero bundles and the fixture was never packed.
                group = settings.CreateGroup(groupName, false, false, false, null,
                    typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                groupCreated = group != null;
            }

            if (group == null)
            {
                return new StepResult(StepName, Status.Fail, "the group " + groupName + " could not be created.");
            }

            int schemasAdded = EnsureSchemas(group);

            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
            if (entry == null)
            {
                return new StepResult(StepName, Status.Fail, "the fixture could not be made addressable.");
            }

            entry.address = FixtureIdentifier;

            List<string> labels = AnatomyAddressablesNames.LabelsFor(record, null);
            for (int i = 0; i < labels.Count; i++)
            {
                entry.SetLabel(labels[i], true, true, false);
            }

            EditorUtility.SetDirty(group);
            AssetDatabase.SaveAssets();

            // Read it back from the settings rather than trusting the calls above.
            AddressableAssetEntry stored = null;
            foreach (AddressableAssetEntry candidate in group.entries)
            {
                if (candidate != null && string.Equals(candidate.guid, guid, StringComparison.Ordinal))
                {
                    stored = candidate;
                    break;
                }
            }

            if (stored == null)
            {
                problems.Add("the fixture is not in " + groupName + " after registration.");
            }
            else
            {
                if (!string.Equals(stored.address, FixtureIdentifier, StringComparison.Ordinal))
                {
                    problems.Add("the stored address is '" + stored.address + "' rather than " + FixtureIdentifier + ".");
                }

                for (int i = 0; i < labels.Count; i++)
                {
                    if (!stored.labels.Contains(labels[i]))
                    {
                        problems.Add("the stored entry is missing the label " + labels[i] + ".");
                    }
                }
            }

            if (!AnatomyAddressablesNames.IsApprovedGroupName(groupName))
            {
                problems.Add("the derived group name " + groupName + " is not an approved name.");
            }

            if (group.Schemas.Count == 0)
            {
                problems.Add("the group " + groupName + " still has no schemas, so nothing in it would be packed.");
            }

            StringBuilder detail = new StringBuilder();
            detail.Append("fixture ").Append(FixturePrefabPath).Append(created ? " created" : " present")
                .Append("; address ").Append(FixtureIdentifier)
                .Append("; group ").Append(groupName).Append(groupCreated ? " created" : " present")
                .Append("; labels ").Append(string.Join(", ", labels.ToArray()))
                .Append("; schemas ").Append(group.Schemas.Count.ToString(CultureInfo.InvariantCulture))
                .Append(" (").Append(schemasAdded.ToString(CultureInfo.InvariantCulture)).Append(" added)")
                .Append("; it is a cube, it is not anatomy, and it is not in the record tree or the registry");

            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, detail + "; " + string.Join(" ", problems.ToArray()));
            }

            return new StepResult(StepName, Status.Pass, detail.ToString());
        }

        /// <summary>A group without a BundledAssetGroupSchema is packed as nothing, and Addressables
        /// only warns about it. This makes the group self-healing rather than dependent on how it
        /// happened to be created.</summary>
        private static int EnsureSchemas(AddressableAssetGroup group)
        {
            bool hasBundled = false;
            bool hasContentUpdate = false;
            for (int i = 0; i < group.Schemas.Count; i++)
            {
                if (group.Schemas[i] is BundledAssetGroupSchema)
                {
                    hasBundled = true;
                }

                if (group.Schemas[i] is ContentUpdateGroupSchema)
                {
                    hasContentUpdate = true;
                }
            }

            int added = 0;
            if (!hasBundled)
            {
                group.AddSchema(typeof(BundledAssetGroupSchema), false);
                added++;
            }

            if (!hasContentUpdate)
            {
                group.AddSchema(typeof(ContentUpdateGroupSchema), false);
                added++;
            }

            return added;
        }

        private static AnatomyRecord LoadFixtureRecord(List<string> problems)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), FixtureRecordPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                problems.Add("the fixture record " + FixtureRecordPath + " is missing.");
                return null;
            }

            List<AnatomyIssue> issues = new List<AnatomyIssue>();
            AnatomyRecord record;
            try
            {
                record = AnatomyRecord.Parse(JsonParser.Parse(File.ReadAllText(path)), FixtureRecordPath, issues);
            }
            catch (JsonParseException exception)
            {
                problems.Add("the fixture record could not be read: " + exception.Message);
                return null;
            }

            if (record.anatomicalId != FixtureIdentifier)
            {
                problems.Add("the fixture record declares '" + record.anatomicalId + "' rather than " + FixtureIdentifier + ".");
                return null;
            }

            return record;
        }

        private static bool EnsurePrefab(List<string> problems)
        {
            if (File.Exists(FixturePrefabPath))
            {
                return false;
            }

            if (!AssetDatabase.IsValidFolder(FixtureFolder))
            {
                Directory.CreateDirectory(FixtureFolder);
                AssetDatabase.Refresh();
            }

            GameObject temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                temporary.name = "MEHR_TestFixture_Appendix";
                temporary.transform.position = Vector3.zero;
                temporary.transform.rotation = Quaternion.identity;
                temporary.transform.localScale = Vector3.one * 0.05f;

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temporary, FixturePrefabPath);
                if (prefab == null)
                {
                    problems.Add("PrefabUtility.SaveAsPrefabAsset returned null for " + FixturePrefabPath + ".");
                    return false;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temporary);
            }

            AssetDatabase.ImportAsset(FixturePrefabPath, ImportAssetOptions.ForceUpdate);
            return true;
        }
    }
}
