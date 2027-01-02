# Edit-mode tests

Reserved for the first test assembly. Task 002 added no tests and no test package: it is a design
task, and `docs/task-002/04` section 7 defers the anatomy validation job to Task 003.

The foundation self-checks run inside the CI editor session
(`Assets/MEHR/Scripts/Editor/SelfChecks.cs`) and need no test framework package, which keeps the
package set minimal. When the project adds production rules that deserve their own suite, this is
where the test assembly goes, and `com.unity.test-framework` gets added to `Packages/manifest.json`
at that point.

## Task 003

Task 003 kept the same architecture. Its assertion suites live in
`Assets/MEHR/Scripts/Editor/Task003/` (`Task003SelfChecks.cs`), they run inside the same CI editor
session, and they write `ci-out/task-003-test-report.json` themselves. There is still no test
framework package and still no asmdef: adding either would change the compilation boundary of the
accepted Task 001 code, and the owner decided against it on 2 January 2027.

This folder stays reserved for the day a suite genuinely needs NUnit.
