# Autobahn Chaos

2D endless runner in pixel art. The player drives a BMW 3.0 CSL on the Autobahn, switches lanes to avoid obstacles and collects fuel cans. The run ends when health or fuel reaches 0.

A sign in the menu selects one of three modes (`GameMode` in `GlobalSettings.cs`). Classic has a constant speed. Kein Tempolimit gets faster with every wave. Vollgas starts faster, and the first hit ends the run, so it has a speed bar instead of the health bar. In the two fast modes the score is the speed in km/h.

- Unity `6000.3.11f1`, URP 2D, new Input System only, uGUI with TextMesh Pro, linear color space.
- Targets: web build (embedded in a portfolio site, 9:16) and phones.
- This repository is public. Keep local paths, personal data and links to private chats out of it.

Exact values (speed, damage, fuel use, spawn rate) are in the scripts, prefabs and scenes. Look them up there, they are not repeated here.

## Rules

- **Portrait only.** The game is not designed for landscape. The design size is 1080 x 1920, and the canvas scales with the screen width, so only the height varies. Check UI changes at 9:16, 9:20 and 3:4.
- **The web build must not store anything on the visitor's device** (no cookies, PlayerPrefs or IndexedDB). Everything that saves goes through `CanSave()` in `GlobalSettings.cs`. Keep `webGLDataCaching` off.
- **The web build must not load anything from other servers.** Keep its compression format on Disabled, the site sends no special headers.
- `Assets/TextMesh Pro` is committed on purpose, a fresh clone needs it.

## Where things are

Scenes: `MainMenu` (first in the build) and `GameScene`. All scripts are in `Assets/Scripts`.

| Script | Role |
|---|---|
| `GlobalSettings` | ScriptableObject shared by both scenes: game mode, speed, lane and map width, running state, volumes, best score of each mode, scene changes |
| `PlayerController` | Steering, lane change animation, fuel, damage, sounds and animations of hits and refueling, end of the run |
| `ObstacleSpawnerController`, `ObstacleController` | Spawn waves, count the score (one point per wave), move and remove obstacles |
| `MapScrolling`, `CameraController` | Endless road, camera size fitted to the road width, vertical shake |
| `UIController`, `ScoreUIController` | Cluster: health bar (speed bar in Vollgas), fuel bar (burns on the emergency lane, which costs a lot of fuel), score digits |
| `DeathScreenController`, `SignButton` | Autobahn sign after the run, its input lock and its two buttons |
| `CarSoundController` | Engine sound with simulated gears, crossfades between two AudioSources. In the two fast modes the gears follow the speed, never shift down, and one seamless clip loops instead. A hit costs grip for a moment: the revs jump to the redline, or drop while the car brakes in Classic |
| `SkidMarks` | Skid marks of the rear wheels after a hit: straight while the car brakes (only in Classic), otherwise a slalom. They follow the way of the wheels, so a lane change bends them |
| `MainMenu/AudioController` | Background music with fades, survives the scene change |
| `MainMenu/ModeSign` | Sign that shows the game mode, a click selects the next one |
| `MainMenu/*` (others) | Pedal buttons, settings menu, chain of intro animations |

Obstacle prefabs: `obstacle 1` is the pothole (Tier 1, most damage), `obstacle 2` the cone (Tier 3), `obstacle 3` the branch (Tier 2). The tag decides the damage, the hit sound, the animation and the text on the death screen. The hit that ends the run only plays the crash sound of the death screen, and the car skids on for half a second and stays turned as a wreck. Without fuel it stops at once.

## Traps

- `GlobalSettings` keeps its values between scenes, and in the Editor also between play sessions. State of a single run needs `[System.NonSerialized]` or a reset.
- `mode` in `GlobalSettings.asset` is the mode for a first visit, also in the build. The choice on the sign is kept apart in `chosenMode`, so playing does not change the asset.
- The intro of the menu is a chain: `AnimationIdleBehaviour` on the last state of a controller sends `Start` to the next entries of `animators` in `MainMenuUIController`. The order of that list matters. `Background.controller` has two of these behaviours, because it starts both pedals and the mode sign.
- The clip `Sign Flip` changes the text of the mode sign with an animation event (`UpdateTexts`), so without the event the sign keeps the old name.
- `GetBackgroundMusic()` is null when `GameScene` is started directly.
- Everything that lies on the road moves with `GetRoadSpeed()` of `GlobalSettings`, also `SkidMarks`. It is not 0 yet right after a crash, although `IsRunning()` is already false.
- The picture of the car is `Body`, a child of `Main Car` with its own Animator (`Car Body.controller`). Steering turns `Main Car` with the collider, the hits only animate `Body`, so they never move the collider. The triggers have the names that `PlayerController` gives the obstacles. `CarSoundController` and `SkidMarks` treat every state except `Idle` as a loss of grip, so a longer clip also makes the engine sound and the skid marks longer. The flames after refueling are in a second layer (`Exhaust`), so they do not count as one.
- The skid marks are a mesh with one row per pixel of the road. The 2D shader for meshes ignores vertex colors, so the four strengths are columns in `Skid Mark.png`. Its sizes are also in `SkidMarks.cs` and `skid_mark.py`.
- The inactive `Score` text in the canvas is not leftover: `UIController` stores the score in it.
- The Animator writes its values every frame. Code that changes an animated property has to do it in `LateUpdate` (see `ButtonController`) or change a parent (`Logo Area` shrinks the logo on short screens).
- The health and fuel bars are plain colored images that slide down behind `Foreground` (`Cluster.png`). The transparent windows in that texture mask them, so the texture and the bar positions belong together.
- `Fuel Bar.controller` animates the color of the fuel bar, its white line and the flames on it. The normal colors are in the clip `Fuel Idle`, not in the scene, because Unity only fades between two clips. The mask on `FuelBar Empty` cuts the flames off at the window, otherwise they stick out of the cluster when the tank is full.
- In Vollgas `UIController` swaps that texture for `Cluster Speed.png`, and `healthBar` shows the speed. The numbers 150 to 330 (the end of the scale in a BMW M4 G82 LCI) are drawn into the texture, so they have to match `vollgasStartKmh` in `GlobalSettings` and `speedBarEnd` in `UIController`. The mark of the best speed moves sideways along the bent window (`GetWindowX()` in `UIController`), otherwise the frame covers some of its three M colors.
- The road is exactly as wide as the screen. Anything that moves the camera sideways shows its edge.
- White overlays look brighter than their alpha suggests, because Unity blends in linear color space.
- Unity stops all sounds when the audio device changes (headphones unplugged). Looping sounds have to restart themselves.

## Testing a change

The Unity Editor is usually open with this project and locks it, so do not start a second Unity on it. The play mode tests in `Tools/tests` run in throwaway copies instead (macOS, about 2 minutes for all parts):

```bash
python3 Tools/tests/run.py
```

Add letters to run only some parts, for example `run.py D H`. The list of parts is at the top of `run.py`. It prints every failed check and the folder with logs and screenshots.

- Add a check to the probe that fits (`*Probe.cs`) when behavior changes. `Probe.cs` has the shared helpers. The probes read private fields by name, so renaming a field can break them.
- For a risky change, make it in a copy of the project outside the repository, test it there with the copy's own `run.py`, and copy only the finished files back, if the real project has not changed in the meantime. An open Editor asks to reload a changed scene, and the user has to choose Reload.
- PlayerPrefs depend on `productName`. A test must not run under the real name, because it would delete the real volumes and best score. `run.py` and `ProbeStart.cs` take care of that.
- Simulate input with virtual devices and remove the real ones, otherwise the user's mouse interferes. Destroy the obstacle spawner and also the obstacles that are already on the road.
- The canvas is an overlay and missing in camera renders. Switch it to Screen Space - Camera for screenshots.

Change scenes with an Editor script in a copy instead of editing the YAML by hand. Then check with `python3 Tools/tests/scene_diff.py Assets/Scenes/GameScene.unity` that nothing unrelated changed. A normal diff is misleading, because Unity can reorder the file.

Say what was not tested. Sound quality, a real phone and the web build cannot be checked this way.

## Textures

Pixel art is drawn on a coarse grid and scaled up without smoothing. Draw on the grid, never on single pixels of the large file.

The scripts in `Tools/textures` draw all textures except `numbers`, plus the crash sound, the hit sounds, the refueling sound (in `hits.py`), the engine loop of the two fast modes and the font. They need Python 3 with Pillow and write into a folder of your choice, never into the project:

```bash
python3 Tools/textures/road.py /tmp/textures
```

They report whether the result is the same as the file in the project. Right now all of them are. When you change a texture, change its script too, look at the result, then copy only the image.

| Texture | Grid | Pixels per cell |
|---|---|---|
| `Main Car` | 64 x 128 | 4 |
| `fuel can`, `obstacle 1` to `3` | 64 x 64 | 4 |
| `Exhaust Flame` (8 frames) | 128 x 32 | 4 |
| `map` | 425 x 800 | 4 |
| `Cluster`, `Cluster Speed` | 200 x 100 | 5.4 |
| `Fuel Flame` (4 frames, stretched to 5.4 in the game) | 192 x 16 | 5 |
| `Pedals` | 200 x 200 | 5.4 |
| `Logo Background` | 200 x 150 | 5.4 |
| `Logo Wheel` | 50 x 50 | 5.4 |
| `Logo` | 200 x 200 | 5 |
| `Best Mark`, `Cluster Icons`, `numbers`, `Sign`, `Sign Button`, `Skid Mark`, `UI Frame` | file size | 1 |

- Light comes from the top left: lit upper and left edges, dark lower and right edges, three to five tones per material.
- When redrawing, keep file size, outline and the `.meta` file (slicing, pivot, GUID). The colliders in the prefabs follow the outline.
- Keep the details of the car: M stripes, BMW logo, number 05, M Power lettering, tail lights.
- M colors: `#81C4FF`, `#16588E`, `#E7222E`. The cluster uses stronger tones in the style of the BMW ID8 display on a plain black background, without gloss or carbon.
- `map` has to repeat seamlessly from bottom to top. Do not put marks on the lanes that look like obstacles.
- The font `Autobahn Pixel` has only one set of letters (lower case looks like upper case) and few special characters. Check that a new text has all its glyphs.
- UI text is English. Only the headline on the death screen and the mode names Kein Tempolimit and Vollgas are German.
- `mapOLD.png`, `map.xcf` and `Main Car.piskel` are source files of the author. Leave them as they are.

## Commits

Commit and push only when asked. Messages are one short lower case line in the past tense: `added ...`, `redrew ...`, `bugfix: ...`. Work happens directly on `master`.

Code comments are short, in English, and explain why. Some older ones are German and can stay.

Update this file in the same commit when a change makes a statement here wrong.
