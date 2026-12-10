#!/usr/bin/env python3
"""Audit the Gate map against the exact prototype/resource tree in this checkout.

The component scan includes the pinned RobustToolbox submodule when checked out.

Requires PyYAML. Writes a Markdown report and a machine-readable CSV.
Unknown YAML tags are preserved as their underlying scalar/list/mapping value.
"""
from __future__ import annotations

import csv
import hashlib
import re
import sys
from collections import defaultdict
from pathlib import Path
from typing import Any

import yaml


class PrototypeLoader(yaml.SafeLoader):
    pass


def construct_unknown(loader: PrototypeLoader, tag_suffix: str, node: yaml.Node) -> Any:
    if isinstance(node, yaml.ScalarNode):
        return loader.construct_scalar(node)
    if isinstance(node, yaml.SequenceNode):
        return loader.construct_sequence(node, deep=True)
    if isinstance(node, yaml.MappingNode):
        return loader.construct_mapping(node, deep=True)
    return None


PrototypeLoader.add_multi_constructor("", construct_unknown)


def load_yaml(path: Path) -> list[Any]:
    with path.open(encoding="utf-8-sig") as stream:
        return list(yaml.load_all(stream, Loader=PrototypeLoader))


def documents(value: Any):
    if isinstance(value, list):
        yield from value
    elif isinstance(value, dict):
        yield value


def scalar_values(value: Any):
    if isinstance(value, dict):
        for key, child in value.items():
            yield from scalar_values(key)
            yield from scalar_values(child)
    elif isinstance(value, (list, tuple, set)):
        for child in value:
            yield from scalar_values(child)
    elif isinstance(value, str):
        yield value


def as_list(value: Any) -> list[Any]:
    if value is None:
        return []
    return value if isinstance(value, list) else [value]


def prototype_parents(proto: dict[str, Any]) -> list[str]:
    return [str(item) for item in as_list(proto.get("parent")) if item is not None]


def main() -> int:
    root = Path.cwd()
    map_path = root / "Resources/Maps/_Goobstation/gate.yml"
    game_map_path = root / "Resources/Prototypes/_Goobstation/Maps/gate.yml"
    report_path = root / "docs/maps/gate-compatibility.md"
    csv_path = root / "docs/maps/gate-prototype-audit.csv"
    integrated_hash_path = root / "docs/maps/gate-integrated.sha256"

    # RobustToolbox at the pinned submodule commit removed these serialized
    # runtime-only components; their state is now owned by SharedPhysicsSystem.
    # Remove only the two known legacy entries from Gate's map root entity.
    legacy_map_components = ("PhysicsMap", "MovedGrids")
    if map_path.is_file():
        map_text = map_path.read_text(encoding="utf-8-sig")
        for component_name in legacy_map_components:
            legacy_line = f"    - type: {component_name}\\n"
            occurrences = map_text.count(legacy_line)
            if occurrences > 1:
                raise ValueError(f"Unexpected duplicate legacy map component {component_name}: {occurrences}")
            if occurrences == 1:
                map_text = map_text.replace(legacy_line, "", 1)
        map_path.write_text(map_text, encoding="utf-8")
        digest = hashlib.sha256(map_path.read_bytes()).hexdigest()
        integrated_hash_path.write_text(
            f"{digest}  Resources/Maps/_Goobstation/gate.yml\\n",
            encoding="utf-8",
        )

    errors: list[tuple[str, str]] = []
    by_type: dict[str, dict[str, list[tuple[dict[str, Any], str]]]] = defaultdict(lambda: defaultdict(list))

    if not map_path.is_file():
        print(f"ERROR: map file is missing: {map_path}", file=sys.stderr)
        return 2

    try:
        map_docs = load_yaml(map_path)
        map_data = next((doc for doc in map_docs if isinstance(doc, dict) and "entities" in doc), None)
        if map_data is None:
            raise ValueError("no top-level map document with an entities key")
    except Exception as exc:
        print(f"ERROR: cannot parse Gate map YAML: {exc}", file=sys.stderr)
        return 2

    prototype_files = sorted(path for path in (root / "Resources/Prototypes").rglob("*.yml") if path.is_file())
    for path in prototype_files:
        try:
            for doc in load_yaml(path):
                for proto in documents(doc):
                    if not isinstance(proto, dict):
                        continue
                    proto_type = proto.get("type")
                    proto_id = proto.get("id")
                    if isinstance(proto_type, str) and isinstance(proto_id, (str, int)):
                        by_type[proto_type][str(proto_id)].append((proto, path.relative_to(root).as_posix()))
        except Exception as exc:
            errors.append((path.relative_to(root).as_posix(), str(exc).splitlines()[0][:240]))

    all_ids: dict[str, set[str]] = {
        proto_type: set(index.keys()) for proto_type, index in by_type.items()
    }
    entity_ids = all_ids.get("entity", set())
    tile_ids = all_ids.get("tile", set())
    decal_ids = all_ids.get("decal", set())
    job_ids = all_ids.get("job", set())
    parallax_ids = all_ids.get("parallax", set())

    groups = map_data.get("entities") or []
    map_proto_ids = sorted({
        str(group.get("proto"))
        for group in groups
        if isinstance(group, dict) and group.get("proto") not in (None, "")
    })
    entity_instances = sum(
        len(group.get("entities") or [])
        for group in groups
        if isinstance(group, dict) and isinstance(group.get("entities"), list)
    )
    map_component_types: set[str] = set()
    component_missing: set[str] = set()
    map_decal_ids: set[str] = set()
    parallax_refs: set[str] = set()
    map_proto_refs: set[str] = set()
    for group in groups:
        if not isinstance(group, dict):
            continue
        for entity in group.get("entities") or []:
            if not isinstance(entity, dict):
                continue
            for component in entity.get("components") or []:
                if not isinstance(component, dict):
                    continue
                component_type = component.get("type")
                if isinstance(component_type, str):
                    map_component_types.add(component_type)
                if component_type == "DecalGrid":
                    collection = component.get("chunkCollection") or {}
                    for decal_node in collection.get("nodes") or []:
                        if not isinstance(decal_node, dict):
                            continue
                        node = decal_node.get("node") or {}
                        decal_id = node.get("id") if isinstance(node, dict) else None
                        if decal_id is not None:
                            map_decal_ids.add(str(decal_id))
                if component_type == "Parallax":
                    value = component.get("parallax")
                    if isinstance(value, str):
                        parallax_refs.add(value)
                for value in scalar_values(component):
                    if value in entity_ids or value in tile_ids or value in decal_ids:
                        map_proto_refs.add(value)

    tilemap_ids = sorted({str(value) for value in (map_data.get("tilemap") or {}).values()})
    decal_list = sorted(map_decal_ids)

    # Component class names are derived from registered C# component classes.
    component_types_registered: set[str] = set()
    csharp_files = []
    for directory in root.iterdir():
        if directory.is_dir() and (directory.name.startswith("Content.") or directory.name == "RobustToolbox"):
            csharp_files.extend(directory.rglob("*.cs"))
    register_marker = re.compile(r"\[[^\]]*\bRegisterComponent\b[^\]]*\]")
    class_pattern = re.compile(r"\b(?:class|struct|record)\s+([A-Za-z_]\w*)")
    for path in csharp_files:
        try:
            source = path.read_text(encoding="utf-8", errors="replace")
        except OSError:
            continue
        for marker in register_marker.finditer(source):
            # ComponentProtoName may be part of the same attribute list as
            # RegisterComponent (for example [RegisterComponent, ComponentProtoName("ContainerContainer")]).
            marker_text = marker.group(0)
            excerpt = source[marker.end():marker.end() + 1800]
            alias_match = re.search(r'\\bComponentProtoName\\s*\\(\\s*"([^"]+)"\\s*\\)', marker_text)
            if alias_match is None:
                alias_match = re.search(r'\\bComponentProtoName\\s*\\(\\s*"([^"]+)"\\s*\\)', excerpt)
            type_match = re.search(r"typeof\\(\\s*([A-Za-z_]\\w*Component)\\s*\\)", excerpt)
            class_match = class_pattern.search(excerpt)
            class_name = alias_match.group(1) if alias_match else (type_match.group(1) if type_match else (class_match.group(1) if class_match else None))
            if class_name:
                if class_name.endswith("Component"):
                    class_name = class_name[:-9]
                # Match RobustToolbox ComponentFactory.CalculateComponentName.
                for prefix in ("Client", "Server", "Shared"):
                    if class_name.startswith(prefix):
                        class_name = class_name[len(prefix):]
                        break
                component_types_registered.add(class_name)

    # Include components used directly by serialized map entities as well as
    # components inherited from the referenced entity prototypes.
    component_missing.update(map_component_types - component_types_registered)

    # Direct prototype and inheritance checks.
    entity_rows: list[dict[str, str]] = []
    missing_entities: list[str] = []
    duplicate_entities: list[str] = []
    missing_parents: set[str] = set()
    duplicate_parents: set[str] = set()
    parent_edges = 0
    cycles: set[str] = set()
    missing_parent_by_id: dict[str, list[str]] = defaultdict(list)

    for proto_id in map_proto_ids:
        candidates = by_type["entity"].get(proto_id, [])
        status = "present"
        reason = ""
        file_names = ";".join(sorted({entry[1] for entry in candidates}))
        parents: set[str] = set()
        components: set[str] = set()
        if not candidates:
            missing_entities.append(proto_id)
            status = "missing"
            reason = "No type: entity prototype with this exact ID was parsed"
        elif len(candidates) > 1:
            duplicate_entities.append(proto_id)
            status = "ambiguous"
            reason = f"{len(candidates)} entity prototype definitions share this ID"
        else:
            proto = candidates[0][0]
            parents.update(prototype_parents(proto))
            for parent_id in parents:
                parent_edges += 1
                parent_candidates = by_type["entity"].get(parent_id, [])
                if not parent_candidates:
                    missing_parents.add(parent_id)
                    missing_parent_by_id[proto_id].append(parent_id)
                elif len(parent_candidates) > 1:
                    duplicate_parents.add(parent_id)
                    missing_parent_by_id[proto_id].append(f"{parent_id} (ambiguous)")
            for component in proto.get("components") or []:
                if isinstance(component, dict) and isinstance(component.get("type"), str):
                    components.add(component["type"])
            absent_components = components - component_types_registered
            if absent_components:
                component_missing.update(absent_components)
                if status == "present":
                    status = "manual-review"
                reason = "Component registration not located by the C# RegisterComponent scan: " + ", ".join(sorted(absent_components))
            if missing_parent_by_id.get(proto_id):
                status = "incompatible"
                reason = "Missing/ambiguous parent prototype(s): " + ", ".join(missing_parent_by_id[proto_id])

        entity_rows.append({
            "kind": "entity",
            "id": proto_id,
            "status": status,
            "definitions": file_names,
            "parents": ";".join(sorted(parents)),
            "components": ";".join(sorted(components)),
            "reason": reason,
        })

    # Walk all inheritance chains for the station prototypes and detect cycles.
    def visit(proto_id: str, stack: tuple[str, ...], visited: set[str]) -> None:
        if proto_id in stack:
            cycles.update(stack[stack.index(proto_id):])
            return
        if proto_id in visited:
            return
        visited.add(proto_id)
        candidates = by_type["entity"].get(proto_id, [])
        if len(candidates) != 1:
            return
        for parent_id in prototype_parents(candidates[0][0]):
            if parent_id in entity_ids:
                visit(parent_id, stack + (proto_id,), visited)

    for proto_id in map_proto_ids:
        visit(proto_id, (), set())

    # Tile/decal definitions are checked by exact prototype type and ID.
    resource_rows: list[dict[str, str]] = []
    missing_tiles: list[str] = []
    duplicate_tiles: list[str] = []
    for proto_id in tilemap_ids:
        candidates = by_type["tile"].get(proto_id, [])
        status = "present" if len(candidates) == 1 else ("missing" if not candidates else "ambiguous")
        if status == "missing":
            missing_tiles.append(proto_id)
        elif status == "ambiguous":
            duplicate_tiles.append(proto_id)
        resource_rows.append({
            "kind": "tile", "id": proto_id, "status": status,
            "definitions": ";".join(sorted({entry[1] for entry in candidates})),
            "parents": ";".join(sorted(set(p for entry in candidates for p in prototype_parents(entry[0])))),
            "components": "", "reason": "",
        })

    missing_decals: list[str] = []
    duplicate_decals: list[str] = []
    for proto_id in decal_list:
        candidates = by_type["decal"].get(proto_id, [])
        status = "present" if len(candidates) == 1 else ("missing" if not candidates else "ambiguous")
        if status == "missing":
            missing_decals.append(proto_id)
        elif status == "ambiguous":
            duplicate_decals.append(proto_id)
        resource_rows.append({
            "kind": "decal", "id": proto_id, "status": status,
            "definitions": ";".join(sorted({entry[1] for entry in candidates})),
            "parents": ";".join(sorted(set(p for entry in candidates for p in prototype_parents(entry[0])))),
            "components": "", "reason": "",
        })

    # Station job references are a distinct prototype family (not entity prototypes).
    station_jobs: set[str] = set()
    station_proto_ids: set[str] = set()
    emergency_paths: set[str] = set()
    game_map_ids: set[str] = set()
    try:
        for doc in load_yaml(game_map_path):
            for proto in documents(doc):
                if not isinstance(proto, dict):
                    continue
                if proto.get("type") == "gameMap":
                    game_map_ids.add(str(proto.get("id")))
                    for station in (proto.get("stations") or {}).values():
                        if not isinstance(station, dict):
                            continue
                        station_proto = station.get("stationProto")
                        if isinstance(station_proto, str):
                            station_proto_ids.add(station_proto)
                        for component in station.get("components") or []:
                            if not isinstance(component, dict):
                                continue
                            if component.get("type") == "StationJobs":
                                station_jobs.update(str(job) for job in (component.get("availableJobs") or {}).keys())
                            if component.get("type") == "StationEmergencyShuttle":
                                shuttle_path = component.get("emergencyShuttlePath")
                                if isinstance(shuttle_path, str):
                                    emergency_paths.add(shuttle_path)
    except Exception as exc:
        errors.append((game_map_path.relative_to(root).as_posix(), str(exc).splitlines()[0][:240]))

    missing_jobs = sorted(station_jobs - job_ids)
    missing_station_prototypes = sorted(
        proto_id for proto_id in station_proto_ids
        if not any(proto_id in index for index in by_type.values())
    )
    missing_parallaxes = sorted(parallax_refs - parallax_ids)
    missing_shuttles = []
    for shuttle_path in emergency_paths:
        local_path = root / "Resources" / shuttle_path.lstrip("/")
        if not local_path.is_file():
            missing_shuttles.append(shuttle_path)

    # Verify absolute resource-path dependencies referenced by the mapped entity
    # prototypes and their parent definitions where the file path is explicit.
    required_proto_defs: set[tuple[str, str]] = set()
    for proto_id in map_proto_ids:
        required_proto_defs.add(("entity", proto_id))
    for proto_id in list(map_proto_ids):
        candidates = by_type["entity"].get(proto_id, [])
        if len(candidates) == 1:
            pending = list(prototype_parents(candidates[0][0]))
            seen: set[str] = set()
            while pending:
                parent_id = pending.pop()
                if parent_id in seen:
                    continue
                seen.add(parent_id)
                required_proto_defs.add(("entity", parent_id))
                parent_candidates = by_type["entity"].get(parent_id, [])
                if len(parent_candidates) == 1:
                    pending.extend(prototype_parents(parent_candidates[0][0]))

    resource_refs: set[str] = set()
    for proto_type, proto_id in required_proto_defs:
        for proto, _ in by_type.get(proto_type, {}).get(proto_id, []):
            for value in scalar_values(proto):
                if value.startswith(("/Textures/", "/Audio/", "/Maps/", "/Prototypes/", "/Locale/", "/Fonts/")):
                    resource_refs.add(value)

    missing_assets: list[str] = []
    for resource_ref in sorted(resource_refs):
        candidate = root / "Resources" / resource_ref.lstrip("/")
        if candidate.exists():
            continue
        # RSI assets are directories; resource paths may name an RSI directly.
        if candidate.suffix == ".rsi" and (candidate / "meta.json").is_file():
            continue
        missing_assets.append(resource_ref)

    # Exact-ID cross-prototype references seen in the map's serialized components.
    # This records positive links without guessing that arbitrary strings are IDs.
    resolved_map_refs = sorted(map_proto_refs)

    for component_id in sorted(component_missing):
        resource_rows.append({
            "kind": "component", "id": component_id, "status": "manual-review",
            "definitions": "", "parents": "", "components": "",
            "reason": "No matching C# RegisterComponent declaration found by the static scan",
        })
    for job_id in sorted(station_jobs):
        resource_rows.append({
            "kind": "job", "id": job_id,
            "status": "missing" if job_id in missing_jobs else "present",
            "definitions": ";".join(sorted({entry[1] for entry in by_type["job"].get(job_id, [])})),
            "parents": "", "components": "",
            "reason": "No type: job prototype with this exact ID was parsed" if job_id in missing_jobs else "",
        })
    for parallax_id in sorted(parallax_refs):
        resource_rows.append({
            "kind": "parallax", "id": parallax_id,
            "status": "missing" if parallax_id in missing_parallaxes else "present",
            "definitions": ";".join(sorted({entry[1] for entry in by_type["parallax"].get(parallax_id, [])})),
            "parents": "", "components": "",
            "reason": "No type: parallax prototype with this exact ID was parsed" if parallax_id in missing_parallaxes else "",
        })

    csv_path.parent.mkdir(parents=True, exist_ok=True)
    with csv_path.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=[
            "kind", "id", "status", "definitions", "parents", "components", "reason",
        ])
        writer.writeheader()
        writer.writerows(entity_rows)
        writer.writerows(resource_rows)

    found_entities = len(map_proto_ids) - len(missing_entities)
    incompatible_ids = sorted(set(duplicate_entities) | set(cycles) | set(missing_parent_by_id) | set(proto for proto in map_proto_ids if next(row for row in entity_rows if row["id"] == proto)["status"] == "manual-review"))
    missing_dependency_count = len(set(missing_parent_by_id) | cycles)
    parse_files = [name for name, _ in errors]
    map_format = (map_data.get("meta") or {}).get("format", "unknown")

    lines = [
        "# Gate map compatibility audit",
        "",
        f"- Source: `Resources/Maps/_Goobstation/gate.yml` (imported from the supplied Gate map file)",
        f"- Map serialization format: `{map_format}`",
        f"- Prototype resource files scanned: **{len(prototype_files)}**",
        f"- Prototype YAML files with parse errors: **{len(errors)}**",
        "",
        "## Summary",
        "",
        "| Category | Total | Found / valid | Missing | Ambiguous / incompatible |",
        "|---|---:|---:|---:|---:|",
        f"| Entity prototypes referenced by Gate | {len(map_proto_ids)} | {found_entities} | {len(missing_entities)} | {len(incompatible_ids)} |",
        f"| Tile prototypes referenced by Gate | {len(tilemap_ids)} | {len(tilemap_ids) - len(missing_tiles)} | {len(missing_tiles)} | {len(duplicate_tiles)} |",
        f"| Decal prototypes referenced by Gate | {len(decal_list)} | {len(decal_list) - len(missing_decals)} | {len(missing_decals)} | {len(duplicate_decals)} |",
        f"| Component types in Gate map entities | {len(map_component_types)} | {len(map_component_types - component_missing)} | 0 | {len(component_missing)} requiring manual registration review |",
        f"| Entity prototype parent dependencies | {parent_edges} | {parent_edges - len(missing_parents) - len(duplicate_parents)} | {len(missing_parents)} | {len(duplicate_parents) + len(cycles)} ambiguous/cyclic |",
        f"| Station job prototypes | {len(station_jobs)} | {len(station_jobs - set(missing_jobs))} | {len(missing_jobs)} | 0 |",
        "",
        f"- Placed entity instances: **{entity_instances}**.",
        f"- Unique non-empty map entity prototype IDs: **{len(map_proto_ids)}**.",
        f"- Parent edges checked: **{parent_edges}**.",
        f"- Distinct decal IDs in serialized DecalGrid nodes: **{len(decal_list)}**.",
        f"- Resolved prototype IDs encountered as exact references inside serialized map components: **{len(resolved_map_refs)}**.",
        f"- Absolute resource paths inspected in Gate entity prototypes and their parents: **{len(resource_refs)}**; missing: **{len(missing_assets)}**.",
        "",
        "## Missing entity prototype IDs",
        "",
    ]
    lines.extend([f"- `{item}`" for item in missing_entities] or ["- None."])
    lines += ["", "## Ambiguous entity prototype IDs", ""]
    lines.extend([f"- `{item}`" for item in duplicate_entities] or ["- None."])
    lines += ["", "## Incompatible entity prototypes and inheritance", ""]
    incompatibility_lines = []
    for proto_id in sorted(missing_parent_by_id):
        incompatibility_lines.append(f"- `{proto_id}`: missing/ambiguous parent(s): {', '.join(missing_parent_by_id[proto_id])}")
    for proto_id in sorted(cycles):
        incompatibility_lines.append(f"- `{proto_id}`: inheritance cycle detected")
    for row in entity_rows:
        if row["status"] == "manual-review":
            incompatibility_lines.append(f"- `{row['id']}`: {row['reason']}")
    lines.extend(incompatibility_lines or ["- None detected by the automated checks."])
    lines += ["", "## Component types requiring manual registration review", ""]
    lines.extend([f"- `{item}`" for item in sorted(component_missing)] or ["- None."])
    lines += ["", "## Missing resource prototype IDs", ""]
    for title, items in [
        ("Tiles", missing_tiles),
        ("Decals", missing_decals),
        ("Station jobs", missing_jobs),
        ("Parallaxes", missing_parallaxes),
        ("Station prototypes", missing_station_prototypes),
        ("Emergency shuttle maps", missing_shuttles),
        ("Explicitly referenced assets", missing_assets),
    ]:
        lines.append(f"### {title}")
        lines.extend([f"- `{item}`" for item in items] or ["- None."])
        lines.append("")
    lines += [
        "## Manual review / unverified inputs",
        "",
        "- The audit verifies serialized map entity IDs, tile IDs, decal IDs, station job IDs, station prototype IDs, parallax IDs, inheritance parents, and explicit absolute resource paths.",
        "- Component type names are cross-checked against C# `[RegisterComponent]` declarations using RobustToolbox naming rules and `ComponentProtoName` aliases.",
        "- Retired serialized map-root components `PhysicsMap` and `MovedGrids` are removed because the pinned RobustToolbox revision purged them; their runtime state is now managed by `SharedPhysicsSystem`.",
        "- Arbitrary scalar strings are not classified as missing prototype references unless they match a known prototype ID. This avoids treating labels, localization keys, and ordinary text as missing prototypes.",
        "- Map serialization format 6 is retained from the source. The repository currently contains a format-6 emergency shuttle map, but the complete Gate map must still be validated by the engine's map loader in integration testing.",
        f"- YAML parse errors: **{len(errors)}**.",
    ]
    for path, error in errors:
        lines.append(f"  - `{path}`: {error}")
    lines += [
        "",
        "## Audit artifacts",
        "",
        "- Full per-ID inventory: `gate-prototype-audit.csv` (one row for each referenced entity, tile, and decal prototype).",
        "",
    ]
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.write_text("\n".join(lines), encoding="utf-8")

    print(f"Gate audit: {len(map_proto_ids)} entity prototype IDs; {found_entities} present; {len(missing_entities)} missing; {len(incompatible_ids)} incompatible/manual review.")
    print(f"Gate audit: {len(tilemap_ids)} tiles; {len(decal_list)} decals; {entity_instances} placed entities.")
    print(f"Gate audit: {len(missing_jobs)} missing jobs; {len(missing_assets)} missing explicit assets; {len(errors)} YAML parse errors.")
    print(f"Report: {report_path}")
    print(f"CSV: {csv_path}")
    # The report is deliberately generated even when gaps exist: missing IDs and
    # incompatibilities are evidence for the PR, not reasons to discard the audit.
    # A malformed Gate map itself remains a hard failure above.
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
