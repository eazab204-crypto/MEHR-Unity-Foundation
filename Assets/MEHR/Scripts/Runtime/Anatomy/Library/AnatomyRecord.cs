using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MEHR.Core.Anatomy.Library
{
    public enum DepthLayer
    {
        Unknown = 0,
        D0 = 1,
        D1 = 2,
        D2 = 3,
        D3 = 4,
        D4 = 5
    }

    public enum CapabilityTier
    {
        Unknown = 0,
        TStatic = 1,
        TInteractive = 2,
        TManipulable = 3
    }

    public enum RelationType
    {
        Unknown = 0,
        PartOf,
        LiesAnteriorTo,
        LiesPosteriorTo,
        LiesLateralTo,
        LiesMedialTo,
        AttachedTo,
        SuppliedBy,
        DrainedBy,
        InnervatedBy,
        Crosses,
        AtRiskIn
    }

    public enum FmaStatus
    {
        Unknown = 0,
        Mapped,
        PartiallyMapped,
        Unmapped
    }

    /// <summary>Vocabulary of docs/task-002/03 section 4, kept in one place so parsing and the
    /// schema document cannot drift apart silently.</summary>
    public static class AnatomyVocabulary
    {
        public const string GeometryOriginMehr = "MEHR-original";

        public static string DepthLayerCode(DepthLayer layer)
        {
            switch (layer)
            {
                case DepthLayer.D0: return "D0";
                case DepthLayer.D1: return "D1";
                case DepthLayer.D2: return "D2";
                case DepthLayer.D3: return "D3";
                case DepthLayer.D4: return "D4";
                default: return string.Empty;
            }
        }

        public static DepthLayer ParseDepthLayer(string text)
        {
            switch (text)
            {
                case "D0": return DepthLayer.D0;
                case "D1": return DepthLayer.D1;
                case "D2": return DepthLayer.D2;
                case "D3": return DepthLayer.D3;
                case "D4": return DepthLayer.D4;
                default: return DepthLayer.Unknown;
            }
        }

        public static string TierCode(CapabilityTier tier)
        {
            switch (tier)
            {
                case CapabilityTier.TStatic: return "T-static";
                case CapabilityTier.TInteractive: return "T-interactive";
                case CapabilityTier.TManipulable: return "T-manipulable";
                default: return string.Empty;
            }
        }

        public static CapabilityTier ParseTier(string text)
        {
            switch (text)
            {
                case "T-static": return CapabilityTier.TStatic;
                case "T-interactive": return CapabilityTier.TInteractive;
                case "T-manipulable": return CapabilityTier.TManipulable;
                default: return CapabilityTier.Unknown;
            }
        }

        public static string RelationCode(RelationType type)
        {
            switch (type)
            {
                case RelationType.PartOf: return "part-of";
                case RelationType.LiesAnteriorTo: return "lies-anterior-to";
                case RelationType.LiesPosteriorTo: return "lies-posterior-to";
                case RelationType.LiesLateralTo: return "lies-lateral-to";
                case RelationType.LiesMedialTo: return "lies-medial-to";
                case RelationType.AttachedTo: return "attached-to";
                case RelationType.SuppliedBy: return "supplied-by";
                case RelationType.DrainedBy: return "drained-by";
                case RelationType.InnervatedBy: return "innervated-by";
                case RelationType.Crosses: return "crosses";
                case RelationType.AtRiskIn: return "at-risk-in";
                default: return string.Empty;
            }
        }

        public static RelationType ParseRelation(string text)
        {
            switch (text)
            {
                case "part-of": return RelationType.PartOf;
                case "lies-anterior-to": return RelationType.LiesAnteriorTo;
                case "lies-posterior-to": return RelationType.LiesPosteriorTo;
                case "lies-lateral-to": return RelationType.LiesLateralTo;
                case "lies-medial-to": return RelationType.LiesMedialTo;
                case "attached-to": return RelationType.AttachedTo;
                case "supplied-by": return RelationType.SuppliedBy;
                case "drained-by": return RelationType.DrainedBy;
                case "innervated-by": return RelationType.InnervatedBy;
                case "crosses": return RelationType.Crosses;
                case "at-risk-in": return RelationType.AtRiskIn;
                default: return RelationType.Unknown;
            }
        }

        public static FmaStatus ParseFmaStatus(string text)
        {
            switch (text)
            {
                case "mapped": return FmaStatus.Mapped;
                case "partially-mapped": return FmaStatus.PartiallyMapped;
                case "unmapped": return FmaStatus.Unmapped;
                default: return FmaStatus.Unknown;
            }
        }

        public static string FmaStatusCode(FmaStatus status)
        {
            switch (status)
            {
                case FmaStatus.Mapped: return "mapped";
                case FmaStatus.PartiallyMapped: return "partially-mapped";
                case FmaStatus.Unmapped: return "unmapped";
                default: return string.Empty;
            }
        }
    }

    public sealed class AnatomyNames
    {
        public string standard;
        public string latin;
        public List<string> aliases = new List<string>();
        public string termSource;
        public string ta2;
        public string fma;
        public FmaStatus fmaStatus;
        public string uberon;
    }

    public sealed class AnatomyClassification
    {
        public string system;
        public string region;
        public string category;
        public DepthLayer depthLayer;
        public string parentAnatomicalId;
        public List<string> partOf = new List<string>();
        public string laterality;
    }

    public sealed class AnatomyRelation
    {
        public RelationType type;
        public string rawType;
        public string target;
        public string via;
        public string source;
    }

    public sealed class AnatomyDimension
    {
        public string name;
        public bool hasValue;
        public double value;
        public string range;
        public string source;
        public string status;
    }

    public sealed class AnatomyLandmark
    {
        public string name;
        public string frame;
        public bool hasTolerance;
        public double toleranceMm;
    }

    public sealed class AnatomyCriticality
    {
        public string anatomical;
        public string rationale;
        public List<string> dangerStructures = new List<string>();
    }

    public sealed class AnatomyLod
    {
        public int index;
        public string path;
        public bool hasTriangles;
        public int triangles;
        public bool hasTransitionHeight;
        public double screenRelativeTransitionHeight;
    }

    public sealed class AnatomyAssets
    {
        public List<AnatomyLod> lods = new List<AnatomyLod>();
        public string interactionMesh;
        public List<string> materials = new List<string>();
    }

    public sealed class AnatomyAttachment
    {
        public string to;
        public string via;
        public string strength;
    }

    public sealed class AnatomyTissueProperties
    {
        public string tissueClass;
        public bool deformable;
        public bool cuttable;
    }

    public sealed class AnatomyCapability
    {
        public CapabilityTier tier;
        public List<string> surgicalStates = new List<string>();
        public List<string> incisionRegions = new List<string>();
        public List<string> dissectionPlanes = new List<string>();
        public List<AnatomyAttachment> attachmentGraph = new List<AnatomyAttachment>();
        public AnatomyTissueProperties tissueProperties;
    }

    public sealed class AnatomySource
    {
        public string tier;
        public string provider;
        public string title;
        public string edition;
        public string page;
        public string retrievedOn;
        public string licence;
        public bool allowsCommercialUse;
        public bool shareAlike;
    }

    public sealed class AnatomyReview
    {
        public string checkedBy;
        public string on;
    }

    public sealed class AnatomyValidationBlock
    {
        public ValidationStatus status;
        public AnatomyReview structural = new AnatomyReview();
        public AnatomyReview anatomical = new AnatomyReview();
        public AnatomyReview clinical = new AnatomyReview();
        public List<string> defects = new List<string>();
    }

    /// <summary>
    /// One anatomical record, schema version 2 of docs/task-002/03 section 4. JSON is the file of
    /// record; this class is the parsed form the validator, the index generator and the Unity
    /// generator all read, so there is exactly one interpretation of a record.
    /// </summary>
    public sealed class AnatomyRecord
    {
        public const int SupportedSchemaVersion = 2;

        public string file;
        public int schemaVersion;
        public bool exampleOnly;
        public string exampleNote;
        public string anatomicalId;
        public string revision;
        public string contentHash;
        public AnatomyNames names = new AnatomyNames();
        public AnatomyClassification classification = new AnatomyClassification();
        public List<AnatomyRelation> relations = new List<AnatomyRelation>();
        public List<AnatomyDimension> dimensions = new List<AnatomyDimension>();
        public List<AnatomyLandmark> landmarks = new List<AnatomyLandmark>();
        public AnatomyCriticality criticality = new AnatomyCriticality();
        public AnatomyAssets assets = new AnatomyAssets();
        public AnatomyCapability capability = new AnatomyCapability();
        public List<AnatomySource> sources = new List<AnatomySource>();
        public string geometryOrigin;
        public AnatomyValidationBlock validation = new AnatomyValidationBlock();
        public string notes;

        public AnatomicalId ParsedId
        {
            get
            {
                AnatomicalId parsed;
                AnatomicalId.TryParse(anatomicalId, out parsed);
                return parsed;
            }
        }

        /// <summary>
        /// Reads one record. Structural problems are collected, never thrown: a single bad record
        /// must not stop the rest of the library from being reported on.
        /// </summary>
        public static AnatomyRecord Parse(JsonValue root, string file, List<AnatomyIssue> issues)
        {
            AnatomyRecord record = new AnatomyRecord();
            record.file = file;

            if (root == null || !root.IsObject)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.RootNotObject, file, string.Empty,
                    "the document is not a JSON object."));
                return record;
            }

            JsonValue schemaVersion;
            if (!root.TryGetValue("schemaVersion", out schemaVersion))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.SchemaVersionMissing, file, "schemaVersion",
                    "schemaVersion is required."));
            }
            else if (!schemaVersion.IsNumber)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file, "schemaVersion",
                    "schemaVersion must be a number, found " + schemaVersion.AsReportText() + "."));
            }
            else
            {
                record.schemaVersion = (int)Math.Round(schemaVersion.numberValue);
                if (record.schemaVersion != SupportedSchemaVersion)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.SchemaVersionUnsupported, file, "schemaVersion",
                        "schemaVersion " + record.schemaVersion.ToString(CultureInfo.InvariantCulture)
                        + " is not supported; this build reads version "
                        + SupportedSchemaVersion.ToString(CultureInfo.InvariantCulture) + "."));
                }
            }

            record.exampleOnly = ReadBool(root, "exampleOnly", false, file, issues);
            record.exampleNote = ReadString(root, "exampleNote", false, string.Empty, file, issues);
            record.anatomicalId = ReadString(root, "anatomicalId", true, string.Empty, file, issues);
            record.revision = ReadString(root, "revision", true, string.Empty, file, issues);
            record.contentHash = ReadString(root, "contentHash", false, string.Empty, file, issues);
            record.geometryOrigin = ReadString(root, "geometryOrigin", true, string.Empty, file, issues);
            record.notes = ReadString(root, "notes", false, string.Empty, file, issues);

            ParseNames(root, record, issues);
            ParseClassification(root, record, issues);
            ParseRelations(root, record, issues);
            ParseDimensions(root, record, issues);
            ParseLandmarks(root, record, issues);
            ParseCriticality(root, record, issues);
            ParseAssets(root, record, issues);
            ParseCapability(root, record, issues);
            ParseSources(root, record, issues);
            ParseValidation(root, record, issues);

            return record;
        }

        private static void ParseNames(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue names;
            if (!root.TryGetValue("names", out names))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "names",
                    "names is required."));
                return;
            }

            if (!names.IsObject)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, "names",
                    "names must be an object, found " + names.AsReportText() + "."));
                return;
            }

            record.names.standard = ReadString(names, "standard", true, string.Empty, record.file, issues);
            record.names.latin = ReadString(names, "latin", false, string.Empty, record.file, issues);
            record.names.aliases = ReadStringArray(names, "aliases", false, record.file, issues);
            record.names.termSource = ReadString(names, "termSource", false, string.Empty, record.file, issues);
            record.names.ta2 = ReadString(names, "ta2", false, string.Empty, record.file, issues);
            record.names.fma = ReadString(names, "fma", false, string.Empty, record.file, issues);
            record.names.uberon = ReadString(names, "uberon", false, string.Empty, record.file, issues);

            JsonValue fmaStatus;
            if (names.TryGetValue("fmaStatus", out fmaStatus))
            {
                string text = fmaStatus.IsString ? fmaStatus.stringValue : string.Empty;
                record.names.fmaStatus = AnatomyVocabulary.ParseFmaStatus(text);
                if (record.names.fmaStatus == FmaStatus.Unknown)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.EnumInvalid, record.file, "names.fmaStatus",
                        "'" + text + "' is not one of mapped, partially-mapped, unmapped."));
                }
            }
            else
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "names.fmaStatus",
                    "names.fmaStatus is required."));
            }
        }

        private static void ParseClassification(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue classification;
            if (!root.TryGetValue("classification", out classification))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "classification",
                    "classification is required."));
                return;
            }

            if (!classification.IsObject)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, "classification",
                    "classification must be an object, found " + classification.AsReportText() + "."));
                return;
            }

            record.classification.system = ReadString(classification, "system", true, string.Empty, record.file, issues);
            record.classification.region = ReadString(classification, "region", true, string.Empty, record.file, issues);
            record.classification.category = ReadString(classification, "category", true, string.Empty, record.file, issues);
            record.classification.parentAnatomicalId = ReadString(classification, "parentAnatomicalId", false, string.Empty, record.file, issues);
            record.classification.partOf = ReadStringArray(classification, "partOf", false, record.file, issues);
            record.classification.laterality = ReadString(classification, "laterality", false, string.Empty, record.file, issues);

            JsonValue depthLayer;
            if (classification.TryGetValue("depthLayer", out depthLayer))
            {
                string text = depthLayer.IsString ? depthLayer.stringValue : string.Empty;
                record.classification.depthLayer = AnatomyVocabulary.ParseDepthLayer(text);
                if (record.classification.depthLayer == DepthLayer.Unknown)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.EnumInvalid, record.file, "classification.depthLayer",
                        "'" + text + "' is not one of D0, D1, D2, D3, D4."));
                }
            }
            else
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "classification.depthLayer",
                    "classification.depthLayer is required."));
            }
        }

        private static void ParseRelations(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue relations;
            if (!root.TryGetValue("relations", out relations))
            {
                return;
            }

            if (!relations.IsArray)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, "relations",
                    "relations must be an array, found " + relations.AsReportText() + "."));
                return;
            }

            for (int i = 0; i < relations.Count; i++)
            {
                JsonValue item = relations[i];
                string field = "relations[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!item.IsObject)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, field,
                        "a relation must be an object, found " + item.AsReportText() + "."));
                    continue;
                }

                AnatomyRelation relation = new AnatomyRelation();
                relation.rawType = ReadString(item, "type", true, string.Empty, record.file, issues);
                relation.type = AnatomyVocabulary.ParseRelation(relation.rawType);
                if (relation.type == RelationType.Unknown)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.EnumInvalid, record.file, field + ".type",
                        "'" + relation.rawType + "' is not in the relationship vocabulary of docs/task-002/03 section 6."));
                }

                relation.target = ReadString(item, "target", true, string.Empty, record.file, issues);
                relation.via = ReadString(item, "via", false, string.Empty, record.file, issues);
                relation.source = ReadString(item, "source", false, string.Empty, record.file, issues);
                record.relations.Add(relation);
            }
        }

        private static void ParseDimensions(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue dimensions;
            if (!root.TryGetValue("dimensions", out dimensions) || !dimensions.IsObject)
            {
                return;
            }

            record.dimensions.Add(ReadDimension(dimensions, "lengthMm", record.file, issues));
            record.dimensions.Add(ReadDimension(dimensions, "diameterMm", record.file, issues));
            record.dimensions.Add(ReadDimension(dimensions, "wallThicknessMm", record.file, issues));
        }

        private static AnatomyDimension ReadDimension(JsonValue parent, string name, string file, List<AnatomyIssue> issues)
        {
            AnatomyDimension dimension = new AnatomyDimension();
            dimension.name = name;

            JsonValue node;
            if (!parent.TryGetValue(name, out node) || !node.IsObject)
            {
                return dimension;
            }

            JsonValue value;
            if (node.TryGetValue("value", out value) && value.IsNumber)
            {
                dimension.hasValue = true;
                dimension.value = value.numberValue;
            }

            JsonValue range;
            if (node.TryGetValue("range", out range) && range.IsString)
            {
                dimension.range = range.stringValue;
            }

            JsonValue source;
            if (node.TryGetValue("source", out source) && source.IsString)
            {
                dimension.source = source.stringValue;
            }

            JsonValue status;
            if (node.TryGetValue("status", out status) && status.IsString)
            {
                dimension.status = status.stringValue;
            }

            return dimension;
        }

        private static void ParseLandmarks(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue landmarks;
            if (!root.TryGetValue("landmarks", out landmarks) || !landmarks.IsArray)
            {
                return;
            }

            for (int i = 0; i < landmarks.Count; i++)
            {
                JsonValue item = landmarks[i];
                if (!item.IsObject)
                {
                    continue;
                }

                AnatomyLandmark landmark = new AnatomyLandmark();
                landmark.name = ReadString(item, "name", true, string.Empty, record.file, issues);
                landmark.frame = ReadString(item, "frame", false, string.Empty, record.file, issues);

                JsonValue tolerance;
                if (item.TryGetValue("toleranceMm", out tolerance) && tolerance.IsNumber)
                {
                    landmark.hasTolerance = true;
                    landmark.toleranceMm = tolerance.numberValue;
                }

                record.landmarks.Add(landmark);
            }
        }

        private static void ParseCriticality(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue criticality;
            if (!root.TryGetValue("criticality", out criticality) || !criticality.IsObject)
            {
                return;
            }

            record.criticality.anatomical = ReadString(criticality, "anatomical", false, string.Empty, record.file, issues);
            record.criticality.rationale = ReadString(criticality, "rationale", false, string.Empty, record.file, issues);
            record.criticality.dangerStructures = ReadStringArray(criticality, "dangerStructures", false, record.file, issues);
        }

        private static void ParseAssets(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue assets;
            if (!root.TryGetValue("assets", out assets))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "assets",
                    "assets is required."));
                return;
            }

            if (!assets.IsObject)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, "assets",
                    "assets must be an object, found " + assets.AsReportText() + "."));
                return;
            }

            record.assets.interactionMesh = ReadString(assets, "interactionMesh", false, string.Empty, record.file, issues);
            record.assets.materials = ReadStringArray(assets, "materials", false, record.file, issues);

            JsonValue lods;
            if (!assets.TryGetValue("lods", out lods) || !lods.IsArray)
            {
                return;
            }

            for (int i = 0; i < lods.Count; i++)
            {
                JsonValue item = lods[i];
                string field = "assets.lods[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!item.IsObject)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, field,
                        "a LOD entry must be an object."));
                    continue;
                }

                AnatomyLod lod = new AnatomyLod();
                lod.index = ReadInt(item, "index", true, -1, record.file, issues, field);
                lod.path = ReadString(item, "path", true, string.Empty, record.file, issues, field);

                JsonValue triangles;
                if (item.TryGetValue("triangles", out triangles) && triangles.IsNumber)
                {
                    lod.hasTriangles = true;
                    lod.triangles = (int)Math.Round(triangles.numberValue);
                }

                JsonValue transition;
                if (item.TryGetValue("screenRelativeTransitionHeight", out transition) && transition.IsNumber)
                {
                    lod.hasTransitionHeight = true;
                    lod.screenRelativeTransitionHeight = transition.numberValue;
                }

                record.assets.lods.Add(lod);
            }
        }

        private static void ParseCapability(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue capability;
            if (!root.TryGetValue("capability", out capability) || !capability.IsObject)
            {
                return;
            }

            JsonValue tier;
            if (capability.TryGetValue("tier", out tier))
            {
                string text = tier.IsString ? tier.stringValue : string.Empty;
                record.capability.tier = AnatomyVocabulary.ParseTier(text);
                if (record.capability.tier == CapabilityTier.Unknown)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.EnumInvalid, record.file, "capability.tier",
                        "'" + text + "' is not one of T-static, T-interactive, T-manipulable."));
                }
            }

            record.capability.surgicalStates = ReadStringArray(capability, "surgicalStates", false, record.file, issues);
            record.capability.incisionRegions = ReadStringArray(capability, "incisionRegions", false, record.file, issues);
            record.capability.dissectionPlanes = ReadStringArray(capability, "dissectionPlanes", false, record.file, issues);

            JsonValue attachments;
            if (capability.TryGetValue("attachmentGraph", out attachments) && attachments.IsArray)
            {
                for (int i = 0; i < attachments.Count; i++)
                {
                    JsonValue item = attachments[i];
                    if (!item.IsObject)
                    {
                        continue;
                    }

                    AnatomyAttachment attachment = new AnatomyAttachment();
                    attachment.to = ReadString(item, "to", true, string.Empty, record.file, issues);
                    attachment.via = ReadString(item, "via", false, string.Empty, record.file, issues);
                    attachment.strength = ReadString(item, "strength", false, string.Empty, record.file, issues);
                    record.capability.attachmentGraph.Add(attachment);
                }
            }

            JsonValue tissue;
            if (capability.TryGetValue("tissueProperties", out tissue) && tissue.IsObject)
            {
                AnatomyTissueProperties properties = new AnatomyTissueProperties();
                properties.tissueClass = ReadString(tissue, "class", false, string.Empty, record.file, issues);
                properties.deformable = ReadBool(tissue, "deformable", false, record.file, issues);
                properties.cuttable = ReadBool(tissue, "cuttable", false, record.file, issues);
                record.capability.tissueProperties = properties;
            }
        }

        private static void ParseSources(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue sources;
            if (!root.TryGetValue("sources", out sources) || !sources.IsArray)
            {
                return;
            }

            for (int i = 0; i < sources.Count; i++)
            {
                JsonValue item = sources[i];
                string field = "sources[" + i.ToString(CultureInfo.InvariantCulture) + "]";
                if (!item.IsObject)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, record.file, field,
                        "a source must be an object."));
                    continue;
                }

                AnatomySource source = new AnatomySource();
                source.tier = ReadString(item, "tier", true, string.Empty, record.file, issues, field);
                source.provider = ReadString(item, "provider", false, string.Empty, record.file, issues, field);
                source.title = ReadString(item, "title", false, string.Empty, record.file, issues, field);
                source.edition = ReadString(item, "edition", false, string.Empty, record.file, issues, field);
                source.page = ReadString(item, "page", false, string.Empty, record.file, issues, field);
                source.retrievedOn = ReadString(item, "retrievedOn", false, string.Empty, record.file, issues, field);
                source.licence = ReadString(item, "licence", false, string.Empty, record.file, issues, field);
                source.allowsCommercialUse = ReadBool(item, "allowsCommercialUse", false, record.file, issues, field);
                source.shareAlike = ReadBool(item, "shareAlike", false, record.file, issues, field);
                record.sources.Add(source);
            }
        }

        private static void ParseValidation(JsonValue root, AnatomyRecord record, List<AnatomyIssue> issues)
        {
            JsonValue validation;
            if (!root.TryGetValue("validation", out validation) || !validation.IsObject)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "validation",
                    "validation is required."));
                return;
            }

            JsonValue status;
            if (validation.TryGetValue("status", out status))
            {
                string text = status.IsString ? status.stringValue : string.Empty;
                ValidationStatus parsedStatus;
                if (TryParseValidationStatus(text, out parsedStatus))
                {
                    record.validation.status = parsedStatus;
                }
                else
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.EnumInvalid, record.file, "validation.status",
                        "'" + text + "' is not one of Unverified, StructurallyValidated, AnatomicallyReviewed, ClinicallyReviewed."));
                }
            }
            else
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, record.file, "validation.status",
                    "validation.status is required."));
            }

            record.validation.structural = ReadReview(validation, "structural", record.file, issues);
            record.validation.anatomical = ReadReview(validation, "anatomical", record.file, issues);
            record.validation.clinical = ReadReview(validation, "clinical", record.file, issues);
            record.validation.defects = ReadStringArray(validation, "defects", false, record.file, issues);
        }

        private static AnatomyReview ReadReview(JsonValue parent, string name, string file, List<AnatomyIssue> issues)
        {
            AnatomyReview review = new AnatomyReview();
            JsonValue node;
            if (!parent.TryGetValue(name, out node) || !node.IsObject)
            {
                return review;
            }

            review.checkedBy = ReadString(node, "checkedBy", false, string.Empty, file, issues, name);
            review.on = ReadString(node, "on", false, string.Empty, file, issues, name);
            return review;
        }

        /// <summary>
        /// The four values of the Task 001 ladder, unchanged. An unrecognised word is a validation
        /// failure, not a fifth value: the ladder is not extended by a typo.
        /// </summary>
        public static bool TryParseValidationStatus(string text, out ValidationStatus status)
        {
            switch (text)
            {
                case "Unverified": status = ValidationStatus.Unverified; return true;
                case "StructurallyValidated": status = ValidationStatus.StructurallyValidated; return true;
                case "AnatomicallyReviewed": status = ValidationStatus.AnatomicallyReviewed; return true;
                case "ClinicallyReviewed": status = ValidationStatus.ClinicallyReviewed; return true;
                default: status = ValidationStatus.Unverified; return false;
            }
        }

        private static string ReadString(JsonValue parent, string name, bool required, string fallback, string file, List<AnatomyIssue> issues)
        {
            return ReadString(parent, name, required, fallback, file, issues, string.Empty);
        }

        private static string ReadString(JsonValue parent, string name, bool required, string fallback, string file, List<AnatomyIssue> issues, string fieldPrefix)
        {
            string field = string.IsNullOrEmpty(fieldPrefix) ? name : fieldPrefix + "." + name;
            JsonValue node;
            if (!parent.TryGetValue(name, out node) || node.IsNull)
            {
                if (required)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, file, field, field + " is required."));
                }

                return fallback;
            }

            if (!node.IsString)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file, field,
                    field + " must be a string, found " + node.AsReportText() + "."));
                return fallback;
            }

            if (required && string.IsNullOrEmpty(node.stringValue))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldEmpty, file, field, field + " is empty."));
            }

            return node.stringValue;
        }

        private static bool ReadBool(JsonValue parent, string name, bool fallback, string file, List<AnatomyIssue> issues)
        {
            return ReadBool(parent, name, fallback, file, issues, string.Empty);
        }

        private static bool ReadBool(JsonValue parent, string name, bool fallback, string file, List<AnatomyIssue> issues, string fieldPrefix)
        {
            string field = string.IsNullOrEmpty(fieldPrefix) ? name : fieldPrefix + "." + name;
            JsonValue node;
            if (!parent.TryGetValue(name, out node) || node.IsNull)
            {
                return fallback;
            }

            if (!node.IsBool)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file, field,
                    field + " must be true or false, found " + node.AsReportText() + "."));
                return fallback;
            }

            return node.boolValue;
        }

        private static int ReadInt(JsonValue parent, string name, bool required, int fallback, string file, List<AnatomyIssue> issues, string fieldPrefix)
        {
            string field = string.IsNullOrEmpty(fieldPrefix) ? name : fieldPrefix + "." + name;
            JsonValue node;
            if (!parent.TryGetValue(name, out node) || node.IsNull)
            {
                if (required)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, file, field, field + " is required."));
                }

                return fallback;
            }

            if (!node.IsNumber)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file, field,
                    field + " must be a number, found " + node.AsReportText() + "."));
                return fallback;
            }

            return (int)Math.Round(node.numberValue);
        }

        private static List<string> ReadStringArray(JsonValue parent, string name, bool required, string file, List<AnatomyIssue> issues)
        {
            List<string> result = new List<string>();
            JsonValue node;
            if (!parent.TryGetValue(name, out node) || node.IsNull)
            {
                if (required)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldMissing, file, name, name + " is required."));
                }

                return result;
            }

            if (!node.IsArray)
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file, name,
                    name + " must be an array, found " + node.AsReportText() + "."));
                return result;
            }

            for (int i = 0; i < node.Count; i++)
            {
                if (!node[i].IsString)
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldWrongType, file,
                        name + "[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        "an entry must be a string, found " + node[i].AsReportText() + "."));
                    continue;
                }

                result.Add(node[i].stringValue);
            }

            return result;
        }

        /// <summary>Normalises a standard name to the form an identifier carries: upper case, and
        /// every run of characters that is not a letter or digit becomes one underscore.</summary>
        public static string NormaliseName(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder(text.Length);
            bool lastWasSeparator = true;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    builder.Append(char.ToUpperInvariant(c));
                    lastWasSeparator = false;
                    continue;
                }

                if (!lastWasSeparator)
                {
                    builder.Append('_');
                    lastWasSeparator = true;
                }
            }

            string normalised = builder.ToString();
            return normalised.TrimEnd('_');
        }
    }
}
