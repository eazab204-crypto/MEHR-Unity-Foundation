using UnityEngine;

namespace MEHR.Core.Coordinates
{
    /// <summary>Anatomical direction in the MEHR-CS-1 frame.</summary>
    public enum AnatomicalDirection
    {
        None = 0,
        Right = 1,
        Left = 2,
        Anterior = 3,
        Posterior = 4,
        Superior = 5,
        Inferior = 6
    }

    /// <summary>
    /// MEHR-CS-1: the one canonical coordinate system shared by the Blender asset
    /// pipeline and the Unity runtime.
    ///
    /// Unity world axes (Unity is left-handed, +Y up):
    ///   +X = patient RIGHT     (-X = patient left)
    ///   +Y = patient ANTERIOR  (-Y = posterior)
    ///   +Z = patient SUPERIOR  (-Z = inferior)
    ///
    /// The patient is supine (face up), cranial direction along +Z, so the table
    /// plane is the XZ plane and the world origin sits on the table surface at the
    /// inter-ASIS midpoint (see docs/01-canonical-coordinate-system.md).
    ///
    /// One Unity unit is one metre. Anatomical coordinates are therefore the world
    /// position itself: (right, anterior, superior) in metres.
    /// </summary>
    public static class MehrCoordinateSystem
    {
        public const string ConventionId = "MEHR-CS-1";
        public const float MetresPerUnit = 1f;
        public const float UnitsPerMetre = 1f;

        public static readonly Vector3 PatientRight = new Vector3(1f, 0f, 0f);
        public static readonly Vector3 PatientLeft = new Vector3(-1f, 0f, 0f);
        public static readonly Vector3 PatientAnterior = new Vector3(0f, 1f, 0f);
        public static readonly Vector3 PatientPosterior = new Vector3(0f, -1f, 0f);
        public static readonly Vector3 PatientSuperior = new Vector3(0f, 0f, 1f);
        public static readonly Vector3 PatientInferior = new Vector3(0f, 0f, -1f);

        /// <summary>Rotation applied to every imported anatomical asset root (identity in MEHR-CS-1).</summary>
        public static Quaternion AssetRootRotation
        {
            get { return Quaternion.identity; }
        }

        /// <summary>Anatomical coordinates in metres to Unity world position.</summary>
        public static Vector3 AnatomicalToWorld(float right, float anterior, float superior)
        {
            return new Vector3(
                right * PatientRight.x + anterior * PatientAnterior.x + superior * PatientSuperior.x,
                right * PatientRight.y + anterior * PatientAnterior.y + superior * PatientSuperior.y,
                right * PatientRight.z + anterior * PatientAnterior.z + superior * PatientSuperior.z);
        }

        /// <summary>Unity world position to anatomical coordinates in metres.</summary>
        public static Vector3 WorldToAnatomical(Vector3 world)
        {
            return new Vector3(world.x, world.y, world.z);
        }

        public static AnatomicalDirection Opposite(AnatomicalDirection direction)
        {
            switch (direction)
            {
                case AnatomicalDirection.Right: return AnatomicalDirection.Left;
                case AnatomicalDirection.Left: return AnatomicalDirection.Right;
                case AnatomicalDirection.Anterior: return AnatomicalDirection.Posterior;
                case AnatomicalDirection.Posterior: return AnatomicalDirection.Anterior;
                case AnatomicalDirection.Superior: return AnatomicalDirection.Inferior;
                case AnatomicalDirection.Inferior: return AnatomicalDirection.Superior;
                default: return AnatomicalDirection.None;
            }
        }

        public static Vector3 ToVector(AnatomicalDirection direction)
        {
            switch (direction)
            {
                case AnatomicalDirection.Right: return PatientRight;
                case AnatomicalDirection.Left: return PatientLeft;
                case AnatomicalDirection.Anterior: return PatientAnterior;
                case AnatomicalDirection.Posterior: return PatientPosterior;
                case AnatomicalDirection.Superior: return PatientSuperior;
                case AnatomicalDirection.Inferior: return PatientInferior;
                default: return Vector3.zero;
            }
        }

        /// <summary>
        /// The anatomical direction a world-space vector points in, or None when it is
        /// not close enough to a single axis.
        /// </summary>
        public static AnatomicalDirection DominantDirection(Vector3 direction, float minDot)
        {
            if (direction.sqrMagnitude < 1e-8f)
            {
                return AnatomicalDirection.None;
            }

            Vector3 d = direction.normalized;
            AnatomicalDirection best = AnatomicalDirection.None;
            float bestDot = minDot;

            AnatomicalDirection[] candidates =
            {
                AnatomicalDirection.Right, AnatomicalDirection.Left,
                AnatomicalDirection.Anterior, AnatomicalDirection.Posterior,
                AnatomicalDirection.Superior, AnatomicalDirection.Inferior
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                float dot = Vector3.Dot(d, ToVector(candidates[i]));
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = candidates[i];
                }
            }

            return best;
        }

        public static string Describe(Vector3 world)
        {
            Vector3 a = WorldToAnatomical(world);
            return string.Format("right {0:F3} m, anterior {1:F3} m, superior {2:F3} m", a.x, a.y, a.z);
        }
    }
}
