# Guns

Guns with their own model. Preview: `_Source/preview.png`. (The EM Raygun isn't here, it's built in code by `RaygunView`.)

| | What it is | Bullets (upgrade bar) |
|---|---|---|
| **AK67** | classic assault rifle: wood furniture, curved magazine, "67" on the side | Brass Round, Red Tip Round, Blue Tip Round |
| **Deathmachine** | minigun: six spinning barrels, ammo drum, skull on the side. The barrels have to spin up before it fires | Iron Slug, Toxic Slug, Death Slug |

- `AK67.prefab`, `Deathmachine.prefab` - what the player holds, set as `Model` on their `ShooterData` (`Data/Weapons/Shooters/`). Root: `GunView`. Muzzle flash, sparks, smoke, casings and the flash light are on the bones
- `AK67/`, `Deathmachine/` - the models with their skeletons. The middle is the point the player holds it at, on the barrel line, front = +Z
- `Actions/` - animations only: `Idle`, `Equip`, `PutAway`, `Fire`, `Reload`, and `Spin` for the barrels. The controllers are in `Animations/Guns/`
- `Bullets/` - bullet prefabs (model, trail, collider), their models, and the `Casing` that flies out
- `Materials/`, `Textures/` - one palette, `GunsPalette`, and `GunsGlow` for the parts that glow

The hands follow the `RightGrip` and `LeftGrip` bones, so moving those in an animation moves the hands. In `Reload` the left hand goes with the magazine (`Mag`).
