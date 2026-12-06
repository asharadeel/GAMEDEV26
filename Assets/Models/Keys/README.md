# Keys

The keys that open the locked level portals in the Hub. They follow the style in `MODELS.md` and share one palette texture, `Textures/KeysPalette.png`.

| Model | What it is |
|---|---|
| `Key_Gold` | Gold key, opens Level 2 |
| `Key_Purple` | Purple key, opens Level 3 |

Each one lies flat along X and is 0.72 m long. The `Models/LevelPortal` prefab has a copy of each in its key pedestal (`PlacedKey_Gold`, `PlacedKey_Purple`), and they drop in with the `Animations/Keys/KeyInsert` controller.

They're built by `Models/Cave/_Source/build_cave.py`; see `Models/Cave/README.md` for how to run it.
