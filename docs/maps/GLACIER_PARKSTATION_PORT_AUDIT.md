# Glacier and ParkStation map port audit

## Scope

This PR normalizes the serialized entity blocks in the Glacier and ParkStation map files, upgrades the map-level format metadata to 7, reconciles the tilemap names, and adds explicit CI loading/rendering of both maps.

The audit report is stored under `docs/maps`, outside `Resources/Maps`. The repository map-schema workflow parses every file under `Resources/Maps` as YAML, so Markdown must not be stored there.

## Structural results

| Map | Format | Entity prototype groups (including root block) | Non-empty entity groups | UID records | Tile names |
|---|---:|---:|---:|---:|---:|
| Glacier | 7 | 1,519 | 1,518 | 18,283 | 62 |
| ParkStation | 7 | 1,214 | 1,213 | 16,751 | 92 |

The two maps contain 2,095 distinct non-empty prototype IDs. ParkStation has one repeated group ID; both occurrences are retained because a repeated group reference is not itself a duplicate entity record.

Both maps have unique UID records and no unresolved numeric Transform parent references. Per-chunk MapGrid serialization versions remain at 6; they are independent of the map-level `meta.format` value.

## Tilemap reconciliation

- All 62 Glacier tile names resolve to current tile prototypes.
- All 92 ParkStation tile names resolve to current tile prototypes.
- ParkStation's unavailable `FloorBedrock` mapping at index 14 was replaced with the existing `FloorBasalt` tile.
- ParkStation's separate `FloorBasaslt` name at index 13 also resolves to a current tile prototype and was retained.

## Targeted prototype decisions

- Glacier's unavailable `ClothingNeckCloakMiner` was removed because no verified equivalent was identified.
- Glacier's `SpawnMobMouse` entity was restored/preserved; the prototype exists in the current entity definitions.
- ParkStation's unavailable `VendingMachineMailDrobe` was replaced with the verified `VendingMachineCargoDrobe` prototype.
- The two ParkStation `VendingMachineCargoDrobe` groups remain separate; both reference the same available entity prototype.

## CI and runtime validation

The map-renderer workflow now explicitly runs against:

- `Resources/Maps/_Goobstation/glacier.yml`
- `Resources/Maps/_Goobstation/parkstation.yml`

The renderer uses the server map loader, initializes the map entities, and paints the grids. This checks map deserialization and the availability of the prototypes/components needed to load and render these maps.

A separate existing RSI validation failure was also corrected: `flashlight.png` existed in the MK58 RSI directory but was absent from `meta.json`; the missing `flashlight` state is now registered.

At the time of this audit revision, CRLF, RGA schema, and RSI checks have passed. Map-schema validation, the Debug build/tests, packaging, and the explicit map-renderer load/render jobs are running on the PR head. Their final results must be checked before merge.

## Remaining source-level items

- The original ParkStation source file previously counted 16,789 UID records, while the converted map contains 16,751. The 38-record difference has not yet been reconciled record-by-record; no missing entities have been fabricated.
- Glacier's referenced surface-outpost dependency is not present as a matching map file in this repository. `CorvaxOutpost` is a distinct station map and has not been substituted as if it were the same dependency.
- CI map-renderer success will establish that these two serialized maps load and render against the current build. It does not replace a manual live-server round-start check.

No Gate map files or prototypes are changed by this PR.
