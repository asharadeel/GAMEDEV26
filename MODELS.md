# MODELS.md: how our 3D models should look

Every model in the game should look like it belongs to the same world. Follow this guide when you make a model by hand in Blender or with a script. Reference sets: `Assets/Models/Nature/` (trees, rocks, fences) `Assets/Models/Cave/` (the Hub cave, stalls, bedroom) and `Assets/Models/Islands/` (floating islands). Each set has a `preview.png` showing all its models.

## The style in one line
**Chunky low-poly, flat-shaded, solid colours, no detailed textures.** Shapes are simple and slightly uneven (rocks and leaves are wobbly icospheres, wood is boxes and 5–8 sided cylinders). Nothing is smooth-shaded or photo-real.

## Rules
1. **Low-poly**
   - Small props: 10–300 faces.
   - Furniture and stalls: up to about 1,500.
   - Big pieces (the cave shell, islands): a few thousand.
   - Cylinders use 5–8 sides and spheres are icospheres (subdivision 1–2).
2. **Flat shading.** Keep shading flat in Blender (no Shade Smooth or Auto Smooth). Each face is one solid colour.
3. **Colour from one palette texture, no painted textures.**
   - Every face's UVs sit in the middle of one colour square of the set's palette image. Each set has one palette: `Nature/Textures/NaturePalette.png`, `Cave/Textures/CavePalette.png`, `General/Textures/GeneralPalette.png`, `Shards/Textures/ShardsPalette.png`, `Islands/Textures/IslandsPalette.png`, `Consumables/Textures/ConsumablesPalette.png`, `Ores/Textures/OresPalette.png`, `Player/Textures/PlayerPalette.png`, `Mobs/Textures/PlainsMobsPalette.png` and `SandMobsPalette.png` (one per domain), `Guns/Textures/GunsPalette.png` (guns and bullets), `Weapons/Textures/WeaponsPalette.png` (also for `Armor/`), `Abilities/Textures/AbilitiesPalette.png` (glows, also for the `RayGun/` bolts). Reusable models (furniture, stalls, torches) go in `Models/General`; a set's own folder keeps only what is specific to it.
   - One model uses one material (`Palette`), which is cheap to draw.
   - **Exception, parts the player can recolour** (hair, shirt, coat, glasses): their faces sit on the palette's white and grey squares and they get their own material on the same texture, so the material's colour tints them.
   - Need a new colour? Paint it into a free square of the set's palette image; don't add a second material.
   - Palette texture import settings: Filter Mode **Point**, no mipmaps, no compression.
4. **Colours are saturated but earthy.**
   - Greens: `#5A9A3C`, `#3E7A2E`, `#7DBB4A`.
   - Wood browns: `#6B4A2F`, `#9C6B3F`, `#C49A6C`.
   - Rock greys: `#8A8A85`, `#6A6A66`, `#A8A8A0`.
   - Cave browns: `#7D5C43`, `#84573A`, `#A8744C`, `#5B3B29`.
   - Use bright accents (red cloth, gold, crystals, flame orange) on small parts only.
   - Use two or three shades of the same colour on neighbouring faces or parts to give a hand-made look.
5. **Real size, in metres.** A door is about 2.2 m and a stall is 4 m wide. The player is 1.8 m tall.
6. **Pivot at the bottom centre** so the model sits on the floor at y = 0. Wall props (torches) have their pivot where they touch the wall.
7. **Facing.** The front of a model faces **−Y in Blender**, which becomes **+Z (forward) in Unity**.
8. **Export as FBX** with:
   - Forward −Z, Up Y
   - Apply Unit and **Apply Transform** (bake space transform) on
   - Smoothing: Face
   - No leaf bones
   - Path mode Relative

   Then the model needs no rotation fix in Unity.
   **Models with a skeleton** (the player, mobs): Apply Transform **off**, Apply Scalings **FBX All**, only Mesh and Armature. People stand in a T pose and use Unity's Humanoid rig, so any humanoid animation fits them.
9. **One folder per model**: `Assets/Models/<Set>/<ModelName>/<ModelName>.fbx`. Each set has `Textures/` (its palette), `_Source/` (preview images only) and a `README.md`. Models are plain `.fbx` files: **don't keep `.py` or other scripts in `Assets/Models`**. Scripts used to make a model stay outside the project (temporary), unless Ashar asks for one.
10. **Names** use `PascalCase_With_Underscores` (`Stall_Market`, `Rock_Mossy`, `Tree_Oak`). Name variants `_A`, `_B` or by what differs (`Fence_Rail`, `Fence_Post`).
11. **Colliders** are added in Unity, not in the model. Use a MeshCollider on big static pieces (the cave shell, stalls) and Box or Capsule colliders on small props.
12. **Previews.** When you add models, render a preview (`_Source/preview.png`) so the team can see them without opening Blender.
13. **AI use.** If AI helped make a model or its script, log it in `ignore/ai-declarations/ai-log.md` (not the README table).

## Quick check before you commit a model
- [ ] Does it look like it belongs next to the Nature and Cave previews?
- [ ] Is it flat-shaded with palette colours only, and one material?
- [ ] Is it real size, with the pivot at the bottom centre and the front facing +Z in Unity?
- [ ] Is it in its own folder, with its `.meta` file?
