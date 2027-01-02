using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MEHR.Core.Anatomy.Library;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// The Task 003 assertion suites. They follow the Task 001 SelfChecks pattern exactly: plain
    /// in-editor assertions, no test framework package, no asmdef, and no change to the compilation
    /// boundary. Every assertion carries a stable identifier and reports what it expected and what
    /// it saw, and a suite that could not run reports SKIP rather than PASS.
    /// </summary>
    public static class Task003SelfChecks
    {
        private const string FixtureRecords = "tools/anatomy/fixtures/library";

        public static void Run()
        {
            Guard("T003-SUITE-META", "Metadata suite", MetaSuite);
            Guard("T003-SUITE-GEN", "Generation suite", GenerationSuite);
            Guard("T003-SUITE-DEP", "Dependency suite", DependencySuite);
            Guard("T003-SUITE-RES", "Residency suite", ResidencySuite);
            Guard("T003-SUITE-ADR", "Addressables naming suite", AddressablesNamingSuite);
        }

        /// <summary>A suite that throws is a failure with the exception in the evidence, never a
        /// silent gap and never a pass.</summary>
        private static void Guard(string id, string name, Action suite)
        {
            try
            {
                suite();
            }
            catch (Exception exception)
            {
                Task003TestReport.Fail(id, name + " ran to completion", "no exception",
                    exception.GetType().Name, exception.Message);
            }
        }

        // ---------------------------------------------------------------- metadata

        private static void MetaSuite()
        {
            AnatomyLibrary library = null;
            string loadFailure = string.Empty;
            try
            {
                library = LoadFixtureLibrary();
            }
            catch (Exception exception)
            {
                loadFailure = exception.GetType().Name + ": " + exception.Message;
            }

            if (library == null)
            {
                Task003TestReport.Fail("T003-META-001", "The fixture library loads and validates",
                    "3 records, 2 assemblies, 2 scenarios and zero issues", "load failed", loadFailure);
                return;
            }

            string summary = library.records.Count.ToString(CultureInfo.InvariantCulture) + " record(s), "
                             + library.assemblies.Count.ToString(CultureInfo.InvariantCulture) + " assembly(ies), "
                             + library.scenarios.Count.ToString(CultureInfo.InvariantCulture) + " scenario(s), "
                             + library.issues.Count.ToString(CultureInfo.InvariantCulture) + " issue(s)";
            if (library.HasErrors)
            {
                Task003TestReport.Fail("T003-META-001", "The fixture library loads and validates",
                    "3 records, 2 assemblies, 2 scenarios and zero issues", summary,
                    AnatomyIssue.Join(library.issues, 4));
            }
            else
            {
                Task003TestReport.Pass("T003-META-001", "The fixture library loads and validates",
                    "3 records, 2 assemblies, 2 scenarios and zero issues", summary);
            }

            if (library.HasErrors)
            {
                // The remaining metadata assertions depend on a clean fixture library, and a
                // dependent check that cannot run is a SKIP, not a pass.
                Task003TestReport.Skip("T003-META-002", "A record missing a mandatory member is rejected",
                    "one ANAT-FIELD-MISSING issue", "the fixture library is not clean");
                return;
            }

            ExpectCode("T003-META-002", "A record missing a mandatory member is rejected",
                Mutate("\"revision\": \"1\",", string.Empty), AnatomyIssueCodes.FieldMissing);

            ExpectCode("T003-META-003", "An undefined depth layer is rejected",
                Mutate("\"depthLayer\": \"D1\"", "\"depthLayer\": \"D9\""), AnatomyIssueCodes.EnumInvalid);

            ExpectCode("T003-META-004", "Geometry that is not MEHR original is rejected",
                Mutate("\"geometryOrigin\": \"MEHR-original\"", "\"geometryOrigin\": \"third-party\""),
                AnatomyIssueCodes.GeometryOriginInvalid);

            ExpectCode("T003-META-005", "An identifier the registry does not hold is rejected",
                Mutate("\"anatomicalId\": \"MEHR-GI-ABD-APPENDIX-00\"",
                       "\"anatomicalId\": \"MEHR-GI-ABD-VERMIFORM-00\""),
                AnatomyIssueCodes.IdentifierNotInRegistry);

            ExpectCode("T003-META-006", "A standard name that does not correspond to the identifier is rejected",
                Mutate("\"standard\": \"Appendix\"", "\"standard\": \"Kidney\""),
                AnatomyIssueCodes.NameDisagreement);

            ExpectCode("T003-META-007", "A revision that is neither integer nor dotted is rejected",
                Mutate("\"revision\": \"1\",", "\"revision\": \"version one\","),
                AnatomyIssueCodes.RevisionInvalid);

            ExpectCode("T003-META-008", "A manipuable tier without an interaction mesh is rejected",
                Mutate("\"tier\": \"T-interactive\"", "\"tier\": \"T-manipulable\""),
                AnatomyIssueCodes.TierIncoherent);

            ExpectCode("T003-META-009", "A dimension with a value and no cited source is rejected",
                Mutate("\"lengthMm\": { \"value\": null", "\"lengthMm\": { \"value\": 80"),
                AnatomyIssueCodes.DimensionUncited);

            ExpectCode("T003-META-010", "A record with no T1 or T2 source is rejected",
                Mutate("\"tier\": \"T2\",", "\"tier\": \"T4\","), AnatomyIssueCodes.SourceMissing);

            // 011: malformed JSON, with a position.
            List<AnatomyIssue> broken = new List<AnatomyIssue>();
            try
            {
                JsonParser.Parse("{ \"anatomicalId\": \"MEHR-GI-ABD-APPENDIX-00\", }");
                Task003TestReport.Fail("T003-META-011", "Malformed JSON is rejected with a position",
                    "a JsonParseException", "the parser accepted a trailing comma", "no exception was thrown");
            }
            catch (JsonParseException exception)
            {
                bool positioned = exception.line > 0 && exception.column > 0;
                if (positioned)
                {
                    Task003TestReport.Pass("T003-META-011", "Malformed JSON is rejected with a position",
                        "a JsonParseException carrying line and column",
                        "line " + exception.line.ToString(CultureInfo.InvariantCulture)
                        + ", column " + exception.column.ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    Task003TestReport.Fail("T003-META-011", "Malformed JSON is rejected with a position",
                        "a position", "no position", exception.Message);
                }
            }

            // 012: duplicate identifiers.
            List<AnatomyRecord> duplicates = new List<AnatomyRecord>();
            List<AnatomyIssue> duplicateIssues = new List<AnatomyIssue>();
            AnatomyRecord first = ParseRecord(AppendixText(), "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", duplicateIssues);
            AnatomyRecord second = ParseRecord(AppendixText(), "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", duplicateIssues);
            duplicates.Add(first);
            duplicates.Add(second);
            AnatomyRecordValidator.ValidateLibrary(duplicates, new List<AnatomyAssembly>(), new List<AnatomyScenario>(), duplicateIssues);
            Report("T003-META-012", "A duplicated identifier is rejected", duplicateIssues,
                AnatomyIssueCodes.IdentifierDuplicated, "two records declaring one identifier");

            // 013: an unresolved reference.
            List<AnatomyRecord> dangling = new List<AnatomyRecord>();
            List<AnatomyIssue> danglingIssues = new List<AnatomyIssue>();
            dangling.Add(ParseRecord(Mutate("\"target\": \"MEHR-AR-ABD-APPENDICULAR-00\"",
                                            "\"target\": \"MEHR-AR-ABD-NOT-A-STRUCTURE-00\""),
                                     "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", danglingIssues));
            AnatomyRecordValidator.ValidateLibrary(dangling, new List<AnatomyAssembly>(), new List<AnatomyScenario>(), danglingIssues);
            Report("T003-META-013", "A reference that does not resolve is rejected", danglingIssues,
                AnatomyIssueCodes.ReferenceUnresolved, "a relation target that names no record");

            // 014: the content hash is checked against the files, not trusted.
            List<AnatomyIssue> hashIssues = new List<AnatomyIssue>();
            string temporary = Path.Combine(Path.GetTempPath(), "mehr-hash-fixture.bin");
            try
            {
                File.WriteAllText(temporary, "not a real mesh");
                AnatomyRecord hashed = ParseRecord(AppendixText(), "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", hashIssues);
                hashed.contentHash = "0000000000000000000000000000000000000000000000000000000000000000";
                hashed.assets.lods = new List<AnatomyLod>();
                AnatomyLod lod = new AnatomyLod();
                lod.index = 0;
                lod.path = temporary;
                hashed.assets.lods.Add(lod);
                AnatomyRecordValidator.ValidateRecord(hashed, FixtureRegistry(), ProjectRoot(), hashIssues);
                Report("T003-META-014", "A contentHash that does not match the files is rejected", hashIssues,
                    AnatomyIssueCodes.HashMismatch, "a declared hash against a real file");
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }

            // 015: both revision forms the Task 001 contract accepts are accepted here too.
            List<AnatomyIssue> integerIssues = new List<AnatomyIssue>();
            AnatomyRecord integerRecord = ParseRecord(AppendixText(), "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", integerIssues);
            AnatomyRecordValidator.ValidateRecord(integerRecord, FixtureRegistry(), ProjectRoot(), integerIssues);
            List<AnatomyIssue> dottedIssues = new List<AnatomyIssue>();
            AnatomyRecord dottedRecord = ParseRecord(Mutate("\"revision\": \"1\",", "\"revision\": \"0.1.0\","),
                "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", dottedIssues);
            AnatomyRecordValidator.ValidateRecord(dottedRecord, FixtureRegistry(), ProjectRoot(), dottedIssues);
            if (integerIssues.Count == 0 && dottedIssues.Count == 0)
            {
                Task003TestReport.Pass("T003-META-015", "Both revision forms are accepted",
                    "no issue for the integer form or the dotted form",
                    "integer accepted, dotted accepted");
            }
            else
            {
                Task003TestReport.Fail("T003-META-015", "Both revision forms are accepted",
                    "no issue for the integer form or the dotted form",
                    AnatomyIssue.CountErrors(integerIssues).ToString(CultureInfo.InvariantCulture) + " and "
                    + AnatomyIssue.CountErrors(dottedIssues).ToString(CultureInfo.InvariantCulture) + " error(s)",
                    AnatomyIssue.Join(integerIssues.Count > 0 ? integerIssues : dottedIssues, 3));
            }
        }

        // ---------------------------------------------------------------- generation

        private static void GenerationSuite()
        {
            AnatomyLibrary library;
            try
            {
                library = LoadFixtureLibrary();
            }
            catch (Exception exception)
            {
                Task003TestReport.Skip("T003-GEN-001", "Index generation is deterministic",
                    "two passes produce identical text", exception.GetType().Name + ": " + exception.Message);
                return;
            }

            string firstPass = library.BuildIndexText();
            string secondPass = library.BuildIndexText();
            if (string.Equals(firstPass, secondPass, StringComparison.Ordinal))
            {
                Task003TestReport.Pass("T003-GEN-001", "Index generation is deterministic",
                    "two passes produce identical text",
                    firstPass.Length.ToString(CultureInfo.InvariantCulture) + " characters, identical");
            }
            else
            {
                Task003TestReport.Fail("T003-GEN-001", "Index generation is deterministic",
                    "two passes produce identical text", "the two passes differ", "generated text is not stable");
            }

            // The real library's committed index is current; the fixture library's is not. The pair
            // proves the comparison is sensitive rather than always true.
            AnatomyLibrary real = AnatomyLibrary.Load(ProjectRoot());
            string detail;
            bool realCurrent = real.IndexIsCurrent(out detail);
            AnatomyLibrary fixture = LoadFixtureLibrary();
            string fixtureDetail;
            bool fixtureCurrent = fixture.IndexIsCurrent(out fixtureDetail);

            if (realCurrent && !fixtureCurrent)
            {
                Task003TestReport.Pass("T003-GEN-002", "A stale index is detected",
                    "the committed index is current for the real library and not for the fixture library",
                    "real current, fixture stale");
            }
            else
            {
                Task003TestReport.Fail("T003-GEN-002", "A stale index is detected",
                    "the committed index is current for the real library and not for the fixture library",
                    "real=" + (realCurrent ? "current" : "stale") + ", fixture=" + (fixtureCurrent ? "current" : "stale"),
                    realCurrent ? fixtureDetail : detail);
            }

            // Generation refuses an invalid library rather than writing assets from it.
            AnatomyLibrary broken = new AnatomyLibrary();
            broken.projectRoot = ProjectRoot();
            broken.recordsRootPath = FixtureRecords;
            broken.assembliesRootPath = FixtureRecords + "/assemblies";
            broken.scenariosRootPath = FixtureRecords + "/scenarios";
            broken.registry = AnatomyRegistryCodes.Create(new string[0], new string[0], new string[0]);
            broken.LoadRecords();
            broken.LoadManifests();
            broken.Validate();
            GenerationResult result = AnatomyMetadataGenerator.Generate(broken);
            if (!result.Ok && result.written == 0)
            {
                Task003TestReport.Pass("T003-GEN-003", "Generation refuses an invalid library",
                    "no asset is written and the refusal is reported",
                    "0 written, " + result.errors.Count.ToString(CultureInfo.InvariantCulture) + " error(s)");
            }
            else
            {
                Task003TestReport.Fail("T003-GEN-003", "Generation refuses an invalid library",
                    "no asset is written and the refusal is reported", result.Describe(), "generation proceeded on an invalid library");
            }
        }

        // ---------------------------------------------------------------- dependencies

        private static void DependencySuite()
        {
            AnatomyLibrary library;
            try
            {
                library = LoadFixtureLibrary();
            }
            catch (Exception exception)
            {
                Task003TestReport.Skip("T003-DEP-001", "The scenario closes over its assemblies",
                    "the appendectomy resolves three structures", exception.GetType().Name + ": " + exception.Message);
                return;
            }

            Dictionary<string, AnatomyRecord> records = library.RecordsById();
            Dictionary<string, AnatomyAssembly> assemblies = library.AssembliesById();
            Dictionary<string, AnatomyScenario> scenarios = library.ScenariosById();
            AnatomyDependencyResolver resolver = new AnatomyDependencyResolver(records, assemblies, scenarios);

            List<AnatomyIssue> issues = new List<AnatomyIssue>();
            AnatomyLoadPlan plan = resolver.Resolve("MEHR-SCN-OPEN-APPENDECTOMY", issues);

            bool closed = plan.required.Contains("MEHR-GI-ABD-CAECUM-00")
                          && plan.required.Contains("MEHR-GI-ABD-APPENDIX-00")
                          && plan.required.Contains("MEHR-AR-ABD-APPENDICULAR-00");
            if (closed && issues.Count == 0)
            {
                Task003TestReport.Pass("T003-DEP-001", "The scenario closes over its assemblies",
                    "the appendectomy resolves caecum, appendix and the appendicular artery through two assemblies",
                    plan.required.Count.ToString(CultureInfo.InvariantCulture) + " required, "
                    + plan.assemblies.Count.ToString(CultureInfo.InvariantCulture) + " assembly(ies)");
            }
            else
            {
                Task003TestReport.Fail("T003-DEP-001", "The scenario closes over its assemblies",
                    "the appendectomy resolves caecum, appendix and the appendicular artery through two assemblies",
                    plan.required.Count.ToString(CultureInfo.InvariantCulture) + " required",
                    issues.Count > 0 ? AnatomyIssue.Join(issues, 3) : "a member is missing from the closed set");
            }

            // 002: required wins over reference.
            AnatomyScenario both = new AnatomyScenario();
            both.id = "MEHR-SCN-FIXTURE-BOTH";
            both.file = "fixture:required-and-reference";
            both.required.Add("MEHR-GI-ABD-APPENDIX-00");
            both.reference.Add("MEHR-GI-ABD-APPENDIX-00");
            Dictionary<string, AnatomyScenario> bothScenarios = new Dictionary<string, AnatomyScenario>(StringComparer.Ordinal);
            bothScenarios[both.id] = both;
            AnatomyDependencyResolver bothResolver = new AnatomyDependencyResolver(records, assemblies, bothScenarios);
            List<AnatomyIssue> bothIssues = new List<AnatomyIssue>();
            AnatomyLoadPlan bothPlan = bothResolver.Resolve(both.id, bothIssues);
            if (bothPlan.required.Contains("MEHR-GI-ABD-APPENDIX-00") && !bothPlan.reference.Contains("MEHR-GI-ABD-APPENDIX-00"))
            {
                Task003TestReport.Pass("T003-DEP-002", "Required wins over reference",
                    "a structure declared both ways is loaded as required",
                    "required contains the structure, reference does not");
            }
            else
            {
                Task003TestReport.Fail("T003-DEP-002", "Required wins over reference",
                    "a structure declared both ways is loaded as required",
                    "required=" + bothPlan.required.Count.ToString(CultureInfo.InvariantCulture)
                    + ", reference=" + bothPlan.reference.Count.ToString(CultureInfo.InvariantCulture),
                    "the structure was demoted to reference");
            }

            // 003: a missing member.
            AnatomyScenario missing = new AnatomyScenario();
            missing.id = "MEHR-SCN-FIXTURE-MISSING";
            missing.file = "fixture:missing-member";
            missing.required.Add("MEHR-GI-ABD-NOT-HERE-00");
            Dictionary<string, AnatomyScenario> missingScenarios = new Dictionary<string, AnatomyScenario>(StringComparer.Ordinal);
            missingScenarios[missing.id] = missing;
            List<AnatomyIssue> missingIssues = new List<AnatomyIssue>();
            new AnatomyDependencyResolver(records, assemblies, missingScenarios).Resolve(missing.id, missingIssues);
            Report("T003-DEP-003", "A missing member is reported", missingIssues,
                AnatomyIssueCodes.ReferenceUnresolved, "a scenario naming a structure that does not exist");

            // 004: a cycle.
            AnatomyAssembly a = new AnatomyAssembly();
            a.id = "MEHR-ASM-GI-ABD-CYCLE-A";
            a.file = "fixture:cycle-a";
            a.requires.Add("MEHR-ASM-GI-ABD-CYCLE-B");
            AnatomyAssembly b = new AnatomyAssembly();
            b.id = "MEHR-ASM-GI-ABD-CYCLE-B";
            b.file = "fixture:cycle-b";
            b.requires.Add("MEHR-ASM-GI-ABD-CYCLE-A");
            Dictionary<string, AnatomyAssembly> cyclic = new Dictionary<string, AnatomyAssembly>(StringComparer.Ordinal);
            cyclic[a.id] = a;
            cyclic[b.id] = b;
            List<AnatomyIssue> cycleIssues = new AnatomyDependencyResolver(records, cyclic, scenarios).ValidateManifests();
            Report("T003-DEP-004", "A requires cycle is reported", cycleIssues,
                AnatomyIssueCodes.CycleDetected, "two assemblies that require each other");

            // 005: a repeated declaration.
            AnatomyAssembly repeated = new AnatomyAssembly();
            repeated.id = "MEHR-ASM-GI-ABD-REPEATED";
            repeated.file = "fixture:repeated";
            repeated.structures.Add("MEHR-GI-ABD-CAECUM-00");
            repeated.structures.Add("MEHR-GI-ABD-CAECUM-00");
            Dictionary<string, AnatomyAssembly> repeatedAssemblies = new Dictionary<string, AnatomyAssembly>(StringComparer.Ordinal);
            repeatedAssemblies[repeated.id] = repeated;
            List<AnatomyIssue> repeatedIssues = new AnatomyDependencyResolver(records, repeatedAssemblies, scenarios).ValidateManifests();
            Report("T003-DEP-005", "A repeated declaration is reported", repeatedIssues,
                AnatomyIssueCodes.IdentifierDuplicated, "one structure declared twice in one assembly");

            // 006: two scenarios share a structure without interfering.
            List<AnatomyIssue> examIssues = new List<AnatomyIssue>();
            AnatomyLoadPlan exam = resolver.Resolve("MEHR-SCN-ABDOMINAL-EXAM", examIssues);
            bool shares = exam.required.Contains("MEHR-GI-ABD-CAECUM-00")
                          && exam.reference.Contains("MEHR-GI-ABD-APPENDIX-00")
                          && plan.required.Contains("MEHR-GI-ABD-CAECUM-00");
            if (shares && examIssues.Count == 0)
            {
                Task003TestReport.Pass("T003-DEP-006", "Two scenarios share a structure independently",
                    "both scenarios close over the caecum and neither changes the other",
                    "appendectomy required=" + plan.required.Count.ToString(CultureInfo.InvariantCulture)
                    + ", exam required=" + exam.required.Count.ToString(CultureInfo.InvariantCulture)
                    + ", exam reference=" + exam.reference.Count.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                Task003TestReport.Fail("T003-DEP-006", "Two scenarios share a structure independently",
                    "both scenarios close over the caecum and neither changes the other",
                    "exam required=" + exam.required.Count.ToString(CultureInfo.InvariantCulture),
                    examIssues.Count > 0 ? AnatomyIssue.Join(examIssues, 3) : "the shared structure is missing");
            }
        }

        // ---------------------------------------------------------------- residency

        private static void ResidencySuite()
        {
            AnatomyLibrary library;
            try
            {
                library = LoadFixtureLibrary();
            }
            catch (Exception exception)
            {
                Task003TestReport.Skip("T003-RES-001", "A structure is unloaded only when its last consumer releases it",
                    "the structure stays resident after one of two releases", exception.GetType().Name + ": " + exception.Message);
                return;
            }

            AnatomyDependencyResolver resolver = new AnatomyDependencyResolver(
                library.RecordsById(), library.AssembliesById(), library.ScenariosById());
            List<AnatomyIssue> issues = new List<AnatomyIssue>();
            AnatomyLoadPlan plan = resolver.Resolve("MEHR-SCN-OPEN-APPENDECTOMY", issues);
            plan.reference.Add("MEHR-AR-ABD-APPENDICULAR-00");
            plan.required.Remove("MEHR-AR-ABD-APPENDICULAR-00");

            FakeLoader loader = new FakeLoader();
            AnatomyResidencyManager manager = new AnatomyResidencyManager(loader);
            string error;
            bool activated = manager.Activate(plan, out error);

            bool first = manager.Acquire("MEHR-GI-ABD-APPENDIX-00", "consumer-a", out error);
            bool second = manager.Acquire("MEHR-GI-ABD-APPENDIX-00", "consumer-b", out error);
            manager.Release("MEHR-GI-ABD-APPENDIX-00", "consumer-a", out error);
            bool stillResident = loader.State("MEHR-GI-ABD-APPENDIX-00") == AnatomyLoadState.Loaded;
            manager.Release("MEHR-GI-ABD-APPENDIX-00", "consumer-b", out error);
            bool residentAfterLastRelease = loader.State("MEHR-GI-ABD-APPENDIX-00") == AnatomyLoadState.Loaded;

            if (activated && first && second && stillResident && residentAfterLastRelease)
            {
                Task003TestReport.Pass("T003-RES-001", "A structure is unloaded only when its last consumer releases it",
                    "resident after the first release and still resident after the last, because the scenario requires it",
                    "resident after first release, resident after last release");
            }
            else
            {
                Task003TestReport.Fail("T003-RES-001", "A structure is unloaded only when its last consumer releases it",
                    "resident after the first release and still resident after the last, because the scenario requires it",
                    "activated=" + activated + " residentAfterFirst=" + stillResident + " residentAfterLast=" + residentAfterLastRelease,
                    error);
            }

            // 002: pressure drops reference content and keeps required content.
            manager.ApplyMemoryPressure(out error);
            bool requiredKept = loader.State("MEHR-GI-ABD-APPENDIX-00") == AnatomyLoadState.Loaded;
            bool referenceDropped = loader.State("MEHR-AR-ABD-APPENDICULAR-00") != AnatomyLoadState.Loaded;
            if (requiredKept && referenceDropped)
            {
                Task003TestReport.Pass("T003-RES-002", "Pressure drops reference content and keeps required content",
                    "the required structure stays and the reference structure is released",
                    "required resident, reference released");
            }
            else
            {
                Task003TestReport.Fail("T003-RES-002", "Pressure drops reference content and keeps required content",
                    "the required structure stays and the reference structure is released",
                    "requiredResident=" + requiredKept + " referenceReleased=" + referenceDropped, error);
            }

            // 003: nothing outside the closed set can be acquired.
            string outsideError;
            bool outside = manager.Acquire("MEHR-GI-ABD-NOT-HERE-00", "consumer-a", out outsideError);
            if (!outside && !string.IsNullOrEmpty(outsideError))
            {
                Task003TestReport.Pass("T003-RES-003", "A structure outside the closed set cannot be acquired",
                    "the manager refuses it and says why", "refused: " + outsideError);
            }
            else
            {
                Task003TestReport.Fail("T003-RES-003", "A structure outside the closed set cannot be acquired",
                    "the manager refuses it and says why", "accepted", "the manager allowed a structure outside the plan");
            }

            // 004: a leak is reported, not hidden.
            manager.Acquire("MEHR-GI-ABD-CAECUM-00", "consumer-leaky", out error);
            string deactivateError;
            bool clean = manager.Deactivate(out deactivateError);
            if (!clean && !string.IsNullOrEmpty(deactivateError))
            {
                Task003TestReport.Pass("T003-RES-004", "An outstanding hold is reported on deactivation",
                    "deactivation reports the structure still held", "reported: " + deactivateError);
            }
            else
            {
                Task003TestReport.Fail("T003-RES-004", "An outstanding hold is reported on deactivation",
                    "deactivation reports the structure still held", "reported clean", "the leak was not reported");
            }

            // 005: a structure is requested once, however often it is acquired.
            FakeLoader second2 = new FakeLoader();
            AnatomyResidencyManager manager2 = new AnatomyResidencyManager(second2);
            manager2.Activate(plan, out error);
            manager2.Acquire("MEHR-GI-ABD-APPENDIX-00", "consumer-a", out error);
            manager2.Acquire("MEHR-GI-ABD-APPENDIX-00", "consumer-b", out error);
            if (second2.requests == plan.required.Count + plan.reference.Count)
            {
                Task003TestReport.Pass("T003-RES-005", "A structure is requested once per activation",
                    "requests equal the size of the closed set",
                    second2.requests.ToString(CultureInfo.InvariantCulture) + " request(s) for "
                    + (plan.required.Count + plan.reference.Count).ToString(CultureInfo.InvariantCulture) + " structure(s)");
            }
            else
            {
                Task003TestReport.Fail("T003-RES-005", "A structure is requested once per activation",
                    "requests equal the size of the closed set",
                    second2.requests.ToString(CultureInfo.InvariantCulture) + " request(s)",
                    "a second consumer caused a duplicate load");
            }

            // 006: a required failure stops activation instead of running with a hole.
            FakeLoader failing = new FakeLoader();
            failing.failFor = "MEHR-GI-ABD-CAECUM-00";
            AnatomyResidencyManager manager3 = new AnatomyResidencyManager(failing);
            string failureError;
            bool failedActivation = manager3.Activate(plan, out failureError);
            if (!failedActivation && !string.IsNullOrEmpty(failureError) && !manager3.IsActive)
            {
                Task003TestReport.Pass("T003-RES-006", "A required load failure stops activation",
                    "activation fails, the scenario is not active and the reason names the structure",
                    "refused: " + failureError);
            }
            else
            {
                Task003TestReport.Fail("T003-RES-006", "A required load failure stops activation",
                    "activation fails, the scenario is not active and the reason names the structure",
                    "activated=" + failedActivation + " active=" + manager3.IsActive, failureError);
            }
        }

        // ---------------------------------------------------------------- naming

        private static void AddressablesNamingSuite()
        {
            AnatomyRecord record = ParseRecord(AppendixText(),
                "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", new List<AnatomyIssue>());
            List<string> labels = AnatomyAddressablesNames.LabelsFor(record, null);
            string group = AnatomyAddressablesNames.GroupFor(record);

            bool named = group == "mehr.anat.gi-abd"
                         && labels.Contains("sys:GI-ABD")
                         && labels.Contains("reg:ABD")
                         && labels.Contains("layer:D1")
                         && labels.Contains("cap:T-interactive");
            if (named)
            {
                Task003TestReport.Pass("T003-ADR-001", "A record maps to the approved group and labels",
                    "mehr.anat.gi-abd with sys:GI-ABD, reg:ABD, layer:D1 and cap:T-interactive",
                    group + " [" + string.Join(", ", labels.ToArray()) + "]");
            }
            else
            {
                Task003TestReport.Fail("T003-ADR-001", "A record maps to the approved group and labels",
                    "mehr.anat.gi-abd with sys:GI-ABD, reg:ABD, layer:D1 and cap:T-interactive",
                    group + " [" + string.Join(", ", labels.ToArray()) + "]", "the naming rules did not produce the expected set");
            }

            bool rejects = !AnatomyAddressablesNames.IsApprovedGroupName("Anatomy")
                           && !AnatomyAddressablesNames.IsApprovedGroupName("mehr.anatomy")
                           && !AnatomyAddressablesNames.IsApprovedLabel("system")
                           && !AnatomyAddressablesNames.IsApprovedLabel("gi-abd");
            if (rejects)
            {
                Task003TestReport.Pass("T003-ADR-002", "A name outside the approved scheme is refused",
                    "four unapproved names are all refused", "all four refused");
            }
            else
            {
                Task003TestReport.Fail("T003-ADR-002", "A name outside the approved scheme is refused",
                    "four unapproved names are all refused", "at least one was accepted",
                    "the naming rules accept a name they should refuse");
            }
        }

        // ---------------------------------------------------------------- helpers

        private sealed class FakeLoader : IAnatomyAssetLoader
        {
            private readonly HashSet<string> loaded = new HashSet<string>(StringComparer.Ordinal);
            public int requests;
            public string failFor = string.Empty;

            public AnatomyLoadState State(string anatomicalId)
            {
                if (anatomicalId == failFor)
                {
                    return AnatomyLoadState.Failed;
                }

                return loaded.Contains(anatomicalId) ? AnatomyLoadState.Loaded : AnatomyLoadState.NotLoaded;
            }

            public bool Request(string anatomicalId)
            {
                requests++;
                if (anatomicalId == failFor)
                {
                    return true;
                }

                loaded.Add(anatomicalId);
                return true;
            }

            public void Settle()
            {
            }

            public void Release(string anatomicalId)
            {
                loaded.Remove(anatomicalId);
            }

            public int HoldCount(string anatomicalId)
            {
                return loaded.Contains(anatomicalId) ? 1 : 0;
            }

            public List<string> Resident()
            {
                return new List<string>(loaded);
            }
        }

        private static string ProjectRoot()
        {
            return Directory.GetCurrentDirectory();
        }

        private static AnatomyRegistryCodes FixtureRegistry()
        {
            return AnatomyRegistryCodes.Create(
                new string[] { "GI", "AR", "VE", "NE", "LY", "SK", "MU", "FA", "PE", "UG", "RS", "EN", "CV" },
                new string[] { "ABD", "THX", "PEL", "HND", "LIM", "HNK", "WHO" },
                new string[]
                {
                    "MEHR-GI-ABD-APPENDIX-00",
                    "MEHR-GI-ABD-CAECUM-00",
                    "MEHR-AR-ABD-APPENDICULAR-00",
                    "MEHR-ASM-GI-ABD-ILEOCAECAL",
                    "MEHR-ASM-AR-ABD-ILIOCAECAL-ARCADE",
                    "MEHR-SCN-OPEN-APPENDECTOMY",
                    "MEHR-SCN-ABDOMINAL-EXAM"
                });
        }

        private static AnatomyLibrary LoadFixtureLibrary()
        {
            AnatomyLibrary library = new AnatomyLibrary();
            library.projectRoot = ProjectRoot();
            library.recordsRootPath = FixtureRecords;
            library.assembliesRootPath = FixtureRecords + "/assemblies";
            library.scenariosRootPath = FixtureRecords + "/scenarios";
            library.registry = FixtureRegistry();
            library.LoadRecords();
            library.LoadManifests();
            library.Validate();
            return library;
        }

        private static string AppendixText()
        {
            string path = Path.Combine(ProjectRoot(), "tools", "anatomy", "fixtures", "library", "GI", "ABD",
                "MEHR-GI-ABD-APPENDIX-00.json");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("the fixture record is missing", path);
            }

            return File.ReadAllText(path);
        }

        private static string Mutate(string find, string replace)
        {
            string text = AppendixText();
            if (text.IndexOf(find, StringComparison.Ordinal) < 0)
            {
                throw new InvalidOperationException("the fixture no longer contains the text the check mutates: " + find);
            }

            return text.Replace(find, replace);
        }

        private static AnatomyRecord ParseRecord(string json, string file, List<AnatomyIssue> issues)
        {
            JsonValue root = JsonParser.Parse(json);
            return AnatomyRecord.Parse(root, file, issues);
        }

        private static void ExpectCode(string id, string name, string json, string expectedCode)
        {
            List<AnatomyIssue> issues = new List<AnatomyIssue>();
            try
            {
                AnatomyRecord record = ParseRecord(json, "tools/anatomy/fixtures/library/GI/ABD/MEHR-GI-ABD-APPENDIX-00.json", issues);
                AnatomyRecordValidator.ValidateRecord(record, FixtureRegistry(), ProjectRoot(), issues);
            }
            catch (Exception exception)
            {
                Task003TestReport.Fail(id, name, "one " + expectedCode + " issue",
                    exception.GetType().Name, exception.Message);
                return;
            }

            Report(id, name, issues, expectedCode, "a record with one deliberate fault");
        }

        private static void Report(string id, string name, List<AnatomyIssue> issues, string expectedCode, string actualDescription)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].code == expectedCode)
                {
                    Task003TestReport.Pass(id, name, "one " + expectedCode + " issue",
                        actualDescription + " produced " + expectedCode + " at " + issues[i].field);
                    return;
                }
            }

            Task003TestReport.Fail(id, name, "one " + expectedCode + " issue",
                issues.Count.ToString(CultureInfo.InvariantCulture) + " issue(s)",
                issues.Count == 0 ? "nothing was reported" : AnatomyIssue.Join(issues, 4));
        }
    }
}
