using System.Collections.Generic;
using MEHR.Core.Anatomy;
using MEHR.Core.Coordinates;
using MEHR.Core.Scenarios;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Deterministic checks of the foundation contracts. They run inside the CI editor
    /// session so the evidence comes from the same editor version that builds the player,
    /// without adding a test framework package.
    /// </summary>
    public static class SelfChecks
    {
        private delegate bool CheckDelegate();

        public static StepResult Run(List<ValidationRow> rows)
        {
            int failed = 0;
            int passed = 0;

            passed += Check(rows, "AnatomicalId round trip", delegate
            {
                AnatomicalId id = AnatomicalId.Create("GI", "ABD", "APPENDIX", 0);
                return id.ToString() == "MEHR-GI-ABD-APPENDIX-00"
                       && id.IsValid
                       && id.SystemCode == "GI"
                       && id.RegionCode == "ABD"
                       && id.StructureCode == "APPENDIX"
                       && id.VariantIndex == 0;
            }, ref failed);

            passed += Check(rows, "AnatomicalId rejects malformed input", delegate
            {
                AnatomicalId a;
                AnatomicalId b;
                AnatomicalId c;
                return !AnatomicalId.TryParse("MEHR-GI-ABD-APPENDIX-1", out a)
                       && !AnatomicalId.TryParse("mehr-gi-abd-appendix-00", out b)
                       && !AnatomicalId.TryParse(string.Empty, out c);
            }, ref failed);

            passed += Check(rows, "AnatomicalId variant index is preserved", delegate
            {
                AnatomicalId id = AnatomicalId.Create("AR", "ABD", "SMA", 7);
                return id.VariantIndex == 7 && id.ToString() == "MEHR-AR-ABD-SMA-07";
            }, ref failed);

            passed += Check(rows, "MEHR-CS-1 maps anatomical coordinates to world axes", delegate
            {
                Vector3 right = MehrCoordinateSystem.AnatomicalToWorld(1f, 0f, 0f);
                Vector3 anterior = MehrCoordinateSystem.AnatomicalToWorld(0f, 1f, 0f);
                Vector3 superior = MehrCoordinateSystem.AnatomicalToWorld(0f, 0f, 1f);
                return right == MehrCoordinateSystem.PatientRight
                       && anterior == MehrCoordinateSystem.PatientAnterior
                       && superior == MehrCoordinateSystem.PatientSuperior
                       && MehrCoordinateSystem.AnatomicalToWorld(0.12f, -0.03f, 0.8f) == new Vector3(0.12f, -0.03f, 0.8f);
            }, ref failed);

            passed += Check(rows, "Direction classification covers all six axes", delegate
            {
                AnatomicalDirection[] axes =
                {
                    AnatomicalDirection.Right, AnatomicalDirection.Left,
                    AnatomicalDirection.Anterior, AnatomicalDirection.Posterior,
                    AnatomicalDirection.Superior, AnatomicalDirection.Inferior
                };

                for (int i = 0; i < axes.Length; i++)
                {
                    if (MehrCoordinateSystem.DominantDirection(MehrCoordinateSystem.ToVector(axes[i]), 0.99f) != axes[i])
                    {
                        return false;
                    }

                    if (MehrCoordinateSystem.Opposite(MehrCoordinateSystem.Opposite(axes[i])) != axes[i])
                    {
                        return false;
                    }
                }

                return MehrCoordinateSystem.DominantDirection(new Vector3(1f, 1f, 0f).normalized, 0.99f) == AnatomicalDirection.None;
            }, ref failed);

            passed += Check(rows, "Anatomical registry resolves identifiers by category", delegate
            {
                AnatomicalRegistry registry = ScriptableObject.CreateInstance<AnatomicalRegistry>();
                AnatomicalAssetMetadata appendix = ScriptableObject.CreateInstance<AnatomicalAssetMetadata>();
                appendix.anatomicalId = AnatomicalId.Create("GI", "ABD", "APPENDIX", 0).ToString();
                appendix.category = AnatomicalCategory.Organ;
                AnatomicalAssetMetadata skin = ScriptableObject.CreateInstance<AnatomicalAssetMetadata>();
                skin.anatomicalId = AnatomicalId.Create("FA", "WHO", "SKIN", 0).ToString();
                skin.category = AnatomicalCategory.Fascia;

                registry.entries.Add(appendix);
                registry.entries.Add(skin);
                registry.Rebuild();

                AnatomicalAssetMetadata resolved;
                bool ok = registry.TryGet("MEHR-GI-ABD-APPENDIX-00", out resolved)
                          && resolved == appendix
                          && registry.CountByCategory(AnatomicalCategory.Organ) == 1
                          && registry.CountByCategory(AnatomicalCategory.Skeleton) == 0;

                Object.DestroyImmediate(registry);
                Object.DestroyImmediate(appendix);
                Object.DestroyImmediate(skin);
                return ok;
            }, ref failed);

            passed += Check(rows, "Scenario asset set reports structures missing from the registry", delegate
            {
                AnatomicalRegistry registry = ScriptableObject.CreateInstance<AnatomicalRegistry>();
                AnatomicalAssetMetadata appendix = ScriptableObject.CreateInstance<AnatomicalAssetMetadata>();
                appendix.anatomicalId = "MEHR-GI-ABD-APPENDIX-00";
                registry.entries.Add(appendix);
                registry.Rebuild();

                ScenarioAssetSet scenario = ScriptableObject.CreateInstance<ScenarioAssetSet>();
                scenario.requiredStructureIds.Add("MEHR-GI-ABD-APPENDIX-00");
                scenario.requiredStructureIds.Add("MEHR-GI-ABD-CAECUM-00");
                scenario.referenceStructureIds.Add("MEHR-SK-ABD-PELVIS-00");

                List<string> missing = scenario.FindUnresolved(registry);
                bool ok = missing.Count == 2
                          && missing.Contains("MEHR-GI-ABD-CAECUM-00")
                          && missing.Contains("MEHR-SK-ABD-PELVIS-00");

                Object.DestroyImmediate(scenario);
                Object.DestroyImmediate(registry);
                Object.DestroyImmediate(appendix);
                return ok;
            }, ref failed);

            string detail = string.Format("{0} check(s) passed, {1} failed.", passed, failed);
            return new StepResult("Foundation self-checks", failed == 0 ? Status.Pass : Status.Fail, detail);
        }

        private static int Check(List<ValidationRow> rows, string name, CheckDelegate check, ref int failed)
        {
            bool ok;
            string note;
            try
            {
                ok = check();
                note = ok ? "assertions returned true" : "assertions returned false";
            }
            catch (System.Exception exception)
            {
                ok = false;
                note = exception.GetType().Name + ": " + exception.Message;
            }

            if (!ok)
            {
                failed++;
            }

            rows.Add(new ValidationRow(name, ok ? Status.Pass : Status.Fail, note));
            return ok ? 1 : 0;
        }
    }
}
