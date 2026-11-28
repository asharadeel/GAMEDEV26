# CLAUDE.md

Instructions for Claude Code (and other AI assistants) working in this Unity project. Unity 2023.1.22f1, scenes: Main Menu, Hub, Scene 1 Plains.

## Read first
- `PROJECT_NOTES.md`: how everything works (folders, scenes, every script). Keep it up to date when you change something.
- `AUTOMATIONS.md`: team rules (UI POLICY etc.) and step-by-step guides for adding items, mobs, menus and admin panel controls. Its rules apply to every change.
- `README.md` > AI Declaration: when Claude writes or substantially changes a script, add or update its row there and put `ai use: ...` with the owner in the script's header.

## Admin panel (testing only), keep it updated
`Assets/adminPanel/` holds the admin panel: a side panel opened with **P** in every scene. It exists **solely for testing**: speed, no collision, camera (orthographic/perspective, FOV...), teleporting, coins/XP, items, time of day and scene loading.

**Whenever you add or change a feature that has a value someone could adjust or give** (a player stat, movement setting, camera setting, currency, new item category, world/time setting, or a cheat that would help test it), **add a control for it to the admin panel in the same change**:
1. Add the row in `Assets/adminPanel/AdminPanelSections.cs` (the matching section, or a new section method called from `BuildSections()`), using the helpers in `AdminPanel.cs` (`Header` (starts a dropdown section), `SubHeader`, `Info`, `Note`, `Buttons`, `SliderRow`, `ToggleRow`, `FieldRow`, `CountRow`)
2. Go through `ProfileManager` / `PlayerProfile` setters or the component's public fields, so values stay in range and save
3. Show a `Note` instead of erroring when the scene doesn't have what the control needs
4. List it under `adminPanel/` in `PROJECT_NOTES.md`

Full rules: `AUTOMATIONS.md` > Admin Panel. New items/ores/armour/food added through the item guides appear on the panel by themselves.
If a user asks for a feature like this and doesn't mention the panel, add the control anyway and say you did.
