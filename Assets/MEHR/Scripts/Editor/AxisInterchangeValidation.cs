using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Proves the Blender to Unity interchange contract with the axis test asset: imports
    /// the GLB Unity actually received, measures where each anatomical marker landed, and
    /// reports the mapping. When the importer's own axis convention differs from
    /// MEHR-CS-1, the normaliser computes the correction rotation, applies it, and the
    /// measurement is repeated so the reported result is the corrected one.
    /// </summary>
    public static class AxisInterchangeValidation
    {
        public const string AssetPath = "Assets/MEHR/Art/Shared/Interchange/mehr-axis-test.glb";

        private static readonly string[] MarkerNames =
        {
            "MEHR_TIP_SUPERIOR",
            "MEHR_TIP_INFERIOR",
            "MEHR_TIP_ANTERIOR",
            "MEHR_TIP_POSTERIOR",
            "MEHR_TIP_RIGHT",
            "MEHR_TIP_LEFT"
        };

        private static readonly Vector3[] ExpectedPositions =
        {
            new Vector3(0f, 0f, 0.60f),
            new Vector3(0f, 0f, -0.30f),
            new Vector3(0f, 0.40f, 0f),
            new Vector3(0f, -0.20f, 0f),
            new Vector3(0.35f, 0f, 0f),
            new Vector3(-0.45f, 0f, 0f)
        };

        public static StepResult Validate(string outputDirectory)
        {
            if (!File.Exists(AssetPath))
            {
                return new StepResult("Blender to Unity interchange", Status.Blocked,
                    "Axis test asset not found at " + AssetPath + ". The Blender job artifact did not reach the Unity job.");
            }

            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetPath);
            if (prefab == null)
            {
                return new StepResult("Blender to Unity interchange", Status.Blocked,
                    "No glTF importer produced a GameObject for " + AssetPath + ". com.unity.cloud.gltfast is probably not resolved.");
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                Transform[] all = instance.GetComponentsInChildren<Transform>(true);
                Transform[] markers = new Transform[MarkerNames.Length];
                List<string> found = new List<string>();
                for (int i = 0; i < all.Length; i++)
                {
                    found.Add(all[i].name);
                    for (int m = 0; m < MarkerNames.Length; m++)
                    {
                        if (markers[m] == null && all[i].name.IndexOf(MarkerNames[m], StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            markers[m] = all[i];
                        }
                    }
                }

                for (int m = 0; m < markers.Length; m++)
                {
                    if (markers[m] == null)
                    {
                        return new StepResult("Blender to Unity interchange", Status.Blocked,
                            "Imported asset has no node matching " + MarkerNames[m] + ". Nodes found: " + string.Join(", ", found.ToArray()));
                    }
                }

                Vector3 origin = instance.transform.position;
                Vector3[] raw = new Vector3[markers.Length];
                for (int m = 0; m < markers.Length; m++)
                {
                    raw[m] = markers[m].position - origin;
                }

                Vector3 rawSuperior = raw[0].normalized;
                Vector3 rawAnterior = raw[2].normalized;
                Vector3 rawRight = raw[4].normalized;

                Matrix4x4 frame = new Matrix4x4();
                frame.SetColumn(0, new Vector4(rawRight.x, rawRight.y, rawRight.z, 0f));
                frame.SetColumn(1, new Vector4(rawAnterior.x, rawAnterior.y, rawAnterior.z, 0f));
                frame.SetColumn(2, new Vector4(rawSuperior.x, rawSuperior.y, rawSuperior.z, 0f));
                frame.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));

                float determinant = frame.determinant;
                StringBuilder evidence = new StringBuilder();
                evidence.Append("raw import: superior=").Append(Format(raw[0]))
                    .Append(" anterior=").Append(Format(raw[2]))
                    .Append(" right=").Append(Format(raw[4]))
                    .Append("; frame determinant ").Append(determinant.ToString("F3"));

                if (determinant < 0f)
                {
                    return new StepResult("Blender to Unity interchange", Status.Fail,
                        evidence.Append(" -> the imported frame is mirrored, so no rotation can restore MEHR-CS-1; the interchange contract itself must change.").ToString());
                }

                Quaternion correction = Quaternion.Inverse(frame.rotation);
                instance.transform.rotation = correction;

                float maxAngleError = 0f;
                float maxDistanceError = 0f;
                StringBuilder rows = new StringBuilder();
                rows.AppendLine("marker\traw\tcorrected\texpected\tangle_error_deg\tdistance_error_m");

                for (int m = 0; m < markers.Length; m++)
                {
                    Vector3 corrected = markers[m].position - instance.transform.position;
                    Vector3 expected = ExpectedPositions[m];
                    float angleError = Vector3.Angle(corrected, expected);
                    float distanceError = Mathf.Abs(corrected.magnitude - expected.magnitude);
                    maxAngleError = Mathf.Max(maxAngleError, angleError);
                    maxDistanceError = Mathf.Max(maxDistanceError, distanceError);
                    rows.AppendLine(string.Format("{0}\t{1}\t{2}\t{3}\t{4:F3}\t{5:F5}",
                        MarkerNames[m], Format(raw[m]), Format(corrected), Format(expected), angleError, distanceError));
                }

                evidence.Append("; correction ").Append(FormatQuaternion(correction))
                    .Append("; after correction max angle error ").Append(maxAngleError.ToString("F3"))
                    .Append(" deg, max distance error ").Append(maxDistanceError.ToString("F5")).Append(" m");

                if (!Directory.Exists(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                File.WriteAllText(Path.Combine(outputDirectory, "axis-validation.tsv"), rows.ToString());
                File.WriteAllText(Path.Combine(outputDirectory, "axis-correction.txt"),
                    "MEHR-CS-1 import correction quaternion (x,y,z,w): " + FormatQuaternion(correction) + Environment.NewLine +
                    "raw frame determinant: " + determinant.ToString("F6") + Environment.NewLine);

                bool pass = maxAngleError <= 1.0f && maxDistanceError <= 0.001f;
                return new StepResult("Blender to Unity interchange", pass ? Status.Pass : Status.Fail, evidence.ToString());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static string Format(Vector3 value)
        {
            return string.Format("({0:F3},{1:F3},{2:F3})", value.x, value.y, value.z);
        }

        private static string FormatQuaternion(Quaternion value)
        {
            return string.Format("({0:F4},{1:F4},{2:F4},{3:F4})", value.x, value.y, value.z, value.w);
        }
    }
}
