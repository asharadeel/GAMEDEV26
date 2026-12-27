# PROJECT_NOTES.MD

This is an AI-written document, kept up to date as the project changes so we can all understand each other's changes. Rules for how things should be built are in `AUTOMATIONS.md`.

# Folder Structure
All project content lives in `Assets/`:

- `Data/` - game data assets (ScriptableObjects)
  - `Consumables/Food/` - `Beans`, `Bread`, `Meat`, `Steak`
  - `Mobs/` - mob profiles: `Plains Grunt`, `Plains Zombie`, `Plains Tank` and the same three for `Sand` (Grunt, Zombie, Tank = level 1, 2, 3), plus `Boss` and `SandWraith`. The third domain's mobs aren't made yet
  - `Consumables/Drinks/` - `WaterBottle`, `Soda`, `Milk`, `Juice`
  - `Weapons/Shooters/` - `EM Raygun`, `AK67`, `Deathmachine`
    - `Lazers/` - `Lazer`, `UV Lazer`, `Gamme Lazer` (the EM Raygun's lazer bar: starting lazer, then 2 upgrades)
    - `Bullets/` - `Brass Round`, `Red Tip Round`, `Blue Tip Round` (AK67) and `Iron Slug`, `Toxic Slug`, `Death Slug` (Deathmachine). `LazerData` assets with `Bullet` ticked
  - `Weapons/Melee/` - `Punch`, `Kick`, `Bat`
  - `Abilities/` - `Fire`, `Ice`, `Lightning` (each holds its skill tree branch)
- `Images/Look/` - pictures for the Customise menu tiles (256x256): `Hair` and `Coat` are white and take the option's colour, `Head` goes behind the hair, one per pair of glasses and backpack. `CustomisePreview` is the Render Texture the professor in the menu is filmed into
- `Images/` - `icon` pictures of every item (512x512, see-through background), one folder per type: `Consumables/`, `Ores/`, `Abilities/`, `Lazers/`, `Bullets/`, `Weapons/` (guns and melee), `Armor/`. File name = the item asset's name. Each one is set as `icon` on its item, the shop and inventory cards show it
- `Images/UI/` - the look of every menu: `Panel` (white rounded box, sliced, tinted by the Image's colour) and `Backdrop` (dark purple low-poly background, 1920x1080)
- Game UI: fonts and colours are in UI POLICY rules 5 and 5b in `AUTOMATIONS.md` (names over things in the world still use the built-in font, LegacyRuntime), floor rings are drawn with a LineRenderer, the aim arrow and door prompt use Unity's built-in UI sprites (the brief allows Unity basic assets only)
- `Materials/Palette/` - ready-to-use materials: `Colours` (23 flat colours), `Metals`, `Glow` (emissive), `Glass` (see-through), `Surfaces` (wood, stone, brick, ice, lava...)
- `Materials/` - materials for scene objects. `Level/` has the level materials (Floor, Grass, Path, SpawnPad, TreeTrunk, TreeLeaves, Door, HexFloor, HexWall). Others: (`Baseplate`, `Bullet`, `Gamme Lazer`, `MapWalls`, `Player`, `UV Lazer`, `Wall`)
- `Animations/` - Animation clips and Animator Controllers (anything that moves on its own uses these, not a script):
  - `Selector/` - `Selector.controller` on the `ShowUIonApproach` root: `Idle` (slow spin, dim glow) and `Active` (faster spin, pulse, bright glow), switched by the `Active` bool that `RadiusUI` sets. A second layer, `Name`, makes the floating name glow gold and grow a little (`Name_Normal` / `Name_Hover`) while the `Hovered` bool is on
  - `UI/` - `HoverInfo.controller` on `UI/HoverInfoPanel`: `Show` slides and fades the panel in each time it's shown. `GeneralButton.controller` on every `UI/Buttons/` template: the Button's Animation transition plays `Normal`, `Highlighted` (grows to 1.05x, `Face/Overlay` lightens), `Pressed` (shrinks to 0.95x, overlay darkens), `Selected` and `Disabled` (faded to 45%). It only touches scale and the overlay, so each template keeps its own colour. Because it sets the scale, resize a button with Width/Height, not Scale. `TabButton` is the same controller with `TabButton_Open` as its disabled clip: the open tab turns gold instead of fading
  - `Customise/` - `CustomiseStage.controller` on the Hub's `CustomiseStage`: `Front`, `Face` and `Back` (where the camera is and how the professor is turned), picked by the `View` int (0, 1, 2) that `CustomiseUI` sets
  - `Portal/` - `LevelPortal.controller` on the `LevelPortal` root: `Open` (spiral spins 70 deg/s and pulses, bright glow) and `Locked` (dead: the spiral is black and doesn't turn, no glow), switched by the `Locked` bool that `PortalSlot` sets, and `Completed` (white: the same spin and pulse with the `Materials/PortalSpiralWhite` material on the spiral and a white glow), switched by the `Completed` bool that `HubPortal` sets while its level is finished. Level 1 has no slot, so it stays `Open`
  - `Shards/` - `ShardInsert.controller` on `PlacedShard_2` / `PlacedShard_3` (it moves their `Model` child): `Placed` (turns slowly) and `Insert` (drops onto the pedestal spinning), played by the `Insert` trigger when the level shard is placed
  - `Player/` - `Player.controller` on `Player_Model`. Base layer: a blend tree of idle, walk, run and sprint in 8 directions (`MoveX` / `MoveZ` in m/s) plus jump and fall (`Grounded`, `Rising`). `Upper Body` layer (`Player_Upper_Body.mask`): fists up (`Guard`), `Punch`, `Swing`, `Cast`, so you can attack while running. `Kick` layer (`Player_Kick.mask`). The parameters are set by `PlayerModel`
  - `Mobs/` - `Grunt`, `Zombie` and `Tank` controllers, shared by both domains: `Idle`, `Walk` (`Walking`, `WalkRate`), `Attack` and `Die` triggers, set by `MobAnimator`. The clips are in `Models/Mobs/Actions/`
  - `Guns/` - `AK67` and `Deathmachine` controllers: `Idle`, `Equip`, `PutAway`, `Fire`, `Reload` (1 second long, `ReloadRate` stretches it to the gun's reload time) and, on its own layer, the Deathmachine's `Spin` (barrels only, `SpinRate` turns a second). Played by `GunView`. The clips are in `Models/Guns/Actions/`
  - `Effects/` - one clip + controller per effect prefab: `Glow_Food`, `Glow_Ore`, `Release_Glow`, `Fireball_Explosion`, `Lightning_Strike`, `Fireball_Fly`, `Frost_Nova`, `Lightning_Arc` and `Lazer_Spin` (all three lazers)
- `Models/` - 3D models and prefabs
  - `ShowUIonApproach` - drop next to anything (e.g. a sign) and set its `UI`: opens that UI when the player walks close or clicks it. A glowing gold rune circle on the floor (`General/Rune_Circle` with `SelectorGlow.mat`, plus a `Glow` light) brightens when the player is near or the mouse is over it (`Animations/Selector`; the mesh is the `RuneCircle/Runes` child so the animator can spin it while `RadiusUI` sizes `RuneCircle`), and `NameLabel` (world canvas, `FaceCamera`, no border) shows its `Hover Text` in capitals, glowing while hovered. Move `NameLabel` on a copy to put the name above the stall. Every stall and portal uses it, so change the prefab to change them all
  - `LevelPortal` - a Hub level portal: stone arch (`General/Portal`), spinning purple spiral (`General/Portal_Spiral`), purple `Glow` light (both animated by `Animations/Portal/LevelPortal.controller` on the root), `Label`, a `ShowUIonApproach` 3.5 in front, `HubPortal` + trigger collider on the root. Locked portals turn on `ShardPedestal` (`General/Shard_Pedestal` + `PortalSlot`, with `PlacedShard_2` / `PlacedShard_3`, the massive level shards, shown once the shard is placed, each with `ShardInsert.controller`).
  - `PortalShard` - the small yellow Portal Shard pickup (`PortalShard.cs`, `Animator`, `Model`, `Glow` light). Drop one in, set its `Portal Animator`, `Approach` and `Portal Name`. Scene 1's four shards are copies of it Level1/2/3Portal in the Hub are copies of it
  - `Nature/` - 26 low-poly props as FBX, one folder each: trees (Oak, Pine, Birch, Dead, Stump, Log), bushes (Round, Berry, Flowering), Bench_Wood, fences (Rail, Picket, Post), rocks (Boulder, Small, Mossy, Pebbles, Stepping_Stone), 2x2 ground tiles (`RockTile_Cobble`, `_Flagstone`, `_Path`, tile seamlessly every 2), mushrooms, Grass_Tuft, Flower_Patch, Campfire. Real size in metres, pivot at the bottom centre. All share one palette texture, `Nature/Textures/NaturePalette.png` (set Filter Mode to Point). Fence segments are 2 long with a post at one end, finish a run with `Fence_Post`. Preview of all of them in `Nature/_Source/preview.png`, details in `Nature/README.md`
  - `Cave/` - only what the Hub cave needs, shared `Textures/CavePalette.png`: `Cave_Shell` (floor + `Walls/Wall_00...` pieces) and cave decor (`Stalagmites`, `Crystals`, `Cave_Rocks`). Details in `Cave/README.md`
  - `General/` - reusable models, one folder each, shared `Textures/GeneralPalette.png`: stalls (`Stall_Market`, `Stall_Backpack`, `Stall_Blacksmith`, `Stall_Wizard`, `Notice_Board`), furniture (`Bed`, `Rug`, `Nightstand`, `Wardrobe`, `Chest`, `Bookshelf`, `Desk`, `Stool`, `Crates`), `Wall_Torch`, the level portal parts (`Portal`, `Portal_Spiral`, `Shard_Pedestal`), `Map_Table` (the Levels entry), `Portal_Small` (half-size arch for island-to-island portals, use `Portal_Spiral` at scale 0.5 centred 1.45 m up), `Signpost` (blank wooden name sign, e.g. "Island 2"), `Rune_Circle` (the selector circle, with `SelectorGlow.mat`) and `Door_Exit`. Details in `General/README.md`
  - `Islands/` - floating sky islands and their props, shared `Textures/IslandsPalette.png` (plus `Water.mat` and the glowing `Lava.mat`): `Island_1`...`Island_4`, `Island_Volcano`, `Islet_1`...`Islet_8`, clouds, tightrope, trees, bushes, flowers, grass, rocks, `Pond`, `Lake`, fences, 3 houses, `Treasure_Chest`. Made on the Mac and brought in as FBX. Details in `Islands/README.md`
  - `Shards/` - the massive level shards (1.6 m crystal clusters), shared `Textures/ShardsPalette.png` and a glowing `Materials/ShardsPalette.mat`: `Level_Shard_1` (green), `Level_Shard_2` (gold, opens Level 2), `Level_Shard_3` (purple, opens Level 3). They replaced the keys. Level 1's isn't placed anywhere yet (its portal is always open)
  - `RayGun/` - `Lazer` (red), `UV Lazer` (purple, twisted), `Gamme Lazer` (blue dart): the shot prefabs, each holds its `_Bolt` model (`Lazer_Bolt`...) that spins as it flies. Set as `model` on each lazer asset. The raygun itself has no model file, `RaygunView` builds it
  - `Guns/` - guns with a model: `AK67` and `Deathmachine` prefabs (`GunView`, flash, sparks, casings, smoke), and `Bullets/` with the six bullet prefabs and the `Casing` that flies out. See its `README.md`
  - `Player/` - the professor: `Player_Model` prefab (under the Player in every scene), the rigged model, its attack animations and the materials that change colour. Details in `Player/README.md`
  - `Mobs/` - mob prefabs `PlainsGrunt`, `PlainsZombie`, `PlainsTank`, `SandGrunt`, `SandZombie`, `SandTank`, their rigged models and animations. Details in `Mobs/README.md`
  - `Consumables/` - what dropped food/drink looks like, low-poly `.fbx` models in their own folders: `Beans`, `Soda`, `WaterBottle` (each inside a prefab of the same name), `Bread`, `Milk`, `Juice`, `Meat`, `Steak` (one `ConsumablesPalette` material, see `MODELS.md`). Set as `model` on each consumable asset
  - `Ores/` - dropped ores, rocks with chunks in them: `StoneOre`, `IronOre` (orange lumps), `SteelOre` (blue crystals) prefabs holding `Stone_Ore`, `Iron_Ore`, `Steel_Ore`. Set as `model` on each ore asset
  - `Weapons/` - `Bat`, `Boxing_Glove` (Punch), `Boot` (Kick), and `Armor/` - `Stone_Armor`, `Iron_Armor`, `Steel_Armor`. Set as `model` on their assets for the store later, nothing shows them in the game yet
  - `Effects/` - effect prefabs (animation, particles and light all on the prefab): `Glow_Food` (green) and `Glow_Ore` (purple) under drops, `Release_Glow` (red, round the player on every shot and ability), `Fireball_Explosion`, `Lightning_Strike`. Materials in `Materials/Effects/`, `SoftGlow` and `Ring` images in `Textures/Effects/`
    - `Spawners/` - `MobSpawner` prefab
  - `Abilities/` - `Fireball` (flames and embers trail behind it), `FrostNova` (ice spikes pop up, 1 m radius, scaled to the ability's), `LightningBolt` (the arc between mobs, 1 m long, stretched to fit). Set as `model` on each ability asset; their models are in `Fire_Ball`, `Frost_Nova`, `Lightning_Arc`, `Lightning_Strike`
  - `Tutorial/` - copies of the `Scene1/` prefabs used by the `Tutorial` scene, so the two scenes can change separately
  - `Scene1/` - Scene 1 scenery: `Tree`, `Bush`, `StreetLight` (iron base 1.4 high, pole, glowing sphere bulb with a point light, always on, light set to Important so it's always drawn), `Lamp` (small glowing yellow cube with a yellow point light, intensity 2.5, range 20, always on), `WallBlocks` (a pair of 25x25 wall blocks side by side: `TallBlock` 50 high in `MapWalls` brown, `ShortBlock` 37.5 high in the darker `MapWallsDark`)
- `Resources/` - `ItemDatabase.asset`, the list of every item in the game
- `Textures/Level3/` - Level 3's tiling textures (sand, sandstone bricks, flagstones, wood planks, rug, sand swirl), `Materials/Level3/` - the materials using them (all `L3_...`)
- `Scenes/` - all game scenes (`Hub`, `Main Menu`, `Scene 1 Plains`, `Scene 2 Desert`, `Tutorial`)
- `Scripts/` - all C# code
  - `Achievements/` - achievement list, progress tracking, panel and popup
  - `Editor/` - editor-only tools (not part of the game)
  - `Generic/` - small reusable scripts that can go on any object
  - `Hub/` - scripts only used in the Hub
  - `Level3/` - scripts only used in Level 3 (the desert)
  - `Items/` - item base class, consumables, item database
  - `Loot/` - mob drops, pickups and floating text
  - `Abilities/` - abilities, using them, and the skill tree
  - `Mobs/` - mob profiles, mobs, spawners
  - `Player/` - player profile, survival stats, combat, inventory
  - `Save/` - saving and loading to JSON, the shared player profile
  - `UI/` - buttons, menus and the player HUD
  - `Weapons/` - weapon types and projectiles
  - `World/` - things in the level the player interacts with (doors, hub portals and menu zones)
- `adminPanel/` - the **admin panel, for testing only** (see adminPanel below). `AdminPanel.cs`, `AdminPanelSections.cs`, `Resources/AdminPanel.prefab`
- `Fonts/` - `melons/Melons` (big titles), `someone_lovely/Someone Lovely` (headings, handwritten), `typographica/TypoGraphica_demo` (button labels). Used in every menu, long text stays in the built-in font. All three are free for personal use only (see each folder's read me). The TypoGraphica demo draws a very thin space and **no punctuation** (`" # $ % & ' ( ) * + , - / : ; < = > ? @ [ ] ^ _`), so text in it uses double spaces and no symbols until the full version is bought
- `UI/` - UI prefabs
  - `Buttons/` - button templates. `GeneralButton` is the base: a chunky rounded button (320x68): the root `Image` is the dark bottom edge, `Face` (inset 6px from the bottom) the colour, `Face/Rim` a light strip on top, `Face/Overlay` the hover/press tint, and a white `Label` (legacy Text in TypoGraphica, Best Fit, outline). Hover, press and disabled come from `Animations/UI/GeneralButton` (unscaled time, so they work while paused). The others are prefab variants of it, so a change to `GeneralButton` reaches them all: `Confirm` (green), `Danger` (red), `Secondary` (grey, e.g. Back/Close), `Gold` (Buy), `Small` (180x46), `Square` (68x68, e.g. X). Copy one into a menu, then change its `Label` text and `OnClick` on the copy. To recolour, change `Face` and the root `Image` (darker) on the copy
    - `Buttons/Actions/` - ready-made buttons for common actions, each a prefab variant of a template (so changing the template changes them too): `Button Enter`, `Exit`, `Click`, `Pick Up` (`E  PICK UP`), `Interact` (square `E`), `Play`, `Start`, `Resume`, `Quit`, `Close`, `Back`, `Cancel`, `Yes`, `No`, `Next`, `Previous`, `Open`, `Use`, `Eat`, `Drop`, `Equip`, `Buy`, `Sell`, `Upgrade`, `Craft`, `Talk`, `Retry`, `Respawn`, `Settings`. Green = go/confirm, red = leave/danger, grey = back/close, gold = money/pick up, purple = everything else. Drag one into a scene and set its `OnClick`
  - `MobHealthBar` - health bar shown above mobs
  - `GeneralPopUpWindow` - standard pop-up: centred rounded box (`Back` is its fill) with a title, one action button and a Close button. The action button is a fixed 380x84, centred, so it can't shrink to nothing on wide or short screens (it used to stretch with the window). Already has `InactiveOnStart` and `OverlayUI`. Use it as a menu's `Frame` for prompts (see UI POLICY in `AUTOMATIONS.md`)
  - `GeneralTextWindow` - standard full-screen text window: Title bar, `Images/UI/Backdrop` behind, scrolling content (heading + body text) in a rounded box, Close button. Use it as a menu's `Frame` (see UI POLICY in `AUTOMATIONS.md`)
  - `AbilityCard` - one ability in the Hub's Inventory (picture, name, "On Q"/"On E", Equip Q and Equip E buttons + `AbilityCard`)
  - `SkillNode` - one circle in the skill tree, made by `SkillTreeUI`
  - `InventoryCard` - one weapon in the Hub's Inventory (picture, name, type, Equip button + `InventoryCard`). Place one per weapon by hand in the inventory grid and drag the weapon asset into `Item`
  - `LookOption` - one tile in the Hub's Customise menu (picture, name, gold `Picked` ring + `LookOption`), a variant of `GeneralButton Square`. Place one per option by hand and set `Part` and `Id`. `Face/Under` is an extra picture behind the main one (the head behind the hair)
  - `ShopItemCard` - one shop item (picture, name, price or level, Buy, Upgrade, Refund, Equip + `ShopItemCard`). All the cards share one layout: `Plate/Picture` (the item's `icon`), `Name`, `Detail`, then a `Buttons` row that closes the gap when a button is hidden. Place one per item by hand in a shop section and drag the item asset into `Item`
  - `ConsumableCard` - one food/drink in the shop (picture, name, price and amount owned, Buy, Refund + `ConsumableCard`). Place one per item by hand and drag the item asset into `Item`
  - `ArmorCard` - one armour (picture, name, recipe, info line, one action button + `ArmorCard`). Used by the Blacksmith (Craft), Store ARMOR tab (Buy) and Inventory Armor tab (Equip)
  - `HoverInfoPanel` - the top-right hover panel (`Frame` > `Panel` with `Title`, `Description`), slides in with `Animations/UI/HoverInfo`. Used by `HoverInfo`
  - `LevelSelectWindow` - level list (a `GeneralTextWindow` variant): Level 1 button (`OpenScene`, Scene 1 Plains), Level 2 and 3 greyed out (locked). Simple for now, the Hub's `LevelsMenu` uses it
  - `GeneralTileWindow` - paged window: Title bar, boxes under `Frames` (`Step (1)`-`Step (4)`, each a Title + Content), Prev/Next and Close. `TilePager` shows one box at a time. Use it as a menu's `Frame` (see UI POLICY in `AUTOMATIONS.md`)
  - Full-screen windows have a RawImage on their root, pop-ups and cards a sliced Image (see UI POLICY rule 2)
  - Editing a copy in a scene only changes that copy (an override). Opening and editing the prefab itself, or **Overrides > Apply**, changes every copy. Unpacked copies never get prefab updates

# Asset packs (import these yourself)
The repo is public and the Asset Store doesn't allow sharing its files, so these are in `.gitignore` and **everyone imports them once**:

- **Human Basic Motions FREE** by Kevin Iglesias (walking, running, sprinting and jumping for the professor): add it to your account on the Unity Asset Store, then Window > Package Manager > My Assets > Download > Import, and leave the folder where it lands (`Assets/Kevin Iglesias/`). Nothing to link, the Animator finds the clips by itself. **Without it the professor slides around in a stiff pose**, everything else still works

# Version Tracking
- The version is in `Assets/Resources/Version.txt` (e.g. `1.0.1`) and shows in the bottom left corner of every scene (`VersionLabel`)
- Every commit adds 1 to the last number: `.githooks/pre-commit` bumps the file and adds it to the commit (it prints `version tracking: 1.0.1 -> 1.0.2`)
- The hook only runs once `git config core.hooksPath .githooks` is set. Opening the project in Unity sets it (`GitHooksSetup`), or run that command in the repo folder
- Bigger releases: change the first or second number by hand, the hook carries on from there
- Two branches both bump it, so merging can conflict on `Version.txt`: keep the higher number and add 1

# Build Settings
- Unity version: 2023.1.22f1
- Scenes:
  - 0: `Main Menu` game starts here: title screen, profile select and tutorial
  - 1: `Hub` (Main Menu's Play loads it after a profile is picked)
  - 2: `Scene 1 Plains`
  - 3: `Scene 2 Desert` (Level 2, it was `Scene 3 Desert` / Level 3 before. Everything loads scenes by name)
  - 4: `Tutorial` (a copy of Scene 1 Plains as it was before the islands, using the `Models/Tutorial/` prefabs)
- `testZone` is **not** in Build Settings on purpose (editor only, not in the web build). Open it from `Assets/Scenes`
- Any new scene must be added here or it can't be loaded by name
- Pick the platform (Windows), click **Build** choose an output folder
- Run the `.exe` from that folder
- Note: the Exit button only closes the app in a build, in the editor it just stops Play mode

## Web build (WebGL)
- The web build lives in `docs/` and is published from `main` by GitHub Pages at https://ashars.co.uk/GAMEDEV26/. Build with File > Build Settings > WebGL into a folder called `WebGL Build`, then copy its contents into `docs/`
- The page comes from the template `Assets/WebGLTemplates/Trayaurus/` (Player Settings > WebGL > Resolution and Presentation > **Trayaurus**): dark page, game icon and title on top, the game centred and scaled to fit the window (16:10), a loading screen with a progress bar, and a `Full screen` toggle button (it moves to the top right corner of the game while full screen). `TemplateData/icon.png` is a copy of `Images/professorTRAYAURUS.png`
- To look at it locally: `python -m http.server 8000 --directory docs`, then open `http://localhost:8000` (opening `index.html` straight from disk doesn't work)

# Scenes 

- Hub (home base)
- Main Menu (title screen, profiles, tutorial)
- Scene 1: Sky islands (Level 1)
- Scene 2: Desert (Level 2)
- Tutorial (copy of Scene 1 Plains before the islands)
- testZone (editor only, not in Build Settings: every prefab on a baseplate)

Scene Descriptions:

testZone:
- A test area for building and checking prefabs: you walk round a grey `Baseplate` (`Materials/TestZoneBaseplate`) as the `Player` (a copy of the Hub's, with its `Main Camera`), and look at UI prefabs in a browser over the screen
- `TestZoneUI` (screen-space overlay canvas) > `TestZoneBrowser` container (script) > `Frame` (with `OverlayUI`, so the player stops while it's open). It opens when the scene starts. It's a border round the screen: `Top Bar` (previous, name, next, `ROAM` to close), `List` on the left, `Bottom Bar` (smaller, bigger, fit, real size), and the `Viewer` in the middle
- **ROAM** or **H** closes the browser; **H** or the `OPEN BROWSER` button (top left) opens it again. `Roam Hint` shows the walking controls while it's closed
- `All buttons` is every button template and action button on one page. Each UI prefab gets its own page at its real size (1920x1080 for full-screen menus): drag or scroll to move, Ctrl + scroll to zoom. Previews are for looks only, their scripts are taken off, so `QUIT GAME`, `RETURN TO HUB` etc. do nothing. `AdminPanel` isn't listed, it builds itself in every scene (press P)
- `World Prefabs`: every non-UI prefab sat on the plate in rows by size, grouped by folder (`Labels` holds the names on the floor). Picking one in the list closes the browser and stands you next to it. The huge `WallBlocks` (50 m) stand in their own area to the right. These are display copies: our scripts and trigger colliders are off and rigidbodies are kinematic, so mobs don't attack and pickups, portals and spawners don't go off. To test one working, drag a fresh copy in
- `Effects` (the row in front of the start point) plays the shots, explosion, nova, lightning and release glow over and over (`EffectPreview`). Food, drinks and ores sit on their glows. Weapons and armour models are in the row behind, and `Guns` (AK67, Deathmachine and their bullets, shown bigger than they are) in the one behind that
- New prefab: UI ones go in the `TestZoneBrowser` component's lists (right click it > **Find all prefabs** fills them in), world ones are dropped in a group under `World Prefabs`. The list is made from these when you press Play
- Fonts: the `TEST ZONE` title in Melons, headings and the page name in Someone Lovely, everything else in TypoGraphica

Hub:
- Home base, a cave you walk around in, built from the hub diagram (`Structure/HubCave`, models in `Models/Cave` and `Models/General`): a head chamber at the top with three narrow pathways, one per level portal (Level 1, 2, 3), that run on past the portal, bend away and fade to black so they look endless, a middle chamber with Shop, Inventory and the Welcome stall on the left and Blacksmith and Skill Tree on the right, and a narrow corridor down to the bedroom, a round room of its own with the bed, furniture and the exit door. Wall torches, room lights and cave decor are under `HubCave`. `Level3Portal` is lit by `Scene3Light`
- Stalls: each stall object (`Shop`, `Inventory`, `Blacksmith`, `Skill Tree`) has its `Model` (`General/Stall_Market`, `Stall_Backpack`, `Stall_Blacksmith`, `Stall_Wizard`, with a box collider) 1.2 back, its `ShowUIonApproach` 2.4 in front, and the name above the stall's sign. `IntroWall` (Welcome) is a `Notice_Board`, `ExitWall` the `Door_Exit`. NPCs will stand behind the counters later
- `Levels` (head chamber, on the way to the portals): a `Map_Table` whose circle opens `LevelsMenu`. The bedroom's exit door (`ExitWall`) is the only exit: it opens `ExitGamePrompt`
- Before that tool is run: a round cave (wall radius about 25, floor 53 across)
- Player starts in the middle
- Back wall: intro text written on the wall
- `StartMenu` (last in the Canvas, `HubStartMenu.cs`): the start screen over the Hub, shown once per run of the game. Its `Frame` has a `RawImage` with `BlurBackground` (the Hub blurred and tinted behind the menu) and `OverlayUI`. `Panel` holds `Title` (the game icon `Images/professorTRAYAURUS.png` on its `Icon` child, it doesn't move) and copies of the Main Menu's `PlayButton` and `ExitButton`. While it shows the player hangs `Drop Height` (6) above the spawn and the camera circles them (`Spin Speed`, 12 degrees a second, by turning `PlayerController`'s camera yaw); Play lets go so they drop in, hides the menu and swings the camera back to its starting angle. The Main Menu scene is untouched
- Level portals (`LevelPortal` prefab copies): Level 1 open, Level 2 locked (pedestal for the gold Level 2 shard), Level 3 locked (pedestal for the purple Level 3 shard). Walk into an open one to load its level
- The 8 Hub lights are set to **Important** so they always render (the quality setting only draws 4 point lights at full quality, which made far ones switch off as you walked)
- `HubSun`: a soft directional light (0.5, soft shadows, from the north west) so everything in the cave casts a shadow and has depth. Ambient is darker than before (0.3) so the stall lights and shadows stand out
- Shadows: the camera sits 50 away, so the Quality levels' shadow distance has to be more than that or nothing gets a shadow. Medium 80, High 100 (the WebGL default), Very High 120, Ultra 150
- A finished level's portal is white: Level 1 once its boss has dropped the portal piece (`HasPortalPiece`), Level 2 once its boss is beaten (`Level2Complete`, saved by `BossCutscene`). `HubPortal.level` says which level a portal is for
- Level 2 and 3 start locked (black, dead portal). Their `PortalSlot`s use their own level shards (`HasLevel2Shard`, `HasLevel3Shard`). The Level 1 boss drops the Level 2 shard; nothing gives the Level 3 one yet (the admin panel can). The shard places itself when you come back to the Hub with it. Once its shard is placed the Level 2 portal comes alive and walking in loads `Scene 2 Desert` (`Opens Scene` on its `PortalSlot`); Level 3 has nothing behind it. With a shard, walking up or clicking the portal asks to place it (`PlacePiecePrompt` for Level 2, `PlaceLevel3ShardPrompt` for Level 3); placing stands the shard on the pedestal and saves `Portal2Open` / `Portal3Open`
- Hover and click: hovering a stall, portal or entry makes its floating name glow and shows `HoverInfo` in the top right (name + short description, under the coins). It stays a moment after the mouse leaves and goes when the player walks up. Clicking opens it from anywhere on screen (`RadiusUI`)
- `LevelsMenu` (`LevelSelectWindow`) and `ExitGamePrompt` (`GeneralPopUpWindow`, "Leave the Hub?": `Button` = Exit Game with `ExitGame`, `MainMenuButton` = Main Menu with `OpenScene`) are under `Canvas`
- Welcome stall (`IntroWall`): closing its window removes the stall for good (saved per profile, `WelcomeSeen`). Done by `HubProgress` on the `IntroMenu` container
- `ShardPortal`: after you kill the Level 1 boss and pick up its shard (the portal piece) a portal stall like Level 1/2's takes the welcome stall's spot, with a 3x3 `ShardGrid`: dark slots, a white cube per shard collected (1 for now). No interaction yet
- Left side: Shop, right side: Inventory (it used to be the Library), east wall: Skill Tree. Stand on the ring and it opens the thing you are standing on
- `IntroMenu`, `StoreUI`, `InventoryMenu`, `SkillTreeMenu` are under `Canvas`
- `PlayerInfo` (first under `Canvas`, so menus draw over it, run by `HubHUD`): top left `NamePanel` with the player's name and an XP bar ("120 / 500 XP"), top right a blue `LevelBadge` ("LEVEL 2") and a `CoinsPill` (gold coin + coins), left of the Controls button
- `InventoryMenu`: a `GeneralSelectorUI` copy titled "Inventory" with 5 tabs: Shooters (EM Raygun, AK67, Deathmachine), Melee (Punch, Kick, Bat), Abilities (Fire, Ice, Lightning), Armor and Backpack. Each tab's `Viewport/Content` has a heading, a line of text and an `Items` grid (`Grid Layout Group` 300 x 400 cells + `InventoryGrid`). The weapon tabs have `InventoryCard`s (only owned weapons show, Equip to swap, the equipped one is greyed out), the Abilities tab has `AbilityCard`s (Equip Q / Equip E)
- `Skill Tree` stall (east wall, x 14.8, with `SkillTreeLight`): same as the other stalls (sign + `ShowUIonApproach`), opens `SkillTreeMenu`: a full-screen `GeneralPopUpWindow` copy (`SkillTreeWindow`, action button off) with a coins line and 3 columns, `Branch (Fire)`, `Branch (Ice)`, `Branch (Lightning)`, each a `Header` and a `Tree` area. `SkillTreeUI` on the container draws the nodes and lines into the `Tree` areas
- `CustomiseMenu` (opened by the bedroom's `Wardrobe`, a `ShowUIonApproach` in front of it): a full-screen `GeneralPopUpWindow` copy with `CustomiseUI` on its `Frame`. Left: `Preview`, a live picture of the professor (drag to turn). Right: a row of `LookOption` tiles each for Hair, Glasses, Lab Coat and Backpack. Pressing one wears it straight away and saves it, no Confirm needed. The shirt colour is still picked on the Main Menu
- `CustomiseStage` (root object, 300 to the side, switched off): the professor on a stand with its own camera and light, only on while `CustomiseMenu` is open. Its Animator looks at the face for hair and glasses, the back for backpacks and the whole front for coats
- `ControlsUI`: the same Controls button as Scene 1 (top right). It opens `ControlsPanel` with the Hub's controls (move, sprint, jump, camera, zoom, flashlight, walk up to signs)
- `Blacksmith` stall (west side, opposite Skill Tree) with `BlacksmithLight`: walk up to open `BlacksmithMenu` (a `GeneralSelectorUI` copy, one Armor tab) with an `ArmorCard` (Craft) for Stone, Iron and Steel Armor
- `InventoryMenu` has an Armor tab (tab 4) with `ArmorCard`s (Equip): wear one armour at a time
- `InventoryMenu` Backpack tab (tab 5): picks the food/drink you take into a level. `Backpack` row: 6 slot buttons (keys 4-9, `BackpackBox`), pressing a filled slot puts it back into stored food. `Items` grid: a `FoodCard` for every food and drink (Beans, Water Bottle, Soda, Bread, Milk, Juice, Meat, Steak) showing how many are stored and what each restores (hunger, thirst...), pressing one packs it into the first free slot
- Esc menu: an `EscMenu` prefab copy under `Canvas` (same as Scene 1)
- `StoreUI > GeneralSelectorUI`: the shop window, 5 section buttons that each show their own frame (`TabSelector`). Tabs in order: Shooters (EM Raygun, AK67, Deathmachine), Melee (Punch, Kick, Bat) as `ShopItemCard`s, an empty third tab (button switched off), Food (Beans, Bread), Drinks (Water Bottle, Soda, Milk, Juice) as `ConsumableCard`s (Meat and Steak aren't sold, mobs drop them), each in the section's `Items` grid. The Shooters tab's frame is still called `Weapons`
- `BuyPopup`, `RefundPopup`: the shop's pop-ups (GeneralPopUpWindow), run by `ShopPopups` on `StoreUI`
- `UpgradePopup`: the weapon upgrade window (a GeneralPopUpWindow stretched full screen, same size as the shop window), run by `WeaponUpgradeUI` on the container. Opened by Upgrade on any weapon's card. Shooters get one bar per upgrade (Lazer, or Bullets for the AK67 and Deathmachine, Damage, Fire Rate, Bullet Speed, Reload Time), melee just a Level bar (2 blocks: levels 2 and 3). Bars are under `Frame/Bars`: label, blocks that fill left to right, "now → next" value and a Buy button that opens `BuyPopup`. Sits right after `StoreUI` (over the shop, under `BuyPopup`). Opening it hides the shop, closing it brings the shop back on the same tab. Built by **Tools > Build Weapon Upgrades** (it replaced the old "Upgrade to level n" pop-up)
- The shop window's title says "Shop"
- `Scene1Prompt`: pop-up "Enter Scene 1?" (from `GeneralPopUpWindow`), Play loads Scene 1 Plains
- `IntroMenu` uses the `GeneralTextWindow` prefab as its Frame: welcome title, how to play, controls, mobs and health
- `IntroMenu`, `InventoryMenu` and `LockedMessage` follow the UI POLICY (container > `Frame` > `Panel`, see `AUTOMATIONS.md`). `ShopMenu` doesn't yet, it's being worked on separately

Main Menu:
- Play, Tutorial and Exit
- Tutorial opens `Tutorial` (a `GeneralTileWindow`): 8 short steps flipped with Prev/Next - movement, camera, shooting, objective, boss, inventory, eating/drinking (keys 4-9), the Hub - then a "Tutorial Complete!" page last. Steps 5-9 are added on the scene copy only, the prefab keeps 4
- Play opens `ProfileSelect` (a `GeneralTextWindow`): 3 profile cards on the left, `NewProfile` window on the right
  - Empty card: opens New Profile - name, optional passkey (toggle, 3-30 characters), shirt colour
  - Filled card (name + creation date): plays and loads the Hub. If it has a passkey, `PasskeyPopup` asks for it first ("Username: ...")
  - Edit on a card: `EditPopup` (change name and shirt colour). Delete: `DeletePopup` to confirm, then `PasskeyPopup` too if it has a passkey
  - All run by `ProfileSelectUI` on the `ProfileSelect` container

Scene 1 Plains
- Level 1, a world of floating sky islands (from the Mac Model folder, `world/all-islands`). The old plains, building and maze were removed (they're still in the `Tutorial` scene)

Scene 1 layout (`SkyIslands`):
- `Islands`: the `Volcano` in the middle (scaled up 2.5x so the lava ring is about 115 m across), the four grass islands around it, `Island 1` ... `Island 4` (the `Island_1` ... `Island_4` models), and `Islet 1` ... `Islet 8`, laid out as in the Mac world (pushed out to make room for the bigger volcano). The grass islands are scaled up so there's more ground to search: 1-1 x1.3, 1-2 x2, 1-3 x1.4, 1-4 x1.6. Mesh colliders on terrain, houses, trees and rocks (the fence has none, the edge walls stop you) (not the volcano's cone, `Volcano_Cone`). The fence built into each island model has holes, so in the scene it is removed and replaced by a `Fence` child on each island: an even ring of `Fence_Post` / `Fence_Rail` pieces (the dark ones on the volcano) on the same line, following the ground, with no gaps
- `PlayerSpawn`: on Island 1, next to the "Island 1" sign
- `EdgeWalls`: a tall (14 m) invisible wall along every island's fence line (along the edge on islets), so you can't jump off. No gaps
- No tightropes in the scene any more (the `Tightropes_World` model is still in `Models/Islands`, unused). The islands are only linked by the portals
- `Portals`: one yellow portal per island, in order: Island 1 -> 1-2 -> 1-3 -> 1-4 -> Boss Level (the boss room, `HexRoom/DoorSpawn`). Each is `General/Portal_Small` with the level portal's spiral (yellow `Materials/PortalSpiralYellow.mat`) and glow at half size under `PortalFX` (`Animations/Portal/LevelPortal.controller`), a `Sand Circle` under it (`Materials/PortalSand.mat`) and a "To ..." `Signpost`
  - Locked until you pick up the island's `Portal Shard` (`PortalShard.cs`, `Models/Islands/Portal_Shard`, spun and bobbed by `Animations/PortalShard/PortalShard.controller`), which is put on the far side of the island from its portal (40 to 70 m away), so it has to be found. Picking it up turns off the portal's `Locked` bool and turns on its `Approach` circle
  - `Approach ...`: a `Models/ShowUIonApproach` in front of the portal. Walk up to it or click it to open its `UsePortal ...` pop-up (a `GeneralPopUpWindow` copy in the Canvas, "Use portal?"). Its button (`OnClickMoveToPos` + `CloseElemOnClick`) moves you to the next island's `Island2Spot` / `Island3Spot` / `Island4Spot` (or the boss room)
- Name signs on every island
- `MobSpawners`: the 3 spawners, one each on Island 2, 3 and 4. Island 1 has no mobs. Island 2: 4 Level 1 + 1 Level 2. Island 3: 6 Level 1 + 2 Level 2. Island 4: 8 Level 1 + 2 Level 2 + 1 Level 3
- `Clouds` (where the Mac layout has them) and `Filler Islets` (16 extra islets around the outside, no colliders)
- `BossRoomReveal` (`HideWhileInside.cs`): hides `Volcano_Cone` while the player is inside the cone's footprint, so the camera can see into the boss room
- `FallCatcher` (`FallCatcher.cs`): fall below `Kill Below` (35 m under the islands) and you're put back where you last stood on solid ground, minus `Fall Damage` (15). Admin panel can change both
- Sky: `Materials/SkyIslandsSky.mat` (procedural skybox, light blue below the horizon too, so the islands float in sky). The Main Camera clears to the skybox
- `HexRoom` (`BossArea`): moved inside the volcano, in the middle of the lava ring where the cone stands. Its old 200x200 `Baseplate` is shrunk under the room and hidden, `Boss Room Ground` (a dark disc) fills the gap between the room and the lava. Its walls and door were removed so the arena is open to the lava ring. `Lava Border`: a low stone curb (`HexWall` material) just inside the lava with a tall invisible wall on it, so you can never step on the lava (and nobody can walk in from outside). Dark hexagonal room 75 across, `DoorSpawn` just inside its door, where the next-floor door will send the player
- `HexRoom/BossArena`: the boss fight (added with **Tools > Build Boss Room**, running it again replaces it)
  - `Boss` (Plains Guardian, 50 health for now) in the middle, wakes up when the player walks into the room
  - 6 purple `Pillar`s on the corners, joined to the boss by a beam. While any pillar stands the boss only takes 20% damage. Break all 6 (shoot or hit them) and the boss turns orange and takes full damage for 12 seconds, then the pillars grow back
  - `BossRoomLights` (under `BossArena`): 4 warm point lights (one high in the middle, three around it), set to **Important** with no shadows. The open hex room only had the sun, so it was really dark, at night most of all
  - Moves: jump slam (a flashing filled red disc shows where it lands, hurts everything inside. it used to be just a red ring and playtesters thought the inside was safe), throws 3 boulders aimed ahead of the player (pillars block them), swings its club when the player is close
  - When it dies all its pillars break for good, you get the boss reward (`BossReward`: 500 coins, enough XP for a level, 4-6 random food/drinks and ores) and a `PortalPiece` appears in the middle. Walking onto it picks it up (saved on the profile as `HasPortalPiece`) and opens `PortalPieceMenu` (a `GeneralPopUpWindow`), both buttons load the Hub

Scene 2 Desert (Level 2; its scripts and folders still say Level3)
- Made from a copy of Scene 1 Plains (same `Player`, `Canvas`, camera, Esc menu, death screen, achievements) with the maze and boss room taken out. The Mobs Left tracker is switched off (no mobs yet)
- Everything for the level is under `Level3`:
  - `Level3Manager`: runs the level (see `Level3Manager.cs`). `Start In Dungeon` skips the desert for testing
  - `Desert` (around the middle of the map): sand `Ground` (300x300), a ring of big `Dunes` as the edge (plus an invisible `Boundary` ring of colliders at radius 44), smaller dunes, `Ruins` (columns, two fallen ones, the `Arch` the path runs through, an `Obelisk` with a gold tip, a half buried `StatueHead`, its blue headdress was taken off), `Rocks`, `Plants` (cacti, dry bushes), `Bones`, `Pots` and `DriftingSand` (sand grains blowing across)
  - The player starts at `DesertSpawn` and sees the treasure glinting at the top of the screen, through the arch. Walking up to it (`SandTrap`) opens a spinning sand pit, shakes the screen and pulls the player and the treasure under, the screen fills with sand ("The sand swallows you...") and they drop into the dungeon
  - `Dungeon/Room1` (400 north of the desert, in the dark): the first room of the dungeon, a sandstone hall with dark timber in the cut-away style (the walls on the camera's side are hidden by `WallHider` on `Walls`, their low `WallBases` always show)
    - `SandFall`: where the player lands, a sand pile under a beam of light (`Sunbeam` spot light with soft shadows, `FallingSand`, `Dust`), rubble and a skull
    - North wall: the `NorthDoor` (blue arch, a double door that swings open when you walk up, `DungeonDoor`) out to the corridor, a torch each side, and the `Fireplace` (fire, embers, flickering light)
    - `Platform` in the north east corner, up the stairs (`StairRamp` is the invisible slope you walk on, the steps are just for looks, the `RailBlock`s stop you falling off): bookshelves, a desk and the `Chest` (walk up to it: it opens, +50 coins, once per visit). A red banner hangs off the rail
    - `DiningArea` in the middle (rug, long table with plates, goblets and candles, benches), `Storage` (barrels, crates, sacks in the south east and under the platform), `WeaponRack` and a tapestry on the east wall, a `Sarcophagus`, pots, sand drifts in the corners
    - Lights: 4 wall torches, the fireplace, 2 `Brazier`s on the camera side (where the walls are cut away), the sunbeam, table candles. All flicker (`TorchFlicker`). Torches, fire, braziers and the sunbeam are **Important** so they always draw
    - `ReturnPortal` against the west wall: blue swirl, walk into it to go back to the Hub (`HubPortal`)
- In the desert the sun (with `DayNight`, a 15 minute day starting mid morning) and a warm flat ambient light it. In the dungeon `Level3Manager` switches the sun and `DayNight` off, makes the ambient dark and the background near black, so only the torches light it
  - `Dungeon/Halls` (everything past room 1, walls use `CutawayWall` so the walls facing the camera are cut away in corridors too):
    - `Corridor`: north from room 1, torches and banners on the east wall. Half way it crosses another corridor (`CrossingMessage`: "The corridor splits three ways"): left to the Block Room, right to the Sun Room, straight on to the Great Door
    - Each key room (`BlockRoom`, `BeamRoom`, run by `PuzzleRoom`): walk in and iron bars (`Gate`) rise out of the floor behind you and one guardian spawns (`GuardianSpawner`, a `MobSpawner` with 1 mob: a Level 2 mob in the Block Room, a Level 3 shooter in the Sun Room). Kill it, the bars drop and the puzzle wakes up. Solve it and a key rises out of the floor (`Key`, `DungeonKey`), walk into it to pick it up. Jackal statues, hieroglyph panels, braziers and pots for decoration
    - `BlockRoom` (west): push the `StoneBlock` (rigidbody, can't move until the guardian is dead) onto the `SunPlate`. It slides into place, the plate lights up, the key appears in the middle of the room. Rubble is in the way on purpose. Stuck? Stand on the blue `ResetPlate` by the entrance and the block goes back to its start (`PushBlockPuzzle`)
    - `BeamRoom` (east): the `SunEmitter` on the east wall shines a beam that's always on (`LightBeamPuzzle` on `Beam`). It bounces off the 3 mirrors (`MirrorA/B/C`, `MirrorPillar`, press E next to one to turn it a quarter, only after the guardian is dead). Keep the beam on the `Crystal` in the middle for a moment: the beam turns gold and the key appears. Answer: A sends it south, B east, C north into the crystal. The player and mobs block the beam
    - `GreatDoor`: the door to the boss room, with two `Keyhole` pedestals in front. Walk up to them with keys and they go in (one at a time or both at once, any order, `KeySlot`). Both in and the door swings open (`DungeonDoor`). Its hint says how many keys are in
    - `BossRoom`: a big sun mosaic arena, columns, braziers, a dais at the back with a giant jackal statue and the `Throne`. The boss fight (see below)
  - **The boss** (`BossRoom`, run by `BossCutscene`): walk in past the great door and the cutscene starts: bars rise behind you (`EntranceGateMount/Gate`), you can't move, the camera pulls back. `FakeKing` (Sobekhet, the "boss" on the throne) brags about owning the ruins, stands up and waddles towards you. Mid sentence the torches gutter, a sand pit (`SandPit`) opens behind him and the real boss, `SandWraith` (Sekhara, Wraith of the Dunes), rises out of it, dashes through him in slow motion (red streak, white flash, shake), he's cut in half and crumbles into sand. Sekhara turns to you: "...And you are?", its name comes up and the fight starts
    - Sekhara's model is the low poly Blender one, `Assets/Resources/Models/Sekhara.fbx`, made by `Tools/Blender/sekhara_boss.py` and swapped in by `SandWraithModel` (the block model under it stays as a fallback)
    - Sekhara (`SandWraithBoss`): the fallback block model is built from shapes after the concept art: hooded skull with red eyes, a spiked crown with silver rings, sand robe and shawl, dark red wraps, four arms with gold bracers and curved blades, swirling sand round it (`SandAura`). It floats and glides round you. Every attack shows a red shape on the floor first (`AttackTelegraph`), a brighter fill grows across it and the hit lands when it's full:
      - Dash slash: red strip through you, then it dashes along it (20 damage)
      - Triple dash: three quick dashes, aiming again each time
      - Sweep: red cone in front, then all four blades swing round (25)
      - Sand ambush: sinks into the sand, a red circle follows you, stops, then it bursts up out of it (30)
      - Under half health it's enraged: warnings and rests about 30% shorter, the sweep becomes a full circle
    - Health is low for testing: 60, in `Assets/Data/Mobs/SandWraith.asset`. It has its own health bar at the top of the screen. When it dies: slow motion, it comes apart into sand, the usual boss reward (`BossReward`), then the bars drop, an `ExitPortal` back to the Hub rises out of the floor and "LEVEL 3 COMPLETE"
    - Checkpoint: once the fight has started, dying and restarting puts you straight back in the fight (no cutscene, the door's already open)
  - The objective line follows what you're doing: the room you're in (defeat the guardian / the puzzle's instructions / take the key), otherwise how many keys you've found
  - Checkpoint: once you've reached the dungeon, dying and pressing restart puts you back at the dungeon instead of the desert (until you leave the level). Rooms and keys reset though
- Adding more rooms: build them under `Dungeon/Halls` with `CutawayWall` walls (the generator's `wall_line` does this), a `PuzzleRoom` on the room and a `DungeonDoor` for any door

Scene 1 Plains UI (`Canvas > PlayerUI`):
- Top centre: Mobs Left tracker (Lvl 1 x n, Lvl 2 x m, Lvl 3 x p)
- Top right: Controls button, opens a panel listing all controls
- Left: Objectives list (edit it on `PlayerHUD`)
- Bottom: Health, Stamina, Hunger, Thirst bars across the full width
- Above the bars: Inventory panel, always on screen (I no longer hides it, playtesters wanted to always see what they carry)
- Esc menu (`Canvas > EscMenu`, a copy of the `Assets/UI/EscMenu` prefab, also in the Hub): `Frame` (dim overlay) > `Panel`, styled like the pop-up windows: rounded box with a "PAUSED" title bar, RETURN TO HUB, RETURN TO MAIN MENU, QUIT GAME (red) and CLOSE (grey) buttons. Change the prefab and both scenes get it
- Death screen (`Canvas > DeathScreen`, on top of everything): full-screen dark red `Frame` with "YOU DIED!", the run's log (time survived, mobs killed, what you picked up) and RETURN TO HUB / RESTART LEVEL. Everything picked up is kept. The container has `DeathScreen` and `SessionTracker`
- Achievements (`Canvas > AchievementUI`): `AchievementsPanel` in the centre (press J), `AchievementBanner` at the top centre when one unlocks

# Controls
All controls use the Input System package and are set up in one place, `Scripts/Input/GameInput.cs` (keyboard + mouse, and a gamepad works for moving, jumping, attacking, abilities and the main buttons). To change a key, change its binding there.

| Key | Action |
|---|---|
| WASD | Move |
| Shift | Sprint (uses stamina) |
| Shift twice (quickly) | Dash: a quick burst in the way you're moving, costs 25 stamina, can't be hurt for 0.3s |
| Space | Jump |
| Mouse | Aim (360 degrees) |
| Right Click + drag / Left + Right arrows | Rotate camera (360 degrees) |
| Scroll / Up + Down arrows | Zoom in / out |
| Left Click / X | Attack with selected weapon |
| 1 / 2 | Select shooter / melee |
| Q / E | Use the ability on that key (picked in the Hub's Inventory) |
| R | Reload the shooter (it also reloads by itself when empty) |
| 4-9 | Eat / drink from that inventory slot (0 shows your worn armour) |
| I | Open / close the bag in levels (stored food and drink: pack into the hotbar or eat) |
| J | Open / close achievements |
| E / Click prompt | Use a door when in range (E opens the door instead of the ability) |
| H | Hide / show the player UI |
| F | Flashlight on / off (points where you aim) |
| Esc | Menu |
| P | Admin panel (testing only) |

# Scripts
All scripts are in `Assets/Scripts/`.

## Scripts/Input/
- `GameInput.cs` - every control in the game as an Input System action (Move, Sprint, Jump, Attack, RotateCamera, Look, Zoom, RotateCameraKeys (left/right arrows), ZoomKeys (up/down arrows; the arrows no longer move the player), Weapon1-2, Reload, AbilityQ, AbilityE, UseSlot 4-0, Interact, Inventory, Achievements, HideUI, Menu). Scripts read them directly, e.g. `GameInput.Jump.WasPressedThisFrame()`. Written with Claude (Anthropic), owner cthullu96

## Scripts/
- `PlayerController.cs` - goes on the Player
  - Dash: double tap Shift (within `Double Tap Window`, 0.28s) dashes `Dash Speed` x `Dash Time` in the way you're moving (or the last way you moved), costs `Dash Cost` stamina, `Dash Cooldown` between dashes. For `Dodge Time` from the start nothing can hurt you (`PlayerStats.dodgeUntil`, a hit shows "Dodged!"). Leaves `DashGhost` copies behind
  - Cutscenes: `PlayerController.cutsceneLock` stops the player moving, `cutsceneFocus` / `cutsceneZoom` move and zoom the camera. `PlayerController.Shake(amount, seconds)` shakes the screen
  - WASD moves the player using its Rigidbody, so walls block it. Movement follows the camera's rotation (W is always up the screen)
  - Space jumps (only when on the ground), Shift sprints while there's stamina
  - Move speed comes from the player profile, `Sprint Multiplier` and `Jump Force` are set here
  - The Player object is still the 1 m ball: it's the hitbox (collider and Rigidbody), its `MeshRenderer` is off. What you see is `Player_Model`, a child of it (`PlayerModel` below)
  - `IsGrounded` - true while standing on something, also used by `PlayerModel`
  - `uiEnabled` (static) - true while a menu with `OverlayUI` is open, all movement and camera controls stop. Exception: a menu opened by a `RadiusUI` circle still lets WASD and sprint move the player (no jump or camera), so they can walk off the circle and close it
  - Right click + drag spins the camera (`Rotate Speed`), holding the left/right arrow keys spins it too, Roblox style (`Key Rotate Speed`, 120 degrees a second, right arrow turns the same way as dragging right), holding up/down arrow zooms in/out smoothly through the same `ZoomBy` and limits as the scroll wheel (`Key Zoom Speed`, 8 scroll notches a second), scroll zooms Orthographic Size between `Min Zoom` (8) and `Max Zoom` (24) in steps of `Zoom Step` (1), starting at `Start Zoom` (13)
  - The camera is isometric (orthographic, Pitch 35, Yaw 45) in the Hub and Plains, and starts zoomed out a bit more than before (playtesters found it less disorientating)
  - Follow: the camera catches up to the player over `Follow Delay` seconds (0.15, 0 = snaps) instead of being glued to them. With `Ignore Jumps` on it doesn't rise when you jump, only follows you down if you fall off something. Further than `Snap Distance` (15, e.g. a teleport) and it snaps straight there
  - `Camera Settings` controls the camera (Camera, Pitch, Yaw, Roll, Distance, Orthographic Size, `Orthographic`: off = perspective using `Field Of View`, and scroll then zooms the FOV between `Min Fov` and `Max Fov`). The camera follows the player and always uses these values, change them here not on the camera
- `DayNight.cs` - goes on GameController
  - Rotates the Directional Light (sun) for a day/night cycle and fades it out at night
  - `Sun` is the light, `Day Length` is seconds per day, `Time Of Day` is where the day starts (0 midnight, 0.25 sunrise, 0.5 noon, 0.75 sunset), `Max Intensity` is noon brightness. At night the same light becomes a dim blue moon (`Moon Intensity` 0.3, `Moon Colour`) so it never goes fully black
- `EscapeMenu.cs` - on the `EscMenu` prefab's container (always on)
  - Pressing Esc toggles the `Menu` object on/off
  - Put `InactiveOnStart` on the menu if it should start hidden

## Scripts/Player/
- `PlayerArmor.cs` - the worn armour's shield (PlayerStats adds it to the player by itself). Damage hits the shield first, the rest goes to health. When it breaks one piece is used up and, if you own more, the next goes on after the armour's `Replace Delay` (health takes the hits until then). Starving/thirst still hits health directly
- `OreDropper.cs` (Scripts/Loot) - every mob kill except the boss rolls each ore: Stone 15%, Iron 5%, Steel 2% (private fields), times the mob's `tier` (1 = x1, 2 = x1.5, 3 = x2)
- `Flashlight.cs` - on the Player (Hub and Scene 1). F turns a spot light on/off that points where you're aiming (`Range` 25, `Spot Angle` 50, `Intensity` 3). The F key is `GameInput.Flashlight`
- `PlayerModel.cs` - on `Player_Model`. If the walking clips are missing (Human Basic Motions not imported) the humanoid drops its hips onto the model's root and the legs go under the floor, so it lifts the model until the feet touch the floor (`Ankle Height`) and logs a warning once. Does nothing while a clip is playing. Turns the professor to the aim (or the way you walk in the Hub, where there's no `PlayerCombat`) and feeds the Animator (`Animations/Player`). While a gun is out both hands reach for its grips and the body stands side-on (`Gun Stance`); with the raygun the left hand lets go while reloading, with the others it takes the magazine out and puts a new one in. Melee weapons with the `Swing` move are put in the right hand (`Hand`, the `Hold` object). `PlayerCombat` calls `Attack(move, rate)`, `PlayerAbilities` calls `Cast()`
- `PlayerLook.cs` - on `Player_Model`. The customise options as lists: hair colours, glasses, coat colours, backpacks (or none), each with an `id` saved on the profile. The shirt takes the profile's colour. `Wear(part, id)` picks one and saves it (Customise menu), `Next(part)` goes to the next one and `SetShirt(colour)` changes the shirt (admin panel). `Changed` tells every `PlayerLook` and the menu to update
- `HeldGun.cs` - what every held gun has (grips, muzzle, `OnFire`, `OnReload`, `SetState`, `SetSpin`), so `PlayerCombat` and `PlayerModel` don't care which gun it is. `RaygunView` and `GunView` are the two kinds
- `GunView.cs` - on the gun prefabs in `Models/Guns` (AK67, Deathmachine). Plays the gun's Animator, points it at the aim, sways with the walk, and sets off the muzzle flash (in the bullet's colour), sparks, casings and the smoke after a burst. `Hold Offset` moves the gun in the hands, lower `Turn Sharpness` makes it feel heavier, `Turns Per Second` is for spinning barrels. The grips are bones of the gun, so the hands follow its animations
- `RaygunView.cs` - the raygun the player holds, made by `PlayerCombat` (its own `Raygun` object in the scene, not a child of the player, no colliders). The model is built in code as a flat-shaded low-poly mesh in the `MODELS.md` style (about 530 faces, scaled x1.12, about 1 m long), held in the professor's hands (`PlayerModel.GunHold`) and turning to follow the aim: dark gunmetal body with rust armour plates and gold trim, two glass energy tubes on top with clamps, a pressure dial on the back with a red needle, a ring sight, a hex barrel with three gold coil rings, three splayed emitter prongs with glowing tips, glowing vent slits on both sides, three glowing capacitor beads under the barrel and a dark grip with finger grooves. Animations are all in code: equip (pops up from below with a flip, 0.25s) / put away (0.15s) when switching to and from slot 1, idle bob and walking sway, recoil kick and muzzle tilt on every shot with the coil rings spinning up, and a reload that lasts the gun's reload time (tilt, tubes drain, full roll while venting steam with the dial needle whirring and the tubes flickering, tubes refill, click with sparks). The tubes' glow length and the dial needle show the ammo left. Particles (square, `Sprites/Default` so they're always in the build): muzzle sparks and a point light flash on each shot, motes drifting off the tubes, steam and sparks on reload. Everything that glows takes the equipped lazer's colour (its model's material colour: red, blue, purple)
- `PlayerProfile.cs` - the player's saved data (not a component)
  - Name, `Password Protected` + passkey (3-30 characters, `PlayerProfile.IsValidPasskey`), shirt colour (`BallColour` in code and saves, from when the player was a ball), creation date/time
  - Level and XP (`AddXp` levels up, `XpToNextLevel` = 500 x level), Coins (new profiles start with 150; still called `tokens` in the save file so old saves keep their balance), Speed, and Health, Stamina, Hunger, Thirst (all 0-100)
  - `Owned Items` - everything the player has bought
  - `Current Inventory` - what they have on them right now: shooter, lazer, melee, the abilities on Q and E (`abilityQ` / `abilityE`, Fire and Ice to start) and the food/drink slots (the backpack).
  - `Stored Food` - food/drink kept back in the Hub (`GetStoredFood`, `AddStoredFood`, `TakeStoredFood`). New profiles start with 2 Beans, 2 Water Bottles and 2 Sodas (`StarterFood`). Pickups that don't fit in the backpack go here, and the Hub's Backpack tab moves them in and out
  - Look: hair colour, glasses, coat colour and backpack ids (`GetLook` / `SetLook`)
  - `Skill Nodes` - the skill tree nodes bought, e.g. `"fire.2"`.
  -  Only owned items can be equipped
  - Selected weapon
  - `Has Portal Piece` (picked up from the Level 1 boss) and `Portal 2 Open` (placed in the Hub)
  - Inventory slots (6 food/drink slots, keys 4-9. 0 shows your armour)
  - Values have getters/setters that keep them in range (e.g. stamina can't go below 0 or above max)
  - To add a new stat: add a private `[SerializeField]` field and a public property
- `PlayerStats.cs` - goes on the Player
  - `TakeDamage(amount)` - mobs and enemy shots call this to lower health
  - `invincible` (hidden) - no damage while true, set by the admin panel
  - Hunger drops by 1 every 2.5 seconds and thirst every 2 seconds in the levels (`Hunger Drop Every`, `Thirst Drop Every`, about 4 and 3.5 minutes from full to empty standing still; the Hub and Tutorial keep the gentler 5)
  - Using stamina makes you hungrier and thirstier: every point used (sprinting, dashing) costs `Hunger Per Stamina` (0.04) food and `Thirst Per Stamina` (0.06) thirst, so a full sprint bar is about 4 food and 6 thirst. Every power used (Q / E) costs `Power Hunger` (3) food and `Power Thirst` (2) thirst (`UsedPower()`, called by `PlayerAbilities`)
  - `thirstMultiplier` (static, back to 1 in every scene): thirst drains this many times faster. The desert sets it to 1.5 (`Level3Manager.desertThirst`), the dungeon back to 1
  - At 25 or below (`Low Level`) a "Hungry!" / "Thirsty!" message pops up once
  - An empty bar hurts: while food or thirst is at 0 you lose `Starve Damage` (3) health every `Health Drop Every` (2) seconds, for each empty bar, straight to health (armour doesn't stop it), until you eat or drink
  - Stamina drains while sprinting and refills otherwise
  - Every time a level starts (any scene except the Hub and Main Menu) health, stamina, hunger and thirst go back to full (`refillOnLevelStart`, static, admin panel toggle)
  - While hunger is above 90 (`Well Fed Level`) and thirst isn't low, health goes up by 1 every second (`Regen Every`)
  - At 0 health: stats refill, the profile saves (everything picked up is kept) and the `DeathScreen` opens (the scene just restarts if there isn't one)
  - Eating/drinking counts towards achievements (items consumed, food eaten, drinks consumed)
  - Drain/regen rates are set in the Inspector, live profile values are shown under `Profile` while playing
  - Right-click the component for **Save Now** / **Delete Save**
- `PlayerCombat.cs` - goes on the Player
  - Aims at the mouse, 360 degrees around the player
  - Left click or X attacks with the selected weapon, limited by its fire rate
  - The shooter fires its `magazineSize` shots, then reloads for its reload time (R reloads early). Damage, fire rate, bullet speed and reload time come from the gun's upgrade bars, the look, size and pierce from its lazer. `AmmoLabel()` gives "12 / 20" / "Reloading..." for the HUD
  - Guns with a `Spin Up` time (Deathmachine, 0.7 s) turn their barrels while attack is held and only fire at full speed. Letting go or reloading slows them down again
  - 1/2 select shooter/melee, R reloads the shooter. `AimDirection` and `ShotOrigin()` are shared with `PlayerAbilities`
  - `Aim Arrow` - flat sprite on the floor that points at the mouse (`Arrow Distance`, `Arrow Height`, `Arrow Spin`)
  - Melee plays the weapon's `move` on the professor (punch, kick or swing), quicker for fast weapons
  - While the shooter (slot 1) is selected and owned, the player holds the equipped gun: its `Model` prefab if it has one (`GunView`), or the raygun (`RaygunView`). Each gun is made the first time it's used. Shots come out of its muzzle, at gun height (1 m, the aim uses the same height), or from the old spot in front of the player if the gun is away, reloading or poking through a wall
  - Right-click the component for **Unlock All Weapons (testing)**
- `PlayerInventory.cs` - goes on the Player
  - The `Inventory Panel` is always on screen. In levels it makes the bag (`LevelBag.Create`): I or the BAG button next to the bar opens it
  - 10 slots: 1 shooter, 2 melee, the Q / E abilities, 4-9 and 0 food/drink
  - Pressing 4-9 or 0 eats/drinks that slot
  - `Slot Labels` - one Text per slot, filled in while the panel is open (selected weapon shows yellow)

## Scripts/Weapons/
All weapons are assets (see Weapons and Items below).
- `WeaponData.cs` - shared by all weapon gear: `unlocked` (starts owned), `model`
- `WeaponData.cs` - base for all weapons: `unlocked`, `model`, and the prices for melee: upgrade to level 2 = half the `coinCost`, level 3 = 1.5x (rounded up), refund = a third of the `coinCost` (rounded up, upgrades aren't refunded). Max level 3
- `ShooterData.cs` - slot 1 gun (EM Raygun, AK67, Deathmachine). No levels: 5 upgrade bars (`ShooterStat`: Lazer, Damage, FireRate, BulletSpeed, ReloadTime), each bought on its own. `Damage`, `Fire Rate`, `Bullet Speed`, `Reload Time` each have `start` (value with 0 upgrades), `perLevel` (added per upgrade, negative for reload) and `firstCost` (upgrade n costs n x firstCost), 5 upgrades each. The `Lazers` list is the lazer bar: 1st = starting lazer, each next one costs its own `coinCost`. `magazineSize` = shots before reloading. `model` = the gun prefab the player holds (empty = the raygun), `spinUp` = seconds the barrels take before the first shot, `ammoName` = the first bar's name ("Lazer" / "Bullets")
- `LazerData.cs` - what a gun fires: `model`, `colour` (its glow, sparks and the gun's lights), `distance` (50), `size` (bigger = easier to hit), `pierce` (how many enemies it goes through), `rotationOffset`, `bullet` (ticked = no lazer glow, just the model and the trail on its prefab). `PerkText` describes it for the shop ("Bigger shots, goes through 2 enemies")
- `MeleeData.cs` - slot 2, hits everything within `radius` in front of the player. 3 `Levels`, each with `model`, `damage`, `fireRate`, `radius`. `move` is the animation: `Punch`, `Kick` or `Swing` (the weapon's `model` is held in the hand)
- `Damage.cs` - shared helpers: `Damage.Hit` (one target) and `Damage.HitArea` (everything in a radius, each mob once)
- `Projectile.cs` - `Projectile.Spawn(...)` fires a model as a shot (used by the player and shooter mobs)
  - Player shots hit everything except the player. Enemy shots hit only the player and pass through mobs
  - Flies straight, disappears on hit or after travelling its `distance`
  - Calls `TakeDamage(float)` on whatever it hits (mobs lose health)
  - `AttachBolt(colour, size)` (raygun shots from `PlayerCombat`, and `ShooterMob`'s in red): puts a `LazerBolt` glow round the lazer's own model, with `LazerImpact` effects when it hits a mob, a wall, or runs out of range. Enemy shots don't show a hit effect
  - `SetHitLook(colour, size)` (bullets): the same `LazerImpact` effects without the glow
  - `SetHitEffect(prefab)` (abilities): played where a shot with a blast radius lands, scaled to the radius (the fireball's explosion). When a shot ends its particles fade out instead of vanishing
- `LazerBolt.cs` - the glow round a raygun shot, with sparks behind it and a light on what it flies past, the same for every lazer but in its colour: a pointed low-poly hex bolt with a white-hot core inside a see-through glow that spins and flickers, and a light trail (0.12s) that thins and fades. Follows its `Projectile`; when the shot ends the bolt goes and the trail fades out on its own
- `LazerImpact.cs` - gun hit effects in the lazer's or bullet's colour, clean themselves up: **Mob** (sparks spraying back towards the shooter + light flash), **Wall** (sparks, flash, expanding hex ring, and a dark scorch mark on the wall that fades after 6s, at most 25 at once), **Fizzle** (out of range: small puff), **Blast** (shots with an explosion radius: big sparks, flash and ring)

## Scripts/Items/
- `ItemData.cs` - base for every item: `id` (used in the save), `displayName`, `coinCost` (100, assets with the old `tokenCost` still load), `levelRequired` (1), `icon` (its picture in `Images/`)
- `ConsumableData.cs` - food/drink: restores `hunger`, `thirst`, `stamina`, `health`
- `OreData.cs` - a crafting ore (`colour` = its pickup colour). Stone, Iron, Steel in `Data/Ores/`. Dropped by mobs and sold in the shop, kept in the profile's ore pouch (not the food/drink slots). Create > Game > Ore
- `ArmorData.cs` - one full armour piece: `healthBonus` (the shield bar size), `replaceDelay` (seconds before the next piece goes on after one breaks, shorter = better armour), `repairCost` (coins to fill the shield). Stone / Iron / Steel Armor in `Data/Armor/`. Create > Game > Armor
- `ItemDatabase.cs` - every item in the game, split into lists: shooters, lazers, melee, food, drinks, abilities, ores, armor
  - The save only stores ids (e.g. `"lazer"`), the game uses this to turn an id back into the item asset
  - Also holds the glow effects: `foodGlow`, `oreGlow`, `releaseGlow`
  - The asset must be at `Assets/Resources/ItemDatabase.asset`

## Scripts/Save/
- `SaveSystem.cs` - saves/loads any `[System.Serializable]` class as JSON
  - `SaveSystem.Save("name", data)`, `SaveSystem.Load("name", fallback)`, `SaveSystem.Exists("name")`, `SaveSystem.Delete("name")`
- `ProfileManager.cs` - the current player profile, usable from any script in any scene
  - `ProfileManager.Profile.Coins += 50;`
  - 3 slots (`profile_1.json` to `profile_3.json`). The Main Menu picks one with `LoadSlot`. Playing a scene directly (testing) uses the old `profile.json` instead, `HasProfile` is false then
  - `CreateProfile`, `EditProfile` (name + colour), `DeleteSlot` (also deletes its achievements), `PeekSlot` (read a slot without switching)
  - Loads the profile the first time it's used, saves when the game closes or the scene changes
  - `TryBuyWeapon`, `TryBuyConsumable`, `TryBuyInventorySlot` (check coins/level/space)
  - `GetLevel`, `CanUpgrade` / `TryUpgrade`, `CanRefund` / `TryRefund` (not starting items, not while equipped), `IsEquipped`, `Equip` / `Unequip` (Unequip empties the slot)
  - Shooters: `GetLevel(shooter, stat)` (0-5), `GetStat(shooter, stat)` (the value with upgrades), `CanUpgrade(shooter, stat)` / `TryUpgrade(shooter, stat)`
  - `Equip` (puts an owned item in the current inventory), `Owns`, `CanAfford`
  - `GetOwned<T>()` - every owned item of a type, e.g. `GetOwned<LazerData>()` for a pick-your-lazer menu

## Scripts/UI/
Button scripts go on a Button and hook into its click automatically (no need to use the On Click list).
- `OpenScene.cs` - loads a scene, picked from a dropdown of scenes in Build Settings
- `HoverInfo.cs` - on the Hub's `HoverInfo` container (Canvas). Shows its `Frame` (a `UI/HoverInfoPanel` copy: top right, under the coins, dark box with no border, `Title` + `Description`) while a `RadiusUI` circle is hovered. Stays `HoverInfo.linger` (1.5) seconds after the mouse leaves, hides at once when the player walks up or a menu opens. Scenes without one just don't show it
- `VersionLabel.cs` - version tracking: small text in the bottom left corner of every scene, `v1.0.1 | P for admin panel` (the hint only shows while the admin panel is running). Reads `Assets/Resources/Version.txt`. Spawns by itself, nothing to place
- `ExitGame.cs` - closes the game (stops Play mode in the editor)
- `OpenElemOnClick.cs` - turns ON every object in its `Elements` list
- `CloseElemOnClick.cs` - turns OFF every object in its `Elements` list
- `MobsLeftUI.cs` - on PlayerUI/MobsLeft (top centre): "Mobs Left" with each mob's `shortName` x how many are still to be killed across all spawners (not spawned yet + alive)
- `OverlayUI.cs` - goes on a menu's `Frame`. While it's showing, `PlayerController.uiEnabled` is true: no moving, jumping, attacking, weapon switching, eating, or camera rotate/zoom. Counts open overlays, so several can be open. On `GeneralTextWindow` (so the Hub intro) and the Hub's `LockedMessage/Frame`
- `HubStartMenu.cs` (Scripts/Hub) - the Hub's start screen: holds the player in the air until Play, static `played` so it only shows once per run
- `BlurBackground.cs` (Scripts/UI) - on a full-screen `RawImage`: shows the main camera's view blurred (`Downsample`, `Passes`), the RawImage's colour tints it
  - `walkAway` (set by `RadiusUI` on every `OverlayUI` in its UI): the menu doesn't stop walking, only jumping, attacking, camera etc. `OverlayUI.BlocksMovement` is true while any other menu is open
- `ProfileSelectUI.cs` - on the Main Menu's `ProfileSelect` container. Runs the profile cards, New Profile window and the Passkey/Delete/Edit pop-ups (see Main Menu above). `Play Scene` is where a picked profile goes (Hub)
- `AbilityCard.cs` - on the `AbilityCard` prefab. Drag an ability into `Item`. Shows its picture, name, "On Q" / "On E" (fixed height like `InventoryCard`) and Equip Q / Equip E buttons. Equipping moves it if it was on the other key, pressing its own key's button again (TAKE OFF) unequips it
- `InventoryCard.cs` - on the `InventoryCard` prefab. Drag a weapon asset into `Item`. Shows its picture, name, type (Shooter / Melee) and a green "Equipped" label (`Equipped Tag`, at a fixed height so it lines up across cards), with an Equip button. Equipping replaces whatever was in that slot. The equipped one shows "Equipped" greyed out: shooters and melee can't be unequipped (you always need one of each to play), only swapped
- `InventoryGrid.cs` - on the grid holding the `InventoryCard`s. Each time the window opens it hides the cards for weapons the player doesn't own (so bought weapons appear, refunded ones disappear)
- `CustomiseUI.cs` - on the Hub's `CustomiseMenu` Frame. Turns the `Stage` on and off with the menu, refreshes the tiles and points the stage's camera (`View`) when something is picked
- `LookOption.cs` - on the `LookOption` prefab. `Part` + `Id` = a row on the player's `PlayerLook`, the name and colour come from there
- `TurnOnDrag.cs` - on a picture of a model: dragging it turns `Model`
- `ShopItemCard.cs` - on the `ShopItemCard` prefab. Drag a weapon asset into `Item`. Shows its picture, name and price, or "Level <n>" once owned (shooters say "Owned"), plus Buy (not owned) or Equip + Upgrade + Refund (owned). Upgrade opens `WeaponUpgradeUI`, Refund is hidden for starting items and greyed out while equipped
- `ConsumableCard.cs` - on the `ConsumableCard` prefab. Drag a food/drink asset into `Item`. Shows its picture, name, price, "Owned: <n>" (how many are in the inventory slots), Buy and Refund. Buying puts one in the first free slot. Refund sells one back for half its price (rounded up), greyed out when you have none
- `FoodCard.cs` - on the `FoodCard` prefab (Hub inventory, Backpack tab). Drag a food/drink into `Item`. Shows how many are stored, how many are in the backpack and what it restores. The button says PACK 1, or NONE STORED (greyed out), and moves one into the backpack. Keeps every card and the `BackpackBox` in sync
- `LevelBag.cs` - the bag in levels (not the Hub). I or the `BagButton` (made just right of the inventory bar) opens it, the game pauses while it's open. Built at the start of the level by `PlayerInventory` from the UI prefabs, linked in `Resources/UI/LevelBag.prefab`: a `GeneralTextWindow` as the Frame (container `BagMenu` under `Canvas`, before `DeathScreen`), the hotbar as 6 `GeneralButton` slots run by a `BackpackBox` (press one to put it back in the bag), and a `FoodCard` for every food and drink in the `ItemDatabase` (new ones appear by themselves) with an EAT button added next to PACK 1. So food picked up while the hotbar is full can be seen, packed or eaten without going back to the Hub
- `BackpackBox.cs` - the Backpack row in the Hub inventory: 6 `Slots` buttons and their `Labels` (keys 4-9). Shows what's in each slot ("4 Beans" / "Empty"), pressing a filled one puts it back into stored food
- `DeathScreen.cs` - on Scene 1's `DeathScreen` container. `Show()` (called by `PlayerStats` at 0 health) shows "YOU DIED!" and the `SessionTracker` log in the `Window` (Frame) and pauses the game. RETURN TO HUB loads `Hub Scene`, RESTART LEVEL reloads the level
- `ArmorCard.cs` - on the `ArmorCard` prefab. Drag an armour asset into `Item` (its picture shows on the card) and pick `Mode`: **Craft** (Blacksmith: shows the ore recipe in green/red, Craft button), **Buy** (Store: Buy pop-up for coins), **Equip** (Inventory: wear this one, only one at a time)
- `ShopPopups.cs` - on the Hub's `StoreUI` container. Runs the shared `BuyPopup` ("Buy <item>", button "Buy: <cost>", also used for every upgrade: "Buy Damage (10 → 13)" / "Buy UV Lazer" / "Buy Punch Level 2") and `RefundPopup` ("Refund <item>: <refund>"). Shows the player's coins, or why it didn't work. Buying food/drink keeps the pop-up open so you can buy several
- `WeaponUpgradeUI.cs` - on the Hub's `UpgradePopup` container. `Open(weapon)` shows "Upgrade <weapon>", the player's coins and its bars: shooters one `UpgradeBar` per `ShooterStat`, melee only the 1st bar as "Level" with what the next level changes (e.g. "Level 1 → 2: Damage 5 → 7.5"), the other rows hide. Buy opens `BuyPopup` for that bar's next upgrade, MAX when full. `Shop` (the shop window) is hidden with a CanvasGroup while it's open, not switched off, so it comes back on the same tab however the window is closed. Blocks past a bar's max hide. `Filled` / `Empty` set the block colours
- `CurrencyChangeButton.cs` - on a Button: `Mode` Add / Subtract and `Amount` of coins. Subtract doesn't go through without enough coins
- `TabSelector.cs` - a row of buttons that each open their own frame. `Tabs` = list of `Button` + `Frame`. Clicking a button shows its frame and hides the rest, the open tab's button is switched off, which turns it gold (`Animations/UI/TabButton`). Opens on the first tab each time the window opens. On the Hub's `StoreUI/GeneralSelectorUI` (5 buttons under `SectionSelector`, 5 frames under `Sections`)
- `TilePager.cs` - shows one box (page) at a time instead of a scroll view. `Pages` = list of `Order` + `Content` (the box/Frame), shown lowest order first. `Left Button` / `Right Button` flip pages and are greyed out when there's no page that way. Optional `Page Label` shows e.g. "2 / 5". Goes back to page 1 each time the window opens. Already set up on the `Assets/UI/GeneralTileWindow` prefab (4 steps)
- `PlayerHUD.cs` - goes on PlayerUI, keeps the Health/Stamina/Hunger/Thirst sliders in sync, shows the shooter's ammo in `Ammo Text` (Scene 1: `PlayerUI/Frame/AmmoCounter`, bottom right, blank when another weapon is selected) and the Q / E cooldowns in `Ability Text` (`PlayerUI/Frame/AbilityCooldowns`, above the ammo) and fills the objectives list from `Objectives`. H hides/shows the whole player UI (`GameInput.HideUI`)

## Scripts/Abilities/
- `AbilityData.cs` - an ability (Create > Game > Ability): `type` (Fire / Ice / Lightning), `colour`, `model`, base `damage`, `radius`, `cooldown`, `extra` (Ice: slow seconds, Lightning: chains) and the skill tree `nodes`
- `DashGhost.cs` - the see-through copies of the professor (in the pose of that moment) left behind while dashing, made in code
- `PlayerAbilities.cs` - on Scene 1's Player. Q / E use the equipped abilities, each with its own cooldown. E doesn't fire next to a door or a level 3 mirror (E uses those instead). Stats are the ability's plus its unlocked nodes. `SlotLabel(slot)` gives "Q  Fire  Ready" for the HUD
- `SkillTreeUI.cs` - on the Hub's `SkillTreeMenu` container. Each time the window opens it shows every branch: unlocked nodes in the ability's colour, buyable ones white with a +, locked ones dark grey. Lines light up when the node above is unlocked. Clicking a buyable node opens `BuyPopup`
- `SkillNodeUI.cs` - on the `SkillNode` prefab (`Assets/UI/SkillNode`): the circle, its icon and the title under it

## Scripts/Mobs/
- `MobData.cs` - a mob profile asset: `id`, `displayName`, `model`, `type` (Follow / Shooter), `health`, `attackDamage`, plus Follow settings (`moveSpeed`, `chaseRange`, `attackRange`, `attackCooldown`) and Shooter settings (`shootRange`, `fireRate`, `projectileModel`, `projectileSpeed`, `projectileSize`), and `drops` (loot: consumable + chance 0-1). Create > Game > Mob
- `Mob.cs` - base for every mob: health, health bar, dies at 0 (drops its loot and counts the kill for achievements). `Slow(multiplier, seconds)` slows it (Ice), `FollowMob` and `BossMob` multiply their speed by `SpeedMultiplier`, helpers for finding the player
  - `MobAnimator.cs` - on the root of the Grunt, Zombie and Tank prefabs: walks at the mob's real speed (`Walk Speed` = the speed the clip looks right at), plays the attack, and when the mob dies leaves its model behind to fall over and sink (`Fall Time`). `Muzzle` = where the Tank's shots come out. These mobs count as big as their Box Collider (`Mob.ModelBounds`), so a raised club doesn't change their size
  - `BossMob.cs` - the Plains boss (on `HexRoom/BossArena/Boss`, not spawned by a spawner). Walks at and keeps facing the player, picks a move after `Rest Between Moves`: club if close, otherwise jump slam or boulders. Takes `Shielded Damage` (0.2) of each hit while any pillar stands, full damage for `Weak Time` seconds once they're all broken. Shows its drop, the massive `Level 2 Shard` (`Portal Piece` field), when it dies. Its health is 1 for now (`Data/Mobs/Boss`, was 50) for testing. Profile: `Data/Mobs/Boss`
  - `BossPillar.cs` - a breakable pillar (`Max Health` 50) with a beam to the boss, shows a health bar (`Health Bar Prefab`) once it's hit, tells the boss when it breaks, `Rebuild()` grows it back
  - `Shockwave.cs` - the flat ring that spreads out when the boss lands
  - `FollowMob.cs` - wanders until the player is within `chaseRange`, then chases and hits them every `attackCooldown` seconds. Has a Rigidbody so walls block it
    - Tracking round walls: once the player has been within `chaseRange` it chases them until they're more than `MobPathfinder.giveUpDistance` (45) away or on a different level (more than 6 up or down, e.g. the boss room), then it goes back to wandering. Without this every mob in the maze searched for a path to the boss room twice a second, which froze or crashed the game. It walks straight at them when nothing is in the way (checked every 0.2s with a box as wide as the mob, at the player's middle height). If a wall is in the way it follows a path from `MobPathfinder` at its normal speed, re-planned every 0.5s or when the player moves 1.5. It goes straight to the furthest path point it can (up to 8 ahead), so it doesn't zig-zag. If it hasn't moved for 1s it re-plans and follows the path square by square for 1.5s
    - Keeping off walls: its wall gap is its collider's furthest corner from its middle (so it fits however it's turned) + 0.15, capped at 1.5. If no path fits with that it tries a tighter gap (about half its width). While chasing it steers away from walls near its sides and front corners, and its colliders get a no-friction material (`MobSlide`, only if they had none) so it slides along a wall instead of catching on it
  - `MobPathfinder.cs` - A* on a grid (`cellSize` 0.5) for `FollowMob`. Nothing is baked: each square is checked for walls (`Physics.OverlapBox`, ignoring the player, mobs and triggers) the first time a mob needs it, then remembered until the scene changes. A square only counts as open if the mob fits there (its clearance, about half its width), so paths keep off walls and corners. Gives up after `maxSearch` (8000) squares, then the mob walks straight at the player. `Blocked(from, to, clearance)` is the mob-width line-of-sight check. Won't search at all if the player is more than `maxPathDistance` (60) away or `maxHeightDifference` (6) up or down. A failed search waits 2s before trying again, and the remembered squares are forgotten past 200,000 so memory can't keep growing. Settings are static (admin panel > World > Mobs)
  - `ShooterMob.cs` - stays still, faces the player within `shootRange` and shoots `projectileModel` at them, out of its cannon if it has a `Muzzle`
  - The spawner adds FollowMob or ShooterMob based on the profile's `type`
- `MobHealthBar.cs` - on the `UI/MobHealthBar` prefab: slider + health number (e.g. `75 / 100`) above each mob, faces the camera
- Each mob prefab has a Box Collider on its root covering the whole model, so hits always land
- `MobSpawner.cs` - goes on a spawner (`Models/Mobs/Spawners/MobSpawner` prefab)
  - `Spawns` - rows of mob + amount, weakest first
  - Row 0 starts straight away and spawns every 5s, each next row starts 30s later and spawns 4s slower (row 1: after 30s every 9s, row 2: after 60s every 13s)
  - `Spawn Radius` - random spread, mobs are placed so they stand on the floor
  - `Activation Radius` (20) - nothing spawns until the player is this close, timings start from then (yellow circle in the Scene view)
  - `Max Alive` (4) - most mobs from one spawner alive at the same time, it waits for one to die before spawning the next
  - `Health Bar Prefab` - put above each mob it spawns
  - `MobSpawner.Make(mob, position, healthBar)` (static) spawns a single mob, used by the admin panel
  - Shows a red circle in the Scene view

| Mob | Type | Health | Attack Damage | Speed | Per spawner |
|---|---|---|---|---|---|
| Grunt (level 1) | Follow | 100 | 10 / hit | 3.5 | 8 |
| Zombie (level 2) | Follow | 125 | 15 / hit | 2.5 | 4 |
| Tank (level 3) | Shooter | 200 | 22 / shot | stays still | 2 |
| Plains Guardian (boss) | Boss | 1500 | 30 slam / 20 boulder / 25 club | 2.5 | 1 (HexRoom) |

Plains and Sand mobs have the same stats and loot. The Plains spawners use the Plains three, the Desert's two guardians are a Sand Zombie (Block Room) and a Sand Tank (Sun Room).

Loot (each rolled separately when the mob dies):

| Mob | Beans | Water Bottle | Soda | Meat | Steak |
|---|---|---|---|---|---|
| Grunt (level 1) | 30% | 25% | - | 25% | - |
| Zombie (level 2) | 40% | 35% | 20% | 35% | 12% |
| Tank (level 3) | 55% | 45% | 35% | 35% | 30% |
| Sand Wraith | - | - | - | 30% | 10% |

Meat and Steak only come from mobs (`spawnsInLevels` off, not in the shop).

## Scripts/Loot/
- `LootDropper.cs` - `LootDropper.Drop(mobData, position)` rolls the mob's `drops` and spawns a Pickup for each success. Called by `Mob` when it dies
- `Pickup.cs` - a dropped consumable on the ground
  - `Pickup.Spawn(position, item)` makes one from the item's `model` (Models/Consumables, Models/Ores). Items with no model fall back to a small cube: blue for drinks, orange for food, the ore's colour for ores, white otherwise
  - Glows so it's easy to spot: green for food and drink, purple for ores (`Effects.AddGlow`)
  - Sits still on the ground, walk over it to pick it up. Food/drink that doesn't fit in the backpack goes into the profile's stored food (pick it in the Hub). Ores always go in the ore pouch
  - Disappears after `Lifetime` (30s)
- `FoodSpawner.cs` - one `FoodSpawner` object in each level scene (Scene 1 Plains, Scene 2 Desert). Every `Interval` (30s in both levels, so food is worth looking for) it drops one random food or drink near the player, up to `Max Alive` (5) at once, each lasting `Lifetime` (60s). Picks from the `ItemDatabase` food and drinks with `spawnsInLevels` on (Beans, Bread, Water Bottle, Soda, Milk, Juice). The spot is 6-14 m from the player, on flat ground, clear of objects and not behind a wall. `spawning` is static (admin panel toggle), `SpawnOne()` drops one straight away
  - Counts towards achievements and the level's `SessionTracker`. (Bag Full / Pack Mule can't unlock any more since food never stays on the ground)
- `FloatingText.cs` - `FloatingText.Show(position, message)` shows a short message (e.g. "+ Beans") that floats up and fades

## Scripts/Achievements/
- `AchievementData.cs` - one achievement: `id`, `title`, `description`, the stat it tracks and the `goal`
  - Tracked stats (`AchievementStat`): MobsKilled, ItemsPickedUp, ItemsConsumed, DrinksConsumed, FoodEaten, DropsMissed
- `AchievementManager.cs` - holds every achievement and a counter per stat
  - Other scripts call `AchievementManager.Add(stat, 1)` when something happens, achievements unlock when their goal is reached
  - `OnUnlocked` event for UI, progress saved per profile (`achievements_1.json` to `achievements_3.json`, `achievements.json` when testing a scene directly)
- `AchievementPanel.cs` - on `Canvas/AchievementUI`. J opens a list of all achievements, e.g. `[ ] Slayer - Kill 10 mobs (7/10)`, `[x]` when unlocked
- `AchievementPopup.cs` - on `Canvas/AchievementUI`. Shows "Achievement unlocked: X" at the top for `Show Time` (3s)

| Achievement | Goal |
|---|---|
| First Blood / Slayer / Exterminator | Kill 1 / 10 / 50 mobs |
| Finders Keepers / Scavenger / Hoarder | Pick up 1 / 10 / 30 items |
| Snack Time / Well Fed | Eat or drink 1 / 20 items |
| Thirsty Work | Drink 5 drinks |
| Hungry Hunter | Eat 5 food items |
| Bag Full / Pack Mule | Walk over 1 / 5 pickups with a full inventory |

## Scripts/Hub/
- `ReadWritePlayerProfile.cs` - was the Library's script (not in any scene since the Library became the Inventory, kept in case it's wanted again). Writes the saved profile out as text: level, coins, health/stamina/hunger/thirst, equipped gear, owned weapons, inventory, and every achievement with progress (e.g. `[ ] Slayer - Kill 10 mobs (7/10)`)
  - Put it on a window's Frame (e.g. a `GeneralTextWindow`), drag `Content/Title1` into `Title Text` and `Content/Context` into `Body Text`
  - Refreshes every time the window opens
  - Title = player name, body = stats. If no profile was picked on the Main Menu (e.g. testing the Hub directly) it shows "Profile not loaded" / "Profile has not generated... something gone wrong :/"

## Scripts/Level3/
- `Level3Manager.cs` - one per Level 3 scene (`Level3Manager.Instance`). Knows the `Desert` and `Dungeon` roots and both spawns. `EnterDungeon(move)` / `EnterDesert(move)` move the player and swap the look: desert = sun + `DayNight` on, warm flat ambient, sand background. Dungeon = sun and `DayNight` off, dark ambient, near black background, and the desert is switched off. Makes its own `ObjectiveText` (top centre, hidden while a menu is open or you're sinking) and the `LevelTitle` ("Level 3 / The Sunken Halls") that fades in when you reach the dungeon
- `SandTrap.cs` - on the treasure in the desert. Within `Trigger Radius` (2.6): the `SandPit` swirl grows and spins, a sand burst, the screen shakes, the player (controls off, physics off) and the `Treasure` sink, then sand fills the screen with "The sand swallows you..." and the manager moves them to the dungeon. The sequence runs on the manager because the desert gets switched off half way. `ResetTrap()` puts the treasure back (the manager does it on `EnterDesert`). Timings and look are all on the component
- `TorchFlicker.cs` - flickers a light (two speeds of noise) and scales its flame. `TorchFlicker.brightness` scales every torch at once
- `DungeonChest.cs` - opens when the player walks up (lid swings back, coins burst, floating "+50 coins"), adds `Coins` to the profile and saves. Once per scene load
- `ProximityHint.cs` - shows a line of text near the bottom of the screen while the player is within `Radius` (sealed door, return portal). All hints share one text
- `BobAndSpin.cs` - spins (any axis) and bobs an object (the coin over the treasure, the portal swirl)
- `Level3Effects.cs` - particle effects built in code: put it on an object and pick `Drifting Sand`, `Embers`, `Falling Sand`, `Dust` or `Sparkles`, `Area` is the box they start in. `Level3Effects.Burst(Sand/Coins, position)` for one-off puffs. Uses `Sprites/Default` with a soft circle texture made in code, so no particle assets
- `ScreenMessage.cs` - static helper that makes text and a full screen fade on the scene's Canvas from code (same font as the HUD)
- `PuzzleRoom.cs` - one per key room: waiting, then fighting (player walks in, `Gate` rises, the room's `MobSpawner`s spawn), then puzzle (all their mobs dead, gate drops), then solved (`Solve()` switches the `Key` on). `PuzzleRoom.Current` is the room the player is in, `Objective()` is what the objective line shows. `Size` is the inside of the room
- `PushBlockPuzzle.cs` - the block puzzle: block kinematic until the room's in puzzle state, low friction so the ball can shove it, snaps onto `Target` within `Snap Radius`, `Reset Plate` puts it back
- `MirrorPillar.cs` - a turning mirror: E within `Radius` turns `Turn Part` by `Turn Step` (90), only in puzzle state. `Mirror Surface` is the collider the beam bounces off. `MirrorPillar.PlayerNear` stops E using the ability
- `LightBeamPuzzle.cs` - the beam: raycasts forward from itself, reflects off mirror surfaces, stops at anything else, draws a `LineRenderer`. On the `Receiver` for `Hold To Solve` seconds in puzzle state = solved
- `DungeonKeys.cs` - static count of keys held and found (cleared when the level loads). `DungeonKey.cs` - the key pickup (rises out of the floor when switched on). `KeySlot.cs` - a keyhole pedestal that takes a held key
- `DungeonDoor.cs` - a double door, both halves swing on their hinges. No slots: opens when the player is close. With slots: opens when they're all filled, and keeps its `ProximityHint` up to date
- `CutawayWall.cs` - on a wall piece with an `Outward` direction: hidden (shadows only) while that side faces the camera. Works for corridors, unlike `WallHider`
- `AreaMessage.cs` - banner message the first time the player walks into a box
- `Level3Manager.Banner(text)` shows a message in the middle of the screen for a few seconds
- `BossCutscene.cs` - on `BossRoom/BossCutscene`. Walk into `Trigger Size` and it plays the opening scene (see the boss room above), then `SandWraithBoss.StartFight()`, then after the boss dies opens the bars, raises the exit portal and drops the Level 3 shard (`Shard Model` = `Models/Shards/Level_Shard_3`, `BossShard`). The king's lines are in `SandWraithKingLines` at the top of the file. `SkipToFight()` jumps straight to the fight (checkpoint and admin panel)
- `BossShard.cs` - the purple Level 3 shard Sekhara drops. `BossShard.Spawn(model, position)` makes it: it rises out of the sand where the boss fell (kept off the exit portal), spins and glows. Walking onto it sets `HasLevel3Shard`, so the Level 3 portal in the Hub opens next time (`PortalSlot` places it, the portal says "Nothing through here yet" until Level 3 has a scene)
- `SandWraithBoss.cs` - the boss, a `Mob` (so weapons, abilities, kill counts and achievements all work on it). Picks an attack after each rest (dash slash, triple dash, sweep, sand ambush, it won't do the same one twice in a row), every attack's damage, warning time, size and speed is on the component. Animates its own arms, cape, lean and float. Can't be hurt until `StartFight()` or while sunk in the sand
- `SandWraithModel.cs` - on the boss. Loads `Resources/Models/Sekhara` (the Blender model), hides the block model, moves the Blender arms and cape onto the boss's own pivots so `SandWraithBoss` still animates them, and adds the effects: a glowing trail off every blade tip (`BladeTip_*`, so slashes and dashes draw arcs), the `SandRibbons` spinning round it (see-through sand), glowing eyes, runes and blade edges. `Yaw Offset` turns the model if it ever faces the wrong way. No fbx = keeps the block model
- `AttackTelegraph.cs` - red warning shapes on the floor from code: `Line`, `Cone`, `Circle`. Faint outline of the whole area, then a fill grows across it over the warning time. `Follow()` / `Lock()` for a circle that chases the player then stops
- `DialogueBox.cs` - speech box along the bottom of the screen for cutscenes, typed out letter by letter. `yield return DialogueBox.Say(name, line)`, a cut off number makes someone get interrupted mid word


## Scripts/World/
- `SessionTracker.cs` - the level's own log for this run: time survived, mobs killed (`Mob` reports) and items picked up (`Pickup` reports). `Report()` is what the death screen shows. One per level, on the `DeathScreen` container
- `HubHUD.cs` (Scripts/Hub) - the Hub's player info: name, level, XP bar and coins. Only changes the text when the profile changes
- Hub floor decoration (`Structure/Decoration`): the four `FloorBlock` bars have colliders the same height as the bars (they were twice as tall, so the player floated over them), and `FloorCircle` uses a mesh collider so its edge matches the round shape (its square box collider stuck out at the corners)
- `HubObjective.cs` (Scripts/Hub) - on `PlayerInfo`. Playtesters felt lost in the Hub, so it shows what to do next as a line at the top centre and a spinning yellow marker over the place: the Welcome stall (until it's read), then the Level 1 portal (until the boss shard is picked up), then "spend your coins" (no marker). Builds its own `ObjectiveText` (next to `PlayerInfo`, so menus draw over it, hidden while a menu is open) and `ObjectiveMarker`. Finds `IntroWall` and `Level1Portal` by name if its fields are empty
- `BossReward.cs` (Scripts/Mobs) - `BossReward.Give(position)`, called by `BossMob` when it dies: 500 coins, XP (at least 500, always enough for one level), 4-6 random items (60% a food/drink into the backpack or stored food, 40% 1-3 ores: stone 60%, iron 30%, steel 10%). Saves and shows each reward as floating text
- `PortalPiece.cs` - spins and bobs the portal piece the boss drops (its `ShowUIonApproach` opens the pop-up). Walking onto it sets `HasPortalPiece` on the profile and saves. `Gives Level Shard` (2 on the Plains boss's drop, which is the `Level_Shard_2` model) also gives that level's shard (`HasLevel2Shard`), so it can be placed on the pedestal by the Level 2 portal in the Hub
- `PortalSlot.cs` - on a `LevelPortal`'s `ShardPedestal`. `Level` 2 takes the gold level shard (`HasLevel2Shard`), 3 the purple one (`HasLevel3Shard`). Arriving in the Hub holding the shard places it by itself after `Place Delay` (1s): the shard drops onto the pedestal and the portal opens (the `Place Prompt` pop-up isn't used any more). Sets the portal animator's `Locked` bool (`Portal Animator`, found on the parent if empty). Place shows `Placed Shard` on the pedestal, plays its `Insert` trigger and saves `Portal2Open` / `Portal3Open`. `Opens Scene` is the level an opened portal loads (Level 2: `Scene 2 Desert`); empty and the open portal does nothing (Level 3). Right-click the component for **Give Shard (testing)**
- `RadiusUI.cs` (was `MenuZone`) - shows a UI when the player walks close, hides it when they walk away. The player can still walk while its UI is open, so walking off the circle closes it (it marks the UI's `OverlayUI`s as `walkAway`)
  - `UI` - what to show, normally a menu's `Frame`. `Radius` - how close to open it. The glowing circle (`Radius Ring`, a flat model 1 unit across) is sized to the radius and brightens (its `Animator`'s `Active` bool, `Animations/Selector`) when the player is within `Show Ring Within` or the mouse is over it
  - Hover and click: with `Clickable` on, the mouse is over a circle when its ray passes over the circle's floor area up to `RadiusUI.hoverHeight` (4) high; then the `Hovered` bool makes the name glow and the top-right `HoverInfo` panel shows `Hover Text` and `Description` (until the player walks up). `Name Label` shows `Hover Text` in capitals; empty `Hover Text` = no floating name (Scene 1's circles). Clicking opens the UI from anywhere; it closes again once the player walks 1.5 away. Ignored while a menu is open or the mouse is over UI
  - The ring always lies flat and matches the radius, even under a rotated or scaled sign
  - Use it through the `Models/ShowUIonApproach` prefab (RadiusUI + glowing rune circle + glow light + floating name). In the Hub, every stall (Shop, Inventory, Blacksmith, Skill Tree, Welcome, Exit), each level portal (3.5 in front) and `Levels` have one
- `HubPortal.cs` - goes on a portal with a trigger collider
  - Walking in loads `Scene Name` (must be in Build Settings)
  - If `Locked`, shows `Locked Message` for `Show Message For` seconds instead
- `PortalShard.cs` - a Portal Shard (the `Models/PortalShard` prefab), used in Scene 1. Its model and light both disappear when picked up. Keeps its portal locked (LevelPortal animator `Locked` on, `approach` circle off) until the player walks within `pickupRadius`, then opens it and hides itself. Static `CollectAll()` for the admin panel. Not saved
- `HideWhileInside.cs` - hides its `hide` renderers while the player is within `radius` (flat) of `centre` and below `maxHeight`. In Scene 1 it hides the volcano's cone while you're in the boss room
- `FallCatcher.cs` - on `SkyIslands/FallCatcher` in Scene 1. Remembers the last spot the player stood on solid ground (rope planks don't count) and puts them back there with `fallDamage` when they drop below `killBelow`. `catchFalls` and `fallDamage` are static so the admin panel can change them
- `WallHider.cs` - goes on `Structure/HubCave/Cave_Shell/Walls` in the hub (each `Wall_nn` piece has a MeshCollider). Hides the walls between the camera and the player so they don't block the view (they still have colliders and shadows)
- `DoorInteract.cs` - goes on a door. `DoorInteract.PlayerNearDoor` is true while the player can use one (then E opens the door, not the E ability)
  - When the player is within `Radius` of `Interact Point`: shows the on-screen `Prompt` (circle with "E" / "Click") above the door
  - Press E (`GameInput.Interact`) or click the prompt to move the player to `Destination`
  - `Radius Ring` - circle on the floor showing the radius, visible within `Show Ring Within`
  - Still used by `PrototypeSkip`. The end-room door's one is switched off (it uses a pop-up now)

## Scripts/Models/
- `StreetLight.cs` - on the `StreetLight` prefab. Keeps it on all the time: the `Bulb` glows (emission, `Glow Colour` white) and its point light is on (white, range 10, intensity 2)

## Scripts/TestZone/
- `TestZoneBrowser.cs` - the prefab browser in testZone. Makes the list and pages from `uiPrefabs`, `buttonTemplates`, `actionButtons` and the groups under `worldPrefabs`. `SetOpen` / `Open` / `Roam`, `Show(page)`, `Next` / `Previous`, `SetZoom` / `Fit` / `RealSize`, `GoTo(target)` stands the player next to a world prefab, `BackToStart()`. H (`GameInput.HideUI`) opens and closes it
- `EffectPreview.cs` - plays an effect prefab over and over where it stands (`Every`, `Seconds`, `Scale`, `Stretch`). With `Fly Distance` it flies forward like a shot and plays `Hit Effect` where it stops

## Scripts/Generic/
- `OnClickMoveToPos.cs` - on a Button: moves the player (tagged `Player`) to `Target`'s position when clicked. Used by the Enter Building pop-up's Enter button
- `Effects.cs` - puts the effect prefabs in the right place: `Play` (one-off), `AddGlow` (drops), `Release` (red glow round the player, one copy played again each shot), `LetFade` (particles of a finished shot), `Ground` (floor under a point). `itemGlow` / `releaseGlow` switch the glows off
- `LowPoly.cs` - shared helpers for models and effects made in code (the raygun, lazer bolts and hits): `LowPolyMesh` builds flat-shaded meshes from boxes, n-sided prisms, rings and icospheres (one submesh per colour), `LowPolyFx` makes lit materials, unlit glow materials, parts and square particle systems. Glow, trails and particles use `Sprites/Default`, which is always in the build
- `FaceCamera.cs` - keeps a label turned towards the camera (used for the names above the portals and stalls). With `Face Player Within` above 0, while the player is that close it smoothly turns to point straight at the camera (which follows the player), so it turns as they walk around it and always reads square-on; it turns back when they leave (`Turn Speed`). The SHOP, INVENTORY and SKILL TREE signs use 10
- `InactiveOnStart.cs` - turns its object off when the scene starts. Leave the object switched on in the editor, otherwise this won't run until it's first enabled

## adminPanel/ (testing only)
The admin panel is **only for testing**, it isn't part of the game. Owner Ashar.
- Press **P** in any scene to open/close it (`GameInput.AdminPanel`). It's a scrolling side panel on the right 20% of the screen (`Width Percent` on the prefab)
- Nothing goes in a scene: `AdminPanel` spawns `Resources/AdminPanel.prefab` by itself when the game starts and keeps it across scene loads (`DontDestroyOnLoad`). It rebuilds its rows on every scene load so it only shows what that scene has
- The prefab only holds settings (built-in font and UI sprites, `Width Percent`, `Start Open`, `Include In Builds`: untick to keep it out of WebGL/exe builds). The UI itself is built in code: `AdminPanel` container (always on) > `Frame` (P toggles it) > `Panel` > title bar + scroll view, following the UI POLICY layers
- While you type in one of its fields, or the mouse is over it, its `InputBlocker` (an `OverlayUI`) freezes the player, so typing numbers doesn't eat food and clicks don't shoot
- Every section is a **dropdown**: click its header bar to open/close it (▼ open, ► closed). **Expand all** / **Collapse all** sit at the top. Info, Player and Stats start open, and open/closed is remembered across scene loads. Closed sections don't update, so they cost nothing
- `AdminPanel.cs` - spawning, the P key, the shell and the row helpers (`Header` starts a dropdown section, `SubHeader`, `Info`, `Note`, `Buttons`, `SliderRow`, `ToggleRow`, `FieldRow`). Every `SliderRow` has a field next to the slider: type an exact value and press Enter or click away (it can go above the slider's top end, never below its bottom end)
- `AdminPanelSections.cs` - every control, one method per section, in this order:
  - **Info**: Reset all (every panel setting back to the scene's own values: cheats off, fly speed, time scale 1, boss lights, torch brightness, day length, mob pathfinding, sprint, jump, camera, survival rates. Doesn't touch the save: coins, items, stats and speed stay), Reload scene, then scene, profile, FPS, time scale
  - World > **Mobs**: a button to spawn any mob in the `ItemDatabase`'s `Mobs` list in front of the player
  - World > **Food on the ground**: how many are out, food spawns by itself on/off, seconds between spawns, most at once, spawn one now. Stats: full health, stamina, food and thirst at the start of every level on/off
  - Items > **Guns**: for each gun, equip it (gives it to you too), next lazer/bullet, max every upgrade, reset its upgrades. Endless ammo on/off and barrel spin up time (x0 = fires straight away)
  - Items > **Drops and effects**: drop all food here, drop all ores here (a ring round the player), glow on new drops on/off, red glow when shooting on/off
  - Player: **Smooth movement** toggle (the player's body is smoothed between physics steps, `PlayerController` turns it on at the start; off = how it was before)
  - Portals and level shards > **Turn on Level 2 now**: opens the Level 2 portal (in the Hub it opens straight away, no shard or reload needed)
  - Portals and level shards > **Finished levels (white portals)**: Level 1 finished, Level 2 finished toggles (the portal changes straight away)
  - **Test zone** (testZone scene only, open by default): controls reminder, prefab browser open (same as H), back to the start
  - **Scenes and save** (second from the top, open by default): load any scene in Build Settings, reload, save profile now. Hub start screen: show it again (reloads the Hub), skip it, camera spin speed
  - **Level 1 (sky islands)** (Scene 1 only, open by default): teleport to Island 1, 2, 3, 4 or the boss room; portal shards: how many are collected, unlock each island portal on its own, go to its shard, unlock all, lock all again; give/take the Level 2 shard; the Plains boss's health (slider or typed) and Kill boss; catch falls on/off and fall damage; the invisible edge walls, the boss room's lava border and hiding the volcano cone on/off
  - **Player**: speed slider and exact value, snap to whole numbers, round speed, reset to 5, sprint multiplier, jump force, dash speed, dash time, dash stamina cost, dodge time, current velocity
    - Look (saved on the profile): hair, glasses, lab coat and backpack (Next goes through the options), shirt colour buttons
  - **Stats (0-100)**: Health, Food (hunger), Thirst, Stamina sliders, All 100 / All 50 / Food+thirst 20 / Food+thirst 0 (tests starving). Damage tests: Hit 10/25 (through armour, like a mob), Heal 25, Health 1, Kill player (tests the death screen). Cheats: invincible, freeze food/thirst/stamina at 100
  - **Collision**: no collision (collider and gravity off, Space flies up, Ctrl down), fly speed
  - **Position**: current position, teleport to X Y Z, save/go to a spot, buttons for `PlayerSpawn`, `LandingSpot`, `HelperSpot`, `DoorSpawn` when the scene has them, middle click teleports to the mouse
  - **Camera**: orthographic/perspective, orthographic size, FOV, distance, pitch, yaw, roll, rotate speed, arrow key spin speed, arrow key zoom speed, follow delay, stay level when jumping, top-down, isometric, reset to the scene's values
  - **World > Boss room** (Plains only): boss room light brightness (x the scene value)
  - **Level 2 (desert)** (Scene 2 Desert only): go to dungeon / back to desert, set off the sand trap, sinking time, torch brightness, desert thirst speed. Dungeon: keys held, teleports to the rooms, give a key, kill room guardians. Boss: health, skip to the fight, kill boss, boss health 10 / full, Level 3 shard state and **Drop the Level 3 shard here**
  - **Hub guide** (Hub only): objective text on/off, yellow marker on/off, marker height
  - **Portals and level shards**: Level 2/3 shard and portal state, give Level 2/3 shard, open both, lock both (reload the Hub to see it), hover area height for the click circles, how long the top-right info panel stays
  - **Survival rates**: every `PlayerStats` rate (food/thirst drop, starving hit time and damage, health regen, food and thirst per stamina and per power, thirst speed, low and well fed levels, sprint cost, stamina regen)
  - **Armour**: worn armour's shield (slider, Repair, Break, Take off), owned pieces (+1, Wear)
  - **Coins and XP**: set coins, +100/+1000/-100/0, set level, +250 XP, +1 level
  - **Items**: unlock all weapons, unlock all skill nodes, ores (+1/+10/0), stored food and drink (+1/+5/0)
  - **Scene menus**: a tick box for every menu in the scene (any Frame under a Canvas with `InactiveOnStart` or `OverlayUI`, plus Esc menus), named after its container: tick to open it, untick to close it, and **Close all menus**. Lets you test a menu without walking to it. Closing a menu this way only hides it, it doesn't press the menu's own Close button (e.g. closing `IntroMenu` here won't remove the welcome stall)
  - **World**: time scale (pause/1x/2x), time of day and day length (scenes with `DayNight`), mobs alive, kill all mobs, mob pathfinding on/off, path grid size, path search limit, draw mob paths (Gizmos), forget walls (re-check)
- Cheats (no collision, invincible, freeze) stay on across scene loads until switched off
- **Adding something that can be tuned?** Add a control for it here too (see `CLAUDE.md` and `AUTOMATIONS.md` > Admin Panel)

## Scripts/Editor/
- `GitHooksSetup.cs` - version tracking: when the project opens in Unity it runs `git config core.hooksPath .githooks` (this repo only), so `.githooks/pre-commit` bumps the version on every commit. Logs once when it switches it on. Editor only
- `SlamWarningDisc.cs` (Scripts/Mobs) - on the boss's `SlamWarning`: adds a see-through red disc inside the ring that flashes (`Colour`, `Pulse Speed`, `Pulse Amount`), same 1-unit size as the ring. `BossMob` adds it by itself if it's missing
- `RingLine.cs` - draws a flat 1-unit circle with a LineRenderer, used for the radius rings (`RadiusUI`, `DoorInteract`, boss slam warning). Written with Claude (Anthropic), owner cthullu96
- `ReloadChangedScenes.cs` - reloads the open scene when its file changes on disk (a `git pull`, or edited outside Unity), including after a recompile or leaving Play mode, when Unity would otherwise keep showing its own old copy. Asks first if the scene has unsaved changes. Nothing to set up. Editor only
- `WeaponUpgradeBuilder.cs` - adds **Tools > Build Weapon Upgrades**. **Old look:** running it again would undo the purple style on `UpgradePopup` and `AmmoCounter`, change them by hand instead. Opens the Hub, sets the shop title to "Shop" and builds `UpgradePopup` (removing the old one), then opens Scene 1 Plains and adds `AmmoCounter` (wired into `PlayerHUD`). Saves both. Running it again replaces them. Editor only
- `PortalSlotBuilder.cs` - adds **Tools > Add Portal Slots**. With the Hub open, puts a square slot on each portal's inner pillar (Level 1 purple, Level 2 dark grey), adds `PortalSlot` to `Level2Portal` and the `PlacePiecePrompt` pop-up (`GeneralPopUpWindow`). Editor only
- `BossRoomBuilder.cs` - adds **Tools > Build Boss Room**. With Scene 1 Plains open, builds the boss, pillars, portal piece, `PortalPieceMenu` and the `PrototypeSkip` pad, and makes `Data/Mobs/Boss.asset` and `Models/Boss/Boulder.prefab` if they don't exist yet. Editor only

# Save Data
- Saved as JSON in Unity's persistent data folder, not in `Assets/` (Assets is read-only in a build)
- Windows: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\GAMEDEV26\`
  - `profile_1.json` to `profile_3.json` - the 3 player profiles (name, passkey, shirt colour, look, created, stats, coins (saved as `tokens`), owned items, item levels, shooter upgrades, skill tree nodes, current inventory incl. abilities on Q/E)
  - `achievements_1.json` to `achievements_3.json` - each profile's achievement progress and unlocks
  - `profile.json` / `achievements.json` - used when a scene is played without picking a profile (testing)
  - The passkey is stored as plain text, it only stops someone clicking into the wrong profile
- Same location in the editor and in builds
- The save only stores item ids, so item stats/models can be changed without breaking saves
- To reset, delete the file or right-click **Player Stats > Delete Save** (resets progress, keeps the name, passkey and colour). Delete a whole profile from the Main Menu

# Weapons and Items
- Every item is an asset in `Assets/Data/`
- Full step-by-step guide: `AUTOMATIONS.md` > Adding Items
- To make a new one:
  - Right-click in Project > **Create > Game > Weapons > Shooter / Lazer / Melee**, or **Create > Game > Consumable**
  - Give it a unique `id`, set its stats (and `model` for weapons)
  - Add it to the right list in `Assets/Resources/ItemDatabase.asset`, otherwise the game can't find it
  - New lazer? Also add it to the gun's `Lazers` list
- EM Raygun, Lazer and Punch are `unlocked` (every player starts with them), everything else must be bought

Upgrades (melee): 3 levels, bought on the Level bar in the upgrade window. Level 1 comes with the item, level 2 costs half its price, level 3 costs 1.5x its price (100-coin item: 50, then 150). Refund = a third of the price (34), whatever the level, and the level goes back to 1.

Shooters have upgrade bars instead, each bought on its own in the shop (Upgrade on the card). Refunding a shooter resets its bars. The refund is always a third of the gun's price: upgrades never change it and aren't refunded. EM Raygun (magazine: 20 shots):

| Bar | Start | Per upgrade | Max (5 upgrades) | Upgrade costs |
|---|---|---|---|---|
| Damage | 10 | +3 | 25 | 20, 40, 60, 80, 100 |
| Fire Rate (shots/sec) | 4 | +0.8 | 8 | 20, 40, 60, 80, 100 |
| Bullet Speed | 20 | +4 | 40 | 15, 30, 45, 60, 75 |
| Reload Time (sec) | 2 | -0.3 | 0.5 | 15, 30, 45, 60, 75 |

| Lazer bar | Cost | Perk | Model |
|---|---|---|---|
| Lazer | starting | - | `Lazer` |
| UV Lazer | 100 | Bigger shots (size 1.5) | `UV Lazer` |
| Gamme Lazer | 200 | Bigger shots, goes through 2 enemies | `Gamme Lazer` |

AK67 (300 coins, magazine: 30 shots):

| Bar | Start | Per upgrade | Max (5 upgrades) | Upgrade costs |
|---|---|---|---|---|
| Damage | 9 | +2.5 | 21.5 | 30, 60, 90, 120, 150 |
| Fire Rate (shots/sec) | 7 | +0.7 | 10.5 | 30, 60, 90, 120, 150 |
| Bullet Speed | 30 | +4 | 50 | 20, 40, 60, 80, 100 |
| Reload Time (sec) | 1.8 | -0.2 | 0.8 | 20, 40, 60, 80, 100 |

| Bullets bar | Cost | Perk |
|---|---|---|
| Brass Round | starting | - |
| Red Tip Round | 120 | Bigger shots (size 1.4) |
| Blue Tip Round | 220 | Bigger shots (size 1.5), goes through 1 enemy |

Deathmachine (750 coins, magazine: 120 shots, barrels spin up for 0.7 s before it fires):

| Bar | Start | Per upgrade | Max (5 upgrades) | Upgrade costs |
|---|---|---|---|---|
| Damage | 6 | +1.5 | 13.5 | 50, 100, 150, 200, 250 |
| Fire Rate (shots/sec) | 14 | +1.2 | 20 | 50, 100, 150, 200, 250 |
| Bullet Speed | 28 | +4 | 48 | 30, 60, 90, 120, 150 |
| Reload Time (sec) | 4 | -0.4 | 2 | 30, 60, 90, 120, 150 |

| Bullets bar | Cost | Perk |
|---|---|---|
| Iron Slug | starting | - |
| Toxic Slug | 200 | Bigger shots (size 1.4) |
| Death Slug | 400 | Bigger shots (size 1.6), goes through 2 enemies |

Melee: level 2 = 1.5x damage, level 3 = 2x damage, everything else the same (change per level in the asset).

| Melee | Damage (Lv 1 / 2 / 3) | Attacks/sec | Radius |
|---|---|---|---|
| Punch | 5 / 7.5 / 10 | 2 | 1.2 |
| Kick | 8 / 12 / 16 | 1.2 | 1.5 |
| Bat | 15 / 22.5 / 30 | 1 | 2 |


# Abilities and Skill Tree
Every player has Fire, Ice and Lightning for free at their base stats. Put one on Q and one on E in the Hub's Inventory (Abilities tab). The Skill Tree stall upgrades them with coins.

| Ability | What it does | Damage | Radius | Cooldown | Extra |
|---|---|---|---|---|---|
| Fire | Fireball towards the mouse, explodes on what it hits | 25 | Blast 3 | 6s | - |
| Ice | Frost nova around you, hurts and slows mobs (half speed) | 10 | 5 | 8s | Slow 2s |
| Lightning | Hits the nearest mob in range, jumps to more (half the range each jump). Nothing in range = no cooldown | 20 | Range 10 | 5s | Chains 2 |

Each ability asset has a `model` and a `hitEffect`: Fire's is the explosion, Lightning's is the bolt that strikes each mob it hits. Using any ability plays the red release glow (Lightning only if it hits something).

Skill tree: each ability's branch starts at the ability (free) and splits into two paths of 3 nodes. A node can only be bought once the node below it is unlocked. Costs 40, 70, 120 along each path.

| Ability | Left path | Right path |
|---|---|---|
| Fire | Hotter Flames +10 Damage, Searing +10 Damage, Inferno +20 Damage | Wider Blast +1 Blast, Quick Cast -1s Cooldown, Firestorm +1.5 Blast |
| Ice | Chill +1s Slow, Frostbite +10 Damage, Deep Freeze +2s Slow | Wide Frost +1.5 Radius, Cold Snap -1.5s Cooldown, Blizzard +2 Radius |
| Lightning | Charged +8 Damage, High Voltage +8 Damage, Overcharge +14 Damage | Arc +1 Chain, Quick Strike -1s Cooldown, Storm +2 Chains |

New node? Add it to the ability asset's `Nodes` list (`title`, `stat`, `amount`, `cost`, `parent` = index of the node below it or -1 for the ability, `column` -1/0/1, `row` 1-3). The tree draws itself from that list.

| Ore | Mob Lv1 (tier 1) | Lv2 (tier 2) | Lv3 (tier 3) |
|---|---|---|---|
| Stone | 15% | 22.5% | 30% |
| Iron | 5% | 7.5% | 10% |
| Steel | 2% | 3% | 4% |

Rolled by `OreDropper` on every kill (not the boss), on top of the mob's own food/drink drops. Ores can't be bought, only crafted with at the Blacksmith.

| Armor | Store (coins) | Blacksmith recipe | Shield | Next piece after | Repair |
|---|---|---|---|---|---|
| Stone Armor | 200 | 5 Stone | 25 | 10s | 15 coins |
| Iron Armor | 500 | 5 Iron + 3 Stone | 50 | 7s | 30 coins |
| Steel Armor | 1000 | 3 Steel + 3 Iron | 75 | 4s | 50 coins |

The armour bar sits above Health in the HUD (`ArmorBar`), hidden when no armour is worn, and shows "New armor in Xs" while the next piece goes on.

| Consumable | Restores | Coin Cost |
|---|---|---|
| Beans | Hunger +40 | 10 |
| Water Bottle | Thirst +50 | 10 |
| Soda | Thirst +25, Stamina +30 | 15 |
| Bread | Hunger +30 | 8 |
| Milk | Thirst +30, Hunger +10, Health +5 | 12 |
| Juice | Thirst +35, Stamina +20 | 12 |
| Meat (mob drop) | Hunger +55, Health +25 | 30 |
| Steak (mob drop) | Hunger +80, Health +45, Stamina +10 | 50 |

`spawnsInLevels` on a consumable (on by default) lets the `FoodSpawner` drop it in levels.

Every item has a `coinCost` and `levelRequired`. Weapons and lazers default to 100 coins and level 1. All lazers travel 50 units.

# Blender Models
- `Tools/Blender/` (outside Assets, Unity ignores it) holds Blender scripts that build models
- `sekhara_boss.py` - the level 3 boss. Open Blender, go to the **Scripting** tab, **Open** this file, **Run Script**. It clears the scene, builds Sekhara (low poly, flat shaded, about 4.6 tall, facing -Y) and exports it straight to `Assets/Resources/Models/Sekhara.fbx` (it looks for `Documents/GAMEDEV26`). Switch back to Unity and it reimports
  - Parts the game looks for by name, keep them if you edit it: `Arm_UL`, `Arm_UR`, `Arm_LL`, `Arm_LR` (origin at the shoulder), `BladeTip_UL/UR/LL/LR` (empties at the blade tips), `Cape` (origin at the shoulders), `SandRibbons`, `EyeGlow`
  - Materials with `Glow` in the name glow in the game, `Sekhara_Sand` on the ribbons turns see-through
  - Editing by hand in Blender is fine too: change it, select everything in the `Sekhara` collection and export as FBX with Forward -Z, Up Y, Apply Scalings "FBX All" and **Apply Transform unticked** (ticked, it turns the arms, cape and ribbons on their side), to the same path
