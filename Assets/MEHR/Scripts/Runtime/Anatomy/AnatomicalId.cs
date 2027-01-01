using System;
using System.Text.RegularExpressions;

namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// What kind of MEHR object an identifier names.
    /// </summary>
    public enum AnatomicalIdKind
    {
        Invalid = 0,
        Structure = 1,
        Assembly = 2,
        Scenario = 3,
        Environment = 4
    }

    /// <summary>
    /// Stable MEHR identifier. Every anatomical structure in MEHR carries one,
    /// independent of the Unity object name and of the transform hierarchy.
    ///
    /// The Task 002 documents (docs/task-002/03, section 2) define two shapes on one grammar.
    ///
    /// Structure identifier:
    ///   MEHR-{SYS}-{REG}-{STRUCTURE}-{VARIANT}
    ///     SYS        two-letter system code (GI, AR, VE, NE, LY, SK, MU, FA, PE, UG, RS, EN, CV)
    ///     REG        three-character region code (ABD, THX, PEL, HND, LIM, HNK, WHO)
    ///     STRUCTURE  upper-case structure name, up to 24 characters, may itself be hyphenated
    ///     VARIANT    two-digit variant index; 00 is the canonical anatomy
    ///   Examples: MEHR-GI-ABD-APPENDIX-00, MEHR-AR-ABD-ILIOCAECAL-ARCADE-00
    ///
    /// Object class identifier, with a reserved prefix in place of the system code:
    ///   MEHR-{ASM|SCN|ENV}-{CODE...}
    ///     ASM  assembly, a named group of structures: MEHR-ASM-GI-ABD-ILEOCAECAL
    ///     SCN  scenario:                             MEHR-SCN-OPEN-APPENDECTOMY
    ///     ENV  environment:                          MEHR-ENV-OR-STANDARD
    ///   Object class identifiers carry no variant index.
    ///
    /// Both shapes are validated by their grammar, not against a fixed vocabulary: the system and
    /// region lists above are the documented vocabulary, and an identifier using a code outside it
    /// is still a well-formed identifier. Whether a code is the right code is a review question,
    /// not a parse question.
    /// </summary>
    [Serializable]
    public struct AnatomicalId : IEquatable<AnatomicalId>
    {
        public const string Prefix = "MEHR";

        private static readonly Regex StructurePattern = new Regex(
            @"^MEHR-([A-Z]{2})-([A-Z0-9]{3})-([A-Z0-9_]+(?:-[A-Z0-9_]+)*)-([0-9]{2})$",
            RegexOptions.CultureInvariant);

        private static readonly Regex ObjectClassPattern = new Regex(
            @"^MEHR-(ASM|SCN|ENV)((?:-[A-Z0-9]+)+)$",
            RegexOptions.CultureInvariant);

        private const int MaxStructureCodeLength = 24;

        public string Value;

        public AnatomicalId(string value)
        {
            Value = value;
        }

        public bool IsValid
        {
            get { return Kind != AnatomicalIdKind.Invalid; }
        }

        public AnatomicalIdKind Kind
        {
            get
            {
                if (string.IsNullOrEmpty(Value))
                {
                    return AnatomicalIdKind.Invalid;
                }

                Match structure = StructurePattern.Match(Value);
                if (structure.Success)
                {
                    return structure.Groups[3].Value.Length <= MaxStructureCodeLength
                        ? AnatomicalIdKind.Structure
                        : AnatomicalIdKind.Invalid;
                }

                Match objectClass = ObjectClassPattern.Match(Value);
                if (!objectClass.Success)
                {
                    return AnatomicalIdKind.Invalid;
                }

                switch (objectClass.Groups[1].Value)
                {
                    case "ASM":
                        return AnatomicalIdKind.Assembly;
                    case "SCN":
                        return AnatomicalIdKind.Scenario;
                    case "ENV":
                        return AnatomicalIdKind.Environment;
                    default:
                        return AnatomicalIdKind.Invalid;
                }
            }
        }

        public bool IsStructure
        {
            get { return Kind == AnatomicalIdKind.Structure; }
        }

        /// <summary>The reserved prefix of an object class identifier (ASM, SCN, ENV), or empty.</summary>
        public string ObjectClassCode
        {
            get
            {
                AnatomicalIdKind kind = Kind;
                switch (kind)
                {
                    case AnatomicalIdKind.Assembly:
                        return "ASM";
                    case AnatomicalIdKind.Scenario:
                        return "SCN";
                    case AnatomicalIdKind.Environment:
                        return "ENV";
                    default:
                        return string.Empty;
                }
            }
        }

        public string SystemCode
        {
            get
            {
                if (IsStructure)
                {
                    return StructurePattern.Match(Value).Groups[1].Value;
                }

                // An object class carries a system and a region only when the two parts after the
                // prefix look like one: a two-letter system and a three-character region.
                string[] parts = Value.Split('-');
                return parts.Length >= 5 && parts[2].Length == 2 && parts[3].Length == 3
                    ? parts[2]
                    : string.Empty;
            }
        }

        public string RegionCode
        {
            get
            {
                if (IsStructure)
                {
                    return StructurePattern.Match(Value).Groups[2].Value;
                }

                string[] parts = Value.Split('-');
                return parts.Length >= 5 && parts[2].Length == 2 && parts[3].Length == 3
                    ? parts[3]
                    : string.Empty;
            }
        }

        /// <summary>
        /// The structure or object-class code. For a structure this is the third field, hyphens
        /// included; for an object class it is everything after the prefix and, when present, the
        /// system and region.
        /// </summary>
        public string StructureCode
        {
            get
            {
                AnatomicalIdKind kind = Kind;
                if (kind == AnatomicalIdKind.Structure)
                {
                    return StructurePattern.Match(Value).Groups[3].Value;
                }

                if (kind == AnatomicalIdKind.Invalid)
                {
                    return string.Empty;
                }

                string[] parts = Value.Split('-');
                int start = parts.Length >= 5 && parts[2].Length == 2 && parts[3].Length == 3 ? 4 : 2;
                return string.Join("-", parts, start, parts.Length - start);
            }
        }

        public int VariantIndex
        {
            get
            {
                if (!IsStructure)
                {
                    return -1;
                }

                int variant;
                return int.TryParse(StructurePattern.Match(Value).Groups[4].Value, out variant) ? variant : -1;
            }
        }

        public static bool TryParse(string candidate, out AnatomicalId id)
        {
            id = new AnatomicalId(candidate);
            return id.IsValid;
        }

        public static AnatomicalId Create(string systemCode, string regionCode, string structureCode, int variantIndex)
        {
            if (string.IsNullOrEmpty(systemCode) || systemCode.Length != 2)
            {
                throw new ArgumentException("System code must be exactly two letters.", "systemCode");
            }

            if (string.IsNullOrEmpty(regionCode) || regionCode.Length != 3)
            {
                throw new ArgumentException("Region code must be exactly three characters.", "regionCode");
            }

            if (string.IsNullOrEmpty(structureCode))
            {
                throw new ArgumentException("Structure code is required.", "structureCode");
            }

            if (variantIndex < 0 || variantIndex > 99)
            {
                throw new ArgumentOutOfRangeException("variantIndex", "Variant index must be between 0 and 99.");
            }

            string id = string.Format("{0}-{1}-{2}-{3}-{4:00}",
                Prefix,
                systemCode.ToUpperInvariant(),
                regionCode.ToUpperInvariant(),
                structureCode.ToUpperInvariant().Replace(' ', '_'),
                variantIndex);

            AnatomicalId parsed = new AnatomicalId(id);
            if (!parsed.IsValid)
            {
                throw new ArgumentException("Resulting identifier is not valid: " + id, "structureCode");
            }

            return parsed;
        }

        /// <summary>
        /// Builds an object class identifier (assembly, scenario or environment) from its prefix
        /// and its hyphen-separated code parts. Example: CreateObjectClass("SCN", "OPEN",
        /// "APPENDECTOMY") returns MEHR-SCN-OPEN-APPENDECTOMY.
        /// </summary>
        public static AnatomicalId CreateObjectClass(string objectClassCode, params string[] codeParts)
        {
            if (string.IsNullOrEmpty(objectClassCode))
            {
                throw new ArgumentException("Object class code is required.", "objectClassCode");
            }

            if (codeParts == null || codeParts.Length == 0)
            {
                throw new ArgumentException("At least one code part is required.", "codeParts");
            }

            string[] normalized = new string[codeParts.Length];
            for (int i = 0; i < codeParts.Length; i++)
            {
                if (string.IsNullOrEmpty(codeParts[i]))
                {
                    throw new ArgumentException("Code parts cannot be empty.", "codeParts");
                }

                normalized[i] = codeParts[i].ToUpperInvariant().Replace(' ', '_');
            }

            string id = string.Format("{0}-{1}-{2}", Prefix, objectClassCode.ToUpperInvariant(), string.Join("-", normalized));
            AnatomicalId parsed = new AnatomicalId(id);
            if (!parsed.IsValid)
            {
                throw new ArgumentException("Resulting identifier is not valid: " + id, "codeParts");
            }

            return parsed;
        }

        public bool Equals(AnatomicalId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is AnatomicalId && Equals((AnatomicalId)obj);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : Value.GetHashCode();
        }

        public override string ToString()
        {
            return Value ?? string.Empty;
        }

        public static bool operator ==(AnatomicalId left, AnatomicalId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(AnatomicalId left, AnatomicalId right)
        {
            return !left.Equals(right);
        }
    }
}
