# CLAUDE.md

Instructions for Claude Code (and other AI assistants) working in this Unity project. Unity 2023.1.22f1, scenes: Main Menu, Hub, Scene 1 Plains.

## Read first
- `PROJECT_NOTES.md`: how everything works (folders, scenes, every script). Keep it up to date when you change something.
- `AUTOMATIONS.md`: team rules (UI POLICY etc.) and step-by-step guides for adding items, mobs, menus and admin panel controls. Its rules apply to every change.
- `MODELS.md`: the style every 3D model follows (chunky low-poly, flat-shaded, one palette texture, metres, pivot at the bottom centre, front = +Z in Unity). Follow it for any model you make or change.
- `ignore/ai-declarations/ai-log.md`: Ashar's AI log. Every time you help, add a dated entry at the top (date, scene(s), files, what AI did, what Ashar did). **Don't add any more rows to the AI Declaration table in `README.md`**; the rows already there stay. The `ignore/` folder is git-ignored, so it stays local.

## Attribution in code and commits
- Script headers say `Written by:` / `Updated by:` the **group member** you're working with (e.g. `Written by:  Ashar`), never Claude. Don't add `ai use: ... claude` lines or "added by Claude" comments to new code
- Commit messages: no "Written by Claude" and no `Co-Authored-By: Claude` lines
- Leave existing headers written by other members as they are
- AI use is still declared, in `ignore/ai-declarations/ai-log.md` (see above), so always add an entry there

## Version tracking (do this on every commit)
The version is in `Assets/Resources/Version.txt` and shows in the bottom left corner of every scene (`v1.0.1 | P for admin panel`), so testers can say which build they were on. Each commit adds 1 to the last number.
1. Before committing, check `git config --get core.hooksPath` prints `.githooks`. If it does, the pre-commit hook bumps the version for you, nothing else to do
2. If it doesn't, the hook isn't on for this member: run `git config core.hooksPath .githooks` (opening the project in Unity also does it) and **tell them this is version tracking**: every commit bumps the version shown in the bottom left corner of the game, to help with testing
3. If commits were made without a bump (the hook was off), catch up: add 1 for each commit since `Version.txt` last changed, plus 1 for this commit. Count them with `git rev-list --count $(git log -1 --format=%H -- Assets/Resources/Version.txt)..HEAD`
4. Merge conflict on `Version.txt`: keep the higher number and add 1
5. Only change the first or second number when the member asks (a bigger release)


## Admin panel (testing only), keep it updated
`Assets/adminPanel/` holds the admin panel: a side panel opened with **P** in every scene. It exists **solely for testing**: speed, no collision, camera (orthographic/perspective, FOV...), teleporting, coins/XP, items, time of day and scene loading.

**Whenever you add or change a feature that has a value someone could adjust or give** (a player stat, movement setting, camera setting, currency, new item category, world/time setting, or a cheat that would help test it), **add a control for it to the admin panel in the same change**:
1. Add the row in `Assets/adminPanel/AdminPanelSections.cs` (the matching section, or a new section method called from `BuildSections()`), using the helpers in `AdminPanel.cs` (`Header` (starts a dropdown section), `SubHeader`, `Info`, `Note`, `Buttons`, `SliderRow`, `ToggleRow`, `FieldRow`, `CountRow`)
2. Go through `ProfileManager` / `PlayerProfile` setters or the component's public fields, so values stay in range and save
3. Show a `Note` instead of erroring when the scene doesn't have what the control needs
4. List it under `adminPanel/` in `PROJECT_NOTES.md`

Full rules: `AUTOMATIONS.md` > Admin Panel. New items/ores/armour/food added through the item guides appear on the panel by themselves.
If a user asks for a feature like this and doesn't mention the panel, add the control anyway and say you did.
