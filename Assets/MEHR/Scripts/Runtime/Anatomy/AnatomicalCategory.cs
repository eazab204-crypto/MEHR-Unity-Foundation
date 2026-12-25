namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// Top-level anatomical category of an asset. Mirrors the folder architecture and
    /// the manifest sections of the Open Appendectomy scenario.
    /// </summary>
    public enum AnatomicalCategory
    {
        Unclassified = 0,
        Skeleton = 1,
        Organ = 2,
        Artery = 3,
        Vein = 4,
        Nerve = 5,
        Lymphatic = 6,
        Muscle = 7,
        Fascia = 8,
        Peritoneum = 9,
        Instrument = 10,
        Environment = 11,
        Marker = 12
    }

    /// <summary>Review state of an anatomical asset. Never upgraded without a named reviewer.</summary>
    public enum ValidationStatus
    {
        Unverified = 0,
        StructurallyValidated = 1,
        AnatomicallyReviewed = 2,
        ClinicallyReviewed = 3
    }
}
