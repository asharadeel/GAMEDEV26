# Island models

Floating sky islands for Scene 1 and later levels, with the props that go on them. Real size in metres. Each island is centred on its own origin with the grass top at about y = 0 and the rocky underside hanging down (about 22 m), so it can be placed anywhere. All the models share `Textures/IslandsPalette.png` through `Materials/Palette.mat`. Ponds and lakes also use `Materials/Water.mat`, and the volcano's lava uses `Materials/Lava.mat`, which glows. Preview: `_Source/preview.png`, with close-ups in `_Source/`.

| Model | What it is |
|---|---|
| `Island_1` | Large grass island (radius 36 m): lake, 2 ponds, cabin, cottage and a large house, trees, fence round the edge |
| `Island_2` | Small grass island (18 m): pond, cottage |
| `Island_3` | Medium grass island (28 m): lake, pond, 2 cottages |
| `Island_4` | Medium-small grass island (23 m): 2 ponds, large house |
| `Island_Volcano` | Big volcano island (42 m, cone 24 m tall): glowing lava crater, streams and ring, red rock, dead trees, charred fence with 4 gates. The cone (with its crater and lava streams) is its own object, `Volcano_Cone`, so it can be hidden |
| `Islet_1` ... `Islet_8` | Small grass-only islets (7-11 m), stepping stones between islands |
| `Cloud_A`, `Cloud_B` | Low-poly clouds |
| `Tightrope_12m` | 12 m rope with a stake at each end |
| `Tightropes_World` | All 16 ropes of the Mac world layout in one model (`Rope_Volcano_Island1`, `Rope_Island1_Islet1` ...), in the same place as in `world/all-islands`. Put it at the same position as the islands' layout origin |
| `Tree_Normal_A/B`, `Tree_Big_A/B`, `Tree_Dead_A/B` | Trees (about 5 m, 9 m, and dead ones for the volcano) |
| `Bush_A/B`, `Flower_Red/Yellow/Purple/White`, `Grass_Tuft_A/B` | Small plants |
| `Rock_Grey`, `Rock_Volcanic` | Rocks |
| `Pond`, `Lake` | Water with a sandy bank (radius about 3.5 m and 11 m) |
| `Fence_Rail`, `Fence_Post`, `Fence_Rail_Dark`, `Fence_Post_Dark` | Fence pieces, rails 3 m long (dark = charred, for the volcano) |
| `House_Cottage`, `House_Cabin`, `House_Large` | Houses, door at the front (+Z) |
| `Treasure_Chest` | Wooden chest with gold bands |
| `Portal_Shard` | Small glowing-yellow crystal (about 1 m tall), picked up to open an island portal in Scene 1 |

Each island is several objects inside one FBX (`Island1_Terrain`, `_Water_1`, `_Fences`, `_Houses`, `_Trees`, `_Bushes`, `_Flowers`, `_Grass`), so a collider can go on just the terrain (MeshCollider on `*_Terrain`, see `MODELS.md` rule 11).

The small portal (`General/Portal_Small`, with `General/Portal_Spiral` at scale 0.5) and the name sign (`General/Signpost`) for travelling between islands are in `Models/General`.

## Where they come from
Made in Blender on the Mac and brought in as FBX (one folder per model, flat shading, materials `Palette`, `Water` and `Lava`). When they came in, the lake and pond water was turned to face up (it faced down, so Unity showed the lake bed), and the chest's colours were moved onto the palette so it uses one material like the rest.

The Mac folder also has `unity/IslandWorldFX.cs` (lava flow, smoke, fireflies, drifting clouds done in code). It isn't brought in: motion in this project uses Animator controllers (`AUTOMATIONS.md` rule 10).
