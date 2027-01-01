# Edit-mode tests

Reserved for the first test assembly. Task 002 added no tests and no test package: it is a design
task, and `docs/task-002/04` section 7 defers the anatomy validation job to Task 003.

The foundation self-checks run inside the CI editor session
(`Assets/MEHR/Scripts/Editor/SelfChecks.cs`) and need no test framework package, which keeps the
package set minimal. When the project adds production rules that deserve their own suite, this is
where the test assembly goes, and `com.unity.test-framework` gets added to `Packages/manifest.json`
at that point.
