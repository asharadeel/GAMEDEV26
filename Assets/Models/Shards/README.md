# Shards

The massive level shards: one big crystal cluster per level. They replaced the keys. They follow the style in `MODELS.md` and share one palette texture, `Textures/ShardsPalette.png` (`Materials/ShardsPalette.mat` makes them glow a little).

| Model | What it is |
|---|---|
| `Level_Shard_1` | Green shard, Level 1 (not placed anywhere yet, Level 1's portal is always open) |
| `Level_Shard_2` | Gold shard, opens Level 2 |
| `Level_Shard_3` | Purple shard, opens Level 3 |

Each one is 1.6 m tall with the pivot at the bottom centre. The `Models/LevelPortal` prefab has the Level 2 and 3 ones on its pedestal (`PlacedShard_2`, `PlacedShard_3`), and they drop in with the `Animations/Shards/ShardInsert` controller.

The small yellow pickup that opens the island portals in Scene 1 is a different model, `Islands/Portal_Shard` (prefab `Models/PortalShard`).
