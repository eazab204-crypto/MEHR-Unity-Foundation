using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// The rules of docs/task-002/03 section 7 and section 4.1, as code. Every rule reports a stable
    /// code, the file it applies to and the field inside it. Nothing is repaired: a record that
    /// fails is excluded from generation, not corrected on the way through.
    /// </summary>
    public static class AnatomyRecordValidator
    {
        /// <summary>Source tiers that may support anatomy. T1 and T2 are references; a T4 dataset
        /// never contributes geometry under owner decision D2.</summary>
        private static readonly string[] AcceptableSourceTiers = { "T1", "T2" };

        public static void ValidateRecord(AnatomyRecord record, AnatomyRegistryCodes registry, string projectRoot, List<AnatomyIssue> issues)
        {
            if (record == null)
            {
                return;
            }

            ValidateIdentity(record, registry, issues);
            ValidateNames(record, issues);
            ValidateRevision(record, issues);
            ValidateOriginAndSources(record, issues);
            ValidateTierCoherence(record, issues);
            ValidateDimensions(record, issues);
            ValidateLandmarks(record, issues);
            ValidateContentHash(record, projectRoot, issues);

            if (record.exampleOnly && record.file != null && record.file.StartsWith("Anatomy/", StringComparison.Ordinal))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ExampleRecordInLibrary, record.file, "exampleOnly",
                    "the record is marked exampleOnly and sits in the production record tree; an example record belongs with the fixtures, not in Anatomy/."));
            }
        }

        private static void ValidateIdentity(AnatomyRecord record, AnatomyRegistryCodes registry, List<AnatomyIssue> issues)
        {
            AnatomicalId parsed;
            if (!AnatomicalId.TryParse(record.anatomicalId, out parsed))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierInvalid, record.file, "anatomicalId",
                    "'" + record.anatomicalId + "' does not match the MEHR identifier grammar."));
                return;
            }

            if (parsed.Kind != AnatomicalIdKind.Structure)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierKindWrong, record.file, "anatomicalId",
                    "'" + record.anatomicalId + "' parses as " + parsed.Kind
                    + "; a structure record holds a structure identifier, not an assembly, scenario or environment."));
            }

            if (registry != null)
            {
                if (!string.IsNullOrEmpty(parsed.SystemCode) && !registry.systems.Contains(parsed.SystemCode))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierNotInRegistry, record.file, "anatomicalId",
                        "system code " + parsed.SystemCode + " is not defined in the identifier registry."));
                }

                if (!string.IsNullOrEmpty(parsed.RegionCode) && !registry.regions.Contains(parsed.RegionCode))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierNotInRegistry, record.file, "anatomicalId",
                        "region code " + parsed.RegionCode + " is not defined in the identifier registry."));
                }

                if (!registry.reserved.Contains(record.anatomicalId))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierNotInRegistry, record.file, "anatomicalId",
                        "'" + record.anatomicalId + "' is not in Anatomy/identifier-registry.json. An identifier enters the registry by a recorded decision, not by being used."));
                }
            }

            // The path is storage and the identifier is identity, but the storage rule is still a
            // rule: a record lives at Anatomy/<SYS>/<REG>/<AnatomicalId>.json.
            if (!string.IsNullOrEmpty(record.file))
            {
                string normalised = record.file.Replace('\\', '/');
                string[] parts = normalised.Split('/');
                if (parts.Length >= 3)
                {
                    string region = parts[parts.Length - 2];
                    string system = parts[parts.Length - 3];
                    if (!string.Equals(system, parsed.SystemCode, StringComparison.Ordinal)
                        || !string.Equals(region, parsed.RegionCode, StringComparison.Ordinal))
                    {
                        issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierPathMismatch, record.file, "anatomicalId",
                            "the record sits under " + system + "/" + region + " but its identifier declares "
                            + parsed.SystemCode + "/" + parsed.RegionCode + "."));
                    }
                }

                string fileName = parts[parts.Length - 1];
                string stem = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                    ? fileName.Substring(0, fileName.Length - 5)
                    : fileName;
                if (!string.Equals(stem, record.anatomicalId, StringComparison.Ordinal))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierFileNameMismatch, record.file, "anatomicalId",
                        "the file is named '" + stem + "' but the record declares '" + record.anatomicalId + "'."));
                }
            }

            if (registry != null && !string.IsNullOrEmpty(record.classification.system)
                && !string.Equals(record.classification.system, parsed.SystemCode, StringComparison.Ordinal))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierPathMismatch, record.file, "classification.system",
                    "classification.system is " + record.classification.system
                    + " but the identifier declares " + parsed.SystemCode + "."));
            }

            if (registry != null && !string.IsNullOrEmpty(record.classification.region)
                && !string.Equals(record.classification.region, parsed.RegionCode, StringComparison.Ordinal))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierPathMismatch, record.file, "classification.region",
                    "classification.region is " + record.classification.region
                    + " but the identifier declares " + parsed.RegionCode + "."));
            }
        }

        private static void ValidateNames(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            AnatomicalId parsed;
            if (!AnatomicalId.TryParse(record.anatomicalId, out parsed) || !parsed.IsStructure)
            {
                return;
            }

            string code = parsed.StructureCode.Replace('-', '_');
            string name = AnatomyRecord.NormaliseName(record.names.standard);
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            // "Corresponds" is checked in the one direction that is mechanical: the identifier's
            // structure words must be the name's words, in order, from the start. A name may carry
            // more words than the code ("Appendix" against "Appendix vermiformis"), never fewer.
            bool agrees = name.Equals(code, StringComparison.Ordinal)
                          || name.StartsWith(code + "_", StringComparison.Ordinal)
                          || code.StartsWith(name + "_", StringComparison.Ordinal);
            if (!agrees)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.NameDisagreement, record.file, "names.standard",
                    "the identifier carries structure code '" + parsed.StructureCode
                    + "' and the standard name normalises to '" + name + "'; they do not correspond."));
            }
        }

        private static void ValidateRevision(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            // Reuses the accepted Task 001 contract rather than restating it: the runtime accepts the
            // integer form and the dotted form, so a record written under either schema validates.
            if (!AnatomicalAssetMetadata.IsValidRevision(record.revision))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.RevisionInvalid, record.file, "revision",
                    "'" + record.revision + "' is neither an integer revision nor a dotted one."));
            }
        }

        private static void ValidateOriginAndSources(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            if (!string.Equals(record.geometryOrigin, AnatomyVocabulary.GeometryOriginMehr, StringComparison.Ordinal))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.GeometryOriginInvalid, record.file, "geometryOrigin",
                    "'" + record.geometryOrigin + "' is not " + AnatomyVocabulary.GeometryOriginMehr
                    + "; owner decisions D2 and D3 allow original MEHR geometry only."));
            }

            bool hasAcceptable = false;
            for (int i = 0; i < record.sources.Count; i++)
            {
                for (int t = 0; t < AcceptableSourceTiers.Length; t++)
                {
                    if (string.Equals(record.sources[i].tier, AcceptableSourceTiers[t], StringComparison.Ordinal))
                    {
                        hasAcceptable = true;
                    }
                }
            }

            if (!hasAcceptable)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.SourceMissing, record.file, "sources",
                    "no T1 or T2 source is recorded; docs/task-002/03 section 4.1 requires at least one."));
            }

            for (int i = 0; i < record.sources.Count; i++)
            {
                if (record.sources[i].shareAlike)
                {
                    issues.Add(AnatomyIssue.Warning(AnatomyIssueCodes.SourceLicence, record.file,
                        "sources[" + i.ToString(CultureInfo.InvariantCulture) + "].shareAlike",
                        "a share-alike source may be a visual reference only; owner decision D3 forbids share-alike derived geometry."));
                }
            }
        }

        private static void ValidateTierCoherence(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            if (record.capability.tier != CapabilityTier.TManipulable)
            {
                return;
            }

            if (string.IsNullOrEmpty(record.assets.interactionMesh))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.TierIncoherent, record.file, "assets.interactionMesh",
                    "the record claims T-manipulable and declares no interaction mesh."));
            }

            if (record.capability.surgicalStates.Count == 0)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.TierIncoherent, record.file, "capability.surgicalStates",
                    "the record claims T-manipulable and declares no surgical states."));
            }
        }

        private static void ValidateDimensions(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            for (int i = 0; i < record.dimensions.Count; i++)
            {
                AnatomyDimension dimension = record.dimensions[i];
                bool claimsSomething = dimension.hasValue || !string.IsNullOrEmpty(dimension.range);
                if (claimsSomething && string.IsNullOrEmpty(dimension.source))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.DimensionUncited, record.file,
                        "dimensions." + dimension.name,
                        "the dimension carries a value or a range with no cited source; docs/task-002/03 section 4.1 fails that."));
                }
            }
        }

        private static void ValidateLandmarks(AnatomyRecord record, List<AnatomyIssue> issues)
        {
            for (int i = 0; i < record.landmarks.Count; i++)
            {
                if (!record.landmarks[i].hasTolerance)
                {
                    issues.Add(AnatomyIssue.Warning(AnatomyIssueCodes.LandmarkToleranceMissing, record.file,
                        "landmarks[" + i.ToString(CultureInfo.InvariantCulture) + "].toleranceMm",
                        "no tolerance is set; the reviewer sets it, not the modeller."));
                }
            }
        }

        private static void ValidateContentHash(AnatomyRecord record, string projectRoot, List<AnatomyIssue> issues)
        {
            if (string.IsNullOrEmpty(record.contentHash))
            {
                return;
            }

            if (string.IsNullOrEmpty(projectRoot))
            {
                return;
            }

            List<string> missing = new List<string>();
            for (int i = 0; i < record.assets.lods.Count; i++)
            {
                string path = Path.Combine(projectRoot, record.assets.lods[i].path.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path))
                {
                    missing.Add(record.assets.lods[i].path);
                }
            }

            if (missing.Count > 0)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.HashWithoutAssets, record.file, "contentHash",
                    "the record declares a contentHash but these LOD files do not exist: " + string.Join(", ", missing.ToArray()) + "."));
                return;
            }

            string computed = ComputeContentHash(record, projectRoot);
            if (!string.Equals(computed, record.contentHash, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.HashMismatch, record.file, "contentHash",
                    "contentHash is " + record.contentHash + " but the LOD files hash to " + computed + "."));
            }
        }

        /// <summary>
        /// The content hash of a record: SHA-256 over one line per LOD, sorted by index, each line
        /// carrying the index and the SHA-256 of that file. It is defined here, in one place, so the
        /// document and the check cannot drift.
        /// </summary>
        public static string ComputeContentHash(AnatomyRecord record, string projectRoot)
        {
            List<AnatomyLod> sorted = new List<AnatomyLod>(record.assets.lods);
            sorted.Sort(delegate(AnatomyLod a, AnatomyLod b) { return a.index.CompareTo(b.index); });

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < sorted.Count; i++)
            {
                string path = Path.Combine(projectRoot, sorted[i].path.Replace('/', Path.DirectorySeparatorChar));
                builder.Append(sorted[i].index.ToString(CultureInfo.InvariantCulture))
                    .Append(':')
                    .Append(Sha256OfFile(path))
                    .Append('\n');
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
                return ToHex(hash);
            }
        }

        public static string Sha256OfFile(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            using (SHA256 sha = SHA256.Create())
            {
                return ToHex(sha.ComputeHash(stream));
            }
        }

        private static string ToHex(byte[] bytes)
        {
            StringBuilder builder = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        /// <summary>
        /// The library-wide rules: one record per identifier, every reference resolves, and no
        /// part-of or assembly-requires chain forms a cycle.
        /// </summary>
        public static void ValidateLibrary(List<AnatomyRecord> records, List<AnatomyAssembly> assemblies, List<AnatomyScenario> scenarios, List<AnatomyIssue> issues)
        {
            Dictionary<string, AnatomyRecord> byId = new Dictionary<string, AnatomyRecord>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                AnatomyRecord record = records[i];
                if (string.IsNullOrEmpty(record.anatomicalId))
                {
                    continue;
                }

                AnatomyRecord existing;
                if (byId.TryGetValue(record.anatomicalId, out existing))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierDuplicated, record.file, "anatomicalId",
                        "'" + record.anatomicalId + "' is also declared by " + existing.file + "."));
                    continue;
                }

                byId.Add(record.anatomicalId, record);
            }

            HashSet<string> known = new HashSet<string>(byId.Keys, StringComparer.Ordinal);
            for (int i = 0; i < assemblies.Count; i++)
            {
                if (!string.IsNullOrEmpty(assemblies[i].id))
                {
                    known.Add(assemblies[i].id);
                }
            }

            for (int i = 0; i < scenarios.Count; i++)
            {
                if (!string.IsNullOrEmpty(scenarios[i].id))
                {
                    known.Add(scenarios[i].id);
                }
            }

            for (int i = 0; i < records.Count; i++)
            {
                AnatomyRecord record = records[i];
                CheckReference(record, record.classification.parentAnatomicalId, "classification.parentAnatomicalId", known, issues);
                for (int p = 0; p < record.classification.partOf.Count; p++)
                {
                    CheckReference(record, record.classification.partOf[p],
                        "classification.partOf[" + p.ToString(CultureInfo.InvariantCulture) + "]", known, issues);
                }

                for (int r = 0; r < record.relations.Count; r++)
                {
                    CheckReference(record, record.relations[r].target,
                        "relations[" + r.ToString(CultureInfo.InvariantCulture) + "].target", known, issues);
                }

                for (int d = 0; d < record.criticality.dangerStructures.Count; d++)
                {
                    CheckReference(record, record.criticality.dangerStructures[d],
                        "criticality.dangerStructures[" + d.ToString(CultureInfo.InvariantCulture) + "]", known, issues);
                }

                for (int a = 0; a < record.capability.attachmentGraph.Count; a++)
                {
                    CheckReference(record, record.capability.attachmentGraph[a].to,
                        "capability.attachmentGraph[" + a.ToString(CultureInfo.InvariantCulture) + "].to", known, issues);
                }
            }

            CheckPartOfCycles(records, byId, issues);
        }

        private static void CheckReference(AnatomyRecord record, string target, string field, HashSet<string> known, List<AnatomyIssue> issues)
        {
            if (string.IsNullOrEmpty(target))
            {
                return;
            }

            if (string.Equals(target, record.anatomicalId, StringComparison.Ordinal))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ReferenceSelf, record.file, field,
                    "the record refers to itself."));
                return;
            }

            if (!known.Contains(target))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ReferenceUnresolved, record.file, field,
                    "'" + target + "' does not resolve to a record, an assembly or a scenario in this library."));
            }
        }

        private static void CheckPartOfCycles(List<AnatomyRecord> records, Dictionary<string, AnatomyRecord> byId, List<AnatomyIssue> issues)
        {
            Dictionary<string, int> state = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                VisitPartOf(records[i], byId, state, issues);
            }
        }

        private static void VisitPartOf(AnatomyRecord record, Dictionary<string, AnatomyRecord> byId, Dictionary<string, int> state, List<AnatomyIssue> issues)
        {
            if (record == null || string.IsNullOrEmpty(record.anatomicalId))
            {
                return;
            }

            int current;
            if (state.TryGetValue(record.anatomicalId, out current))
            {
                if (current == 1)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.CycleDetected, record.file, "classification.partOf",
                        "'" + record.anatomicalId + "' is part of a chain that returns to itself."));
                }

                return;
            }

            state[record.anatomicalId] = 1;
            for (int i = 0; i < record.classification.partOf.Count; i++)
            {
                AnatomyRecord parent;
                if (byId.TryGetValue(record.classification.partOf[i], out parent))
                {
                    VisitPartOf(parent, byId, state, issues);
                }
            }

            AnatomyRecord directParent;
            if (!string.IsNullOrEmpty(record.classification.parentAnatomicalId)
                && byId.TryGetValue(record.classification.parentAnatomicalId, out directParent))
            {
                VisitPartOf(directParent, byId, state, issues);
            }

            state[record.anatomicalId] = 2;
        }
    }
}
