# Mobs

Three types, one set per domain. Preview: `_Source/preview.png`.

| | Plains | Sand | What it does |
|---|---|---|---|
| **Grunt** (level 1) | blue goblin with a spiked club | desert goblin with a spear and scarab helmet | chases and clubs |
| **Zombie** (level 2) | spiked balls for hands | mummy with stone blocks for hands | slow, spins its arms round |
| **Tank** (level 3) | mech with a purple helmet | stone golem with an obelisk head | stands still and fires its cannon |

The third domain isn't made yet.

- `PlainsGrunt.prefab`... - the mobs. Root: Box Collider (its size in the game) + `MobAnimator`, the model is the `Model` child
- `Plains_Grunt/`... - the models with their skeletons, pivot between the feet
- `Actions/` - animations only: `Idle`, `Walk`, `Attack`, `Die`, one file per type. Plains and Sand share them because their bones are the same, so a third domain's models can use them too (keep the bone names and places)
- `Materials/`, `Textures/` - one palette per domain (`PlainsMobsPalette`, `SandMobsPalette`), and a `...Glow` material for eyes and cores
- `Spawners/` - the `MobSpawner` prefab

The bosses aren't in here.
