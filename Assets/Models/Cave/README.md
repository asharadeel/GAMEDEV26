# Hub cave models

Only what the Hub's cave needs. Reusable models it uses (stalls, furniture, wall torch) are in `Models/General`. They follow the style in `MODELS.md` and share one palette texture, `Textures/CavePalette.png` (its first 31 colours match Nature's palette). They're placed in the Hub under `Structure/HubCave`.

## Layout
- **Head chamber (top):** three narrow pathways, one per level portal (Level 1, 2, 3). Each leaves the chamber through a doorway, runs on past its portal, then bends away (`BENDS`) and fades to black, so you never see where it ends.
- **Middle chamber:** Shop, Inventory and the Welcome stall on the left, Blacksmith and Skill Tree on the right.
- **Bedroom (bottom):** a round room of its own at the end of a narrow corridor, with the bed, furniture and the exit door.

## Models
| Model | What it is |
|---|---|
| `Cave_Shell` | `Floor` plus `Walls` (an empty holding `Wall_00`, `Wall_01` and so on, so `WallHider` can hide each piece). Walls about 11 m high that lean in at the top (less in the narrow pathways), coloured rock layers, outer rock slope |
| `Stalagmites`, `Crystals`, `Cave_Rocks` | Cave decor |

## Changing them
Edit `_Source/build_cave.py`, then run this from the project root (Blender 4.2):

`blender -b --python Assets/Models/Cave/_Source/build_cave.py`

It rebuilds these models, the `Models/General` ones (including the portal, key pedestal, rune circle and exit door), the `Models/Keys` keys and all three palettes, and the Hub picks up the changes. Where to make each change:
- **Main cave's shape:** `CIRCLES`.
- **Pathways and portal spot:** `PATHS` (straight part), `BENDS` (where each one turns and carries on), `PORTAL_IN`, `DARK_FROM`/`DARK_TO`.
- **Corridor and bedroom:** `CORRIDOR`, `BEDROOM`.
- **Wall height and lean:** `WALL_H` and `Wall`.

If you change the shape, move the portals, exit and bedroom furniture in the Hub to match.
