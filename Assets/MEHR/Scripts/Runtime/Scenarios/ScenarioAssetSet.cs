using System.Collections.Generic;
using MEHR.Core.Anatomy;
using UnityEngine;

namespace MEHR.Core.Scenarios
{
    /// <summary>
    /// Which anatomical structures a surgical scenario loads. The full anatomy library
    /// is never loaded: a scenario declares the structures it needs and the loader adds
    /// only those, plus the reference structures it must show for orientation.
    /// </summary>
    [CreateAssetMenu(menuName = "MEHR/Scenarios/Scenario Asset Set", fileName = "MEHR_ScenarioAssetSet")]
    public class ScenarioAssetSet : ScriptableObject
    {
        public string scenarioId;
        public string displayName;

        [Tooltip("Structures the trainee operates on or must see for the task to be completable.")]
        public List<string> requiredStructureIds = new List<string>();

        [Tooltip("Structures shown for orientation only, droppable on low-memory devices.")]
        public List<string> referenceStructureIds = new List<string>();

        [TextArea(2, 6)]
        public string notes;

        public int TotalStructureCount
        {
            get { return requiredStructureIds.Count + referenceStructureIds.Count; }
        }

        /// <summary>Returns the identifiers that the registry cannot resolve.</summary>
        public List<string> FindUnresolved(AnatomicalRegistry anatomicalRegistry)
        {
            List<string> missing = new List<string>();
            for (int i = 0; i < requiredStructureIds.Count; i++)
            {
                AnatomicalAssetMetadata metadata;
                if (!anatomicalRegistry.TryGet(requiredStructureIds[i], out metadata))
                {
                    missing.Add(requiredStructureIds[i]);
                }
            }

            for (int i = 0; i < referenceStructureIds.Count; i++)
            {
                AnatomicalAssetMetadata metadata;
                if (!anatomicalRegistry.TryGet(referenceStructureIds[i], out metadata))
                {
                    missing.Add(referenceStructureIds[i]);
                }
            }

            return missing;
        }
    }
}
