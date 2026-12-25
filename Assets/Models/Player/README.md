# Player

The professor you play as. Preview: `_Source/preview.png`.

- `Player_Model.prefab` - what goes under the Player in every scene, at (0, -0.5, 0). Animator, `PlayerModel` (moves it) and `PlayerLook` (hair, glasses, shirt, coat, backpack)
- `Professor/Professor.fbx` - the model with its skeleton, 1.8 m tall, standing in a T pose. Every part you can change is its own mesh: `Body`, `Shirt`, `Coat`, `Hair`, `Glasses_...`, `Backpack_...`
- `Professor/Professor_Actions.fbx` - only animations: `Punch`, `Swing` (bat), `Kick`, `Cast` (abilities), `Fists` (standing ready)
- `Materials/` - `PlayerPalette` (all the fixed colours), `PlayerGlow` (watch, test tubes), and one each for `PlayerHair`, `PlayerShirt`, `PlayerCoat` and `PlayerGlasses`. Those four sit on grey parts of the palette, so changing the material's colour changes the part's colour
- `Textures/PlayerPalette.png` - the colours

Walking, running, sprinting and jumping come from the free asset pack **Human Basic Motions FREE** by Kevin Iglesias. The Asset Store doesn't let us put it in a public repo, so everyone imports it themselves (see `PROJECT_NOTES.md` > Asset packs).
