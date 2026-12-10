# Gate map compatibility audit

- Source: `Resources/Maps/_Goobstation/gate.yml` (imported from the supplied Gate map file)
- Map serialization format: `6`
- Prototype resource files scanned: **4913**
- Prototype YAML files with parse errors: **0**

## Summary

| Category | Total | Found / valid | Missing | Ambiguous / incompatible |
|---|---:|---:|---:|---:|
| Entity prototypes referenced by Gate | 1626 | 1626 | 0 | 0 |
| Tile prototypes referenced by Gate | 86 | 86 | 0 | 0 |
| Decal prototypes referenced by Gate | 274 | 274 | 0 | 0 |
| Component types in Gate map entities | 67 | 67 | 0 | 0 requiring manual registration review |
| Entity prototype parent dependencies | 1779 | 1779 | 0 | 0 ambiguous/cyclic |
| Station job prototypes | 38 | 38 | 0 | 0 |

- Placed entity instances: **33880**.
- Unique non-empty map entity prototype IDs: **1626**.
- Parent edges checked: **1779**.
- Distinct decal IDs in serialized DecalGrid nodes: **274**.
- Resolved prototype IDs encountered as exact references inside serialized map components: **283**.
- Absolute resource paths inspected in Gate entity prototypes and their parents: **241**; missing: **0**.

## Missing entity prototype IDs

- None.

## Ambiguous entity prototype IDs

- None.

## Incompatible entity prototypes and inheritance

- None detected by the automated checks.

## Component types requiring manual registration review

- None.

## Missing resource prototype IDs

### Tiles
- None.

### Decals
- None.

### Station jobs
- None.

### Parallaxes
- None.

### Station prototypes
- None.

### Emergency shuttle maps
- None.

### Explicitly referenced assets
- None.

## Manual review / unverified inputs

- The audit verifies serialized map entity IDs, tile IDs, decal IDs, station job IDs, station prototype IDs, parallax IDs, inheritance parents, and explicit absolute resource paths.
- Component type names are cross-checked against C# `[RegisterComponent]` declarations using RobustToolbox naming rules and `ComponentProtoName` aliases.
- Retired serialized map-root components `PhysicsMap` and `MovedGrids` are removed because the pinned RobustToolbox revision purged them; their runtime state is now managed by `SharedPhysicsSystem`.
- Arbitrary scalar strings are not classified as missing prototype references unless they match a known prototype ID. This avoids treating labels, localization keys, and ordinary text as missing prototypes.
- Map serialization format 6 is retained from the source. The repository currently contains a format-6 emergency shuttle map, but the complete Gate map must still be validated by the engine's map loader in integration testing.
- YAML parse errors: **0**.

## Audit artifacts

- Full per-ID inventory: `gate-prototype-audit.csv` (one row for each referenced entity, tile, and decal prototype).
