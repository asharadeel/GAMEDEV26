# Nature props (low-poly)

26 low-poly props. Each model has its own folder containing an FBX. A preview of all of them is in `_Source/preview.png`.

- **Shared texture:** every model uses one palette texture, `Textures/NaturePalette.png` (each face samples one colour cell). Unity finds it through the `Textures` folder. It's set to Filter Mode **Point**, no mipmaps and no compression, so the colours stay crisp.
- **Scale:** metres, real-world size (oak about 4 m tall, bench 1.6 m wide). The pivot is at the bottom centre. Exported Y-up for Unity, so no rotation fix is needed.
- **Ground tiles:** `RockTile_*` are 2 x 2 m and tile seamlessly (snap to 2 m).
- **Fences:** `Fence_Rail` and `Fence_Picket` are 2 m segments with a post at one end. Snap them every 2 m along X, and finish the run with a `Fence_Post`.
- **Editing:** change the model function in `_Source/generate_models.py`, then run:
  `blender -b --python Assets/Models/Nature/_Source/generate_models.py`
  This rebuilds every FBX and the palette.

| Group | Models |
|---|---|
| Trees | Tree_Oak, Tree_Pine, Tree_Birch, Tree_Dead, Tree_Stump, Log |
| Bushes | Bush_Round, Bush_Berry, Bush_Flowering |
| Built | Bench_Wood, Fence_Rail, Fence_Picket, Fence_Post, Campfire |
| Rocks | Rock_Boulder, Rock_Small, Rock_Mossy, Rock_Pebbles, Stepping_Stone |
| Ground tiles | RockTile_Cobble, RockTile_Flagstone, RockTile_Path |
| Plants | Mushroom_Red, Mushroom_Cluster, Grass_Tuft, Flower_Patch |
