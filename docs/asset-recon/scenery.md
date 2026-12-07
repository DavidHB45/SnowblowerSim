# Scenery shopping list

Scenery is downloaded or bought, never modeled (machines are the exception: Claude builds those,
see `machines.md`). Four sources:

1. **Quixel Megascans via Fab**: rock, ice, snow-covered plants, pavement, curbs, ground scatter.
   Free on Fab under the Fab Standard License, which allows use in any engine, Unity included.
   Claim assets in the Fab library, download the Unity/FBX + 4k texture export on Dave's machine.
2. **Poly Haven** (CC0): HDRIs for sky and ambient light; asphalt, concrete, brick textures.
3. **ambientCG** (CC0): snow, asphalt, concrete, brick, siding materials.
4. **One or two paid suburban neighborhood packs** (Unity Asset Store or Fab): houses, garages,
   fences, mailboxes, street lamps, parked cars. Pick for real scale and PBR materials over count.

Poly Haven and ambientCG are downloaded by `scripts/fetch-thirdparty.sh` from
`unity/Assets/ThirdParty/manifest.json`. Fab and Asset Store items are downloaded by hand (they need
Dave's account). The cloud container can reach none of these hosts. Everything lands in
`unity/Assets/ThirdParty/<source>/<id>/` and is never edited. Wrappers and material overrides go in
`unity/Assets/Art/`. Record every asset in `LICENSES-AND-ATTRIBUTION.md`.

## What photorealism needs (the bar for every pick)

- **Textures:** 4k minimum, full PBR set: albedo/diffuse, normal (OpenGL or DirectX, noted per
  asset), roughness, AO. Height/displacement if offered. No 1k/2k "preview" sets.
- **No baked lighting:** reject albedo maps with baked shadows/AO and models with baked lightmaps.
  Lighting is real-time (URP) plus an HDRI for sky/ambient.
- **Real scale:** meshes must be in meters at real size (a door is ~2.03 m, a mailbox post ~1.1 m).
  Textures need a known physical tile size (Poly Haven and ambientCG list it); record it in the
  material wrapper.
- **HDRIs:** unclipped, 4k for lighting (8k+ only if used as a visible backdrop). Prefer overcast
  or snowy captures so sky, ambient and snow albedo agree.
- **Licenses:** CC0, the Fab Standard License, or a paid Asset Store/Fab license. CC-BY only with
  the attribution recorded. No NC/ND licenses.

## Sources and exact search terms

### Fab / Megascans (fab.com, filter *Megascans*)
- **Surfaces:** `snow`, `fresh snow`, `packed snow`, `ice`, `asphalt`, `concrete sidewalk`,
  `curb`, `brick pavers`, `frozen ground`.
- **3D assets:** `curb`, `rock`, `boulder`, `snowy rock`.
- **Plants:** `shrub`, `boxwood`, `juniper`, `dead grass`, `bare tree` (winter variants first).

### Poly Haven (polyhaven.com): all CC0
- **HDRIs.** Search `snowy`, `winter`, `overcast`. Browse *Skies > Overcast*.
- **Textures.** Search `snow`, `asphalt`, `concrete`, `pavement`, `brick`, `gravel`.

### ambientCG (ambientcg.com): all CC0
- **Materials** (4K-JPG zip). Search `Snow`, `Asphalt`, `Concrete`, `PavingStones`, `Bricks`,
  `WoodSiding`, `Gravel`.

### Neighborhood packs (Unity Asset Store or Fab, paid)
- Search `suburban`, `american neighborhood`, `residential houses`, `modular house`,
  `town street`. Must ship URP materials (or plain PBR textures), real scale, LODs.
- Need from the pack(s): detached houses with garages, a small strip mall or storefront row,
  fences, mailboxes, street lamps, parked cars and pickups.

## Per route stage

The company's routes grow in five stages; each needs a little more of the city.

| Stage | Surfaces to clear | Scenery needed | Sources |
|---|---|---|---|
| 2–3 driveways | driveways, front walks | 3 houses, lawns, mailboxes, one street | pack houses; Poly Haven `asphalt_snow`, `pavement_03`; ambientCG `Asphalt006`, `Snow006` |
| Cul-de-sac | driveways, sidewalks, bulb | 8–10 houses, parked cars, shrubs | pack; Megascans shrubs and curbs |
| HOA | shared walks, paths, mailbox kiosks, small lot | clubhouse or gate, path lighting | pack; Megascans pavers, plants |
| Commercial lots | parking lots, storefront sidewalks | strip mall, lot lighting, islands, cars | pack storefronts; ambientCG `Bricks038`, `Bricks066` |
| City contracts | streets, municipal lots, airport apron (MB4) | main street, lamps, larger open pavement | pack street kit; Megascans asphalt and curbs |

Sky and lighting for every stage: Poly Haven `snowy_park_01`, `snow_field_puresky`, `winter_sky`
(overcast or snowy captures first). Snow surface reference: ambientCG `Snow005`, `Snow006`, `Snow010A`.

IDs in `code` were checked against the source sites (via web search) on 2026-09-24 and are in
`unity/Assets/ThirdParty/manifest.json`. Fab and pack picks are added to
`LICENSES-AND-ATTRIBUTION.md` when downloaded.
