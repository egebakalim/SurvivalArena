# Survival Arena

A portrait 2D survival roguelite for iPhone and the browser. Guide a mage through forest ruins, collect experience from fallen enemies, and survive five minutes. Weapons fire automatically. Choosing when to cross a crowd for an experience gem is the player's main risk.

[Release notes and installation guide](Docs/Release-v1.0.0.md) · [Project releases](https://github.com/egebakalim/SurvivalArena/releases)

## Gameplay

Press **Start Game** to begin. The timer and combat wait at the main menu. Continue Run resumes the current session, and Start Over asks for confirmation.

| Main menu | Floating joystick | Upgrade selection |
|---|---|---|
| ![Main menu](Docs/Screenshots/main-menu.png) | ![Moving through combat with the floating joystick](Docs/Screenshots/combat.png) | ![Three upgrade cards at level two](Docs/Screenshots/level-up.png) |

| Wave four | Pause and audio controls |
|---|---|
| <img src="Docs/Screenshots/late-game.png" width="240" alt="Wave four combat with three weapons at 03:00"> | <img src="Docs/Screenshots/pause.png" width="240" alt="Pause menu with music and effects controls"> |

Four captures come from the production Web build in desktop Chrome. The wave-four capture comes from a Unity Play Mode run with scripted movement and normal player health.

| Input | Action |
|---|---|
| WASD, arrow keys, or a gamepad's left stick | Move. Partial analog deflection gives partial speed. |
| Touch or mouse drag | Press in the lower safe area to place the stick. Drag from that point to move and release to stop. |
| Tap or click an upgrade | Apply one eligible upgrade and continue the run. |
| Escape or the HUD pause button | Pause or resume. Adjust music and effects separately, or restart after confirmation. |

**Magic Bolt** starts unlocked. It targets the nearest living enemy in range and fires a swept projectile. **Orbiting Blades** sweep around the mage and share a hit cooldown for each enemy. **Arcane Pulse** damages enemies inside a radius and displays the strike as an expanding ring.

| Enemy | HP | Speed (units/s) | Contact damage | XP |
|---|---:|---:|---:|---:|
| Grunt | 20 | 2.2 | 10 | 5 |
| Runner | 10 | 3.8 | 8 | 7 |
| Brute | 60 | 1.4 | 20 | 15 |

Enemies enter outside the camera view. Each death drops a gem, which starts following the mage within its attraction radius. The first upgrade costs 20 XP, then 30, then 40. Excess XP carries over. Each level offers up to three randomly sampled eligible upgrades. Players can unlock or improve weapons, trade a damage increase for faster attacks, or invest in speed, reach, attraction, and health.

The first minute introduces Grunts. Runners enter in minute two and Brutes enter in minute three. The last two waves spawn pairs, with the final wave requesting a pair every 0.35 seconds up to 120 active enemies. Reaching 05:00 alive wins the run. Death and victory both lead to a restart.

## Implementation

- **Movement and presentation.** The Input System feeds a shared movement reader from keyboard, gamepad, or virtual stick. The floating stick captures one pointer in the bottom 38% of the safe area, sets its origin on press, and sends analog displacement to the virtual gamepad. Releasing or leaving active gameplay clears it. Rigidbody2D movement uses the physics step. CameraFollow smooths the orthographic camera within ArenaBounds. A screen-space canvas places the joystick, HUD, and modal panels inside the safe area.
- **Data and state.** EnemyDefinition, WeaponDefinition, UpgradeDefinition, and WaveSchedule hold shared settings. PlayerUpgrades and WeaponInventory apply modifiers to the current run. GameManager coordinates initializing, main menu, playing, paused, level-up, game-over, and victory states. UI and audio keep responding while game time is frozen.
- **Object lifetimes.** PrefabPool manages explicit leases for each enemy variant, projectiles, and gems. Reusable damage labels and bounded particles handle crowded fights. At gem capacity, rewards merge into an existing pickup so XP is preserved.
- **Events.** Health publishes applied damage and death. The spawner forwards kills, pickups award XP, and RunFeedback translates combat and state events into audio and visuals. HUD labels subscribe to changes in their respective systems.
- **Rendering.** The URP 2D renderer draws the pixel characters over a single 80 × 80 ground Tilemap. Repeated terrain, paths and ruins use shared tile assets. Four physical walls bound the arena.

## Performance measurements

The benchmark ran in actual Unity Editor Play Mode in headless batch mode with graphics disabled. At each enemy target it warmed up for 60 frames, then sampled 240 test-frame intervals. Each interval advanced simulation by 1/60 second. The wall clock included the player loop, population replenishment, and test-runner overhead.

| Active enemy target | Mean interval | P95 interval |
|---:|---:|---:|
| 30 | 0.23 ms | 0.33 ms |
| 60 | 0.33 ms | 0.50 ms |
| 90 | 0.41 ms | 0.60 ms |
| 120 | 0.52 ms | 0.70 ms |

These measurements describe headless test-frame intervals. Rendered frame times and iPhone FPS require separate measurements. The before/after comparison showed no consistent speedup. Pool sizing did reduce runtime creation in the sampled ordinary runs. To reproduce the workload, open **Window → General → Test Runner → EditMode** and run **CombatLoadTests.MixedCombatAtFourPopulations**. The stress harness is Editor-only. For real-time frame pacing by wave on a physical iPhone, see the [device recording and report retrieval guide](Docs/iPhone-Performance.md).

## Open and build

1. In Unity Hub, install **6000.3.29f1** with **iOS Build Support** and **Web Build Support**. The iOS export also needs macOS and Xcode.
2. Add the repository root to Hub. Open it, let its pinned packages import, then open **Assets/Scenes/GameScene.unity** and press Play. The scene is configured in source control.
3. In **File → Build Profiles**, switch to the required platform. The global scene list includes GameScene. **Tools → Survival Arena → Release → Apply v1.0.0 Settings** reapplies the product settings and mage icon if needed.
4. For iPhone, use **Tools → Survival Arena → Release → Export iOS Release**. For physical-device profiling, use **Export iOS Profiling**. These write separate Xcode projects under **Builds/iOS** and **Builds/iOS-Profiling**. The iOS Profiling profile also has Development Build and Autoconnect Profiler enabled.
5. For Web, use **Tools → Survival Arena → Release → Build Web Release**. Serve the contents of **Builds/Web** from a static host with WebAssembly MIME support. Unity compression is disabled so precompressed-file response headers are unnecessary. To test locally from the repository root, run the following command and open the printed loopback address. Click or tap the game to enable browser audio.

```sh
python3 -m http.server 8000 --bind 127.0.0.1 --directory Builds/Web
```

Download [SurvivalArena-Web-v1.0.0.zip](https://github.com/egebakalim/SurvivalArena/releases/download/v1.0.0/SurvivalArena-Web-v1.0.0.zip). Extract it, run `python3 -m http.server 8000 --bind 127.0.0.1` inside the folder containing `index.html`, and open `http://127.0.0.1:8000`.

To package a fresh export on macOS, run the following from the repository root with a fresh ZIP destination. The archive opens directly onto index.html.

```sh
(cd Builds/Web && zip -qr ../SurvivalArena-Web-v1.0.0.zip . -x '*.DS_Store')
```

See the [release notes](Docs/Release-v1.0.0.md) for Xcode signing, installation, and device QA.

## Development and asset provenance

This four-day portfolio project used AI-assisted implementation, review, Editor automation, and test development. The developer set milestone boundaries, tested keyboard and mobile interactions in Unity, and used observed issues to direct revisions to character legibility, pause controls, music, and the environment.

The original character sprites, terrain tiles, and weapon art are generated by [the pixel-art tool](Tools/generate_pixel_art.py). The app icon uses the mage's idle artwork. [The audio generator](Tools/generate_polish.py) synthesizes the effects and the 115 BPM D-minor score, Night Watch. TextMesh Pro's bundled Liberation Sans includes its [font license](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).

## Known limitations

An earlier revision was deployed to a physical iPhone and its playtest informed the final camera, hitbox and joystick changes. The signed production build was installed on an iPhone 17 Pro, and the developer confirmed gameplay on that device. Five-minute hardware performance measurements remain pending. Chrome was tested locally. Safari and Firefox remain unverified. Browser audio depends on a user gesture and browser policy. Volume preferences are local to each installation or browser origin. Scope is one arena and five-minute runs with three weapons and three enemy variants.
