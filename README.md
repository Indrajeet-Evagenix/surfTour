# Surf Tour

A portrait endless runner for Android and iOS, built in Unity 6. You ride a sandboard down a curved desert half-pipe, dodge cacti, stone blocks and broken pillars, hit ramps, flip in the air for speed, and collect golden scarab coins. World 1, **Sand Dune Surfing**, is playable. **Lava Boarding**, **Jungle River Rapids** and **Neon Sky-Rails** appear in World Select as locked "COMING SOON" cards.

Everything at runtime is built from code: track, rider, scenery, UI and ads. The scene `Assets/Scenes/Main.unity` is empty on purpose.

## Requirements

- Unity 6 (6000.x). `ProjectSettings/ProjectVersion.txt` names **6000.7.1f1**. The code uses only APIs available from 6000.0 LTS onward.
- **Android Build Support** module (with OpenJDK and Android SDK & NDK Tools) for Android builds.
- **iOS Build Support** module and Xcode (macOS only) for iOS builds. If the module is missing: Unity Hub, Installs, the gear on 6000.7.1f1, Add modules, iOS Build Support.

## First open

1. Open the project folder in Unity Hub (Add, then pick this folder) and open it with 6000.7.1f1.
2. Setup runs automatically after the first import. It creates `Assets/Scenes/Main.unity`, the tuning asset, the material assets and the player settings. You can run it again at any time with **Surf Tour > Setup Project**; it is idempotent and never discards an unsaved open scene.
3. If the console says *Active Input Handling set to Input Manager (Old). Restart the editor.*, restart the editor once.
4. Unity 6000.7.1f1 raises `com.unity.ugui` to 2.7.0 or later and `com.unity.test-framework` to 1.9.0 or later and rewrites `Packages/manifest.json` on first open. Commit that rewrite. It adds no TextMeshPro, Input System, URP or HDRP packages.
5. Commit the `.meta` files Unity generates.

### Expected console notices

These two notices come from technologies the project brief requires. Any other warning or error is a bug.

- The Input Manager notice: "This project uses Input Manager, which is marked for deprecation. To manage input in your project, use the Input System package instead."
- A Built-In Render Pipeline deprecation notice, if shown.

Two Info messages are also normal: `[SurfTour] No audio clips in Resources/Audio; running silent` (until you add clips) and `[SurfTour] Mock ad service active`.

## Play in the editor

Press Play in `Main.unity` or in any untitled scene. Mouse controls:

- left-drag sideways to steer; the rider can ride up both walls;
- a fast drag upward jumps;
- hold the mouse button while airborne to spin a flip; a fast vertical drag in the air adds one flip;
- Escape acts as the Android back button.

Use the Device Simulator (Window > General > Device Simulator) with a notched phone to check the safe area.

## Building

From the menu:

- **Surf Tour > Build Android APK** writes `Builds/Android/SurfTour.apk`.
- **Surf Tour > Build iOS Xcode Project** writes `Builds/iOS` (macOS with iOS Build Support only). Open it in Xcode, set your signing team, then archive.

From the command line (Windows paths shown; use the `Unity.app/Contents/MacOS/Unity` binary on macOS):

```powershell
$U = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
& $U -batchmode -nographics -projectPath . -executeMethod SurfTour.EditorTools.ProjectSetup.RunFromCommandLine -quit -logFile Builds/setup.log
& $U -batchmode -nographics -projectPath . -executeMethod SurfTour.EditorTools.BuildScripts.BuildAndroidCli -quit -logFile Builds/android.log
& $U -batchmode -nographics -projectPath . -executeMethod SurfTour.EditorTools.BuildScripts.BuildIOSCli -quit -logFile Builds/ios.log
```

Player settings applied by setup: product "Surf Tour", company "Surf Tour Studio", bundle id `com.surftour.game` (Android and iOS), portrait only, IL2CPP, ARM64, Android min API 26, Gamma colour space, legacy Input Manager.

## Running tests

Window > General > Test Runner > EditMode > Run All, or:

```powershell
& $U -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Builds/editmode-results.xml -logFile Builds/tests.log
```

## Project layout

```
Assets/Scripts/Core        bootstrap, GameController, state machine, tick policy, time, input, audio, pools
Assets/Scripts/Config      GameTuning, world and shop catalogs, palette, ad IDs, pool sizes
Assets/Scripts/Track       centreline generator, ring-buffer path, half-pipe cross-section, chunk meshing
Assets/Scripts/Gameplay    rider physics and controller, collisions, spawn planner, revive, camera, scenery
Assets/Scripts/Gameplay/Visuals  procedural meshes, materials, textures, rider view
Assets/Scripts/Shop        wallet, shop rules, 3D preview stage
Assets/Scripts/Ads         IAdService, mock service, AdMob service, pacing policy
Assets/Scripts/Save        versioned JSON save with atomic write and backup
Assets/Scripts/UI          UI root, factory, screens
Assets/Scripts/Editor      project setup and build scripts
Assets/Tests/EditMode      NUnit EditMode tests
```

## Tuning

Every gameplay number lives in `Assets/Resources/Config/GameTuning.asset` (track, rider, difficulty, spawn, score, revive, ads, camera, input). Out-of-range values are clamped at runtime with one warning. Set `ads.mockNotReadyChance` to 1 to test the "no ad available" flows.

## Adding your own content

- **World preview images:** `Assets/Resources/WorldPreviews/{sand,lava,jungle,neon}.png`. A present image replaces the card's gradient and is shown aspect-filled. All four images are already included.
- **Audio:** drop clips named `coin`, `jump`, `land`, `flip`, `perfect`, `crash`, `button`, `whoosh`, `revive` and `music_sand` into `Assets/Resources/Audio`. Missing clips are silent.
- **Art:** a prefab at `Assets/Resources/Art/Sand/{key}` replaces the procedural model. Keys: Rider, Board, Cactus, StoneBlock, Pillar, RampSmall, RampBig, Coin, Palm, Column, Arch, Dune, Pyramid, Sphinx, Oasis, RuinArches. Hitboxes stay the same, so gameplay does not change.

## Enabling AdMob

Builds without the plugin use the mock ad service (a full-screen "TEST AD" overlay), including on devices. Release builds must enable AdMob:

1. Import the latest **v11.x** Google Mobile Ads Unity plugin (OpenUPM `com.google.ads.mobile`, or the `.unitypackage` from GitHub releases). Since 11.7.0 the plugin installs `com.unity.external-dependency-manager` as a UPM package.
2. Assets > Google Mobile Ads > Settings: set the app IDs. Google's test app IDs are Android `ca-app-pub-3940256099942544~3347511713` and iOS `ca-app-pub-3940256099942544~1458002511`.
3. Assets > External Dependency Manager > Android Resolver > Resolve.
4. Add `ADMOB_ENABLED` to Scripting Define Symbols for Android and iOS (Project Settings > Player > Other Settings).
5. Before release, replace the test unit IDs in `Assets/Scripts/Config/AdIds.cs` (marked `TODO(release)`). Test IDs: https://developers.google.com/admob/unity/test-ads
6. Android min API 26 (set by setup) meets the plugin's minimum of 24. If a future plugin release ships an assembly definition instead of precompiled DLLs, add its name to `references` in `Assets/Scripts/SurfTour.Runtime.asmdef`.

Ad rules: a rewarded revive at most once per run, coin revives for 100 then 200 coins, Double Coins once per Game Over, and an interstitial only from the 3rd lifetime run, at most every 3 runs, never after a rewarded ad in that run, and never when leaving a run from Pause.

## Next steps (not implemented)

- UMP consent through Google's User Messaging Platform before loading ads in the EEA and UK.
- iOS App Tracking Transparency prompt, plus the `NSUserTrackingUsageDescription` and `SKAdNetworkItems` Info.plist keys.
- Remove Ads in-app purchase (TODO). There are no real-money purchases.
- A privacy policy.

## Known limitations

- The art is placeholder low-poly geometry with vertex colours.
- Only the Sand world is playable.
- English only.
