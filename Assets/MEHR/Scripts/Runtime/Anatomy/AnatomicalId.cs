using System;
using System.Text.RegularExpressions;

namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// Stable anatomical identifier. Every anatomical structure in MEHR carries one,
    /// independent of the Unity object name and of the transform hierarchy.
    ///
    /// Format: MEHR-{SYS}-{REG}-{STRUCTURE}-{VARIANT}
    ///   SYS        two-letter system code (GI, AR, VE, NE, LY, SK, MU, FA, PE)
    ///   REG        three-character region code (ABD, THX, PEL, HND, LIM, WHO)
    ///   STRUCTURE  upper-snake-case structure name, up to 24 characters
    ///   VARIANT    two-digit variant index; 00 is the canonical anatomy
    ///
    /// Example: MEHR-GI-ABD-APPENDIX-00
    /// </summary>
    [Serializable]
    public struct AnatomicalId : IEquatable<AnatomicalId>
    {
        public const string Prefix = "MEHR";
        private static readonly Regex Pattern =
            new Regex(@"^MEHR-[A-Z]{2}-[A-Z0-9]{3}-[A-Z0-9_]{1,24}-[0-9]{2}$", RegexOptions.CultureInvariant);

        public string Value;

        public AnatomicalId(string value)
        {
            Value = value;
        }

        public bool IsValid
        {
            get { return !string.IsNullOrEmpty(Value) && Pattern.IsMatch(Value); }
        }

        public string SystemCode
        {
            get { return IsValid ? Value.Substring(5, 2) : string.Empty; }
        }

        public string RegionCode
        {
            get { return IsValid ? Value.Substring(8, 3) : string.Empty; }
        }

        public string StructureCode
        {
            get
            {
                if (!IsValid)
                {
                    return string.Empty;
                }

                string[] parts = Value.Split('-');
                return parts.Length == 5 ? parts[3] : string.Empty;
            }
        }

        public int VariantIndex
        {
            get
            {
                if (!IsValid)
                {
                    return -1;
                }

                string[] parts = Value.Split('-');
                int variant;
                return parts.Length == 5 && int.TryParse(parts[4], out variant) ? variant : -1;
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
