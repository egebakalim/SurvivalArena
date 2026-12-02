# Survival Arena v1.0.0

Survive five minutes of escalating waves with automatic Magic Bolt, Orbiting Blades and Arcane Pulse attacks. Collect experience, choose randomized upgrades, and guide the mage using keyboard, gamepad or a floating mobile joystick. The main menu, pause and confirmed restart share a run state machine. ScriptableObjects configure weapons, enemies and waves. Pools reuse enemies, projectiles, pickups and damage labels.

## Release validation

| Artifact | Size | Verification |
|---|---:|---|
| Production iOS Xcode project | 1,199.76 MiB | Xcode compiled the unsigned ARM64 Release application for iPhoneOS. Final installation and gameplay confirmation on a physical iPhone are pending. |
| Production Web directory | 63.58 MiB | Served over loopback HTTP in desktop Chrome. Tested main menu, keyboard and mouse-stick movement, combat, XP, upgrade selection, pause, resume, confirmed restart and resizing. Web Audio reached the running state following interaction. The test browser was muted. |
| Web distribution ZIP | 19.60 MiB | Fresh archive with index.html at its root. SHA-256: `1b47c1cec41a38bfb8c0d74ef515e93d934d815e23958160411a0a7c4099f95f`. |

All 21 Unity regression tests passed. The iOS profiling configuration is separate from the production export. See the [device recorder guide](iPhone-Performance.md) for report retrieval.

## Install on an iPhone

1. Use Xcode on macOS. Connect an iPhone running iOS 15 or newer, unlock it, and trust the Mac when prompted. On versions that require Developer Mode, enable it in **Settings → Privacy & Security → Developer Mode** and complete the requested restart.
2. Open **Builds/iOS/Unity-iPhone.xcodeproj** in Xcode. Select the blue **Unity-iPhone** project and the **Unity-iPhone** application target. In **Signing & Capabilities**, select **Automatically manage signing**, choose your own existing Team, and verify **com.egebakalim.survivalarena**. A team must have permission to use that identifier. If Xcode requests a Team for another signable target, choose the same Team there.
3. Select the **Unity-iPhone** scheme, choose the connected iPhone as the run destination, and press **Product → Run**. If Xcode reports a signing error, read the message on the application target before changing any settings. Signing is performed locally by the developer.
4. For device measurements, export **iOS Profiling** from Unity, open the project in **Builds/iOS-Profiling**, and repeat the signing and Run steps. In Unity, open **Window → Analysis → Profiler** and select the connected player. Capture the opening and final waves and record the device model, OS, temperature, and frame-time percentiles separately from the Editor benchmark.

[Apple's physical-device run instructions](https://developer.apple.com/documentation/xcode/running-your-app-on-simulated-or-physical-devices)

## Run in iOS Simulator on Apple Silicon

Switch to iOS in **File → Build Profiles**, then choose **Tools → Survival Arena → Release → Export iOS Simulator (Apple Silicon)**. Open **Builds/iOS-Simulator/Unity-iPhone.xcodeproj**, select the **Unity-iPhone** scheme and an iPhone simulator destination, and choose **Product → Run**. The command uses Unity’s ARM64 Simulator SDK development player and restores the previous SDK settings afterward.

The physical-device and simulator players both use ARM64 on Apple Silicon. Their executable platform identifiers differ. Use **Builds/iOS** for a connected iPhone and **Builds/iOS-Simulator** for a simulated one.

## Release checks on hardware

- Confirm portrait launch, mage icon, notch and home-indicator clearance, and stop-on-release joystick behavior.
- Collect XP, select an upgrade, unlock both additional weapons, then test pause, resume, mute and volume persistence.
- Listen across the music loop and check touch response in the final wave. Verify victory, defeat and restart.
- For Web, serve the extracted archive over HTTP or HTTPS. Test movement keys, mouse drag, audio after a gesture, window resizing, Escape, sliders, and restart in each browser claimed for distribution.

## Portfolio screenshots

Capture the game area in portrait at native resolution. In a local browser, use the browser's node screenshot of the canvas. On an iPhone, use a device screenshot. Save PNGs in this directory's **Screenshots** folder.

| Capture | Moment |
|---|---|
| Normal combat | Show the mage, an approaching enemy, HUD, and joystick in the same frame. |
| Level selection | Collect enough XP to pause the run and show all offered cards. |
| Late combat | Unlock Orbiting Blades and Arcane Pulse, then capture the final wave during a pulse. |
| Pause menu | Pause a live run with music and effects percentages visible. |
| Victory | Survive until 05:00 and capture the result before pressing Play Again. |
