# Surf Tour — Requirements

## Summary

Build "Surf Tour" (working title), a portrait endless-runner for Android and iOS in Unity 6 (6000.x; the project file names 6000.7.1f1, and the code stays compatible with 6000.0 LTS) with C#. The genre reference is a downhill sledding runner: a curved half-pipe track, obstacles to dodge, flips in the air that boost speed, coins, and unlockable riders and boards. Surf Tour replaces snow with a "world tour" of themed worlds. World 1, **Sand Dune Surfing** (desert ruins), is fully playable. Worlds 2–4 (**Lava Boarding**, **Jungle River Rapids**, **Neon Sky-Rails**) appear in world select as locked "COMING SOON" previews. The game includes a coin shop (riders and boards) and ads (rewarded revive, rewarded double coins, paced interstitials).

The repository is empty apart from `.git`. The whole Unity project is created by hand as text files: scripts, shaders, `Packages/manifest.json`, `.gitignore`, `ProjectSettings/ProjectVersion.txt`, and an editor setup script that creates the scene, materials and player settings the first time the project is opened.

### Environment check (re-run for this revision, this machine, 2026-12-19 16:28)

- `ls /Applications/Unity/Hub/Editor/*/Unity.app/Contents/MacOS/Unity` → "No such file or directory".
- `ls /Applications | grep -i unity` → no output.
- `~/Applications` contains `Unity Hub.app` (Hub 4.0.3). Hub installs editors to `~/Applications/Unity/Hub/Editor`, which exists but is empty.
- Hub's download folder holds `Unity-6000.7.1f1.pkg`, `UnitySetup-Android-Support-for-Editor-6000.7.1f1.pkg`, `UnitySetup-iOS-Support-for-Editor-6000.7.1f1.pkg` and the Android SDK, NDK, OpenJDK and CMake modules; the editor and iOS packages were still being written. The user is installing **Unity 6000.7.1f1 with Android and iOS Build Support**.
- `dotnet`, `mono`, `mcs` and `csc` are not on PATH.
- The Unity 6000.7 documentation and Google's AdMob Unity documentation are reachable from this machine.

No editor is usable yet. If `~/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app` exists when implementation starts, the implementer compiles and runs the EditMode tests in batch mode (design section 20.3). Otherwise verification during implementation is limited to static review, and compilation, tests and device checks run when the user opens the project.

### Naming rule

The three existing game titles named in the brief must not appear anywhere in the project: code, comments, UI text, docs (including these task docs), asset names, or commit messages. The brief names them as "<word> Surfers" with the words Sled, Subway and Snow. So that no file contains them literally, tooling and tests store them reversed: `srefruS delS`, `srefruS yawbuS`, `srefruS wonS`.

## Assumptions

- A1. Target editor is Unity 6 (6000.x). `ProjectVersion.txt` names **6000.7.1f1**, the editor being installed on this machine, so the project opens in it without a version prompt. The code uses only APIs available from 6000.0 LTS through 6000.7, so a 6000.0 LTS editor also opens it (after Hub's version prompt).
- A2. Bundle id `com.surftour.game` on both platforms. Product name "Surf Tour", company name "Surf Tour Studio".
- A3. Boards and riders are cosmetic only. They have no gameplay stats, which keeps balance simple.
- A4. Coins collected during a run are banked to the wallet when the run ends (game over, or abandoning the run through Pause → Restart/Home). A coin revive is paid from the banked wallet balance only.
- A5. Flips are backflips only (one rotation axis). Swiping up or down while airborne both add a flip.
- A6. Only the first touch (finger) is tracked. Additional fingers are ignored.
- A7. The colour space is Gamma, so hex colours authored as vertex colours look the same on screen.
- A8. Builds without the AdMob plugin (`ADMOB_ENABLED` not defined) use the mock ad service, including on devices. The README states that release builds must enable AdMob.
- A9. The AdMob test IDs in the brief match Google's published test IDs. The design review confirmed all six against Google's test-ads and quick-start pages.
- A11. iOS builds need the iOS Build Support module and Xcode. iOS Build Support 6000.7.1f1 was downloading at the last check; the README still explains how to add it in Unity Hub if it is missing.
- A12. The project must behave the same whether or not Unity reloads the scripting domain on entering Play mode (Unity 6.6+ defaults new projects to no domain reload).
- A13. The AdMob integration targets the latest v11.x Google Mobile Ads Unity plugin, the current supported major per Google's deprecation table.
- A10. First-run hint text is shown in the first 3 runs. It is a small onboarding aid, not a full tutorial.

## Functional Requirements

### FR-1 Project scaffolding
1. Create `Assets/`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt` (6000.7.1f1), a Unity `.gitignore`, and `README.md`.
2. `manifest.json` lists only packages that ship with or are in the registry for Unity 6: `com.unity.ugui`, `com.unity.test-framework`, and the needed `com.unity.modules.*`. TextMeshPro, Input System and render pipeline packages are excluded.
3. Code lives under `Assets/Scripts/{Core,Gameplay,Track,UI,Shop,Ads,Save,Config,Editor}` in namespaces `SurfTour.*`, split into a runtime assembly, an editor assembly, and an EditMode test assembly.
4. A runtime bootstrap (`[RuntimeInitializeOnLoadMethod]`) builds the camera, light, world, rider, and all UI from code.
5. An editor script (`[InitializeOnLoad]` auto-run once, plus menu **Surf Tour/Setup Project**) does the following:
   - creates `Assets/Scenes/Main.unity` and adds it to Build Settings;
   - creates the tuning asset and material assets under `Assets/Resources`;
   - sets PlayerSettings: portrait only, product and company name, bundle ids for Android and iOS, Android min API at least 26 (meets the brief's 23+, AdMob's 24 and the 6000.7 minimum of 26; a higher editor default is kept), IL2CPP and ARM64, Gamma colour space, legacy Input Manager;
   - never discards an open scene with unsaved changes;
   - makes sure the runtime shaders and fog variants are not stripped.
6. Menu items and command-line entry points for an Android build and an iOS Xcode build.

### FR-2 Game flow
1. Screens: Main Menu → World Select / Shop / Settings → Gameplay (HUD) → Pause → Revive Offer → Game Over.
2. Main Menu shows the title, Play (starts Sand Dune Surfing), Worlds, Shop, Settings, best score, and the coin balance.
3. Pause offers Resume, Restart and Home. Gameplay time stops while paused.
4. The app auto-pauses when it goes to the background during a run.
5. The Android back button navigates back: gameplay → pause, pause → resume, sub-screen → main menu, Revive → Skip, Game Over → Home. On the main menu it does nothing. It is ignored while an ad is showing or an ad request is pending.

### FR-3 Worlds
1. A world catalog defines 4 worlds:
   - Sand Dune Surfing: playable.
   - Lava Boarding: locked. Volcano, obsidian track, lava rivers, geysers, falling fire rocks; orange and black.
   - Jungle River Rapids: locked. Muddy river, logs, rocks, crocodiles, waterfall; greens and browns.
   - Neon Sky-Rails: locked. Floating synthwave neon rail, laser gates, drones; cyan and magenta on dark purple.
2. Each locked card shows a themed gradient (or the user image `Assets/Resources/WorldPreviews/{sand,lava,jungle,neon}.png` if present), the title, a tagline, a lock icon, and an animated COMING SOON badge.
3. Tapping a locked card shows the toast "Coming soon! Keep surfing to be ready." and starts nothing.
4. A locked world cannot be started through any code path. The run-start entry point rejects it.

### FR-4 Track
1. An endless, procedurally generated, curved half-pipe built from 40 m chunks. Chunks are streamed ahead of the rider and recycled behind through pooling.
2. The track curves left and right and always slopes downhill. Its world-space lateral drift is bounded so it never loops back on itself.
3. The desert theme covers the track and its surroundings:
   - sandy half-pipe with ruin-stone rims;
   - sand ramps and golden scarab coins;
   - obstacles: cactus, fallen stone block, broken pillar;
   - scenery: pyramids, sphinx, ruined arches and columns, palm trees, oasis;
   - sand spray particles.

### FR-5 Rider controls and physics
1. One-thumb controls with no joystick:
   - horizontal drag steers across the half-pipe cross-section, and the rider can ride up the walls;
   - swipe up while grounded jumps;
   - ramps launch the rider;
   - while airborne, a swipe adds one flip and holding a touch that began in the air spins continuously.
2. Curves push the rider toward the outer wall. Whenever the player is not actively dragging outward (no touch, or a finger held still), the rider slides back down from high on a wall, so the wall is never a lasting refuge from obstacles.
3. Flips are counted on landing. An upright landing succeeds and gives a speed boost scaled by flip count, with combo text such as "FLIP!", "FLIP x2!", "PERFECT LANDING" and "COMBO x3". A landing that is not upright is a crash.
4. Hitting an obstacle is a crash unless the rider is high enough to clear it or is invulnerable.
5. The rider is an adventurer with goggles and a flowing scarf on a sandboard, not a hoverboard.

### FR-6 Spawning and difficulty
1. Scarab coins spawn in lines along lanes and in arcs over ramps.
2. Obstacles spawn in rows and always leave a free lane the rider can reach.
3. Speed, obstacle density, obstacles per row, curvature and big-ramp frequency increase with distance, following the concrete curve in the design.
4. The first 80 m of a run have no obstacles.

### FR-7 Scoring
1. Score = distance in metres (1 point per m) + flip points (with a combo multiplier and a perfect bonus) + coins × 10.
2. Best score, best distance and total coins persist.

### FR-8 Revive
1. On a crash, the Revive Offer screen shows a 5 s countdown with up to two options:
   - "Watch ad to revive": rewarded ad, at most once per run;
   - "Revive for N coins": N = 100, then 200, at most 2 per run, shown only when affordable.
   - "Skip" goes to Game Over.
2. If no option is available, the game goes straight to Game Over. The ad option counts as available only when the ad revive is unused and a rewarded ad is ready or actively loading (a load in flight, or a retry due within 8 s).
3. A revive resumes the run just before the crash point: the rider is rewound 10 m and grounded, obstacles in the next 50 m are cleared, and the rider gets 2.5 s of invulnerability with blinking. Score, coins and distance are kept. Coins and ramps in the rewound stretch work again.
4. The countdown pauses while an ad is showing. A failed ad shows a toast and resumes the countdown.
5. An ad reward that arrives after the state or run has changed is dropped.

### FR-9 Ads
1. An `IAdService` abstraction with these members: `Initialize`, `IsRewardedReady`, `IsLoadingRewarded`, `IsInterstitialReady`, `IsShowing`, `ShowRewarded(onReward, onFail)`, `ShowInterstitial(onClosed)`. Game time and audio stop while an ad shows, and the game resumes correctly afterwards.
2. `MockAdService` is used in the editor or when the SDK is absent. It shows a full-screen fake ad overlay with a countdown, then grants the reward. It also has a "close without reward" button for testing failures.
3. `AdMobAdService` compiles only under `#if ADMOB_ENABLED`. It uses the Google Mobile Ads Unity plugin with Google test IDs.
4. Game Over offers "Double coins" through a rewarded ad, once per game over.
5. An interstitial may show when leaving Game Over (Retry or Home) only if all of these hold:
   - the run is at least the 3rd lifetime run;
   - at least 3 runs have ended since the last interstitial;
   - no rewarded ad was watched during this run's crash or game-over flow;
   - an interstitial is ready.
6. No real-money purchases. "Remove Ads" is a documented TODO only.
7. The README documents UMP consent and iOS ATT as next steps.

### FR-10 Shop
1. Tabs for Riders (6 colour-variant outfits) and Boards (6 boards), each with name, price, and a locked, owned or equipped state.
2. A rotating 3D preview of the equipped or selected rider and board.
3. Buy deducts coins and auto-equips the item. Equip switches between owned items. Buying is refused when coins are insufficient, and the coin balance can never go negative.
4. Ownership and equipped items persist.

### FR-11 Settings and save
1. Settings: Sound, Music and Haptics toggles, persisted.
2. Save data is versioned JSON in `Application.persistentDataPath`, written atomically with a backup. Missing, corrupt or invalid data falls back to safe defaults.
3. Persisted fields: best score, best distance, total coins, owned and equipped items, settings, ad pacing counters, run statistics, and the first-run hint counter.

### FR-12 Audio and haptics
1. An SFX and music manager loads clips from `Resources/Audio`. It stays silent and raises no errors if clips are missing, and it respects the settings.
2. The device vibrates on a crash when haptics are enabled (Android and iOS only).

### FR-13 HUD
1. Minimal HUD: score, coins, distance and a pause button, plus combo pop text. First-run hint text appears in the first 3 runs.

## Non-Functional Requirements

- NFR-1 Performance:
  - 60 fps target with `Application.targetFrameRate = 60` and `QualitySettings.vSyncCount = 0`;
  - all spawned objects are pooled;
  - zero managed allocations per frame in the track, physics, spawn, collision and camera code;
  - HUD text updates are throttled to 10 Hz and happen only when the value changes;
  - fewer than about 100 draw calls and about 150k triangles in view.
- NFR-2 Portrait only. UI respects the safe area. CanvasScaler reference resolution 1080×1920, match 0.5.
- NFR-3 Built-in render pipeline. Shaders used at runtime must be present in device builds.
- NFR-4 Legacy Input Manager. Touch input is used on devices, with a mouse fallback in the editor.
- NFR-5 UI text uses `UnityEngine.UI.Text` with the `LegacyRuntime.ttf` built-in font. No TextMeshPro.
- NFR-6 Visuals are low-poly procedural meshes with vertex colours. Each model is produced behind a factory seam that loads `Resources/Art/...` prefabs first, so real art can replace procedural meshes later without code changes.
- NFR-7 Gameplay logic lives in plain C# classes (no MonoBehaviour) that EditMode tests can cover.
- NFR-8 Secure defaults: no secrets in code. Ad unit IDs are Google's public test IDs and are marked TODO for replacement.
- NFR-9 Runs stay stable over long distances: floating-origin rebasing keeps world coordinates under 2 km.

## Acceptance Criteria

1. AC-1: The repo contains `Packages/manifest.json` (no TextMeshPro, Input System, URP or HDRP), `ProjectSettings/ProjectVersion.txt` with `m_EditorVersion: 6000.7.1f1`, a Unity `.gitignore`, `README.md`, and three `.asmdef` files: runtime, editor and EditMode tests. The runtime asmdef references `UnityEngine.UI`.
2. AC-2: A case-insensitive search over the whole repo for the three forbidden titles (the reversed strings above, un-reversed at run time) returns nothing, and so does the same search over `git log --format=%B`. `NamingTests` checks files under `Assets/`, `README.md` and `.agents/`. Files under `.agents/` never quote the user's messages verbatim.
3. AC-3: Opening the project in Unity 6000.7.1f1 (or any 6000.x from 6000.0 LTS) compiles with zero errors. With `ADMOB_ENABLED` undefined, no file references `GoogleMobileAds`.
4. AC-4: On first open, setup runs automatically and produces:
   - `Assets/Scenes/Main.unity` as the only enabled scene in Build Settings;
   - `Assets/Resources/Config/GameTuning.asset` and the material assets;
   - PlayerSettings: Portrait only, `com.surftour.game` for Android and iOS, Android min API ≥ 26, IL2CPP, ARM64.
   
   Running **Surf Tour/Setup Project** again is idempotent. Setup never discards an open scene with unsaved changes.
5. AC-5: Pressing Play in either Main.unity or an untitled scene (including Unity's default scene with its own camera and light) shows the main menu over the desert scene, with a visible gradient sky. Exactly one enabled `AudioListener` and one `EventSystem` exist. Stopping and pressing Play again in the same editor session, with or without a domain reload, gives the same result. There are no errors or warnings in the console, apart from the documented "no audio clips" info message and the two editor deprecation notices for the brief-mandated Built-In Render Pipeline and legacy Input Manager (listed in the README). No compiler warning CS0618 or CS0619 appears.
6. AC-6: Pressing Play on the main menu starts a Sand Dune Surfing run. A drag steers the rider up both walls. On a straight stretch, with no touch or with a finger held still, the rider slides back from a wall to 20° (±0.5°) within 2 s. A swipe up jumps. Tapping the Pause button never steers.
7. AC-7: Hitting a ramp launches the rider. Holding in the air spins the rider. Landing within 45° of upright with at least 1 flip shows "FLIP!" or "FLIP xN!", raises speed, and adds flip points. Landing within 15° also shows "PERFECT LANDING". Landing more than 45° off upright crashes. A plain jump (swipe up with no further input) lands clean, with no flip text, boost or flip points.
8. AC-8: Hitting a cactus, stone block or pillar while grounded crashes. Jumping over a 1.0 m stone block at peak height does not crash.
9. AC-9: The SpawnPlanner tests show:
   - every obstacle row leaves at least 2 free lanes;
   - the free lane is reachable from the previous row's free lane under the tuning;
   - no obstacle lies within 80 m of the run start;
   - no obstacle lies in a ramp's lane from 15 m before the ramp's front edge to its back edge;
   - no obstacle row lies in a ramp's landing zone, which runs from the ramp's back edge to the predicted landing point at base speed plus maximum boost, plus 6 m;
   - every coin of a ramp arc is collectable by a rider launched at base speed;
   - no coin of a coin line lies within 3 m of an obstacle in its lane, including obstacles of rows planned in later chunks, and no line coin lies in a ramp landing zone;
   - the peak live count of each object kind stays within its pool size.
10. AC-10: A TrackGenerator property test over 2,000 chunks with 5 seeds keeps the world-x of the centreline within ±70 m and the heading within ±45° (+0.001° tolerance). A track started outside the corridor returns inside ±45 m.
11. AC-11: After a crash with an ad revive available, tapping "Watch ad to revive" shows the mock overlay (3 s), then resumes the run 10 m before the crash with obstacles in the next 50 m cleared and 2.5 s of blinking invulnerability. The run moves at normal speed and audio plays afterwards. Android back (Escape in the editor) does nothing while the overlay shows, and pauses gameplay again once the run has resumed. The ad revive button does not appear on a second crash in the same run, and that second Revive screen counts down and responds to input.
12. AC-12: The coin revive button shows cost 100, then 200, and appears only when the wallet holds at least the cost. Paying reduces the wallet by exactly the cost.
13. AC-13: AdPacingPolicy tests show:
   - no interstitial in lifetime runs 1–2;
   - none if fewer than 3 runs have ended since the last one;
   - none if a rewarded ad was watched in the run;
   - none if no interstitial is ready;
   - otherwise one is shown, and the counter resets only when it is actually shown.
14. AC-14: Double Coins on Game Over adds the run's coins to the wallet a second time, exactly once. A failed ad adds nothing and shows the toast "Ad not available".
15. AC-15: World Select shows 4 cards. Sand has a PLAY button. Lava, Jungle and Neon show a lock icon, a pulsing COMING SOON badge, title and tagline. Tapping a locked card shows the toast and starts nothing. `GameController.TryStartRun("lava")` returns false and the state remains Menu.
16. AC-16: If `Assets/Resources/WorldPreviews/lava.png` exists, the Lava card uses it as the background. Otherwise it uses the orange and black gradient.
17. AC-17: In the Shop:
   - buying an affordable item deducts exactly its price, marks it owned and equips it;
   - buying an unaffordable item is refused with "Not enough coins" and the balance is unchanged;
   - buying an owned item is a no-op;
   - after restarting play mode, the item is still owned and equipped.
18. AC-18: Wallet and ShopService tests show the balance never goes below 0 for any sequence of add, spend and purchase calls, including negative or overflow amounts.
19. AC-19: Save tests show:
   - round-trip equality;
   - a missing file yields defaults;
   - corrupt JSON falls back to `.bak`, then to defaults, and recovering from `.bak` never overwrites `.bak` with the corrupt file;
   - negative coins clamp to 0;
   - an equipped item that is not owned resets to the default;
   - a v0 file (no version field) migrates to v1.
20. AC-20: The game-state-machine tests show only the transitions in the design's table succeed. Any other transition returns false and leaves the state unchanged.
21. AC-21: Toggling Sound, Music or Haptics persists across restarts. Muted sound plays no SFX.
22. AC-22: On a notched device or simulator, no interactive UI sits outside `Screen.safeArea`.
23. AC-23: The Unity Profiler on a mid-range Android device (or the editor with the Deep Profile allocation column) shows 0 B GC Alloc per frame in `GameController.Update` during steady riding, excluding throttled HUD text frames and touch-began frames, and holds 60 fps. A 10-minute run logs no `Pool exhausted` warning.
24. AC-24: The README documents the following: opening the project in Unity 6 (6000.7.1f1); adding the iOS Build Support module in Unity Hub if missing; the two expected deprecation notices; running setup; building for Android and iOS; enabling AdMob (import the latest v11.x plugin, set app IDs, run the External Dependency Manager resolve, define `ADMOB_ENABLED`); replacing test IDs; UMP consent and iOS ATT next steps; dropping world preview images and audio clips into `Resources`; replacing procedural art through `Resources/Art`; and Remove Ads as a TODO.

## Out of Scope

- Playable Lava, Jungle and Neon worlds (preview cards only).
- Real-money IAP, including Remove Ads (TODO in the README).
- Integrating UMP consent and iOS ATT (documented only).
- Leaderboards, cloud save, analytics, push notifications, daily rewards, missions.
- Hand-made 3D art, animation rigs, authored audio. The game must work without them.
- Localization (English only).
- Board or rider gameplay stats.
- Multiplayer and accessibility options beyond the three toggles.
- Device builds and device testing on this machine. Batch-mode compile and EditMode tests run here only if the 6000.7.1f1 editor has finished installing and is licensed.
- Installing the iOS Build Support module or Xcode (documented only). An Xcode project export runs here only if the iOS module has finished installing.

## Revision notes, round 2 (design review CHANGES_REQUESTED)

Each finding's full response is in design.md section 27.
- Finding 1 added A12 and the second-Play clause of AC-5.
- Finding 2 added the plain-jump clause of AC-7.
- Finding 5 extended AC-11 (back works after an ad revive; the second Revive screen is live).
- Finding 6 added the coin-line clause of AC-9.
- Finding 7 added the single AudioListener and EventSystem clause and the default-scene case to AC-5.
- Finding 8 added A13, raised the Android min API in FR-1.5 and AC-4 to 26, and updated AC-24's AdMob steps.
- Finding 10 narrowed AC-5's deprecation exceptions to the Built-In Render Pipeline and Input Manager notices and added the CS0618/CS0619 clause.
- Finding 11 updated the environment check, A11 and Out of Scope.
- The Summary now names 6000.7.1f1, matching A1.

## Revision notes, round 1 (design review CHANGES_REQUESTED)

These requirement changes follow the review findings. Each finding's full response is in design.md section 26.
- Findings 1, 2, 7, 12, 17, 22, 23, 25 and 26 tightened AC-1, AC-2, AC-6, AC-9, AC-10, AC-11, AC-19 and AC-23, and FR-2.5, FR-5.2 and FR-8.2.
- Finding 3 added FR-9.1's "time and audio stop during an ad and resume correctly".
- Finding 11 added the visible sky to AC-5.
- Finding 18 reworded AC-9's ramp zones to match the design, measured from the ramp's front and back edges.
- The environment re-check found Unity 6000.7.1f1 being installed. This changed A1, FR-1.1, AC-1, AC-3, AC-4, AC-5 and AC-24, and added A11 and the Out of Scope note above.
