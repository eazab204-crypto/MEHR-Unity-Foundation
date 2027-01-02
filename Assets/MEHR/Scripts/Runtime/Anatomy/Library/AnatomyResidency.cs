using System;
using System.Collections.Generic;
using System.Globalization;

namespace MEHR.Core.Anatomy.Library
{
    public enum AnatomyLoadState
    {
        NotLoaded = 0,
        Loading = 1,
        Loaded = 2,
        Failed = 3
    }

    /// <summary>
    /// The seam between residency and whatever actually moves bytes. The residency rules are tested
    /// against a fake implementation, so a reference-counting defect is a test failure and not a
    /// memory leak on a headset. The Addressables implementation is one implementation of this.
    /// </summary>
    public interface IAnatomyAssetLoader
    {
        AnatomyLoadState State(string anatomicalId);

        /// <summary>Starts a load. True means the request was accepted, not that the asset is in
        /// memory: the caller settles the requests and then reads <see cref="State"/>.</summary>
        bool Request(string anatomicalId);

        /// <summary>Blocks until every outstanding request has resolved. A loader that resolves
        /// immediately implements this as a no-op.</summary>
        void Settle();

        void Release(string anatomicalId);
        int HoldCount(string anatomicalId);
        List<string> Resident();
    }

    /// <summary>What is in memory, and what should not be.</summary>
    public sealed class AnatomyResidencyReport
    {
        public string scenarioId;
        public bool active;
        public List<string> requiredResident = new List<string>();
        public List<string> referenceResident = new List<string>();
        public List<string> unexpectedResident = new List<string>();
        public List<string> outstandingHolds = new List<string>();
        public int requestCount;
        public int releaseCount;

        public string Describe()
        {
            return "scenario=" + (string.IsNullOrEmpty(scenarioId) ? "<none>" : scenarioId)
                   + " active=" + (active ? "true" : "false")
                   + " required resident=" + requiredResident.Count.ToString(CultureInfo.InvariantCulture)
                   + " reference resident=" + referenceResident.Count.ToString(CultureInfo.InvariantCulture)
                   + " unexpected resident=" + unexpectedResident.Count.ToString(CultureInfo.InvariantCulture)
                   + " outstanding holds=" + outstandingHolds.Count.ToString(CultureInfo.InvariantCulture)
                   + " requests=" + requestCount.ToString(CultureInfo.InvariantCulture)
                   + " releases=" + releaseCount.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Reference counting and load order for one active scenario. The rules are docs/task-002/02
    /// section 5: required structures are loaded first and never unloaded while the scenario is
    /// active, reference structures are loaded after them and are released first under pressure, a
    /// structure loaded by two consumers is unloaded when the last one releases it, and nothing
    /// outside the scenario's closed set is loaded at all.
    /// </summary>
    public sealed class AnatomyResidencyManager
    {
        private readonly IAnatomyAssetLoader loader;
        private readonly Dictionary<string, int> holds = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> consumers = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> managed = new HashSet<string>(StringComparer.Ordinal);
        private AnatomyLoadPlan plan;
        private bool active;
        private int requestCount;
        private int releaseCount;

        public AnatomyResidencyManager(IAnatomyAssetLoader loader)
        {
            if (loader == null)
            {
                throw new ArgumentNullException("loader");
            }

            this.loader = loader;
        }

        public bool IsActive { get { return active; } }
        public AnatomyLoadPlan Plan { get { return plan; } }

        /// <summary>
        /// Loads the closed set: every required structure first, then every reference structure.
        /// A required failure stops activation; a reference failure is recorded and the scenario
        /// still runs, because orientation content is droppable.
        /// </summary>
        public bool Activate(AnatomyLoadPlan loadPlan, out string error)
        {
            error = string.Empty;
            if (loadPlan == null)
            {
                error = "no load plan was supplied.";
                return false;
            }

            if (active)
            {
                error = "scenario '" + plan.scenarioId + "' is already active; deactivate it first.";
                return false;
            }

            plan = loadPlan;
            for (int i = 0; i < loadPlan.required.Count; i++)
            {
                if (!Load(loadPlan.required[i]))
                {
                    error = "the request for required structure '" + loadPlan.required[i] + "' was refused.";
                    UnloadAll();
                    plan = null;
                    return false;
                }
            }

            // The loader is allowed to be asynchronous. Activation is not: when this method returns,
            // the required set is either resident or the scenario did not start.
            loader.Settle();
            for (int i = 0; i < loadPlan.required.Count; i++)
            {
                string id = loadPlan.required[i];
                if (loader.State(id) != AnatomyLoadState.Loaded)
                {
                    error = "required structure '" + id + "' did not load (" + loader.State(id) + ").";
                    UnloadAll();
                    plan = null;
                    return false;
                }
            }

            for (int i = 0; i < loadPlan.reference.Count; i++)
            {
                if (!Load(loadPlan.reference[i]))
                {
                    Unload(loadPlan.reference[i]);
                }
            }

            loader.Settle();
            for (int i = 0; i < loadPlan.reference.Count; i++)
            {
                string id = loadPlan.reference[i];
                if (loader.State(id) != AnatomyLoadState.Loaded)
                {
                    // Reference content is orientation only: it is dropped, not fatal, and the
                    // report says so because the loader still reports Failed for it.
                    Unload(id);
                }
            }

            active = true;
            return true;
        }

        private bool Load(string anatomicalId)
        {
            managed.Add(anatomicalId);
            requestCount++;
            return loader.Request(anatomicalId);
        }

        /// <summary>Registers a consumer. A structure outside the active scenario's closed set is
        /// refused: the runtime must not load the library merely because it exists.</summary>
        public bool Acquire(string anatomicalId, string consumer, out string error)
        {
            error = string.Empty;
            if (!active || plan == null)
            {
                error = "no scenario is active.";
                return false;
            }

            if (!plan.Contains(anatomicalId))
            {
                error = "'" + anatomicalId + "' is not in the closed set of scenario '" + plan.scenarioId + "'.";
                return false;
            }

            if (string.IsNullOrEmpty(consumer))
            {
                error = "a consumer name is required.";
                return false;
            }

            int count;
            holds.TryGetValue(anatomicalId, out count);
            holds[anatomicalId] = count + 1;

            List<string> list;
            if (!consumers.TryGetValue(anatomicalId, out list))
            {
                list = new List<string>();
                consumers.Add(anatomicalId, list);
            }

            if (!list.Contains(consumer))
            {
                list.Add(consumer);
            }

            return true;
        }

        /// <summary>Drops one hold. At zero holds the structure is released, unless it is required by
        /// the active scenario, which is never unloaded while the scenario runs.</summary>
        public bool Release(string anatomicalId, string consumer, out string error)
        {
            error = string.Empty;
            int count;
            if (!holds.TryGetValue(anatomicalId, out count) || count == 0)
            {
                error = "'" + anatomicalId + "' has no outstanding hold.";
                return false;
            }

            holds[anatomicalId] = count - 1;
            if (holds[anatomicalId] == 0)
            {
                holds.Remove(anatomicalId);
                List<string> list;
                if (consumers.TryGetValue(anatomicalId, out list))
                {
                    list.Remove(consumer);
                    if (list.Count == 0)
                    {
                        consumers.Remove(anatomicalId);
                    }
                }

                if (active && plan != null && plan.required.Contains(anatomicalId))
                {
                    return true;
                }

                Unload(anatomicalId);
            }

            return true;
        }

        /// <summary>Unloads reference structures first, then any required structure no consumer
        /// holds. The active scenario's required set is never unloaded by pressure.</summary>
        public bool ApplyMemoryPressure(out string error)
        {
            error = string.Empty;
            if (!active || plan == null)
            {
                error = "no scenario is active.";
                return false;
            }

            for (int i = plan.reference.Count - 1; i >= 0; i--)
            {
                string id = plan.reference[i];
                int count;
                if (holds.TryGetValue(id, out count) && count > 0)
                {
                    continue;
                }

                Unload(id);
            }

            for (int i = plan.required.Count - 1; i >= 0; i--)
            {
                string id = plan.required[i];
                int count;
                if (holds.TryGetValue(id, out count) && count > 0)
                {
                    continue;
                }

                // A required structure stays resident while the scenario is active: pressure does not
                // take away what the trainee needs to finish the task.
            }

            return true;
        }

        private void Unload(string anatomicalId)
        {
            if (!managed.Remove(anatomicalId))
            {
                return;
            }

            releaseCount++;
            loader.Release(anatomicalId);
        }

        private void UnloadAll()
        {
            List<string> ids = new List<string>(managed);
            for (int i = ids.Count - 1; i >= 0; i--)
            {
                Unload(ids[i]);
            }
        }

        /// <summary>Ends the scenario. Any consumer still holding a structure is reported, because an
        /// outstanding hold after deactivation is the leak this class exists to make visible.</summary>
        public bool Deactivate(out string error)
        {
            error = string.Empty;
            List<string> outstanding = OutstandingHolds();
            if (outstanding.Count > 0)
            {
                error = outstanding.Count.ToString(CultureInfo.InvariantCulture)
                        + " structure(s) are still held: " + string.Join(", ", outstanding.ToArray()) + ".";
            }

            holds.Clear();
            consumers.Clear();
            UnloadAll();
            active = false;
            plan = null;
            return outstanding.Count == 0;
        }

        public List<string> OutstandingHolds()
        {
            List<string> outstanding = new List<string>();
            foreach (KeyValuePair<string, int> pair in holds)
            {
                if (pair.Value > 0)
                {
                    outstanding.Add(pair.Key);
                }
            }

            outstanding.Sort(StringComparer.Ordinal);
            return outstanding;
        }

        public AnatomyResidencyReport BuildReport()
        {
            AnatomyResidencyReport report = new AnatomyResidencyReport();
            report.active = active;
            report.scenarioId = plan != null ? plan.scenarioId : string.Empty;
            report.requestCount = requestCount;
            report.releaseCount = releaseCount;
            report.outstandingHolds = OutstandingHolds();

            if (plan != null)
            {
                for (int i = 0; i < plan.required.Count; i++)
                {
                    if (loader.State(plan.required[i]) == AnatomyLoadState.Loaded)
                    {
                        report.requiredResident.Add(plan.required[i]);
                    }
                }

                for (int i = 0; i < plan.reference.Count; i++)
                {
                    if (loader.State(plan.reference[i]) == AnatomyLoadState.Loaded)
                    {
                        report.referenceResident.Add(plan.reference[i]);
                    }
                }
            }

            List<string> resident = loader.Resident();
            for (int i = 0; i < resident.Count; i++)
            {
                if (plan == null || !plan.Contains(resident[i]))
                {
                    report.unexpectedResident.Add(resident[i]);
                }
            }

            return report;
        }
    }
}
