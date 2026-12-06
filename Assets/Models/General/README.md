# General models

Reusable models any scene can use. They follow the style in `MODELS.md`. Each model has its own folder with an FBX, and they all share one palette texture, `Textures/GeneralPalette.png`.

| Model | What it is |
|---|---|
| `Stall_Market`, `Stall_Backpack`, `Stall_Blacksmith`, `Stall_Wizard` | Same wooden stall (4 m wide, striped canopy, sign board) with different goods. The blacksmith has a forge, anvil and smith; the wizard stall has a crystal ball, potions and a wizard |
| `Notice_Board` | Board with pinned notes |
| `Bed`, `Rug`, `Nightstand`, `Wardrobe`, `Chest`, `Bookshelf`, `Desk`, `Stool`, `Crates` | Furniture (used in the Hub's bedroom) |
| `Wall_Torch` | Torch for walls, pivot where it touches the wall |

They're built by `Models/Cave/_Source/build_cave.py`; see `Models/Cave/README.md` for how to run it.
