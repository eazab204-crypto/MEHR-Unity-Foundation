using System;
using System.Collections.Generic;
using System.IO;
using MEHR.Core.Anatomy;
using MEHR.Core.Scenarios;
using UnityEditor;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Checks the two rules the owner set on 1 January 2027: anatomy lives where Task 002 says it
    /// lives, and every identifier the project uses is in the identifier registry.
    ///
    /// The layout is Art/Anatomy/&lt;SYS&gt;/&lt;REG&gt;/ for assets and Anatomy/&lt;SYS&gt;/&lt;REG&gt;/ for records,
    /// with no category folders alongside. The registry is Anatomy/identifier-registry.json: the
    /// official identity table, changed by recorded decision and never by an edit in passing.
    /// </summary>
    public static class AnatomyLayoutCheck
    {
        public const string RegistryPath = "Anatomy/identifier-registry.json";
        public const string RecordsRoot = "Anatomy";
        public const string AssetsRoot = "Assets/MEHR/Art/Anatomy";
        private const string StepName = "Anatomy layout and identifier registry";

        private static readonly string[] RetiredCategoryFolders =
        {
            "Organs", "Arteries", "Veins", "Nerves", "Lymphatics", "Muscles", "Skeleton",
            "Fascia", "Peritoneum"
        };

        [Serializable]
        private class RegistryCode
        {
            public string code;
            public string name;
            public string meaning;
        }

        [Serializable]
        private class RegistryEntry
        {
            public string identifier;
            public string kind;
            public string meaning;
            public string status;
        }

        [Serializable]
        private class IdentifierRegistry
        {
            public string registryVersion;
            public string status;
            public string decidedBy;
            public string decidedOn;
            public string authority;
            public string grammar;
            public string[] rules;
            public RegistryCode[] systems;
            public RegistryCode[] regions;
            public RegistryCode[] objectClassPrefixes;
            public RegistryEntry[] reserved;
        }

        public static StepResult Run()
        {
            List<string> problems = new List<string>();

            IdentifierRegistry registry = LoadRegistry(problems);
            if (registry == null)
            {
                return new StepResult(StepName, Status.Fail, string.Join(" ", problems.ToArray()));
            }

            HashSet<string> systemCodes = ReadCodes(registry.systems, 2, "system", problems);
            HashSet<string> regionCodes = ReadCodes(registry.regions, 3, "region", problems);
            HashSet<string> prefixCodes = ReadCodes(registry.objectClassPrefixes, 3, "object-class prefix", problems);

            HashSet<string> registeredIdentifiers = new HashSet<string>(StringComparer.Ordinal);
            if (registry.reserved != null)
            {
                for (int i = 0; i < registry.reserved.Length; i++)
                {
                    RegistryEntry entry = registry.reserved[i];
                    if (entry == null || string.IsNullOrEmpty(entry.identifier))
                    {
                        problems.Add("the registry has an empty reserved entry.");
                        continue;
                    }

                    AnatomicalId parsed;
                    if (!AnatomicalId.TryParse(entry.identifier, out parsed))
                    {
                        problems.Add("the registry reserves '" + entry.identifier + "', which is not a valid MEHR identifier.");
                        continue;
                    }

                    if (!string.IsNullOrEmpty(entry.kind))
                    {
                        string actualKind = parsed.IsStructure ? "STRUCTURE" : parsed.ObjectClassCode;
                        if (!string.Equals(entry.kind, actualKind, StringComparison.Ordinal))
                        {
                            problems.Add("the registry lists '" + entry.identifier + "' as kind " + entry.kind
                                         + " but it parses as " + actualKind + ".");
                        }
                    }

                    if (!parsed.IsStructure && !prefixCodes.Contains(parsed.ObjectClassCode))
                    {
                        problems.Add("'" + entry.identifier + "' uses the object-class prefix "
                                     + parsed.ObjectClassCode + ", which the registry does not define.");
                    }

                    if (!string.IsNullOrEmpty(parsed.SystemCode) && !systemCodes.Contains(parsed.SystemCode))
                    {
                        problems.Add("'" + entry.identifier + "' uses system code " + parsed.SystemCode
                                     + ", which the registry does not define.");
                    }

                    if (!string.IsNullOrEmpty(parsed.RegionCode) && !regionCodes.Contains(parsed.RegionCode))
                    {
                        problems.Add("'" + entry.identifier + "' uses region code " + parsed.RegionCode
                                     + ", which the registry does not define.");
                    }

                    if (!registeredIdentifiers.Add(entry.identifier))
                    {
                        problems.Add("the registry lists '" + entry.identifier + "' more than once.");
                    }
                }
            }

            int assetFiles = CheckAssetLayout(systemCodes, regionCodes, problems);
            int recordFiles = CheckRecordLayout(systemCodes, regionCodes, problems);
            int usedIdentifiers = CheckIdentifiersInProject(registeredIdentifiers, problems);

            string summary = "registry " + registry.registryVersion + ": " + systemCodes.Count + " systems, "
                             + regionCodes.Count + " regions, " + prefixCodes.Count + " object-class prefixes, "
                             + registeredIdentifiers.Count + " reserved identifiers; " + assetFiles
                             + " asset file(s) in the layout, " + recordFiles + " record folder(s), "
                             + usedIdentifiers + " identifier(s) used in the project.";

            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, summary + " " + string.Join(" ", problems.ToArray()));
            }

            return new StepResult(StepName, Status.Pass, summary);
        }

        private static IdentifierRegistry LoadRegistry(List<string> problems)
        {
            if (!File.Exists(RegistryPath))
            {
                problems.Add("no identifier registry at " + RegistryPath + ".");
                return null;
            }

            IdentifierRegistry registry;
            try
            {
                registry = JsonUtility.FromJson<IdentifierRegistry>(File.ReadAllText(RegistryPath));
            }
            catch (Exception exception)
            {
                problems.Add("the identifier registry could not be read: " + exception.Message);
                return null;
            }

            if (registry == null)
            {
                problems.Add("the identifier registry is empty or not an object.");
                return null;
            }

            if (string.IsNullOrEmpty(registry.registryVersion))
            {
                problems.Add("the identifier registry has no registryVersion.");
            }

            if (registry.systems == null || registry.systems.Length == 0)
            {
                problems.Add("the identifier registry defines no system codes.");
            }

            if (registry.regions == null || registry.regions.Length == 0)
            {
                problems.Add("the identifier registry defines no region codes.");
            }

            if (registry.objectClassPrefixes == null || registry.objectClassPrefixes.Length == 0)
            {
                problems.Add("the identifier registry defines no object-class prefixes.");
            }

            return registry;
        }

        private static HashSet<string> ReadCodes(RegistryCode[] codes, int length, string label, List<string> problems)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
            if (codes == null)
            {
                return set;
            }

            for (int i = 0; i < codes.Length; i++)
            {
                RegistryCode entry = codes[i];
                if (entry == null || string.IsNullOrEmpty(entry.code))
                {
                    problems.Add("the registry has an empty " + label + " code.");
                    continue;
                }

                if (entry.code.Length != length)
                {
                    problems.Add("the registry " + label + " code '" + entry.code + "' is not " + length + " characters.");
                }

                for (int c = 0; c < entry.code.Length; c++)
                {
                    if (!char.IsLetterOrDigit(entry.code[c]) || char.IsLower(entry.code[c]))
                    {
                        problems.Add("the registry " + label + " code '" + entry.code + "' is not upper case letters and digits.");
                        break;
                    }
                }

                if (!set.Add(entry.code))
                {
                    problems.Add("the registry lists the " + label + " code '" + entry.code + "' more than once.");
                }
            }

            return set;
        }

        private static int CheckAssetLayout(HashSet<string> systemCodes, HashSet<string> regionCodes, List<string> problems)
        {
            if (!Directory.Exists(AssetsRoot))
            {
                problems.Add("no anatomy asset root at " + AssetsRoot + ".");
                return 0;
            }

            for (int i = 0; i < RetiredCategoryFolders.Length; i++)
            {
                string retired = Path.Combine(AssetsRoot, RetiredCategoryFolders[i]);
                if (Directory.Exists(retired))
                {
                    problems.Add("the retired category folder " + retired.Replace('\\', '/')
                                 + " still exists; anatomy lives under " + AssetsRoot + "/<SYS>/<REG>/ and the category folders are retired.");
                }
            }

            string[] files = Directory.GetFiles(AssetsRoot, "*", SearchOption.AllDirectories);
            int counted = 0;
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Replace('\\', '/').Substring(AssetsRoot.Length).TrimStart('/');
                string fileName = Path.GetFileName(relative);
                if (fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) || fileName == ".gitkeep")
                {
                    continue;
                }

                counted++;
                string[] parts = relative.Split('/');
                if (parts.Length < 3)
                {
                    problems.Add(relative + " is outside the layout; an asset belongs at <SYS>/<REG>/<file>.");
                    continue;
                }

                if (!systemCodes.Contains(parts[0]))
                {
                    problems.Add(relative + " sits under '" + parts[0] + "', which is not a system code in the registry.");
                }

                if (!regionCodes.Contains(parts[1]))
                {
                    problems.Add(relative + " sits under region '" + parts[1] + "', which is not a region code in the registry.");
                }
            }

            return counted;
        }

        private static int CheckRecordLayout(HashSet<string> systemCodes, HashSet<string> regionCodes, List<string> problems)
        {
            if (!Directory.Exists(RecordsRoot))
            {
                problems.Add("no anatomy records root at " + RecordsRoot + ".");
                return 0;
            }

            int folders = 0;
            string[] directories = Directory.GetDirectories(RecordsRoot, "*", SearchOption.AllDirectories);
            for (int i = 0; i < directories.Length; i++)
            {
                string relative = directories[i].Replace('\\', '/').Substring(RecordsRoot.Length).TrimStart('/');
                string[] parts = relative.Split('/');
                if (parts.Length == 1)
                {
                    // the system level itself: Anatomy/<SYS>/
                    continue;
                }

                if (parts.Length != 2)
                {
                    problems.Add(relative + " is outside the record layout; a record belongs at <SYS>/<REG>/<identifier>.json.");
                    continue;
                }

                if (!systemCodes.Contains(parts[0]) || !regionCodes.Contains(parts[1]))
                {
                    problems.Add(relative + " is not a <SYS>/<REG> pair from the registry.");
                    continue;
                }

                folders++;
            }

            return folders;
        }

        private static int CheckIdentifiersInProject(HashSet<string> registeredIdentifiers, List<string> problems)
        {
            int used = 0;

            string[] metadataGuids = AssetDatabase.FindAssets("t:AnatomicalAssetMetadata");
            for (int i = 0; i < metadataGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(metadataGuids[i]);
                AnatomicalAssetMetadata metadata = AssetDatabase.LoadAssetAtPath<AnatomicalAssetMetadata>(path);
                if (metadata == null)
                {
                    continue;
                }

                used += CheckOneIdentifier(metadata.anatomicalId, path, registeredIdentifiers, problems);
                used += CheckOneIdentifier(metadata.parentAnatomicalId, path, registeredIdentifiers, problems);
            }

            string[] scenarioGuids = AssetDatabase.FindAssets("t:ScenarioAssetSet");
            for (int i = 0; i < scenarioGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(scenarioGuids[i]);
                ScenarioAssetSet scenario = AssetDatabase.LoadAssetAtPath<ScenarioAssetSet>(path);
                if (scenario == null)
                {
                    continue;
                }

                used += CheckOneIdentifier(scenario.scenarioId, path, registeredIdentifiers, problems);
                for (int e = 0; e < scenario.requiredStructureIds.Count; e++)
                {
                    used += CheckOneIdentifier(scenario.requiredStructureIds[e], path, registeredIdentifiers, problems);
                }

                for (int e = 0; e < scenario.referenceStructureIds.Count; e++)
                {
                    used += CheckOneIdentifier(scenario.referenceStructureIds[e], path, registeredIdentifiers, problems);
                }
            }

            return used;
        }

        private static int CheckOneIdentifier(string identifier, string path, HashSet<string> registeredIdentifiers, List<string> problems)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return 0;
            }

            AnatomicalId parsed;
            if (!AnatomicalId.TryParse(identifier, out parsed))
            {
                problems.Add(path + " uses '" + identifier + "', which is not a valid MEHR identifier.");
                return 1;
            }

            if (!registeredIdentifiers.Contains(identifier))
            {
                problems.Add(path + " uses '" + identifier + "', which is not in " + RegistryPath
                             + ". An identifier enters the registry by a recorded decision, not by being used.");
            }

            return 1;
        }
    }
}
