using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MEHR.Core.Anatomy.Library;
using UnityEditor;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// The editor-side anatomy step: read the record tree, validate it, generate the runtime assets
    /// and the registry from it, and prove the committed index is what the records generate. It also
    /// re-runs the Task 001 layout and registry gate after generation, so an identifier that reached
    /// the project through a generated asset is held to the same rule as a hand-authored one.
    /// </summary>
    public static class AnatomyLibraryCheck
    {
        private const string StepName = "Anatomy library: records, registry and generation";
        public const string IndexPath = "Anatomy/index.json";

        public static StepResult Run(List<ValidationRow> rows)
        {
            string projectRoot = Directory.GetCurrentDirectory();
            AnatomyLibrary library = AnatomyLibrary.Load(projectRoot);
            library.Validate();

            if (library.HasErrors)
            {
                if (rows != null)
                {
                    rows.Add(new ValidationRow("Anatomy metadata validation", Status.Fail,
                        library.ErrorCount.ToString(CultureInfo.InvariantCulture) + " error(s): "
                        + AnatomyIssue.Join(library.issues, 6)));
                }

                return new StepResult(StepName, Status.Fail,
                    library.records.Count.ToString(CultureInfo.InvariantCulture) + " record(s) read, "
                    + library.ErrorCount.ToString(CultureInfo.InvariantCulture) + " validation error(s): "
                    + AnatomyIssue.Join(library.issues, 6));
            }

            if (rows != null)
            {
                rows.Add(new ValidationRow("Anatomy metadata validation", Status.Pass,
                    library.records.Count.ToString(CultureInfo.InvariantCulture) + " record(s), "
                    + library.assemblies.Count.ToString(CultureInfo.InvariantCulture) + " assembly(ies), "
                    + library.scenarios.Count.ToString(CultureInfo.InvariantCulture) + " scenario(s), 0 error(s); "
                    + library.issues.Count.ToString(CultureInfo.InvariantCulture) + " warning(s)"));
            }

            string indexDetail;
            bool indexCurrent = library.IndexIsCurrent(out indexDetail);
            if (rows != null)
            {
                rows.Add(new ValidationRow("Anatomy index freshness", indexCurrent ? Status.Pass : Status.Fail, indexDetail));
            }

            GenerationResult generation = AnatomyMetadataGenerator.Generate(library);
            if (rows != null)
            {
                rows.Add(new ValidationRow("Anatomy metadata generation", generation.Ok ? Status.Pass : Status.Fail,
                    generation.Describe()));
            }

            // The Task 001 gate again, now over the generated assets as well as the hand-authored
            // ones. It is the same check, run at a point where it can see the generated result.
            StepResult afterGeneration = AnatomyLayoutCheck.Run();
            if (rows != null)
            {
                rows.Add(new ValidationRow("Anatomy layout and identifier registry after generation",
                    afterGeneration.status, afterGeneration.detail));
            }

            StringBuilder detail = new StringBuilder();
            detail.Append("records ").Append(library.records.Count.ToString(CultureInfo.InvariantCulture))
                .Append("; warnings ").Append(library.issues.Count.ToString(CultureInfo.InvariantCulture))
                .Append("; ").Append(generation.Describe())
                .Append("; ").Append(indexDetail)
                .Append("; after generation: ").Append(afterGeneration.status)
                .Append(" (").Append(afterGeneration.detail).Append(")");

            bool ok = generation.Ok && indexCurrent && afterGeneration.status == Status.Pass;
            return new StepResult(StepName, ok ? Status.Pass : Status.Fail, detail.ToString());
        }
    }
}
