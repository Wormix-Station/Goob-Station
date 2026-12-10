#!/usr/bin/env python3
"""Remove only Gate map groups whose exact entity prototype IDs are absent from this build."""
# This one-shot helper is invoked by the branch cleanup workflow.
from __future__ import annotations

import csv
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
map_path = root / "Resources/Maps/_Goobstation/gate.yml"
audit_path = root / "docs/maps/gate-prototype-audit.csv"

with audit_path.open(encoding="utf-8", newline="") as stream:
    rows = list(csv.DictReader(stream))

missing_entities = {row["id"] for row in rows if row["kind"] == "entity" and row["status"] == "missing"}
other_missing = [row for row in rows if row["status"] == "missing" and row["kind"] != "entity"]
if other_missing:
    raise SystemExit("Refusing automatic cleanup: non-entity missing references require manual review.")
if not missing_entities:
    raise SystemExit("No missing entity prototype groups were reported; refusing an empty cleanup.")

original = map_path.read_text(encoding="utf-8")
sections = re.split(r"(?m)(?=^- proto: )", original)
removed = [part for part in sections if any(part.startswith(f"- proto: {proto_id}\n") for proto_id in missing_entities)]
if len(removed) != len(missing_entities):
    raise SystemExit(f"Expected {len(missing_entities)} missing groups, found {len(removed)}; map left unchanged.")

removed_instances = sum(len(re.findall(r"(?m)^  - uid:", part)) for part in removed)
cleaned = "".join(part for part in sections if not any(part.startswith(f"- proto: {proto_id}\n") for proto_id in missing_entities))
for proto_id in missing_entities:
    if re.search(rf"(?m)^- proto: {re.escape(proto_id)}$", cleaned):
        raise SystemExit(f"Prototype group {proto_id} remains after cleanup.")

map_path.write_text(cleaned, encoding="utf-8", newline="")
removed_report = root / "docs/maps/gate-removed-prototypes.txt"
removed_report.write_text("# Gate map groups removed because their exact entity prototypes are absent from the target build.\\n" + "".join(f"- {proto_id}\\n" for proto_id in sorted(missing_entities)), encoding="utf-8")
print(f"Removed {len(removed)} unsupported entity prototype groups and {removed_instances} placed instances.")
print(f"Remaining map groups: {len(re.findall(r'(?m)^- proto: ', cleaned))}.")
