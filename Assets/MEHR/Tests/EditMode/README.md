# Edit-mode tests

Reserved for Task 002.

The foundation self-checks run inside the CI editor session
(`Assets/MEHR/Scripts/Editor/SelfChecks.cs`) and need no test framework package, which keeps the
package set of this task minimal. When Task 002 adds production rules that deserve their own
suite, this is where the test assembly goes, and `com.unity.test-framework` gets added to
`Packages/manifest.json` at that point.
