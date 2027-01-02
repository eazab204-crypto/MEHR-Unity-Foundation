using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MEHR.Core.Anatomy.Library;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// Stage C: the loading path, exercised for real. Not against a fake loader and not against a
    /// bundle that was never built: against Addressables, in the editor, on the fixture that
    /// AnatomyFixtureContent registered.
    ///
    /// This proves the load and release lifecycle, the reference count through the residency
    /// manager and the clean failure of an identifier that has no content. It does not prove a
    /// bundle load on a device, and the row says so.
    /// </summary>
    public static class AnatomyRuntimeLoadingCheck
    {
        private const string StepName = "Anatomy runtime loading (Addressables, editor)";

        public static StepResult Run()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return new StepResult(StepName, Status.Fail,
                    "no Addressables settings exist, so nothing can be loaded.");
            }

            string builder = ActivePlayModeBuilder(settings);
            List<string> problems = new List<string>();
            StringBuilder detail = new StringBuilder();
            detail.Append("play mode script: ").Append(builder);

            AddressablesAnatomyLoader loader = new AddressablesAnatomyLoader();
            string identifier = AnatomyFixtureContent.FixtureIdentifier;

            // 1. one direct load, one release.
            bool accepted = loader.Request(identifier);
            loader.Settle();
            AnatomyLoadState loaded = loader.State(identifier);
            if (!accepted || loaded != AnatomyLoadState.Loaded)
            {
                problems.Add("the fixture did not load through Addressables: accepted=" + accepted + ", state=" + loaded + ".");
            }

            loader.Release(identifier);
            AnatomyLoadState afterRelease = loader.State(identifier);
            if (afterRelease != AnatomyLoadState.NotLoaded)
            {
                problems.Add("the fixture is still resident after release: " + afterRelease + ".");
            }

            detail.Append("; direct load ").Append(loaded)
                .Append(", after release ").Append(afterRelease);

            // 2. the same load through the residency manager, with a real plan.
            AnatomyLoadPlan plan = new AnatomyLoadPlan();
            plan.scenarioId = "MEHR-SCN-OPEN-APPENDECTOMY";
            plan.required.Add(identifier);
            plan.order.Add(identifier);

            AnatomyResidencyManager manager = new AnatomyResidencyManager(loader);
            string error;
            bool activated = manager.Activate(plan, out error);
            if (!activated)
            {
                problems.Add("the residency manager could not activate the plan: " + error);
            }
            else
            {
                manager.Acquire(identifier, "loading-check", out error);
                manager.Release(identifier, "loading-check", out error);
                AnatomyLoadState held = loader.State(identifier);
                if (held != AnatomyLoadState.Loaded)
                {
                    problems.Add("a required structure was unloaded while its scenario was active.");
                }

                AnatomyResidencyReport report = manager.BuildReport();
                if (report.unexpectedResident.Count > 0)
                {
                    problems.Add("something outside the closed set is resident: "
                                 + string.Join(", ", report.unexpectedResident.ToArray()) + ".");
                }

                manager.Deactivate(out error);
                AnatomyLoadState afterDeactivate = loader.State(identifier);
                if (afterDeactivate != AnatomyLoadState.NotLoaded)
                {
                    problems.Add("the fixture is still resident after deactivation: " + afterDeactivate + ".");
                }

                detail.Append("; residency activate ").Append(activated)
                    .Append(", held while active ").Append(held)
                    .Append(", after deactivate ").Append(afterDeactivate)
                    .Append(", unexpected resident ").Append(report.unexpectedResident.Count.ToString(CultureInfo.InvariantCulture));
            }

            // 3. an identifier with no content fails cleanly instead of pretending.
            string missing = "MEHR-GI-ABD-NOT-ADDRESSABLE-00";
            loader.Request(missing);
            loader.Settle();
            AnatomyLoadState missingState = loader.State(missing);
            loader.Release(missing);
            if (missingState == AnatomyLoadState.Loaded)
            {
                problems.Add("an identifier with no addressable content reported Loaded.");
            }

            detail.Append("; unknown identifier ").Append(missingState);

            if (problems.Count > 0)
            {
                return new StepResult(StepName, Status.Fail, detail + "; " + string.Join(" ", problems.ToArray()));
            }

            detail.Append("; this is the editor loading path, not a bundle on a device");
            return new StepResult(StepName, Status.Pass, detail.ToString());
        }

        private static string ActivePlayModeBuilder(AddressableAssetSettings settings)
        {
            try
            {
                return "index " + settings.ActivePlayModeDataBuilderIndex.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return "unknown";
            }
        }
    }
}
