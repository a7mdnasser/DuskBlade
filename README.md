# DUSKBLADE

A 2D stealth game for the Game Development Lab (Unity project).

You play a hooded infiltrator crossing a temple at night. Guards patrol with lanterns
and vision cones. You move through shadow, climb vine-covered walls, silence guards
from behind, throw daggers, and reach the gate. Three levels, then the run is over.

Everything in this project was made for this assignment: the sprites, the tile set, the
music and the sound effects are generated from scratch, and the code is original.

---

## 1. Requirements

| What | Version |
| --- | --- |
| Unity Editor | **2022.3 LTS** (any 2022.3.x). Unity 6 also works if you accept the upgrade prompt. |
| Packages | Installed automatically from `Packages/manifest.json` (Universal RP 14, uGUI, 2D Sprite) |
| Internet | Needed the first time the project opens, so Unity can download those packages |

You do **not** need to install anything else. No TextMeshPro import, no extra assets.

---

## 2. Quick start (3 steps)

1. **Open the folder in Unity Hub** → Add → select this folder → open it with 2022.3.
2. Wait for the import bar to finish, then click the menu **Tools ▸ Duskblade ▸ 1. Build Everything**.
3. Open `Assets/Scenes/MainMenu` (the tool opens it for you) and press **Play**.

That is the whole setup. Step 2 builds the scenes, prefabs, animations, lights, UI and
Build Settings from the assets in the project. You never have to drag anything by hand.

Full walkthrough with screenshots-level detail: **[ASSEMBLY_GUIDE.md](ASSEMBLY_GUIDE.md)**.

---

## 3. Controls

| Action | Keys |
| --- | --- |
| Move | `A` / `D` or `←` / `→` |
| Jump | `W` or `↑` |
| Sneak (slower, harder to see) | hold `Ctrl` or `S` / `↓` |
| Climb a vine wall or ladder | hold toward it and press `W` / `↑` |
| Throw dagger | `Space`, `Left Mouse` or `F` |
| Takedown (behind an unaware guard) | `E` |
| Pause / resume | `Esc` or `P` |

---

## 4. How the game plays

**Level 1 — The Outer Court.** A long torch-lit corridor with three vine columns, ledges
above them, six patrolling guards and five optional sigils. Reach the gate on the far
right. This level teaches the loop: stay out of the light, climb, take guards down.

**Level 2 — The Inner Sanctum.** Darker, wider, with two pits you can fall into, six guards
(one of them stands still and watches), and a gate that only opens once you pick up the
**gate key** from the ledge above the middle of the level.

**Level 3 — The Vault.** The one that goes down instead of across. You start high on the
top-left platform and work your way down a zig-zag of ledges to the vault floor, with three
guards patrolling the ledges above you and one on the floor below. The **vault key** sits on
a ledge halfway down. The vault door is at the far right of the floor, and it only opens
once you have the key. Two ladders climb back up: one from the floor to the bottom landing,
one from the floor all the way back to the starting platform.

**Detection.** Every guard has a visible cone. Inside the cone, suspicion fills up
(`Suspicion` 0 → 1). It fills slower if you are crouching, and much slower if you are
standing in darkness, because the cone's real length shrinks with the light level. When
suspicion hits 1 the guard turns red, chases you and attacks. Walls block sight.

**Light matters.** The torches are real `Light2D` point lights, and the same torches feed
`Torch.LightLevel()`, which `PlayerStealth` reads. Bright ground = easier to spot. That is
why the level is built around pools of light and dark gaps between them.

**Health.** Three hearts. A guard's spear costs one heart, a fall into a pit costs one
heart and puts you back at the start. At zero hearts you go to the lose screen.

---

## 5. Project structure

```
Assets/
  Art/
    Characters/      assassin animation frames (idle, run, crouch, jump, fall, climb, hurt, takedown)
    Enemies/         guard frames (idle, walk, alert, attack)
    Collectibles/    sigil and gate-key frames
    Projectiles/     dagger
    Environment/     tileset.png (sliced into 16 tiles), backgrounds, vision cone, vignette
    UI/              panels, buttons, hearts, icons, takedown prompt
    Particles/       glow, spark, smoke, dust textures
  Resources/Audio/
    Music/           menu, level 1, level 2 and 3 (looping)
    SFX/             16 effects (jump, land, step, throw, hit, takedown, alert, ...)
  Scripts/
    Core/            GameConfig, GameSession, GameManager, AudioManager, SceneFlow, ScreenFader
    Player/          PlayerController, PlayerHealth, PlayerStealth, PlayerCombat
    Enemies/         Guard, VisionCone
    Items/           Dagger, Sigil, GateKey, Torch, AutoDestroy
    Level/           LevelManager, CameraFollow, Parallax, ClimbableWall, ExitGate
    UI/              HUD, PauseMenuUI, MainMenuUI, EndScreenUI, MenuButtonAction, UIButtonSfx
  Editor/
    DuskbladeBuilder*.cs   the one-click project builder (5 files, partial class)
  Scenes/            created by the builder: MainMenu, Level1_Court, Level2_Sanctum, Level3_Vault, WinScreen, LoseScreen
  Prefabs/           created by the builder: Player, Guard, Dagger, Sigil, GateKey, Torch, ExitGate, HUD, PauseMenu, effects
  Animations/        created by the builder: clips + animator controllers
  Materials/         created by the builder: particle materials
  Settings/          created by the builder: URP 2D renderer + pipeline asset
```

`Assets/Scenes`, `Prefabs`, `Animations`, `Materials` and `Settings` are empty until you run
the builder once. That is normal: they are generated so the project stays consistent.

---

## 6. Where each lab requirement is implemented

| Requirement | Where to show it |
| --- | --- |
| Three distinct levels | `Scenes/Level1_Court`, `Scenes/Level2_Sanctum`, `Scenes/Level3_Vault` — a horizontal corridor, a wide level with pits, and a vertical descent; different guards, and a key-gated exit in levels 2 and 3 |
| Main menu with Start / Quit | `Scenes/MainMenu` + `Scripts/UI/MainMenuUI.cs` |
| Pause menu | `Prefabs/PauseMenu` + `Scripts/UI/PauseMenuUI.cs` (timeScale 0, resume/restart/menu) |
| Win and lose screens | `Scenes/WinScreen`, `Scenes/LoseScreen` + `Scripts/UI/EndScreenUI.cs` |
| Sprites, backgrounds, fonts, UI assets | `Assets/Art/**`, imported at 32 PPU, point filtered, sliced tile set |
| Prefabs | `Prefabs/Player`, `Guard`, `Dagger`, `Sigil`, `GateKey`, `Torch`, `ExitGate`, `HUD`, `PauseMenu`, effects |
| Responsive controls | `PlayerController.cs`: acceleration, coyote time, jump buffering, variable jump height, climb |
| Enemy logic | `Guard.cs`: patrol, edge detection, vision cone, suspicion, chase, attack, search |
| Interactions and rules | `Sigil.cs`, `GateKey.cs`, `ExitGate.cs`, `LevelManager.cs`, `PlayerHealth.cs` |
| Background music + SFX | `AudioManager.cs` + `Assets/Resources/Audio/**` (3 tracks, 16 effects) |
| 2D lighting | `GlobalLight` in all three levels, `Torch` point lights with flicker, player glow, gate glow, sigil glow |
| Particles | torch embers, footstep dust, hurt sparks, takedown smoke, dagger impact, sigil/key bursts, gate burst, guard death |
| Scene management | `SceneFlow.cs` + `ScreenFader.cs` (fade, `SceneManager.LoadScene`, Build Settings filled by the builder) |
| Sprite sheets + slicing | `tileset.png` sliced into 16 named sprites by the builder (`SliceTileset`) |
| Sorting layers | Background, Midground, Ground, Props, Characters, Effects, Foreground (created by the builder) |
| Physics and colliders | `Rigidbody2D` + `CapsuleCollider2D` player, `BoxCollider2D` guard, trigger colliders for items/gate/dagger |
| Prefabs and instantiation | daggers, impact/collect/death effects and every level object are instantiated from prefabs |
| Animator state machines | `Animations/Player.controller` (8 states, 17 transitions), `Guard.controller`, sigil/key loops |
| Central managers | `GameManager` (pause, flow), `LevelManager` (objectives, HUD), `AudioManager`, `HUD` |

---

## 7. Publishing on itch.io

The build has to be made on your machine (a build is not included here, because builds are
made by the Unity editor).

**WebGL build (recommended for itch.io):**

1. `File ▸ Build Settings`, choose **WebGL**, click **Switch Platform**, wait.
2. Make sure the six scenes are listed and ticked (the builder already did this).
3. `Player Settings ▸ Publishing Settings ▸ Compression Format` → **Gzip**.
4. `Player Settings ▸ Resolution and Presentation` → set the default canvas size to 1280×720.
5. Click **Build**, choose an empty folder (for example `Builds/WebGL`), wait for it to finish.
6. Zip the **contents** of that folder (so `index.html` sits at the top of the zip).
7. On itch.io: *Create new project* → Kind of project: **HTML** → upload the zip →
   tick **This file will be played in the browser** → set the viewport to 1280×720 → Save.

**Windows build:** same steps, platform `Windows`, x86_64, then zip the whole output folder
(`.exe`, `_Data`, `UnityPlayer.dll`) and upload it as a downloadable file instead.

Screenshots for the project page: press **Play** in the editor, play a little, then use
`Window ▸ General ▸ Screenshot` (or `Win + Shift + S`) during the guard-alert moment and
while climbing — those two read best.

---

## 8. Troubleshooting

| Symptom | Fix |
| --- | --- |
| Console says `2D lights need one manual step` | Do the 4 clicks in ASSEMBLY_GUIDE.md §5, then run the builder again |
| Everything looks pink/magenta | The render pipeline is not set: Project Settings ▸ Graphics ▸ Default Render Pipeline |
| The scene is pitch black | Same cause: no URP 2D pipeline, so the global light does nothing. Raise the global light intensity to check |
| UI text is invisible | Select a `Text` object in the scene and assign the built-in font (`LegacyRuntime`) to its Font slot |
| Buttons do nothing | The scene was not saved with its `EventSystem`; re-run the builder |
| `Missing audio clip at Resources/Audio/...` | The `Assets/Resources/Audio` folder was moved or renamed; put it back |
| Guards never notice me | That is intended in shadow: crouch in a dark spot and the cone shrinks to half length |
| I fell through the floor | Check the floor blocks in `Level` are still `BoxCollider2D` and not triggers |

---

## 9. What was tested, and what was not

Honest status, because it matters for the live demo:

**Tested**
- The builder tool has been run. It generates the six scenes, the prefabs, the animator
  controllers, the particle materials and the URP 2D pipeline from the assets in the project.
- All three levels have been built and played through: menu, level 1, level 2, level 3, then
  the win screen, plus the lose screen, pause, retry and next level.
- The gameplay in section 4 was checked in play: guards detect, chase and attack; the cone
  shrinks in darkness; takedown from behind works; daggers throw and hit; sigils, keys and the
  gate behave as described; falling into a pit costs a heart and puts you back at the start.
- The lighting (global light per level, torch flicker, glows) and the animator states
  (player idle/run/jump/fall/crouch/climb/hurt/takedown, guard idle/walk/alert/attack) are
  visible in play.

**Not tested**
- There is no automated test suite. Everything above was checked by playing the game.
- Balance (jump heights, guard speeds, level length, how fast suspicion fills) was tuned by
  feel rather than measured. Expect to nudge `moveSpeed`, `jumpForce`, `patrolSpeed` and the
  suspicion rate in the Inspector.
- Not tested on other machines or screen resolutions, and not with a gamepad. The controls
  are keyboard and mouse only.

If the builder reports an error, copy the red line from the Console — it names the exact
file and step that failed.
