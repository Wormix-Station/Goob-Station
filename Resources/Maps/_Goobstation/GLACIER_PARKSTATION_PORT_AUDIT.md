# Glacier and ParkStation map port audit

## Scope of this change

This change fixes the serialized entity-block structure in the two format-6 map files. It removes only redundant consecutive empty `entities:` keys. The cleaned map data was taken from the existing `fix/glacier-parkstation-duplicate-entities` branch and applied to the current `master` versions; no map entity records or tile data were intentionally rewritten in this change.

## Structural comparison

| Map | Format | Entity prototype groups | UID records | `entities:` keys before | `entities:` keys after | Redundant keys removed |
|---|---:|---:|---:|---:|---:|---:|
| Glacier | 6 | 1,519 | 18,283 | 3,049 | 1,531 | 1,518 |
| ParkStation | 6 | 1,214 | 16,751 | 2,435 | 1,221 | 1,214 |

The entity prototype-group counts and UID-record counts are unchanged by this structural cleanup. The remaining `entities:` key counts are consistent with one key per serialized entity block plus the map's outer structure.

## Porting decisions already recorded in the map-port PR

- Glacier's unavailable `ClothingNeckCloakMiner` was removed because no verified equivalent was identified.
- Glacier's `SpawnMobMouse` entity was restored/preserved.
- ParkStation's unavailable `VendingMachineMailDrobe` was replaced with `VendingMachineCargoDrobe`.
- Glacier references a surface-outpost map file that is not present in this repository. `CorvaxOutpost` is a distinct station map and was not treated as a drop-in replacement.

## Outstanding audit items

This document does **not** claim that the full prototype-availability or runtime audit is complete.

1. Reconcile the original Glacier source against all 1,519 current entity prototype groups and verify every entity prototype, tile ID, inheritance parent, component dependency, and referenced resource.
2. Reconcile the original ParkStation source against all 1,214 current entity prototype groups and verify every entity prototype, tile ID, inheritance parent, component dependency, and referenced resource.
3. Investigate the 38-record difference previously reported between the original ParkStation source (16,789 UID records) and the converted map (16,751). The current structural cleanup preserves the converted map's 16,751 records; it does not resolve that source reconciliation.
4. Verify the Glacier surface-outpost dependency and decide whether the map should ship without it or whether the exact source dependency can be restored.
5. Run the repository's YAML/schema validation, map prototype audit, renderer/load checks, and build/integration workflows. No passing result is asserted here.

## Validation performed for this change

- Compared the current `master` map files with the cleaned files.
- Confirmed both maps declare format 6.
- Confirmed entity prototype-group counts and UID-record counts are unchanged.
- Confirmed the redundant `entities:` key counts were reduced by 1,518 (Glacier) and 1,214 (ParkStation).

The repository build and in-engine map-load checks have not been run as part of this change.


## Follow-up validation

- Updated both map-level `meta.format` values from 6 to 7. Per-chunk `MapGrid` serialization versions were not rewritten; the repository's existing format-7 map metadata uses chunk version 6, so these are separate version fields.
- Glacier's 62 tilemap names all resolve to current tile prototypes.
- ParkStation had one unavailable tile name, `FloorBedrock`, at tilemap index 14. It was remapped to the current `FloorBasalt` tile prototype defined in `Resources/Prototypes/Tiles/planet.yml`.
- UID integrity check: Glacier has 18,283 unique UID records; ParkStation has 16,751 unique UID records. No duplicate UIDs or unresolved numeric Transform parent references were found.
- Targeted entity checks: `SpawnMobMouse` exists in `Resources/Prototypes/Entities/Markers/Spawners/Mobs/animals.yml`; `VendingMachineCargoDrobe` exists in `Resources/Prototypes/Entities/Structures/Machines/vending_machines.yml`. `VendingMachineMailDrobe` is not present in the current entity prototype file and remains replaced by the verified CargoDrobe prototype.
- ParkStation contains two separate `VendingMachineCargoDrobe` prototype groups; both are valid references to the same current prototype and have been left separate to avoid rewriting entity grouping without a structural need.

## Remaining verification

The complete entity-prototype reconciliation across all 1,518 Glacier groups and 1,213 ParkStation groups is still outstanding. The GitHub code-search index for this repository did not return code matches, and the available repository-file interface does not provide a bulk content export for all prototype YAML files. No claim is made that every entity prototype, component, inheritance parent, or resource has been validated. Build and in-engine map-load checks also remain outstanding.
