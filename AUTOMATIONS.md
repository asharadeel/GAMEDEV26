# AUTOMATIONS

This is an AI-written document: step-by-step guides and rules for repeatable tasks, so everything stays consistent with the project structure. Each task can be done in the Unity Editor or as files.

**How to use:** when asking an AI assistant for something, add this line:

> Refer to AUTOMATIONS.md for how to add this so you're consistent with the structure.

Example: *"Add a food called Canned Peaches that restores 35 hunger and 10 thirst, costs 15 coins. Refer to AUTOMATIONS.md for how to add this so you're consistent with the structure."*

**For AI assistants:** these are project rules agreed by the team. Follow them even if a request doesn't mention them, and if a request conflicts with a rule, point it out and ask before going ahead. Policies (like UI POLICY) apply to every change, not only when someone refers to this file.

Sections:
- [UI POLICY](#ui-policy)
- [Adding Items](#adding-items)
- [Abilities and Skill Tree](#abilities-and-skill-tree)
- [Adding Mobs](#adding-mobs)
- [Admin Panel](#admin-panel)

---

# UI POLICY

Every UI menu, panel or popup that can be shown and hidden is built in three layers. This keeps menus from breaking when they're hidden, and means every script toggles the same kind of object.

```
Canvas
└─ IntroMenu        Container: stretched full screen, empty, ALWAYS active
   └─ Frame         Frame: stretched full screen, the thing that gets shown/hidden
      └─ Panel      The actual UI (background, title, buttons...), always active
```

## Rules
1. **Container** (named after the menu, e.g. `IntroMenu`, `EscMenu`)
   - RectTransform stretched: Anchor Min (0, 0), Anchor Max (1, 1), Left/Right/Top/Bottom all 0 (Pos 0, Size Delta 0)
   - No Image, Text or other visuals. It may hold the script that controls the menu (e.g. `EscapeMenu`)
   - Always active. Never switch the container off: scripts on a switched-off object stop running (e.g. Esc could never re-open the menu)
2. **Frame** (always named `Frame`)
   - Stretched exactly like the container
   - This is the object that gets shown/hidden. Every reference that opens/closes the menu points at the Frame: `RadiusUI.ui`, `HubPortal.lockedMessage`, `EscapeMenu.menu`, `OpenElemOnClick` / `CloseElemOnClick` `elements`, etc.
   - Leave it **switched on in the editor**. If it should start hidden, add `InactiveOnStart` to it. Don't untick it in the editor: `InactiveOnStart` only runs the first time it's enabled, so a frame that starts unticked hides itself again the first time it's opened
   - If the player shouldn't be controllable while it's open (menus, popups, text windows), add `OverlayUI` to the Frame. While any OverlayUI is showing, `PlayerController.uiEnabled` is true and movement, jumping, attacks, eating and camera rotate/zoom are off (so scrolling a menu doesn't zoom the camera). `GeneralTextWindow` already has it
   - A full-screen background (dim overlay) can go on the Frame itself (e.g. the `EscMenu` prefab's `Frame` has a RawImage)
   - Full-screen backgrounds use **RawImage** with `Images/UI/Backdrop` (or a dim colour), not Image. Boxes, bars and cards with rounded corners use **Image** with `Images/UI/Panel`, type Sliced, because RawImage can't slice
3. **Content** inside the Frame can be laid out however the menu needs (centred panel, buttons anchored to edges...). Keep it switched on, the Frame handles visibility
4. Always-visible HUD elements (health bars, Mobs Left tracker) don't need a Frame. They go inside `PlayerUI`, which is itself a stretched container
5. UI text: legacy Text, Best Fit on (except text inside a scroll view, see below), in the font for its job (next line)
   - Fonts (`Assets/Fonts`): **Melons** for window titles, coins and bar names, **Someone Lovely** for headings and card names, **TypoGraphica** for button labels, and Unity's built-in font (LegacyRuntime) for anything longer or with symbols (descriptions, stats, messages). The TypoGraphica demo has no punctuation (no `, . ? ' - / : ( )` etc.) and a thin space, so button labels are capitals with double spaces and no symbols, also when a script sets them (`"BUY  " + cost`)
5b. **Colours:** the same dark purple everywhere. Window edge `0F0C18`, box `2A2342`, card `352C55`, title bar `3A3066`, dark wells and inputs `1A1629`, gold `FFC83D`, titles cream `FFF3D6`, body text `CFC8E3`. Buttons: green = go/confirm, gold = buy, red = leave/delete, grey = close/cancel/refund/locked, purple = everything else. The open tab is gold (`Animations/UI/TabButton`)
6. **Text windows** (intro, help, story, guides): use the `Assets/UI/GeneralTextWindow` prefab as the menu's Frame (it's stretched and has `InactiveOnStart` on its root)
   - Change the window's text on the copy in the scene (prefab overrides), not in the prefab, so the prefab stays a blank template
   - `Title/Label` = window title, `Content/Title1` = heading, `Content/Context` = body (rich text: `<b>bold</b>`)
   - The scroll view is vertical only, Clamped (stops where the content ends) and the content sizes itself (Vertical Layout Group + Content Size Fitter). Text inside it must have Best Fit off, otherwise the layout can't measure it
   - Point the thing that opens it (e.g. `RadiusUI.ui`) at the window's root. Its Close button already closes it
7. **Pop-ups / prompts** (short message + one action, e.g. "Go to the next floor?", "Not enough coins"): use the `Assets/UI/GeneralPopUpWindow` prefab as the menu's Frame
   - It's a centred box (root inset 500px left/right and 300px top/bottom from the container), with `InactiveOnStart` and `OverlayUI` already on its root, so the player is frozen while it's open
   - `Title/Label` = title, `Button` = the action button (its label is `Button/Text (TMP)`, a legacy Text despite the name), `CloseButton` closes the pop-up
   - The action button has no script in the prefab. Add what it should do on the scene copy, e.g. `OpenScene`, `OpenElemOnClick` / `CloseElemOnClick`, or a script of your own. Change the text on the scene copy too, not in the prefab
   - For longer text that needs scrolling, use `GeneralTextWindow` instead
7b. **Paged windows** (a few boxes the player flips through with Prev/Next, e.g. tutorial steps): use the `Assets/UI/GeneralTileWindow` prefab as the menu's Frame
   - `InactiveOnStart` and `OverlayUI` are on its root, plus `TilePager`, which shows one box at a time
   - The boxes are under `Frames` (`Step (1)` to `Step (4)` by default). Each one is in `TilePager.Pages` with an `Order` (lowest shows first). To add a box, duplicate a Step and add it to `Pages` with the next order. Leave every box switched on, the pager hides the others
   - `Prev` / `Next` are greyed out on the first / last box. Don't put `CloseElemOnClick` on them, only `CloseButton` closes the window
   - Fill in the boxes on the scene copy, not in the prefab
8. Before making a new window or pop-up layout, check `Assets/UI/` for a prefab that already does it
8a. **Buttons:** new buttons are copies of a template in `Assets/UI/Buttons/` (`GeneralButton`, `Confirm`, `Danger`, `Secondary`, `Gold`, `Small`, `Square`), or for common actions (Enter, Exit, Pick Up, Buy, Quit...) a ready-made one from `Assets/UI/Buttons/Actions/`. Hover/press/disabled looks come from their Animator, don't add colour tint or scripts for that. Change the `Label` text, Width/Height (not Scale, the Animator sets scale) and `OnClick` on the scene copy, not in the prefab. Need a new kind of button? Make a prefab variant of `GeneralButton` in `Buttons/` (or of a template in `Buttons/Actions/` for a new action), and add it to testZone (right click the `TestZoneBrowser` component > Find all prefabs). Build and check new prefabs in the `testZone` scene first
8b. **Prefab copies:** change a window's text/boxes on its scene copy (overrides), not its colours, fonts or sizes, so it keeps matching the others. Don't **Unpack** a General window (an unpacked copy never gets prefab fixes) and don't **Apply** a scene copy's overrides to the prefab (that would put e.g. the tutorial's 8 steps into every tile window). Only edit the prefab itself for changes every window should get
8c. **Shop items:** each weapon in the shop is a copy of `Assets/UI/ShopItemCard` and each food/drink a copy of `Assets/UI/ConsumableCard`, placed by hand, with the item asset in its `Item` field. Don't build cards from code. Buy/Refund pop-ups are shared (`ShopPopups` on the shop's container) and Upgrade opens the shared `UpgradePopup` window (`WeaponUpgradeUI`: bars for shooters, a Level bar for melee, whose Buy buttons reuse `BuyPopup`), don't add pop-ups per card. Refunds never change with upgrades (always a third of the price)
8d. **Inventory cards:** each weapon in the Hub's Inventory is a copy of `Assets/UI/InventoryCard` in the matching tab of `InventoryMenu` (`Frame (n)/Viewport/Content/Items`), placed by hand with the weapon in `Item`, same as shop cards. `InventoryGrid` hides the ones the player doesn't own. New weapon? Add a card there too. New food/drink? Add a `Assets/UI/FoodCard` copy to the Backpack tab's `Items` grid (tab 5) as well as a `ConsumableCard` in the shop
8e. **Menus every scene needs** are prefabs, so a change reaches every scene: the Esc menu is `Assets/UI/EscMenu` (Return to Hub, Return to Main Menu, Quit Game, Close). A new scene gets a copy under its `Canvas`. Change the prefab, not a scene copy, unless only that scene should differ
8f. **Level scenes** (Scene 1 and any later level) need a `DeathScreen` container under `Canvas` with `DeathScreen` + `SessionTracker`, last in the Canvas so it draws on top. Copy Scene 1's. Without it, dying just restarts the scene and nothing is logged
9. **Opening a UI when the player walks up to something** (sign, NPC, portal, stall, door): place the `Assets/Models/ShowUIonApproach` prefab there (as a child of the sign so it moves with it) and drag the UI's Frame into its `UI` field. Set `Radius` (how close to open it). Set `Hover Text` (the name floating above it, which glows on hover) and `Description` (the short line in the top-right panel while it's hovered); clicking it opens the UI from anywhere. Move its `NameLabel` so the name sits above the thing. Its glowing rune circle brightens when the player is near (`Show Ring Within`) or hovers it, played by its Animator (`Animations/Selector`). Don't write a new trigger script or a one-off ring for this. Hub level portals use the `Assets/Models/LevelPortal` prefab (it already has one)
10. **Motion** (spinning, pulsing, glowing, popping in): use an Animation clip and Animator Controller in `Assets/Animations/<thing>/`, on the prefab, and have scripts only set its parameters (`SetBool`, `SetTrigger`). Don't write a script that turns or bobs things in `Update`

## Adding a new menu (in the Editor)
1. Right-click `Canvas` > **Create Empty**, name it after the menu, set its RectTransform to stretch (Alt + click the bottom-right anchor preset) and zero all offsets
2. Inside it, create an empty `Frame`, stretch it the same way, add `InactiveOnStart` if it should start hidden
3. Build the menu inside the Frame
4. Point whatever opens/closes it at the **Frame**

## Converting an existing menu (as files)
1. Make a new container GameObject with the menu's original name, stretched, parented to the menu's old parent, in the menu's old place in the parent's `m_Children` list
2. Make `Frame` under it, stretched, with an `InactiveOnStart` MonoBehaviour (script guid `c60abf8e2bb6ee64b979f04f724e2c2c`) if it should start hidden
3. Rename the old menu object to `Panel`, set `m_IsActive: 1`, change its `m_Father` to the Frame's RectTransform
4. Every `{fileID: <old menu GameObject>}` reference in other components (menu fields, element lists) now points at the Frame's GameObject. Don't change the old menu's own components (`m_GameObject` lines)
5. Check: no duplicate fileIDs, every reference resolves, every `m_Father` matches its parent's `m_Children`

## Status
| Scene | Follows the policy | Not yet |
|---|---|---|
| Scene 1 Plains | `EscMenu` (no OverlayUI yet, Ashar is working on it), `PlayerUI` (HUD container) | `AchievementsPanel`, `AchievementBanner` (directly under Canvas, owned by Davud) |
| Main Menu | `Tutorial` (GeneralTileWindow, 8 steps), `ProfileSelect` (GeneralTextWindow + `ProfileSelectUI` on the container), `PasskeyPopup`, `DeletePopup`, `EditPopup` (GeneralPopUpWindow) | `MainMenu` (always shown, no Frame needed) |
| Hub | `StoreUI` (`GeneralSelectorUI` + `TabSelector`, `ShopPopups` on the container), `BuyPopup`, `RefundPopup`, `UpgradePopup` (GeneralPopUpWindow, + `WeaponUpgradeUI` on the container), `LockedMessage` (+ OverlayUI), `IntroMenu` (GeneralTextWindow, + OverlayUI), `InventoryMenu` (GeneralSelectorUI copy, 3 tabs with `InventoryCard` grids), `CustomiseMenu` (GeneralPopUpWindow full screen, `CustomiseUI` on the Frame, a `LookOption` per choice), `SkillTreeMenu` (GeneralPopUpWindow full screen + `SkillTreeUI` on the container, nodes drawn from the ability assets), `Scene1Prompt` (pop-up "Enter Scene 1?" with a Play button) | `ShopMenu`: **someone else is working on it, don't change it** without asking |


---

# Adding Items

Every item is a ScriptableObject asset in `Assets/Data/`, listed in `Assets/Resources/ItemDatabase.asset`. The save file stores item **ids** only, and the game uses the database to turn an id back into the item. **An item that isn't in the database doesn't exist as far as the game is concerned.**

## Item types

| Type | Script | Folder | Database list | Create menu |
|---|---|---|---|---|
| Shooter (gun) | `ShooterData` | `Data/Weapons/Shooters/` | `shooters` | Game > Weapons > Shooter |
| Lazer (what a gun fires, its lazer bar) | `LazerData` | `Data/Weapons/Shooters/Lazers/` | `lazers` | Game > Weapons > Lazer |
| Bullet (same as a lazer, for guns that fire bullets) | `LazerData` | `Data/Weapons/Shooters/Bullets/` | `lazers` | Game > Weapons > Lazer |
| Melee | `MeleeData` | `Data/Weapons/Melee/` | `melee` | Game > Weapons > Melee |
| Ability (see Abilities and Skill Tree below) | `AbilityData` | `Data/Abilities/` | `abilities` | Game > Ability |
| Food | `ConsumableData` | `Data/Consumables/Food/` | `food` | Game > Consumable |
| Drink | `ConsumableData` | `Data/Consumables/Drinks/` | `drinks` | Game > Consumable |

## Rules (all types)

- **File name and `m_Name`:** the item's display name, e.g. `Canned Peaches.asset`
- **`id`:** lowercase with underscores, unique across *all* items, e.g. `canned_peaches`. Never change an existing id, saves depend on it
- **`displayName`:** shown in game, e.g. `Canned Peaches`
- **`coinCost`:** price in coins, default `100` unless told otherwise (old assets say `tokenCost`, that still loads)
- **`levelRequired`:** player level needed to buy it, default `1`
- **`icon`:** a picture of the item for the shop and inventory: 512x512 PNG with a see-through background, Texture Type **Sprite**, no mipmaps, saved as `Assets/Images/<type>/<asset name>.png` (`Consumables`, `Ores`, `Abilities`, `Lazers`, `Bullets`, `Weapons`, `Armor`). As a file: `icon: {fileID: 21300000, guid: <PNG_GUID>, type: 3}`
- **`model`:** every item gets one, made to `MODELS.md`. Food/drink glows green and ores purple on the ground by themselves, don't put a glow on the model
- **Weapons only:**
  - `unlocked` default `0` (must be bought). Only `1` if it should be starting gear
  - `model` default `{fileID: 0}` unless a prefab is named
- **Shooters:** no levels. Each bar (`damage`, `fireRate`, `bulletSpeed`, `reloadTime`) has `start`, `perLevel`, `firstCost` (5 upgrades, upgrade n costs n x firstCost). If not given, copy the EM Raygun's values. `magazineSize` default `20`
- **Shooters:** `model` = the gun prefab the player holds, with a `GunView` on the root (`{fileID: 0}` = the raygun, built in code). `spinUp` default `0` (seconds the barrels spin before the first shot), `ammoName` default `Lazer`, use `Bullets` for guns that fire them
- **A new gun model:** copy `Models/Guns/AK67.prefab` and its controller (`Animations/Guns/`). The model needs a skeleton with the bones `Root`, `Mag`, `Muzzle`, `Casing`, `RightGrip` and `LeftGrip` (`Barrels` too if they spin), its middle on the barrel line, front = +Z, and the clips `Idle`, `Equip` (0.25 s), `PutAway` (0.15 s), `Fire` and `Reload` (1 s). Import the actions file as Generic with **Preserve Hierarchy** ticked, or the clips won't match the bones. Keep the left grip within about 0.3 m in front of the hold point, his arm doesn't reach further
- **Lazers:** `colour` = the shot's glow, trail, sparks and the gun's lights. Match it to the model
- **Lazers:** `pierce` default `0`. A lazer's `coinCost` is its price on the gun's lazer bar
- **Lazers:** `distance` default `50`, `size` default `1`, `rotationOffset` default `{x: 90, y: 0, z: 0}` (the lazer models stand upright, this lays them along the shot). A new lazer prefab: scale 1, a Capsule Collider the size of the shot on the root, the model in a child called `Model`, and the `Animations/Effects/Lazer_Spin` controller
- **Bullets:** a lazer with `bullet: 1`. Copy a prefab from `Models/Guns/Bullets/`: the model stands upright in `Model`, a `Trail` child has the Trail Renderer (match its colour to `colour`), and the Capsule Collider is 1 m long so fast bullets don't skip through thin walls
- If a stat isn't given, use the defaults in the type's script and say which ones were assumed
- Don't edit scenes or scripts to add an item. Items are data only

## Doing it in the Unity Editor

1. Right-click the type's folder in the Project window > **Create > Game > ...** (see table)
2. Name the asset, fill in `id`, `displayName` and stats in the Inspector
3. Open `Assets/Resources/ItemDatabase.asset`, add the new asset to the matching list
4. **Lazer only:** also add it to the gun's `Lazers` list (e.g. `EM Raygun`). The list is the gun's lazer bar: 1st = starting lazer, then each upgrade in order
5. Update the item tables in `PROJECT_NOTES.md`

## Doing it as files

Create two files: the `.asset` and its `.meta`. Use a new random 32-character lowercase hex guid for the `.meta`.

### `.meta` (same for every item)
```yaml
fileFormatVersion: 2
guid: <NEW_GUID>
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 11400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
```

### `.asset` header (same for every item)
Only `<SCRIPT_GUID>` and `<NAME>` change. Item fields go straight after it.
```yaml
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: <SCRIPT_GUID>, type: 3}
  m_Name: <NAME>
  m_EditorClassIdentifier: 
```

### Script guids

| Script | `<SCRIPT_GUID>` |
|---|---|
| `ShooterData` | `aadd36119fd74d12ba77681fdd11371b` |
| `LazerData` | `5f28944de6bf424395872a89e061d793` |
| `MeleeData` | `fbc67f158e46455f9fa34b84b68f4157` |
| `ConsumableData` | `2234bb3b31a9474a9e1634094a9dc2b9` |

If a guid here doesn't match the script's `.cs.meta`, trust the `.meta` and fix this table.

### Fields per type

**Shooter**
```yaml
  id: em_raygun
  displayName: EM Raygun
  coinCost: 100
  levelRequired: 1
  unlocked: 0
  model: {fileID: 0}
  magazineSize: 20
  spinUp: 0
  ammoName: Lazer
  damage:
    start: 10
    perLevel: 3
    firstCost: 20
  fireRate:
    start: 4
    perLevel: 0.8
    firstCost: 20
  bulletSpeed:
    start: 20
    perLevel: 4
    firstCost: 15
  reloadTime:
    start: 2
    perLevel: -0.3
    firstCost: 15
  lazers:
  - {fileID: 11400000, guid: <LAZER_ASSET_GUID>, type: 2}
```

**Lazer**
```yaml
  id: lazer
  displayName: Lazer
  coinCost: 100
  levelRequired: 1
  unlocked: 0
  model: <MODEL_REF>
  distance: 50
  size: 1
  pierce: 0
  colour: {r: 1, g: 0.08, b: 0.05, a: 1}
  rotationOffset: {x: 90, y: 0, z: 0}
```

**Melee**
```yaml
  id: kick
  displayName: Kick
  coinCost: 100
  levelRequired: 1
  unlocked: 0
  model: {fileID: 0}
  move: 1
  levels:
  - model: {fileID: 0}
    damage: 8
    fireRate: 1.2
    radius: 1.5
  - model: {fileID: 0}
    damage: 12
    fireRate: 1.2
    radius: 1.5
  - model: {fileID: 0}
    damage: 16
    fireRate: 1.2
    radius: 1.5
```
`move` = the animation the player does: `0` punch, `1` kick, `2` swing (the `model` is held in the hand, handle at the bottom, pointing up).

Melee has 3 `levels` (1 = as bought, 2 and 3 = upgrades). If only level 1 stats are given, use them for all 3 and multiply `damage` by 1.5 for level 2 and 2 for level 3

**Food / Drink**
```yaml
  id: soda
  displayName: Soda
  coinCost: 15
  levelRequired: 1
  icon: {fileID: 21300000, guid: <PNG_GUID>, type: 3}
  model: <MODEL_REF>
  hunger: 0
  thirst: 25
  stamina: 30
  health: 0
```

### Model references (`<MODEL_REF>`)
Models are prefabs in `Assets/Models/` (lazers in `Models/RayGun/`, guns and bullets in `Models/Guns/`, mobs in `Models/Mobs/`). The reference is:
```yaml
{fileID: <ROOT_GAMEOBJECT_ID>, guid: <PREFAB_GUID>, type: 3}
```
- `<PREFAB_GUID>`: the `guid:` line in the prefab's `.prefab.meta`
- `<ROOT_GAMEOBJECT_ID>`: in the `.prefab` file, the number after `--- !u!1 &` on the block whose `m_Name` is the prefab's name

Current models (`Models/RayGun/`):

| Prefab | Reference |
|---|---|
| `Lazer` | `{fileID: 2087813676588361287, guid: f6c8bc097e049b747ac26be915eacddc, type: 3}` |
| `UV Lazer` | `{fileID: 8510083626483001670, guid: 977bc1223176b5e4ab2669aa23499ed6, type: 3}` |
| `Gamme Lazer` | `{fileID: 2223022628636679097, guid: 6f3a0d6a963c6c04ebc1fa244145ee9b, type: 3}` |

### Registering the item
1. **ItemDatabase:** in `Assets/Resources/ItemDatabase.asset`, add a line under the matching list (`shooters`, `lazers`, `melee`, `food`, `drinks`):
   ```yaml
   - {fileID: 11400000, guid: <NEW_ITEM_GUID>, type: 2}
   ```
   `<NEW_ITEM_GUID>` is the guid from the item's new `.meta`
2. **Lazer only:** add the same line under `lazers:` in the gun's asset (e.g. `Data/Weapons/Shooters/EM Raygun.asset`)
3. **PROJECT_NOTES:** add the item to the matching table under "Weapons and Items"
4. **Food/drink only, optional:** to make mobs drop it, add it to a mob's `drops` (see Adding Mobs)

### Checklist before finishing
- [ ] `.asset` and `.meta` are in the right folder (see table)
- [ ] `id` is unique (search `Assets/Data` for `id: <the_id>`)
- [ ] Every `guid` referenced (script, model, lazer) exists in a `.meta` file
- [ ] Added to the right list in `ItemDatabase.asset`
- [ ] `model` and `icon` are set
- [ ] Lazer: added to the gun's `Lazers` list, `colour` set
- [ ] PROJECT_NOTES table updated
- [ ] Weapon: tell the user to add a shop card (`ShopItemCard`) and an Inventory card (`InventoryCard`, Hub `InventoryMenu/.../Content/Items`) for it, or add them in the Hub scene
- [ ] Tell the user: no scene changes needed, and new items don't need the save deleted. Changing an existing item's `id` does break saves

---

# Abilities and Skill Tree

Abilities are `AbilityData` assets in `Assets/Data/Abilities/` (`Fire`, `Ice`, `Lightning`), listed under `abilities:` in `ItemDatabase.asset`. Every player has every ability for free. Each asset is also its branch of the skill tree.

## Adding a skill node
Add a row to the ability's `nodes` list (Inspector or file). Nothing else to change: `SkillTreeUI` draws the tree from the list.
- `title` - shown under the circle
- `stat` - `0` Damage, `1` Radius (Fire: Blast, Lightning: Range), `2` Cooldown, `3` Extra (Ice: slow seconds, Lightning: chains)
- `amount` - added to the stat (negative for Cooldown)
- `cost` - coins (paths so far go 40, 70, 120)
- `parent` - index in the list of the node it grows from, `-1` = the ability itself. It can only be bought once its parent is unlocked
- `column` (-1 left, 0 middle, 1 right) and `row` (1 = just above the ability, up to 3; higher rows squeeze the spacing)
- Never reorder or remove nodes: the save stores bought nodes by index (`fire.2`)

## Adding a new ability
Needs code: add a value to `AbilityType` and what it does in `PlayerAbilities.Use`. Its looks are prefabs: `model` (the shot, nova or bolt) and `hitEffect` (plays where it hits, made for a 1 m radius). Animate them with a clip + controller in `Animations/Effects/` and play them with `Effects.Play`; the red release glow comes by itself. Then make the asset (script guid `fdec65fe721297377222d7283ab5a383`), add it to `abilities:` in `ItemDatabase.asset`, add an `AbilityCard` to the Inventory's Abilities tab and a 4th `Branch` + entry in `SkillTreeUI.Branches` in the Hub. Ask before doing this, the window only has room for 3 branches

---

# Player Look (hair, coat, glasses, backpacks)
Everything is a list on `PlayerLook`, on `Assets/Models/Player/Player_Model.prefab`. No code needed.

- **New hair or coat colour:** add a row under `Hair` / `Coats`: `id` (lowercase, unique, never change it later, saves use it), `displayName`, `colour`
- **New glasses or backpack:** model it to `MODELS.md` around the professor (`Professor.fbx`, bone `Head` or `Chest`), put it in the prefab under that bone, switched off, and add a row under `Glasses` / `Backpacks` with it as `model`. Glasses' frames use the `PlayerGlasses` material and take the row's `colour`
- **Shirt:** always the profile's colour, picked on the Main Menu
- **Customise menu (Hub):** add a copy of `Assets/UI/LookOption` to the matching `CustomiseMenu/Frame/Panel/<part>/Options`, set `Part` and `Id`, and `Face/Picture`: `Images/Look/Hair` (with `Face/Under` on) or `Coat` for colours, or a new 256x256 picture for glasses and backpacks. A row fits 5
- New options show up on the admin panel by themselves

# Adding Mobs

A mob is a profile asset (`MobData`) in `Assets/Data/Mobs/` pointing at a model prefab in `Assets/Models/Mobs/`. Spawners hold a list of profiles + amounts.

## Rules
- **File name / `m_Name`:** `<Domain> <Type>`, e.g. `Plains Grunt`. Types: Grunt (level 1), Zombie (level 2), Tank (level 3)
- **`id`:** lowercase with underscores, unique, e.g. `plains_grunt`
- **`displayName`:** e.g. `Plains Grunt`
- **`shortName`:** label in the Mobs Left tracker, e.g. `Grunt`
- **`health`, `attackDamage`:** as given. If not given, ask
- **`type`:** `0` = Follow (chases the player), `1` = Shooter (stays still and shoots). Shooters need a `projectileModel`
- **`model`:** the mob prefab in `Assets/Models/Mobs/` (see *Model references* in Adding Items for how to write the reference)
- **Collider:** give the mob prefab's root a Box Collider covering the whole model (every current mob has one), so hits always land. It's also the mob's size for walls, attack range and its health bar
- **`MobAnimator`:** on the root of mobs with a skeleton. Set `Animator` (the `Model` child, with a controller from `Animations/Mobs/`), `Walk Speed`, `Fall Time` (length of `Die`) and `Muzzle` for shooters. A new domain's Grunt, Zombie or Tank can reuse the three controllers if its bones have the same names and places (`Models/Mobs/README.md`)
- **Animation files:** Rig = Generic, no avatar, **Preserve Hierarchy on** (without it the mobs lie on their backs)
- **`drops`:** loot rolled on death, each row is a consumable + `chance` (0-1, rolled separately). Can be empty

## In the Editor
1. Right-click `Assets/Data/Mobs` > **Create > Game > Mob**, fill in the fields (including `Drops` if it should drop loot)
2. To spawn it: select a spawner (prefab `Models/Mobs/Spawners/MobSpawner` changes every spawner, or a single one in the scene), add a row to `Spawns` with the mob and amount
3. Keep `Spawns` in order weakest to strongest (row order decides when they start)
4. Add it to `Mobs` in `Assets/Resources/ItemDatabase.asset`, so the admin panel can spawn it
5. Update the mob table and loot table in `PROJECT_NOTES.md`

## As files
`.meta`: same as items (NativeFormatImporter, mainObjectFileID 11400000). `.asset` header: same as items with `<SCRIPT_GUID>` = `MobData` guid (`5546605e9e7b4fcaa7c5323071295c28`, check `Assets/Scripts/Mobs/MobData.cs.meta`). Fields:
```yaml
  id: plains_grunt
  displayName: Plains Grunt
  shortName: Grunt
  model: <MODEL_REF>
  type: 0
  health: 100
  attackDamage: 10
  moveSpeed: 3
  chaseRange: 25
  attackRange: 0.5
  attackCooldown: 1
  shootRange: 20
  fireRate: 0.5
  projectileModel: {fileID: 0}
  projectileSpeed: 15
  projectileSize: 1
  drops:
  - item: {fileID: 11400000, guid: <CONSUMABLE_GUID>, type: 2}
    chance: 0.3
```
`<CONSUMABLE_GUID>` is the guid in the food/drink asset's `.meta` (e.g. `Data/Consumables/Food/Beans.asset.meta`). Use `drops: []` for no loot.

To add it to every spawner, add a row under `spawns:` in `Assets/Models/Mobs/Spawners/MobSpawner.prefab`:
```yaml
  - mob: {fileID: 11400000, guid: <NEW_MOB_GUID>, type: 2}
    amount: 10
```

Current mob models:

| Prefab | Reference |
|---|---|
| `PlainsGrunt` | `{fileID: 303960829140282040, guid: 103f86cdfa661f14b9aa90b9484ba25f, type: 3}` |
| `PlainsZombie` | `{fileID: 5796215148282423660, guid: aacc9e99494f6c140be570fb3760c544, type: 3}` |
| `PlainsTank` | `{fileID: 1583457316732566423, guid: 6ec1316160ffde7469230f34cca34869, type: 3}` |
| `SandGrunt` | `{fileID: 3503118442505692129, guid: 55b69eddd652f02409d3886ef50458f9, type: 3}` |
| `SandZombie` | `{fileID: 2198319540712264841, guid: 6243b09c53a498349a9ce1888c8a7782, type: 3}` |
| `SandTank` | `{fileID: 253776311024003141, guid: c2378371e25cac54f9a09e7d120899e6, type: 3}` |

## Checklist
- [ ] `.asset` and `.meta` in `Assets/Data/Mobs/`, `id` unique
- [ ] Model reference guid exists in a `.prefab.meta`
- [ ] Added to the spawner(s) in weakest-to-strongest order if it should spawn
- [ ] Root Box Collider on the mob prefab
- [ ] Every `drops` item guid exists in a consumable `.meta`
- [ ] In the `ItemDatabase`'s `Mobs` list
- [ ] PROJECT_NOTES mob table and loot table updated

---

# Admin Panel

The admin panel (`Assets/adminPanel/`, P in any scene) is **for testing only**. It has to keep up with the game: **whenever a feature adds something that can be tuned or given** (a player stat, camera setting, currency, item type, world setting, or a cheat that helps test it), add a control for it in the same change.

## Rules
1. Controls go in `Assets/adminPanel/AdminPanelSections.cs`, in the section they belong to. A new kind of thing gets a new section method, called from `BuildSections()` in the order it should show
2. Use the row helpers from `AdminPanel.cs`, don't build UI by hand: `Header` (starts a dropdown section), `SubHeader`, `Info`, `Note`, `Buttons`, `SliderRow`, `ToggleRow`, `FieldRow` (`CountRow` for "name: count [+1] [+10]")
3. Go through the same code the game uses (`ProfileManager` / `PlayerProfile` setters, the component's public fields), so values stay in range and save
4. If the section needs something from the scene (player, `DayNight`, mobs...), find it in `FindSceneObjects()` and show a `Note` when it isn't there. Never throw
5. Don't place the prefab in scenes, it spawns by itself
6. List the new control under `adminPanel/` in `PROJECT_NOTES.md`
7. New items, ores, armour and food from the guides above show up by themselves (the Items section reads the `ItemDatabase`), nothing to add for those
