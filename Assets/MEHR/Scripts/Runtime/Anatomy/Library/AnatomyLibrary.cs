using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// The codes the identifier registry defines, read once so a record, a manifest and a generated
    /// asset are all checked against the same table. It is a read of Anatomy/identifier-registry.json;
    /// nothing here writes it, because changing an entry is a recorded decision.
    /// </summary>
    public sealed class AnatomyRegistryCodes
    {
        public string version;
        public HashSet<string> systems = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> regions = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> objectClassPrefixes = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> reserved = new HashSet<string>(StringComparer.Ordinal);

        public static AnatomyRegistryCodes Load(string path, List<AnatomyIssue> issues)
        {
            AnatomyRegistryCodes codes = new AnatomyRegistryCodes();
            if (!File.Exists(path))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FileUnreadable, path, string.Empty,
                    "no identifier registry at " + path + "."));
                return codes;
            }

            JsonValue root;
            try
            {
                root = JsonParser.Parse(File.ReadAllText(path));
            }
            catch (JsonParseException exception)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FileNotJson, path, string.Empty, exception.Message));
                return codes;
            }

            JsonValue version;
            if (root.TryGetValue("registryVersion", out version) && version.IsString)
            {
                codes.version = version.stringValue;
            }

            ReadCodes(root, "systems", codes.systems, issues, path);
            ReadCodes(root, "regions", codes.regions, issues, path);
            ReadCodes(root, "objectClassPrefixes", codes.objectClassPrefixes, issues, path);

            JsonValue reserved;
            if (root.TryGetValue("reserved", out reserved) && reserved.IsArray)
            {
                for (int i = 0; i < reserved.Count; i++)
                {
                    JsonValue entry = reserved[i];
                    if (!entry.IsObject)
                    {
                        continue;
                    }

                    JsonValue identifier;
                    if (entry.TryGetValue("identifier", out identifier) && identifier.IsString)
                    {
                        codes.reserved.Add(identifier.stringValue);
                    }
                }
            }

            return codes;
        }

        private static void ReadCodes(JsonValue root, string member, HashSet<string> target, List<AnatomyIssue> issues, string path)
        {
            JsonValue array;
            if (!root.TryGetValue(member, out array) || !array.IsArray)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, path, member,
                    member + " is missing from the identifier registry."));
                return;
            }

            for (int i = 0; i < array.Count; i++)
            {
                JsonValue entry = array[i];
                if (!entry.IsObject)
                {
                    continue;
                }

                JsonValue code;
                if (entry.TryGetValue("code", out code) && code.IsString)
                {
                    target.Add(code.stringValue);
                }
            }
        }

        /// <summary>A registry built in memory, for fixture suites that must not touch the real one.</summary>
        public static AnatomyRegistryCodes Create(string[] systems, string[] regions, string[] reserved)
        {
            AnatomyRegistryCodes codes = new AnatomyRegistryCodes();
            codes.version = "fixture";
            if (systems != null)
            {
                for (int i = 0; i < systems.Length; i++)
                {
                    codes.systems.Add(systems[i]);
                }
            }

            if (regions != null)
            {
                for (int i = 0; i < regions.Length; i++)
                {
                    codes.regions.Add(regions[i]);
                }
            }

            codes.objectClassPrefixes.Add("ASM");
            codes.objectClassPrefixes.Add("SCN");
            codes.objectClassPrefixes.Add("ENV");
            if (reserved != null)
            {
                for (int i = 0; i < reserved.Length; i++)
                {
                    codes.reserved.Add(reserved[i]);
                }
            }

            return codes;
        }
    }

    /// <summary>
    /// The anatomy library on disk: the records of Anatomy/&lt;SYS&gt;/&lt;REG&gt;/, the object-class
    /// manifests, and the generated index. Loading and validating are separate calls so a caller can
    /// read the library, inspect the issues and only then decide to generate anything.
    /// </summary>
    public sealed class AnatomyLibrary
    {
        public const string RecordsRoot = "Anatomy";
        public const string RegistryPath = "Anatomy/identifier-registry.json";
        public const string IndexPath = "Anatomy/index.json";
        public const string AssembliesRoot = "Anatomy/assemblies";
        public const string ScenariosRoot = "Anatomy/scenarios";
        public const int IndexSchemaVersion = 1;

        public string projectRoot;
        public string recordsRootPath = RecordsRoot;
        public string assembliesRootPath = AssembliesRoot;
        public string scenariosRootPath = ScenariosRoot;
        public AnatomyRegistryCodes registry = new AnatomyRegistryCodes();
        public List<AnatomyRecord> records = new List<AnatomyRecord>();
        public List<AnatomyAssembly> assemblies = new List<AnatomyAssembly>();
        public List<AnatomyScenario> scenarios = new List<AnatomyScenario>();
        public List<AnatomyIssue> issues = new List<AnatomyIssue>();

        public static AnatomyLibrary Load(string projectRoot)
        {
            AnatomyLibrary library = new AnatomyLibrary();
            library.projectRoot = projectRoot;
            library.LoadRegistry();
            library.LoadRecords();
            library.LoadManifests();
            return library;
        }

        public void LoadRegistry()
        {
            registry = AnatomyRegistryCodes.Load(Resolve(RegistryPath), issues);
        }

        public void LoadRecords()
        {
            records.Clear();
            string root = Resolve(recordsRootPath);
            if (!Directory.Exists(root))
            {
                return;
            }

            string[] files = Directory.GetFiles(root, "*.json", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            string prefix = recordsRootPath.Replace('\\', '/').TrimEnd('/') + "/";
            for (int i = 0; i < files.Length; i++)
            {
                string relative = Relative(files[i]);
                string inside = relative;
                int start = relative.IndexOf(prefix, StringComparison.Ordinal);
                if (start >= 0)
                {
                    inside = relative.Substring(start + prefix.Length);
                }

                string[] parts = inside.Split('/');

                // A record of a structure lives at <records root>/<SYS>/<REG>/<id>.json. Files at the
                // root of the tree are the registry and the index, and the object-class manifests
                // live in their own folders, which the manifest loader reads. The depth is measured
                // from the records root, so a fixture tree at a different path loads the same way.
                if (parts.Length != 3)
                {
                    continue;
                }

                AnatomyRecord record = ParseRecord(files[i], relative);
                if (record != null)
                {
                    records.Add(record);
                }
            }

            records.Sort(delegate(AnatomyRecord a, AnatomyRecord b)
            {
                return string.CompareOrdinal(a.anatomicalId, b.anatomicalId);
            });
        }

        private AnatomyRecord ParseRecord(string path, string relative)
        {
            JsonValue root;
            try
            {
                root = JsonParser.Parse(File.ReadAllText(path));
            }
            catch (JsonParseException exception)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FileNotJson, relative, string.Empty, exception.Message));
                return null;
            }

            AnatomyRecord record = AnatomyRecord.Parse(root, relative, issues);
            return record;
        }

        public void LoadManifests()
        {
            assemblies.Clear();
            scenarios.Clear();

            string assemblyRoot = Resolve(assembliesRootPath);
            if (Directory.Exists(assemblyRoot))
            {
                string[] files = Directory.GetFiles(assemblyRoot, "*.json", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i < files.Length; i++)
                {
                    string relative = Relative(files[i]);
                    JsonValue root = TryRead(files[i], relative);
                    if (root == null)
                    {
                        continue;
                    }

                    AnatomyAssembly assembly = new AnatomyAssembly();
                    assembly.file = relative;
                    assembly.id = ReadString(root, "id");
                    assembly.displayName = ReadString(root, "displayName");
                    assembly.structures = ReadArray(root, "structures");
                    assembly.requires = ReadArray(root, "requires");
                    assembly.optional = ReadArray(root, "optional");

                    if (string.IsNullOrEmpty(assembly.id))
                    {
                        issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, relative, "id",
                            "an assembly manifest needs an id."));
                        continue;
                    }

                    assemblies.Add(assembly);
                }
            }

            string scenarioRoot = Resolve(scenariosRootPath);
            if (Directory.Exists(scenarioRoot))
            {
                string[] files = Directory.GetFiles(scenarioRoot, "*.json", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i < files.Length; i++)
                {
                    string relative = Relative(files[i]);
                    JsonValue root = TryRead(files[i], relative);
                    if (root == null)
                    {
                        continue;
                    }

                    AnatomyScenario scenario = new AnatomyScenario();
                    scenario.file = relative;
                    scenario.id = ReadString(root, "id");
                    scenario.displayName = ReadString(root, "displayName");
                    scenario.required = ReadArray(root, "required");
                    scenario.reference = ReadArray(root, "reference");

                    if (string.IsNullOrEmpty(scenario.id))
                    {
                        issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, relative, "id",
                            "a scenario manifest needs an id."));
                        continue;
                    }

                    scenarios.Add(scenario);
                }
            }
        }

        private JsonValue TryRead(string path, string relative)
        {
            try
            {
                return JsonParser.Parse(File.ReadAllText(path));
            }
            catch (JsonParseException exception)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FileNotJson, relative, string.Empty, exception.Message));
                return null;
            }
        }

        private static string ReadString(JsonValue root, string name)
        {
            JsonValue value;
            if (root.TryGetValue(name, out value) && value.IsString)
            {
                return value.stringValue;
            }

            return string.Empty;
        }

        private static List<string> ReadArray(JsonValue root, string name)
        {
            List<string> result = new List<string>();
            JsonValue array;
            if (!root.TryGetValue(name, out array) || !array.IsArray)
            {
                return result;
            }

            for (int i = 0; i < array.Count; i++)
            {
                if (array[i].IsString)
                {
                    result.Add(array[i].stringValue);
                }
            }

            return result;
        }

        /// <summary>Runs every rule. The library's issue list is extended, never cleared, so a load
        /// problem and a validation problem both survive into the report.</summary>
        public void Validate()
        {
            for (int i = 0; i < records.Count; i++)
            {
                AnatomyRecordValidator.ValidateRecord(records[i], registry, projectRoot, issues);
            }

            AnatomyRecordValidator.ValidateLibrary(records, assemblies, scenarios, issues);

            Dictionary<string, AnatomyRecord> byId = RecordsById();
            Dictionary<string, AnatomyAssembly> assemblyById = AssembliesById();
            Dictionary<string, AnatomyScenario> scenarioById = ScenariosById();
            AnatomyDependencyResolver resolver = new AnatomyDependencyResolver(byId, assemblyById, scenarioById);
            issues.AddRange(resolver.ValidateManifests());
        }

        public Dictionary<string, AnatomyRecord> RecordsById()
        {
            Dictionary<string, AnatomyRecord> byId = new Dictionary<string, AnatomyRecord>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                if (!string.IsNullOrEmpty(records[i].anatomicalId) && !byId.ContainsKey(records[i].anatomicalId))
                {
                    byId.Add(records[i].anatomicalId, records[i]);
                }
            }

            return byId;
        }

        public Dictionary<string, AnatomyAssembly> AssembliesById()
        {
            Dictionary<string, AnatomyAssembly> byId = new Dictionary<string, AnatomyAssembly>(StringComparer.Ordinal);
            for (int i = 0; i < assemblies.Count; i++)
            {
                if (!string.IsNullOrEmpty(assemblies[i].id) && !byId.ContainsKey(assemblies[i].id))
                {
                    byId.Add(assemblies[i].id, assemblies[i]);
                }
            }

            return byId;
        }

        public Dictionary<string, AnatomyScenario> ScenariosById()
        {
            Dictionary<string, AnatomyScenario> byId = new Dictionary<string, AnatomyScenario>(StringComparer.Ordinal);
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (!string.IsNullOrEmpty(scenarios[i].id) && !byId.ContainsKey(scenarios[i].id))
                {
                    byId.Add(scenarios[i].id, scenarios[i]);
                }
            }

            return byId;
        }

        public int ErrorCount
        {
            get { return AnatomyIssue.CountErrors(issues); }
        }

        public bool HasErrors
        {
            get { return ErrorCount > 0; }
        }

        /// <summary>The generated index of docs/task-002/03 section 5: every identifier with its
        /// system, region, depth layer, revision and validation status, sorted so the file is stable.</summary>
        public JsonValue BuildIndex()
        {
            JsonValue root = JsonValue.NewObject(0, 0);
            root.Add("schemaVersion", JsonValue.NewNumber(IndexSchemaVersion));
            root.Add("generatedBy", JsonValue.NewString("MEHR.Core.Anatomy.Library.AnatomyLibrary.BuildIndex"));
            root.Add("recordCount", JsonValue.NewNumber(records.Count));

            JsonValue entries = JsonValue.NewArray(0, 0);
            for (int i = 0; i < records.Count; i++)
            {
                AnatomyRecord record = records[i];
                JsonValue entry = JsonValue.NewObject(0, 0);
                entry.Add("anatomicalId", JsonValue.NewString(record.anatomicalId));
                entry.Add("system", JsonValue.NewString(record.classification.system));
                entry.Add("region", JsonValue.NewString(record.classification.region));
                entry.Add("depthLayer", JsonValue.NewString(AnatomyVocabulary.DepthLayerCode(record.classification.depthLayer)));
                entry.Add("revision", JsonValue.NewString(record.revision));
                entry.Add("validationStatus", JsonValue.NewString(record.validation.status.ToString()));
                entry.Add("capabilityTier", JsonValue.NewString(AnatomyVocabulary.TierCode(record.capability.tier)));
                entry.Add("commercialUseAllowed", JsonValue.NewBool(AllowsCommercialUse(record)));
                entry.Add("contentHash", string.IsNullOrEmpty(record.contentHash)
                    ? JsonValue.NewNull(0, 0)
                    : JsonValue.NewString(record.contentHash));
                entry.Add("file", JsonValue.NewString(record.file));
                entries.Add(entry);
            }

            root.Add("records", entries);
            return root;
        }

        public static bool AllowsCommercialUse(AnatomyRecord record)
        {
            if (record == null || record.sources.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < record.sources.Count; i++)
            {
                if (!record.sources[i].allowsCommercialUse)
                {
                    return false;
                }
            }

            return true;
        }

        public string BuildIndexText()
        {
            return JsonWriter.Write(BuildIndex());
        }

        /// <summary>True when the committed index is exactly what the records generate.</summary>
        public bool IndexIsCurrent(out string detail)
        {
            string path = Resolve(IndexPath);
            if (!File.Exists(path))
            {
                detail = IndexPath + " does not exist; run the generator and commit it.";
                return false;
            }

            string committed = File.ReadAllText(path).Replace("\r\n", "\n");
            string expected = BuildIndexText();
            if (!string.Equals(committed, expected, StringComparison.Ordinal))
            {
                detail = IndexPath + " does not match the records; run the generator and commit the result.";
                return false;
            }

            detail = IndexPath + " matches the " + records.Count.ToString(CultureInfo.InvariantCulture) + " record(s).";
            return true;
        }

        public void WriteIndex()
        {
            string path = Resolve(IndexPath);
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, BuildIndexText(), new UTF8Encoding(false));
        }

        public string Resolve(string relativePath)
        {
            if (string.IsNullOrEmpty(projectRoot))
            {
                return relativePath;
            }

            return Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        public string Relative(string absolutePath)
        {
            string normalised = absolutePath.Replace('\\', '/');
            if (!string.IsNullOrEmpty(projectRoot))
            {
                string root = projectRoot.Replace('\\', '/').TrimEnd('/') + "/";
                if (normalised.StartsWith(root, StringComparison.Ordinal))
                {
                    return normalised.Substring(root.Length);
                }
            }

            return normalised;
        }
    }
}
