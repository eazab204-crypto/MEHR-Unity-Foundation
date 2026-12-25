using UnityEngine;

namespace MEHR.Core.Anatomy
{
    /// <summary>
    /// Scene-side handle for one anatomical structure. Holds no anatomical truth of its
    /// own: it points at the metadata asset, so a structure can be moved, renamed or
    /// reparented in Unity without changing its anatomical identity.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnatomicalStructure : MonoBehaviour
    {
        public AnatomicalAssetMetadata metadata;

        public string AnatomicalIdValue
        {
            get { return metadata != null ? metadata.anatomicalId : string.Empty; }
        }

        public AnatomicalCategory Category
        {
            get { return metadata != null ? metadata.category : AnatomicalCategory.Unclassified; }
        }

        public void SetVisible(bool visible)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = visible;
            }
        }

        public bool TryGetWorldBounds(out Bounds bounds)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = new Bounds(transform.position, Vector3.zero);
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return true;
        }
    }
}
