#!/usr/bin/env python3
"""The anatomy data gate.

This is the fast, editor-free half of the Task 003 validation. It reads the record tree, the
identifier registry, the object-class manifests and the committed index, and it fails on the
data-level faults that would otherwise cost a twenty minute editor run to discover. It is not a
replacement for the editor checks: the authoritative rules of docs/task-002/03 section 7 run in the
editor session against the same records, and docs/task-003/05 says which rule lives where.

Every check has a stable identifier, states its expected result, states the actual result, and
reports SKIP with a reason when it genuinely cannot run. A skipped check is never reported as PASS.

Usage:
    python3 tools/anatomy/validate_library.py --root . --out ci-out-anatomy
"""

import argparse
import json
import os
import re
import subprocess
import sys

SCHEMA_VERSION = 2
INDEX_SCHEMA_VERSION = 1
RECORD_REQUIRED = [
    "schemaVersion",
    "anatomicalId",
    "revision",
    "names",
    "classification",
    "assets",
    "capability",
    "sources",
    "geometryOrigin",
    "validation",
]
STRUCTURE_ID = re.compile(r"^MEHR-([A-Z]{2})-([A-Z0-9]{3})-([A-Z0-9_]+(?:-[A-Z0-9_]+)*)-([0-9]{2})$")


class Check:
    def __init__(self, check_id, name, expected):
        self.check_id = check_id
        self.name = name
        self.expected = expected
        self.status = "PASS"
        self.actual = ""
        self.failure = ""

    def fail(self, actual, failure):
        self.status = "FAIL"
        self.actual = actual
        self.failure = failure
        return self

    def skip(self, actual, reason):
        self.status = "SKIP"
        self.actual = actual
        self.failure = reason
        return self

    def ok(self, actual):
        self.actual = actual
        return self

    def as_dict(self):
        return {
            "id": self.check_id,
            "name": self.name,
            "status": self.status,
            "expected": self.expected,
            "actual": self.actual,
            "failure": self.failure,
        }


def read_json(path):
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def record_files(root):
    """Structure records: Anatomy/<SYS>/<REG>/<id>.json, exactly three levels below Anatomy."""
    found = []
    base = os.path.join(root, "Anatomy")
    if not os.path.isdir(base):
        return found
    for name in sorted(os.listdir(base)):
        system_dir = os.path.join(base, name)
        if not os.path.isdir(system_dir):
            continue
        for region in sorted(os.listdir(system_dir)):
            region_dir = os.path.join(system_dir, region)
            if not os.path.isdir(region_dir):
                continue
            for entry in sorted(os.listdir(region_dir)):
                if entry.endswith(".json"):
                    found.append((os.path.join(region_dir, entry), name, region))
    return found


def manifest_files(root, folder):
    base = os.path.join(root, "Anatomy", folder)
    if not os.path.isdir(base):
        return []
    return [os.path.join(base, entry) for entry in sorted(os.listdir(base)) if entry.endswith(".json")]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", default=".")
    parser.add_argument("--out", default="ci-out-anatomy")
    arguments = parser.parse_args()
    root = os.path.abspath(arguments.root)
    out = os.path.abspath(arguments.out)
    os.makedirs(out, exist_ok=True)

    checks = []

    # 001: the registry itself.
    registry_path = os.path.join(root, "Anatomy", "identifier-registry.json")
    registry = {}
    check = Check("T003-DATA-001", "Identifier registry readable with codes and reserved identifiers",
                  "a registry with systems, regions, object-class prefixes and a version")
    if not os.path.isfile(registry_path):
        check.fail("missing", "no Anatomy/identifier-registry.json")
    else:
        try:
            registry = read_json(registry_path)
            systems = [entry["code"] for entry in registry.get("systems", [])]
            regions = [entry["code"] for entry in registry.get("regions", [])]
            prefixes = [entry["code"] for entry in registry.get("objectClassPrefixes", [])]
            reserved = [entry["identifier"] for entry in registry.get("reserved", [])]
            version = registry.get("registryVersion", "")
            if not systems or not regions or not prefixes or not version:
                check.fail(
                    "systems=%d regions=%d prefixes=%d version=%r" % (len(systems), len(regions), len(prefixes), version),
                    "the registry is missing a required section",
                )
            else:
                check.ok("version %s: %d systems, %d regions, %d prefixes, %d reserved identifiers"
                         % (version, len(systems), len(regions), len(prefixes), len(reserved)))
        except Exception as error:  # noqa: BLE001 - the message is the evidence
            check.fail("unreadable", "%s: %s" % (type(error).__name__, error))
    checks.append(check)
    systems = set(entry.get("code", "") for entry in registry.get("systems", []))
    regions = set(entry.get("code", "") for entry in registry.get("regions", []))
    reserved = set(entry.get("identifier", "") for entry in registry.get("reserved", []))

    files = record_files(root)

    # 002: every record parses.
    records = {}
    broken = []
    for path, _system, _region in files:
        relative = os.path.relpath(path, root).replace(os.sep, "/")
        try:
            records[relative] = read_json(path)
        except Exception as error:  # noqa: BLE001
            broken.append("%s: %s" % (relative, error))
    check = Check("T003-DATA-002", "Every record file is valid JSON", "%d record(s) parse" % len(files))
    if broken:
        check.fail("%d unreadable" % len(broken), "; ".join(broken[:5]))
    else:
        check.ok("%d record(s) parse" % len(files))
    checks.append(check)

    # 003 and 004: file name and folder agree with the identifier.
    name_mismatch = []
    path_mismatch = []
    for path, system, region in files:
        relative = os.path.relpath(path, root).replace(os.sep, "/")
        record = records.get(relative)
        if record is None:
            continue
        identifier = record.get("anatomicalId", "")
        stem = os.path.basename(path)[:-5]
        if identifier != stem:
            name_mismatch.append("%s declares %s" % (relative, identifier))
        match = STRUCTURE_ID.match(identifier or "")
        if not match:
            path_mismatch.append("%s: %r does not match the identifier grammar" % (relative, identifier))
            continue
        if match.group(1) != system or match.group(2) != region:
            path_mismatch.append("%s sits under %s/%s but declares %s/%s"
                                 % (relative, system, region, match.group(1), match.group(2)))

    check = Check("T003-DATA-003", "Record file name equals its anatomicalId",
                  "every file is named after the identifier it declares")
    check.ok("no mismatch") if not name_mismatch else check.fail("%d mismatch(es)" % len(name_mismatch),
                                                                 "; ".join(name_mismatch[:5]))
    checks.append(check)

    check = Check("T003-DATA-004", "Record folder agrees with the identifier's system and region",
                  "every record sits at Anatomy/<SYS>/<REG>/ matching its identifier")
    check.ok("no mismatch") if not path_mismatch else check.fail("%d mismatch(es)" % len(path_mismatch),
                                                                 "; ".join(path_mismatch[:5]))
    checks.append(check)

    # 005: identity comes from the registry, not from being used.
    unregistered = []
    for relative, record in records.items():
        identifier = record.get("anatomicalId", "")
        if identifier and identifier not in reserved:
            unregistered.append("%s: %s" % (relative, identifier))
    check = Check("T003-DATA-005", "Every record identifier is reserved in the registry",
                  "no record uses an identifier the registry does not hold")
    check.ok("all %d record(s) reserved" % len(records)) if not unregistered else check.fail(
        "%d unregistered" % len(unregistered), "; ".join(unregistered[:5]))
    checks.append(check)

    # 006: schema version and the mandatory members.
    structural = []
    for relative, record in records.items():
        if record.get("schemaVersion") != SCHEMA_VERSION:
            structural.append("%s: schemaVersion %r" % (relative, record.get("schemaVersion")))
            continue
        for member in RECORD_REQUIRED:
            if member not in record:
                structural.append("%s: missing %s" % (relative, member))
        classification = record.get("classification") or {}
        for member in ("system", "region", "category", "depthLayer"):
            if member not in classification:
                structural.append("%s: missing classification.%s" % (relative, member))
        if classification.get("system") and classification.get("system") not in systems:
            structural.append("%s: classification.system %r is not a registry system code"
                              % (relative, classification.get("system")))
        if classification.get("region") and classification.get("region") not in regions:
            structural.append("%s: classification.region %r is not a registry region code"
                              % (relative, classification.get("region")))
    check = Check("T003-DATA-006", "Every record declares schema version 2 and the mandatory members",
                  "no record is missing a mandatory member or uses an undefined code")
    check.ok("no structural fault") if not structural else check.fail("%d fault(s)" % len(structural),
                                                                      "; ".join(structural[:5]))
    checks.append(check)

    # 007: a fixture never enters the production tree.
    examples = [relative for relative, record in records.items() if record.get("exampleOnly") is True]
    check = Check("T003-DATA-007", "No example record sits in the production record tree",
                  "no record under Anatomy/ sets exampleOnly")
    check.ok("none") if not examples else check.fail("%d example record(s)" % len(examples), "; ".join(examples[:5]))
    checks.append(check)

    # 008: the committed index matches the records.
    index_path = os.path.join(root, "Anatomy", "index.json")
    check = Check("T003-DATA-008", "Anatomy/index.json lists exactly the records that exist",
                  "the index and the record tree agree on identifier and revision")
    if not os.path.isfile(index_path):
        check.fail("missing", "Anatomy/index.json does not exist")
    else:
        try:
            index = read_json(index_path)
            listed = {}
            for entry in index.get("records", []):
                listed[entry.get("anatomicalId", "")] = entry.get("revision", "")
            actual = {}
            for relative, record in records.items():
                actual[record.get("anatomicalId", "")] = record.get("revision", "")
            missing = sorted(set(actual) - set(listed))
            extra = sorted(set(listed) - set(actual))
            differing = sorted(identifier for identifier in set(actual) & set(listed)
                               if actual[identifier] != listed[identifier])
            problems = []
            if index.get("schemaVersion") != INDEX_SCHEMA_VERSION:
                problems.append("index schemaVersion %r" % (index.get("schemaVersion"),))
            if index.get("recordCount") != len(records):
                problems.append("recordCount %r against %d record(s)" % (index.get("recordCount"), len(records)))
            if missing:
                problems.append("missing from the index: %s" % ", ".join(missing))
            if extra:
                problems.append("in the index but not on disk: %s" % ", ".join(extra))
            if differing:
                problems.append("revision differs for: %s" % ", ".join(differing))
            if problems:
                check.fail("stale", "; ".join(problems))
            else:
                check.ok("%d record(s) agree with the index" % len(records))
        except Exception as error:  # noqa: BLE001
            check.fail("unreadable", "%s: %s" % (type(error).__name__, error))
    checks.append(check)

    # 009 and 010: the object-class manifests.
    manifests = {}
    for folder in ("assemblies", "scenarios"):
        for path in manifest_files(root, folder):
            relative = os.path.relpath(path, root).replace(os.sep, "/")
            try:
                manifests[relative] = read_json(path)
            except Exception as error:  # noqa: BLE001
                manifests[relative] = {"__error__": str(error)}
    check = Check("T003-DATA-009", "Every object-class manifest parses and declares an id",
                  "each manifest in Anatomy/assemblies and Anatomy/scenarios has an id")
    problems = []
    for relative, manifest in manifests.items():
        if "__error__" in manifest:
            problems.append("%s: %s" % (relative, manifest["__error__"]))
        elif not manifest.get("id"):
            problems.append("%s: no id" % relative)
    check.ok("%d manifest(s)" % len(manifests)) if not problems else check.fail(
        "%d fault(s)" % len(problems), "; ".join(problems[:5]))
    checks.append(check)

    known = set(record.get("anatomicalId", "") for record in records.values())
    known.update(manifest.get("id", "") for manifest in manifests.values())
    unresolved = []
    for relative, manifest in manifests.items():
        if "__error__" in manifest:
            continue
        for member in ("structures", "requires", "optional", "required", "reference"):
            for identifier in manifest.get(member, []) or []:
                if identifier not in known:
                    unresolved.append("%s: %s in %s" % (relative, identifier, member))
    check = Check("T003-DATA-010", "Every manifest member resolves",
                  "no manifest names a structure, assembly or scenario that does not exist")
    check.ok("all members resolve") if not unresolved else check.fail(
        "%d unresolved" % len(unresolved), "; ".join(unresolved[:5]))
    checks.append(check)

    # 011: built output must never be tracked.
    check = Check("T003-DATA-011", "No Addressables build output is committed",
                  "no tracked file under Assets/StreamingAssets/aa or ServerData")
    try:
        tracked = subprocess.run(["git", "-C", root, "ls-files"], capture_output=True, text=True, check=True).stdout
        offenders = [line for line in tracked.splitlines()
                     if line.startswith("Assets/StreamingAssets/aa") or line.startswith("ServerData/")]
        if offenders:
            check.fail("%d tracked file(s)" % len(offenders), "; ".join(offenders[:5]))
        else:
            check.ok("none tracked")
    except Exception as error:  # noqa: BLE001
        check.skip("git unavailable", "could not list tracked files: %s" % error)
    checks.append(check)

    failures = [check for check in checks if check.status == "FAIL"]
    skipped = [check for check in checks if check.status == "SKIP"]
    passed = [check for check in checks if check.status == "PASS"]

    report = {
        "task": "TASK 003",
        "stage": "anatomy data gate",
        "generatedAtUtc": __import__("datetime").datetime.utcnow().strftime("%Y-%m-%dT%H:%M:%SZ"),
        "root": root,
        "recordCount": len(records),
        "manifestCount": len(manifests),
        "totals": {"pass": len(passed), "fail": len(failures), "skip": len(skipped)},
        "checks": [check.as_dict() for check in checks],
    }

    with open(os.path.join(out, "anatomy-report.json"), "w", encoding="utf-8") as handle:
        json.dump(report, handle, indent=2, sort_keys=False)
        handle.write("\n")

    lines = []
    lines.append("# Anatomy data gate")
    lines.append("")
    lines.append("- Records: %d" % len(records))
    lines.append("- Manifests: %d" % len(manifests))
    lines.append("- Result: %d PASS, %d FAIL, %d SKIP" % (len(passed), len(failures), len(skipped)))
    lines.append("")
    lines.append("| Check | Status | Expected | Actual |")
    lines.append("| --- | --- | --- | --- |")
    for check in checks:
        lines.append("| %s %s | %s | %s | %s |" % (check.check_id, check.name, check.status,
                                                   check.expected, check.actual))
    if failures:
        lines.append("")
        lines.append("## Failures")
        for check in failures:
            lines.append("- %s: %s" % (check.check_id, check.failure))
    with open(os.path.join(out, "anatomy-report.md"), "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")

    print("\n".join(lines))
    if failures:
        print("\nanatomy data gate failed: %d check(s)" % len(failures), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
