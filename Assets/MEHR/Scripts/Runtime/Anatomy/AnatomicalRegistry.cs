using System.Collections.Generic;
using UnityEngine;

namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// Lookup of every metadata asset the project knows about. Deliberately a flat
    /// registry loaded on demand rather than a database: Task 002 owns the database
    /// design, this is the contract it will fill.
    /// </summary>
    [CreateAssetMenu(menuName = "MEHR/Anatomy/Registry", fileName = "MEHR_AnatomicalRegistry")]
    public class AnatomicalRegistry : ScriptableObject
    {
        public List<AnatomicalAssetMetadata> entries = new List<AnatomicalAssetMetadata>();

        private Dictionary<string, AnatomicalAssetMetadata> index;

        public void Rebuild()
        {
            index = new Dictionary<string, AnatomicalAssetMetadata>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                AnatomicalAssetMetadata entry = entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.anatomicalId))
                {
                    continue;
                }

                index[entry.anatomicalId] = entry;
            }
        }

        public bool TryGet(string anatomicalId, out AnatomicalAssetMetadata metadata)
        {
            if (index == null)
            {
                Rebuild();
            }

            return index.TryGetValue(anatomicalId, out metadata);
        }

        public int CountByCategory(AnatomicalCategory category)
        {
            int count = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].category == category)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
