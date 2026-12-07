# General models

Reusable models any scene can use. They follow the style in `MODELS.md`. Each model has its own folder with an FBX, and they all share one palette texture, `Textures/GeneralPalette.png`.

| Model | What it is |
|---|---|
| `Stall_Market`, `Stall_Backpack`, `Stall_Blacksmith`, `Stall_Wizard` | Same wooden stall (4 m wide, striped canopy, sign board) with different goods. The blacksmith has a forge, anvil and smith; the wizard stall has a crystal ball, potions and a wizard |
| `Notice_Board` | Board with pinned notes |
| `Bed`, `Rug`, `Nightstand`, `Wardrobe`, `Chest`, `Bookshelf`, `Desk`, `Stool`, `Crates` | Furniture (used in the Hub's bedroom) |
| `Wall_Torch` | Torch for walls, pivot where it touches the wall |
| `Portal` | Stone arch for a level portal, 6.4 m wide at the step, opening centred 2.75 m up |
| `Portal_Spiral` | Purple spiral disc (radius 1.95) that fills the arch, pivot in its middle so it can spin |
| `Shard_Pedestal` | Stone stand, 1 m tall, a level shard stands on top |
| `Rune_Circle` | Flat ring of runes, 1 unit across, for the selector circle. `SelectorGlow.mat` is its glowing gold material |
| `Door_Exit` | Wooden door in a stone frame (1.7 x 2.7 m) |
| `Portal_Small` | Half-size portal arch for travelling between islands. Opening fits `Portal_Spiral` at scale 0.5 (centre 1.45 m up), 3.6 m wide step |
| `Signpost` | Wooden sign on two posts for a place name (e.g. "Island 1-2"). Blank board 2.0 x 0.75 m, centre 1.75 m up: put the text on its front in Unity |
| `Map_Table` | Table with the map of the levels on it (1.8 x 1.1 m), level markers and a candle. The Hub's Levels entry |

The `Models/LevelPortal` and `Models/ShowUIonApproach` prefabs put these together, with their animations in `Assets/Animations/`.
