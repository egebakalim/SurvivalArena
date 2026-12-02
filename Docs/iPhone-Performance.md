# Recording an iPhone gameplay session

1. In Unity, switch to iOS under **File → Build Profiles**. In iOS Player Settings confirm **Target SDK → Device SDK**. Choose **Tools → Survival Arena → Release → Export iOS Profiling**.
2. Open `Builds/iOS-Profiling/Unity-iPhone.xcodeproj`. Select the **Unity-iPhone** target, then **Signing & Capabilities → Team** and your development team. Unlock and pair your iPhone, enable Developer Mode if prompted, and choose the physical phone as the run destination. Press **⌘R**. The existing release export and the simulator export are separate builds.
3. Play a normal five-minute run to Victory. Move and choose upgrades as usual. The recorder starts automatically. Game Over saves a shorter run. Restarting from Pause saves a partial report. Wait for the result before stopping the app in Xcode. Force-quitting can lose the current run. Keep Deep Profiling and the Unity Profiler capture off for a baseline measurement.
4. In Xcode, open **View → Debug Area → Activate Console** (⇧⌘C). Search for **[ArenaPerf]** and expand the final message for overall and per-wave results. Each completed report also persists in the app's Documents directory until the app or its data is removed.

## Copy the text files to your Mac

Connect and unlock the phone. In Terminal run `xcrun devicectl list devices`. Copy the identifier of the connected **physical** iPhone. Use the following command with that identifier and a fresh local destination:

```sh
xcrun devicectl device copy from \
  --device "<physical-iPhone-identifier>" \
  --domain-type appDataContainer \
  --domain-identifier com.egebakalim.survivalarena \
  --source Documents/PerformanceReports \
  --destination "$HOME/Downloads/SurvivalArena-Reports"
```

Alternatively, in **Xcode → Window → Devices and Simulators → Devices**, select the phone and the installed **Survival Arena** app. From the installed-app actions menu choose **Download Container…**. In Finder, right-click the downloaded `.xcappdata`, choose **Show Package Contents**, and open **AppData/Documents/PerformanceReports**. Each UTF-8 text file is named with its UTC completion time.

## Reading the measurements

- The clock measures wall time between successive Unity LateUpdates in the foreground Playing state. This includes frame pacing and waits. It measures application frame cadence. GPU execution time and display presentation timestamps require separate instrumentation.
- Scene loading, prewarming, pause, upgrade selection, background time and intervals crossing those boundaries are excluded. The first gameplay callback establishes a timestamp. Measured seconds can differ slightly from the survival timer. A frame interval belongs to the wave and enemy population at its start.
- Average FPS is interval count divided by measured seconds. The 1% low is the reciprocal of the mean duration of the slowest 1% of intervals, rounded up to a whole interval. P95 and P99 are nearest-rank frame times. Overall results use the combined samples across all waves.
- Population includes a time-weighted mean and a sampled peak. Pool counts are runtime expansions during active play for each enemy variant, projectiles, experience gems and damage labels. Counts exclude prewarming.
- Managed bytes come from Unity's frame-wide **GC Allocated In Frame** counter. The report gives mean and peak bytes plus sample coverage. **Unavailable** means the counter supplied no samples. These values describe allocations, independent of retained memory or garbage collection duration.
- The 60 FPS target is configuration. Measure achieved FPS on the phone and record the model, OS, build and whether a profiler was attached when comparing runs.
