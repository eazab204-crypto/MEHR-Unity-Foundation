using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// The Addressables implementation of the residency manager's loader seam. One handle per
    /// anatomical identifier: the address of a structure is its identifier, so a structure cannot be
    /// loaded twice under two names, and a release cannot take away a handle somebody else still
    /// holds.
    ///
    /// This class compiles and is the only implementation used outside tests, but Stage B ships no
    /// addressable anatomy, so it has not been exercised against real bundles. docs/task-003/06
    /// records that as Build Verified at most, never Device Verified.
    /// </summary>
    public sealed class AddressablesAnatomyLoader : IAnatomyAssetLoader
    {
        private readonly Dictionary<string, AsyncOperationHandle<GameObject>> handles =
            new Dictionary<string, AsyncOperationHandle<GameObject>>(StringComparer.Ordinal);

        public AnatomyLoadState State(string anatomicalId)
        {
            if (string.IsNullOrEmpty(anatomicalId))
            {
                return AnatomyLoadState.NotLoaded;
            }

            AsyncOperationHandle<GameObject> handle;
            if (!handles.TryGetValue(anatomicalId, out handle))
            {
                return AnatomyLoadState.NotLoaded;
            }

            switch (handle.Status)
            {
                case AsyncOperationStatus.Succeeded:
                    return AnatomyLoadState.Loaded;
                case AsyncOperationStatus.Failed:
                    return AnatomyLoadState.Failed;
                default:
                    return AnatomyLoadState.Loading;
            }
        }

        /// <summary>Starts a load. Addressables' own reference count keeps the asset alive, so a
        /// second request for the same identifier returns the existing handle.</summary>
        public bool Request(string anatomicalId)
        {
            if (string.IsNullOrEmpty(anatomicalId))
            {
                return false;
            }

            AsyncOperationHandle<GameObject> existing;
            if (handles.TryGetValue(anatomicalId, out existing))
            {
                return existing.Status != AsyncOperationStatus.Failed;
            }

            AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(anatomicalId);
            handles[anatomicalId] = handle;
            return handle.Status != AsyncOperationStatus.Failed;
        }

        /// <summary>
        /// Blocks until every outstanding handle has resolved. Loading on a device is asynchronous
        /// and this is not called per frame; it exists so activation can be a synchronous decision
        /// ("the required set is resident or the scenario did not start") rather than a hope.
        /// </summary>
        public void Settle()
        {
            List<string> pending = new List<string>();
            foreach (KeyValuePair<string, AsyncOperationHandle<GameObject>> pair in handles)
            {
                if (pair.Value.Status == AsyncOperationStatus.None)
                {
                    pending.Add(pair.Key);
                }
            }

            for (int i = 0; i < pending.Count; i++)
            {
                AsyncOperationHandle<GameObject> handle;
                if (handles.TryGetValue(pending[i], out handle))
                {
                    handle.WaitForCompletion();
                }
            }
        }

        public void Release(string anatomicalId)
        {
            AsyncOperationHandle<GameObject> handle;
            if (!handles.TryGetValue(anatomicalId, out handle))
            {
                return;
            }

            handles.Remove(anatomicalId);
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }

        public int HoldCount(string anatomicalId)
        {
            return handles.ContainsKey(anatomicalId) ? 1 : 0;
        }

        public List<string> Resident()
        {
            List<string> resident = new List<string>();
            foreach (KeyValuePair<string, AsyncOperationHandle<GameObject>> pair in handles)
            {
                if (pair.Value.Status == AsyncOperationStatus.Succeeded)
                {
                    resident.Add(pair.Key);
                }
            }

            resident.Sort(StringComparer.Ordinal);
            return resident;
        }
    }
}
