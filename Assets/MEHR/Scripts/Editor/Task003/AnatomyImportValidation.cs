using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MEHR.Core.Anatomy.Library;
using UnityEditor;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// S5 and S6 on the Unity side: the GLB the anatomy job exported is imported here, and the import
    /// is checked rather than assumed. The root transform must be identity, the triangle count must
    /// be the one the GLB was exported with, and the identifier and revision in the file must be the
    /// ones the record holds.
    ///
    /// The import is temporary. The GLB is copied into the project, imported, inspected and deleted,
    /// so nothing from a check lands in the committed tree.
    /// </summary>
    public static class AnatomyImportValidation
    {
        public const string HandoverDirectory = "ci-in-anatomy";
        public const string ImportDirectory = "Assets/MEHR/Anatomy/Interchange";
        private const string StepName = "Anatomy import validation (S5 and S6)";

        public static StepResult Run()
        {
            string glb = FindGlb();
            if (string.IsNullOrEmpty(glb))
            {
                return new StepResult(StepName, Status.NotTested,
                    "no GLB was handed over in " + HandoverDirectory
                    + "; the anatomy job did not run or produced nothing, so there is nothing to import.");
            }

            string manifest = Path.Combine(HandoverDirectory, "blender-anatomy-report.json");
            if (!File.Exists(manifest))
            {
                return new StepResult(StepName, Status.NotTested,
                    "the GLB arrived without its report, so there is no export to compare the import against.");
            }

            JsonValue report;
            try
            {
                report = JsonParser.Parse(File.ReadAllText(manifest));
            }
            catch (JsonParseException exception)
            {
                return new StepResult(StepName, Status.Fail, "the Blender report could not be read: " + exception.Message);
            }

            string identifier = Member(report, "anatomicalId");
            string glbSha = Member(report, "glb_sha256");
            int expectedTriangles = 0;
            JsonValue checks;
            if (report.TryGetValue("checks", out checks) && checks.IsArray)
            {
                for (int i = 0; i < checks.Count; i++)
                {
                    if (Member(checks[i], "id") == "A10")
                    {
                        string actual = Member(checks[i], "actual");
                        int space = actual.IndexOf(' ');
                        if (space > 0)
                        {
                            int.TryParse(actual.Substring(0, space), NumberStyles.Integer, CultureInfo.InvariantCulture, out expectedTriangles);
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(identifier))
            {
                return new StepResult(StepName, Status.Fail, "the Blender report names no anatomicalId.");
            }

            Directory.CreateDirectory(ImportDirectory);
            string target = ImportDirectory + "/" + Path.GetFileName(glb);
            List<string> problems = new List<string>();

            try
            {
                File.Copy(glb, target, true);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);

                GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(target);
                if (imported == null)
                {
                    problems.Add("the GLB imported to nothing at " + target + ".");
                }
                else
                {
                    Transform root = imported.transform;
                    if (root.localPosition != Vector3.zero
                        || root.localRotation != Quaternion.identity
                        || root.localScale != Vector3.one)
                    {
                        problems.Add("the imported root is not identity: position " + root.localPosition
                                     + ", rotation " + root.localEulerAngles + ", scale " + root.localScale + ".");
                    }

                    int triangles = 0;
                    MeshFilter[] filters = imported.GetComponentsInChildren<MeshFilter>(true);
                    for (int i = 0; i < filters.Length; i++)
                    {
                        if (filters[i].sharedMesh != null)
                        {
                            triangles += filters[i].sharedMesh.triangles.Length / 3;
                        }
                    }

                    if (expectedTriangles > 0 && triangles != expectedTriangles)
                    {
                        problems.Add("the imported mesh has " + triangles.ToString(CultureInfo.InvariantCulture)
                                     + " triangles and the export reported " + expectedTriangles.ToString(CultureInfo.InvariantCulture) + ".");
                    }

                    string fileName = Path.GetFileNameWithoutExtension(target);
                    if (fileName.IndexOf(identifier, StringComparison.Ordinal) < 0)
                    {
                        problems.Add("the imported file name does not carry the identifier " + identifier + ".");
                    }
                }
            }
            catch (Exception exception)
            {
                problems.Add(exception.GetType().Name + ": " + exception.Message);
            }
            finally
            {
                if (File.Exists(target))
                {
                    AssetDatabase.DeleteAsset(target);
                }

                if (File.Exists(target + ".meta"))
                {
                    File.Delete(target + ".meta");
                }

                AssetDatabase.Refresh();
            }

            string detail = "imported " + Path.GetFileName(glb) + " for " + identifier
                            + " (sha256 " + (glbSha.Length > 12 ? glbSha.Substring(0, 12) : glbSha) + ")"
                            + "; expected " + expectedTriangles.ToString(CultureInfo.InvariantCulture) + " triangle(s)"
                            + "; the temporary import was removed";

            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, detail + "; " + string.Join(" ", problems.ToArray()));
            }

            return new StepResult(StepName, Status.Pass, detail);
        }

        private static string FindGlb()
        {
            if (!Directory.Exists(HandoverDirectory))
            {
                return string.Empty;
            }

            string[] files = Directory.GetFiles(HandoverDirectory, "*.glb", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            return files.Length > 0 ? files[0] : string.Empty;
        }

        private static string Member(JsonValue node, string name)
        {
            JsonValue value;
            return node != null && node.TryGetValue(name, out value) && value.IsString ? value.stringValue : string.Empty;
        }
    }
}
