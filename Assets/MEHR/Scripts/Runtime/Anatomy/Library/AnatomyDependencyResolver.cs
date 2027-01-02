using System;
using System.Collections.Generic;
using System.Globalization;

namespace MEHR.Core.Anatomy.Library
{
    /// <summary>
    /// An assembly manifest, the shape docs/task-002/02 section 4.1 defines: the structures it
    /// gathers, the assemblies it cannot do without, and the ones it can show without.
    /// </summary>
    public sealed class AnatomyAssembly
    {
        public string id;
        public string file;
        public string displayName;
        public List<string> structures = new List<string>();
        public List<string> requires = new List<string>();
        public List<string> optional = new List<string>();
    }

    /// <summary>A scenario manifest: the closed set it needs, split into what the task cannot be
    /// completed without and what is shown for orientation.</summary>
    public sealed class AnatomyScenario
    {
        public string id;
        public string file;
        public string displayName;
        public List<string> required = new List<string>();
        public List<string> reference = new List<string>();
    }

    /// <summary>The resolved closed set for one scenario, in load order.</summary>
    public sealed class AnatomyLoadPlan
    {
        public string scenarioId;
        public List<string> required = new List<string>();
        public List<string> reference = new List<string>();
        public List<string> order = new List<string>();
        public List<string> assemblies = new List<string>();

        public int TotalCount
        {
            get { return required.Count + reference.Count; }
        }

        public bool Contains(string anatomicalId)
        {
            return required.Contains(anatomicalId) || reference.Contains(anatomicalId);
        }
    }

    /// <summary>
    /// Resolves a scenario's declarations into the exact set of structures to load. The resolver is
    /// plain C# with no Unity dependency, so it can be tested on its own and so a cycle or a missing
    /// reference is a test result rather than a runtime surprise.
    /// </summary>
    public sealed class AnatomyDependencyResolver
    {
        private readonly Dictionary<string, AnatomyRecord> records;
        private readonly Dictionary<string, AnatomyAssembly> assemblies;
        private readonly Dictionary<string, AnatomyScenario> scenarios;

        public AnatomyDependencyResolver(Dictionary<string, AnatomyRecord> records,
                                         Dictionary<string, AnatomyAssembly> assemblies,
                                         Dictionary<string, AnatomyScenario> scenarios)
        {
            this.records = records ?? new Dictionary<string, AnatomyRecord>(StringComparer.Ordinal);
            this.assemblies = assemblies ?? new Dictionary<string, AnatomyAssembly>(StringComparer.Ordinal);
            this.scenarios = scenarios ?? new Dictionary<string, AnatomyScenario>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Closes the graph for one scenario. Required wins over reference: a structure needed by the
        /// task is never demoted because another declaration also mentioned it as orientation.
        /// </summary>
        public AnatomyLoadPlan Resolve(string scenarioId, List<AnatomyIssue> issues)
        {
            AnatomyLoadPlan plan = new AnatomyLoadPlan();
            plan.scenarioId = scenarioId;

            AnatomyScenario scenario;
            if (!scenarios.TryGetValue(scenarioId, out scenario))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ReferenceUnresolved, scenarioId, "scenarioId",
                    "no scenario manifest declares '" + scenarioId + "'."));
                return plan;
            }

            HashSet<string> required = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> reference = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> visiting = new HashSet<string>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            List<string> assemblyOrder = new List<string>();

            for (int i = 0; i < scenario.required.Count; i++)
            {
                Expand(scenario.required[i], true, scenario.file, "required[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                    required, reference, visiting, order, assemblyOrder, issues);
            }

            for (int i = 0; i < scenario.reference.Count; i++)
            {
                Expand(scenario.reference[i], false, scenario.file, "reference[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                    required, reference, visiting, order, assemblyOrder, issues);
            }

            // Required wins: anything reachable both ways is loaded as required.
            List<string> referenceOnly = new List<string>();
            foreach (string id in reference)
            {
                if (!required.Contains(id))
                {
                    referenceOnly.Add(id);
                }
            }

            plan.required.AddRange(Sorted(required));
            plan.reference.AddRange(Sorted(referenceOnly));
            plan.assemblies.AddRange(assemblyOrder);
            plan.order.AddRange(order);
            return plan;
        }

        private void Expand(string id, bool asRequired, string file, string field,
                            HashSet<string> required, HashSet<string> reference, HashSet<string> visiting,
                            List<string> order, List<string> assemblyOrder, List<AnatomyIssue> issues)
        {
            if (string.IsNullOrEmpty(id))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.FieldEmpty, file, field, "an empty identifier is declared."));
                return;
            }

            AnatomyRecord record;
            AnatomyAssembly assembly;

            if (records.TryGetValue(id, out record))
            {
                if (asRequired)
                {
                    required.Add(id);
                    if (reference.Contains(id))
                    {
                        reference.Remove(id);
                    }
                }
                else if (!required.Contains(id))
                {
                    reference.Add(id);
                }

                if (!order.Contains(id))
                {
                    order.Add(id);
                }

                // A structure's own declared requirements travel with it.
                for (int i = 0; i < record.classification.partOf.Count; i++)
                {
                    string parent = record.classification.partOf[i];
                    if (records.ContainsKey(parent) && !order.Contains(parent))
                    {
                        order.Add(parent);
                    }
                }

                return;
            }

            if (assemblies.TryGetValue(id, out assembly))
            {
                if (visiting.Contains(id))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.CycleDetected, file, field,
                        "the assembly chain returns to '" + id + "'."));
                    return;
                }

                visiting.Add(id);
                if (!assemblyOrder.Contains(id))
                {
                    assemblyOrder.Add(id);
                }

                for (int i = 0; i < assembly.structures.Count; i++)
                {
                    Expand(assembly.structures[i], asRequired, assembly.file,
                        "structures[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        required, reference, visiting, order, assemblyOrder, issues);
                }

                for (int i = 0; i < assembly.requires.Count; i++)
                {
                    Expand(assembly.requires[i], asRequired, assembly.file,
                        "requires[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        required, reference, visiting, order, assemblyOrder, issues);
                }

                for (int i = 0; i < assembly.optional.Count; i++)
                {
                    Expand(assembly.optional[i], false, assembly.file,
                        "optional[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        required, reference, visiting, order, assemblyOrder, issues);
                }

                visiting.Remove(id);
                return;
            }

            issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ReferenceUnresolved, file, field,
                "'" + id + "' is neither a structure record nor an assembly manifest."));
        }

        private static List<string> Sorted(IEnumerable<string> values)
        {
            List<string> list = new List<string>(values);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        /// <summary>
        /// Checks the manifests themselves: every member resolves, no assembly requires itself
        /// directly or through a chain, and no declaration is repeated inside one manifest.
        /// </summary>
        public List<AnatomyIssue> ValidateManifests()
        {
            List<AnatomyIssue> issues = new List<AnatomyIssue>();

            foreach (KeyValuePair<string, AnatomyAssembly> pair in assemblies)
            {
                AnatomyAssembly assembly = pair.Value;
                CheckDuplicateDeclarations(assembly.structures, assembly.file, "structures", issues);
                CheckDuplicateDeclarations(assembly.requires, assembly.file, "requires", issues);
                CheckDuplicateDeclarations(assembly.optional, assembly.file, "optional", issues);
                CheckAssemblyMembers(assembly.structures, assembly.file, "structures", issues);
                CheckAssemblyMembers(assembly.requires, assembly.file, "requires", issues);
                CheckAssemblyMembers(assembly.optional, assembly.file, "optional", issues);
                CheckAssemblyCycles(assembly, new HashSet<string>(StringComparer.Ordinal), issues);
            }

            foreach (KeyValuePair<string, AnatomyScenario> pair in scenarios)
            {
                AnatomyScenario scenario = pair.Value;
                CheckDuplicateDeclarations(scenario.required, scenario.file, "required", issues);
                CheckDuplicateDeclarations(scenario.reference, scenario.file, "reference", issues);
                CheckAssemblyMembers(scenario.required, scenario.file, "required", issues);
                CheckAssemblyMembers(scenario.reference, scenario.file, "reference", issues);
            }

            return issues;
        }

        private void CheckAssemblyMembers(List<string> ids, string file, string field, List<AnatomyIssue> issues)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (records.ContainsKey(ids[i]) || assemblies.ContainsKey(ids[i]) || scenarios.ContainsKey(ids[i]))
                {
                    continue;
                }

                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.ReferenceUnresolved, file,
                    field + "[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                    "'" + ids[i] + "' does not resolve to a record, an assembly or a scenario."));
            }
        }

        private static void CheckDuplicateDeclarations(List<string> ids, string file, string field, List<AnatomyIssue> issues)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!seen.Add(ids[i]))
                {
                    issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.IdentifierDuplicated, file,
                        field + "[" + i.ToString(CultureInfo.InvariantCulture) + "]",
                        "'" + ids[i] + "' is declared more than once in the same manifest."));
                }
            }
        }

        private void CheckAssemblyCycles(AnatomyAssembly assembly, HashSet<string> visiting, List<AnatomyIssue> issues)
        {
            if (!visiting.Add(assembly.id))
            {
                issues.Add(AnatomyIssue.Error(AnatomyIssueCodes.CycleDetected, assembly.file, "requires",
                    "the assembly chain returns to '" + assembly.id + "'."));
                return;
            }

            for (int i = 0; i < assembly.requires.Count; i++)
            {
                AnatomyAssembly next;
                if (assemblies.TryGetValue(assembly.requires[i], out next))
                {
                    CheckAssemblyCycles(next, visiting, issues);
                }
            }

            visiting.Remove(assembly.id);
        }
    }
}
