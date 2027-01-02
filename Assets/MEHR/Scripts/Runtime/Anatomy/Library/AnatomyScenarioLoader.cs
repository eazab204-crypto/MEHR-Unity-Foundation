using System;
using System.Collections.Generic;
using MEHR.Core.Anatomy;
using MEHR.Core.Scenarios;
using UnityEngine;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// The runtime entry point: a scenario asset set goes in, the closed set it declares is loaded
    /// through the residency manager, and the report comes out. It reads the Task 001 contracts and
    /// changes none of them.
    ///
    /// Assembly expansion is not done here on purpose. A ScenarioAssetSet holds concrete structure
    /// identifiers, so the closure is an authoring and build-time question, answered by
    /// AnatomyDependencyResolver when the set is produced. The runtime loads the closed set it is
    /// given and refuses to load anything else.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnatomyScenarioLoader : MonoBehaviour
    {
        [Tooltip("The scenario to load. Its identifiers must resolve in the registry.")]
        public ScenarioAssetSet scenario;

        [Tooltip("Registry used to check the scenario before anything is loaded.")]
        public AnatomicalRegistry registry;

        private AnatomyResidencyManager manager;
        private AnatomyLoadPlan plan;

        public string LastError { get; private set; }

        public bool IsLoaded
        {
            get { return manager != null && manager.IsActive; }
        }

        public AnatomyLoadPlan Plan
        {
            get { return plan; }
        }

        public AnatomyResidencyReport Report
        {
            get { return manager != null ? manager.BuildReport() : null; }
        }

        /// <summary>
        /// Loads the scenario's required structures and then its reference structures. Returns false
        /// and sets LastError when the scenario cannot be loaded, and leaves nothing resident.
        /// </summary>
        public bool LoadScenario(IAnatomyAssetLoader loader)
        {
            LastError = string.Empty;
            if (scenario == null)
            {
                LastError = "no scenario asset set is assigned.";
                return false;
            }

            if (registry == null)
            {
                LastError = "no anatomical registry is assigned, so the scenario cannot be checked.";
                return false;
            }

            List<string> unresolved = scenario.FindUnresolved(registry);
            if (unresolved.Count > 0)
            {
                LastError = "the scenario names structures the registry cannot resolve: "
                            + string.Join(", ", unresolved.ToArray()) + ".";
                return false;
            }

            plan = new AnatomyLoadPlan();
            plan.scenarioId = scenario.scenarioId;
            plan.required.AddRange(scenario.requiredStructureIds);
            for (int i = 0; i < scenario.referenceStructureIds.Count; i++)
            {
                if (!plan.required.Contains(scenario.referenceStructureIds[i]))
                {
                    plan.reference.Add(scenario.referenceStructureIds[i]);
                }
            }

            plan.order.AddRange(plan.required);
            plan.order.AddRange(plan.reference);

            string previous;
            if (manager != null && manager.IsActive)
            {
                manager.Deactivate(out previous);
            }

            manager = new AnatomyResidencyManager(loader);
            string error;
            if (!manager.Activate(plan, out error))
            {
                LastError = error;
                manager = null;
                return false;
            }

            return true;
        }

        public void UnloadScenario()
        {
            if (manager == null)
            {
                return;
            }

            string error;
            manager.Deactivate(out error);
            if (!string.IsNullOrEmpty(error))
            {
                LastError = error;
            }

            manager = null;
        }

        private void OnDisable()
        {
            UnloadScenario();
        }
    }
}
