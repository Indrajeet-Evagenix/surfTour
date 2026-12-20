# Surf Tour — Design Review (round 3)

Reviewed: `.agents/tasks/surftour/design.md` (revision with the section 27 responses) against `.agents/tasks/surftour/requirements.md` and the original user request.

**Verdict: CHANGES_REQUESTED** (1 HIGH, 4 MEDIUM, 9 NIT)

All 20 round-2 findings are addressed, and I re-checked the main fixes: the `wasGrounded`/`consumedSwipe` jump rule, `TickPolicy`, the shift ordering in `LateUpdate`, the `AwaitingCallback` resets, the coin-line cap, the `AudioListener` and scene hygiene, the v11 plugin target, ad expiry, and the banned-API list. The new findings come from two places. First, the crash and run-reset paths, which no previous round traced end to end. Second, the environment changed after the design was written: the Unity 6000.7.1f1 editor finished installing at 16:46–16:50, and it ships a C# compiler and the 6000.7 reference assemblies. I used them to check the design's API claims by compiling against them.

Method:
- Read both documents in full.
- Compiled three probe files with the editor's bundled compiler (`MonoBleedingEdge/bin/mono` + `lib/mono/4.5/csc.exe`, `-langversion:9`) against the 6000.7.1f1 reference assemblies:
  - a runtime probe against `Managed/UnityEngine/UnityEngine.*Module.dll` covering about 60 APIs the design names;
  - a UI probe against `UnityEngine.UI.dll`, which I built from the editor's bundled `com.unity.ugui` 2.7.0 source;
  - an editor probe against `UnityEditor.*Module.dll` covering every `PlayerSettings`, `EditorSceneManager`, `GraphicsSettings`, `AssetDatabase` and `BuildPipeline` call in section 17.
- Read the editor's package registry (`Resources/PackageManager/Editor/manifest.json`), its bundled packages, its `unity default resources`, and the serialized property names in the editor binary.
- Fetched Google's AdMob Unity deprecation, quick-start, rewarded, interstitial, global-settings and test-ads pages, plus the Android and iOS quick-start pages.
- Ran the section 20.3 mutable-static grep (BSD grep 2.6.0) against a sample file.
- Ran the reversed-string naming search over the working tree.
- The probe files lived in a scratch folder under `.agents/tasks/surftour/`. I deleted it afterwards.

---

## Findings

### 1. HIGH: The crash entry is unspecified, so a second crash can soft-lock in Crashed and most crashes call `OnCrash` twice

**Where:** §5.1 `RiderState` (`crashed`, `tumbleTimer`, `tumbleDoneRaised`); §5.2 ("`tumbleTimer` (set to 0.8 by the crash)", and `TickTumble` "returns true exactly once"); §6.2 ("`RiderController` applies the hits after each sub-step … then obstacle (crash)"); §5.3 (a landing Crash fires `Crash`); §7 `Apply` (resets `crashed = false` and the flip fields, but not the tumble fields); §3.1 Playing → Crashed.

**Problem:**
- **Second-crash soft lock.** `tumbleDoneRaised` is set when `TumbleDone` fires, and nothing ever resets it. The crash sets only `tumbleTimer = 0.8`, and `ReviveService.Apply` does not touch the tumble fields. Implemented as written, the second crash of a run never raises `TumbleDone`. The game then stays in Crashed (scale 1, HUD shown, no input) forever. AC-11 explicitly requires that the second Revive screen opens and is live.
- **Double crash in one frame.** At 60 fps a frame has 2 sub-steps, and up to 6 when `dt` reaches the 0.05 clamp. Nothing says the sub-step loop stops when a crash fires. A stone block covers 2.6 m of s overlap (0.8 + 0.5 on each side), and a sub-step moves at most 0.3 m. So the next sub-step of the same frame hits the same obstacle again. The second `Crash` event calls `OnCrash` from Crashed. `TryTransition(Crashed)` from Crashed is illegal, so it logs the Warning, which breaks AC-5. It also re-runs `CaptureCrash`, which moves `crashS` forward. A landing crash and an obstacle hit in the same sub-step cause the same double call.
- `RiderState.crashed` is reset by `Apply`, but no step ever sets it.

**Fix:** Add a "Crash entry" paragraph to §5.2, and the matching tests:
```csharp
// RiderController, inside the sub-step loop, after Step() and after applying hits:
if ((events & RiderEvents.Crash) != 0 && !st.crashed) {
    st.crashed = true; st.tumbleTimer = 0.8f; st.tumbleDoneRaised = false;
    Crashed?.Invoke();           // GameController.OnCrash
    break;                       // no further sub-steps or hits this frame
}
// GameController.OnCrash():
if (stateMachine.State != GameState.Playing) return;   // defensive, no log
session.CaptureCrash(rider.State); ... TryTransition(GameState.Crashed);
```
- Within one sub-step, an obstacle hit is ignored when the landing evaluation of that sub-step already crashed.
- `ReviveService.Apply` also sets `tumbleTimer = 0` and `tumbleDoneRaised = false`, so the state is clean even if a later edit moves the reset.
- `RiderPhysicsTests`: crash, `TickTumble` to true, `Apply`, crash again, and `TickTumble` returns true again exactly once.
- `RiderController` behaviour test (or a pure helper `CrashGate`): two crash events in one frame produce one `Crashed` callback.

### 2. MEDIUM: Starting a run or going Home does not reset the world-space and view state left by the previous run

**Where:** §3.4 `TryStartRun` resets only `trackManager`, `spawnManager`, `rider` and `scoreKeeper`. §3.1 "idle track" (Boot → Menu, Paused → Menu, GameOver → Menu) is never defined. §4.5 `ResetForRun` lists generator x, z, ψ, κ and ground origin, but not `xOffset`. §4.6 and §11.3: `EnvironmentBuilder` keeps its own shifted ground origin. §7: `RiderView.EndTumble()` is called only from `ApplyRevive`. §11.4: `SceneryManager` has its own rng and `nextLandmarkS`. §10: `CameraRig` SmoothDamp state.

**Problem:** After any run longer than about 1,500 m, the floating origin has shifted at least once. The next `TryStartRun` or `GoHome` then leaves stale state behind:
- **Ground plane.** The generator's ground origin goes back to (0, 0), but `EnvironmentBuilder` keeps its accumulated shifted origin. The shift delta is `−round(riderPos)`, and the rider is 1–4 m above the ground (clearance + bump + h). So after one shift the ground sits 1–4 m below where the new track expects it, and the skirts visibly float. The error grows with each shift.
- **Scenery.** If `nextLandmarkS` is not reset, it still holds the previous run's distance, for example 2,500 m. The next run then gets no landmarks until it reaches that distance, and old landmarks stay at stale positions.
- **Rider view.** After Game Over → Home or Retry, nothing calls `RiderView.EndTumble()`. The menu idle rider and the next run's rider keep the tumble pose with the board separated. If a run ends during invulnerability (Pause → Home), the blink may have left the renderers disabled. The scarf trail holds positions from the old run.
- **Camera.** SmoothDamp from the old position (up to about 1.5 km away) flies the camera through the terrain for several frames.
- **Spray.** Live particles from the old run stay where they were.
- **Generator.** A non-zero `xOffset` makes the corridor test of the new run wrong.

**Fix:** Define one method in §3.4 and use it for Boot → Menu, `GoHome`, and `TryStartRun`:
```csharp
void ResetWorld(int seed, bool forRun) {
  trackManager.ResetForRun(seed);        // generator: x=z=psi=kappa=0, xOffset=0, ground origin (0,0), new bump phases
  sceneryManager.ResetForRun(seed);      // release all props and landmarks, rng = new System.Random(seed ^ 0x5EED), nextLandmarkS = first spacing
  spawnManager.ResetForRun();            // forRun=false: the idle track has no spawn plan (no obstacles, ramps or coins)
  rider.ResetForRun(session);            // RiderState zeroed, s = sPrev = 6, grounded
  riderView.ResetView();                 // EndTumble, renderers enabled, scarf trail filled with the current anchor position
  sandSpray.Clear();                     // ParticleSystem.Clear(true); WorldAnchor.position = Vector3.zero
  cameraRig.Snap();                      // pos = desiredPos, vel = 0, rot = LookRotation(lookAt - pos, up)
}
```
- `EnvironmentBuilder` stops holding its own copy of the ground origin. It reads `trackGenerator.GroundY(z)` every frame, so only one source is shifted.
- `GoHome` and Boot use `ResetWorld(NewSeed(), forRun: false)`. Say explicitly whether the idle track has spawned objects; I suggest none.
- Add a manual check to §20.2: after a run past 2 km, press Home and then Play. The ground meets the skirts, landmarks appear within the first 400 m, and the rider is upright.

### 3. MEDIUM: Chunk meshing needs a sample that does not exist yet, and the "last sample reuses the previous fwd" rule puts a seam at every chunk boundary on curves

**Where:** §4.1 (frames: "the last sample reuses the previous fwd"), §4.4 ("Rows are every 2 m, so a chunk has 21 rows", that is rows at offsets 0, 2, …, 40), §4.5 (generation is chunk by chunk, 40 samples each).

**Problem:** A chunk's samples are indices `chunkStart … chunkStart+39`. Its last mesh row sits at offset 40, which is the next chunk's first sample, and that sample is not generated when chunk k is meshed. If the implementer uses the last available sample with the "reuse previous fwd" rule, chunk k's last row gets `fwd_39`. Chunk k+1's first row later gets the true `fwd_40`. At κ = 1.3°/m the two frames differ by about 1.3° of yaw. At the rim (Rp sin 75° ≈ 6.8 m), that opens a crack or overlap of about 0.15 m along s at every seam on a curve.

**Fix:** In §4.1/§4.5, have the generator write each chunk's samples `chunkStart … chunkStart+40` plus a lookahead position at `+41`. These are fully determined by chunk k, because `κ(chunkStart_{k+1}) = lerp(κ_k, κ_{k+1}, smoothstep(0, 10, 0)) = κ_k`. Then:
- frames for `chunkStart … chunkStart+40` use the true `fwd_i = normalize(pos_{i+1} − pos_i)`;
- chunk k+1's generation starts from sample `chunkStart+40` and overwrites it with identical values;
- the "reuse previous fwd" rule applies only to the lookahead sample `+41`, which is never meshed or queried;
- `TrackPathTests` adds: for 200 chunks at κmax = 1.3, the last row of chunk k and the first row of chunk k+1 produce identical vertices (within 1e-4 m).

### 4. MEDIUM: `AutoRun` only re-runs when the scene or the tuning asset is missing, and it does not wait for the first import to finish

**Where:** §17 `AutoRun() { if (!File.Exists("Assets/Scenes/Main.unity") || !File.Exists("Assets/Resources/Config/GameTuning.asset")) Run(false); }`, with steps 3 and 8 depending on `Shader.Find`.

**Problem:**
- On a fresh project (no `Library/`), Unity compiles scripts and reloads the domain before importing the remaining assets. `[InitializeOnLoad]` therefore runs early, and the design does not show that the shaders are imported by the time `delayCall` fires. If `Shader.Find` returns null, step 3 logs an Error and skips the materials, and step 8 skips the always-included shaders.
- Steps 2 and 4 still create the tuning asset and `Main.unity`, so `AutoRun`'s condition is false from then on, and setup is never retried. AC-4 requires the material assets, and nothing restores them except a manual menu run.

**Fix:**
```csharp
static void AutoRun() {
  if (EditorApplication.isPlayingOrWillChangePlaymode) return;
  if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += AutoRun; return; }
  if (Shader.Find("SurfTour/VertexColorLit") == null || Shader.Find("SurfTour/UnlitVertexColor") == null) { EditorApplication.delayCall += AutoRun; return; }  // bounded: give up after 20 tries with one Warning
  if (!SetupComplete()) Run(interactive: false);
}
static bool SetupComplete() =>
  File.Exists("Assets/Scenes/Main.unity") && File.Exists("Assets/Resources/Config/GameTuning.asset") &&
  File.Exists("Assets/Resources/Materials/VertexColorLit.mat") && File.Exists("Assets/Resources/Materials/UnlitAlpha.mat") &&
  File.Exists("Assets/Resources/Materials/UnlitOpaque.mat");
```
Keep a static retry counter for the 20-try bound. It is editor-only, so the runtime static rule does not apply. Each step is already idempotent, so re-running is safe.

### 5. MEDIUM: The editor is now installed and ships a compiler, but the verification plan still treats compilation as impossible without a licensed batch run

**Where:** §1 environment check ("`~/Applications/Unity/Hub/Editor` … still empty"; "`dotnet`, `mono`, `mcs` and `csc` are not on PATH"), §25 "No compiler yet … the main implementation risk", §20.3 batch-mode steps. The requirements environment check says the same.

**Problem:**
- `~/Applications/Unity/Hub/Editor/6000.7.1f1/` now exists. It holds `Unity.app/Contents/MacOS/Unity` and the `PlaybackEngines` `AndroidPlayer`, `iOSSupport` and `MacStandaloneSupport`, written at 16:46–16:50.
- No Unity license file exists (`~/Library/Application Support/Unity/` is absent). The §20.3 batch-mode steps will most likely fail on licensing, and the plan then falls back to grep checks only.
- The editor bundle contains a working C# compiler: `Contents/Resources/Scripting/MonoBleedingEdge/bin/mono` with `lib/mono/4.5/csc.exe`. It also has all the 6000.7 reference assemblies. The bundled `DotNetSdk/dotnet` hung on this machine, but mono works.
- With these I compiled probes covering the design's runtime, uGUI and editor API surface. The results show this is a real CS0618/CS0619 gate:
  - `GetInstanceID` gave error CS0619;
  - `FindFirstObjectByType` and both `FindObjectsByType(…, FindObjectsSortMode)` overloads gave warning CS0618;
  - everything else was clean.
- That gate removes most of the risk §25 calls the main one, without a license.

**Fix:** Update §1, §25 and the requirements environment check with the new facts. Add a step to §20.3 that runs whenever the editor folder exists, before the batch-mode steps:
```bash
S=~/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/Resources/Scripting
CSC="perl -e 'alarm 300; exec @ARGV' $S/MonoBleedingEdge/bin/mono $S/MonoBleedingEdge/lib/mono/4.5/csc.exe -nologo -noconfig -nostdlib -langversion:9 -target:library"
ENG="-r:$S/NetStandard/ref/2.1.0/netstandard.dll $(for f in $S/Managed/UnityEngine/UnityEngine.*Module.dll; do printf -- '-r:%s ' "$f"; done)"
UGUI=$S/../PackageManager/BuiltInPackages/com.unity.ugui/Runtime/UGUI
# 1. uGUI from the bundled source (it needs Unity.Scripting.dll):
eval $CSC -nowarn:0618,0414,0649,0169,0067 -define:PACKAGE_PHYSICS -define:PACKAGE_ANIMATION -define:PACKAGE_UITOOLKIT \
  -out:Builds/ref/UnityEngine.UI.dll $ENG -r:$S/Managed/UnityEngine/Unity.Scripting.dll $(find $UGUI -name '*.cs')
# 2. Runtime, once per platform define set:
for D in "UNITY_ANDROID" "UNITY_IOS" "UNITY_EDITOR"; do
  eval $CSC -define:$D -out:Builds/ref/SurfTour.Runtime.dll $ENG -r:Builds/ref/UnityEngine.UI.dll $(find Assets/Scripts -name '*.cs' -not -path '*/Editor/*')
done
# 3. Editor scripts: reference UnityEditor.*Module.dll only (adding the UnityEditor.dll facade gives CS0433).
```
Any `error CS` line, or `warning CS0618`/`CS0619` in the runtime output, fails the gate. These compiles run without `ADMOB_ENABLED` and without the plugin, so they also prove AC-3's "no `GoogleMobileAds` reference" rule. Write the uGUI reference to `Builds/ref/`, which `.gitignore` already covers. Keep the batch-mode steps as the next tier for when a license exists.

### 6. NIT: Android back for the HUD and the menu sub-screens is not stated in the design

**Where:** §15.1 ("routed to the topmost visible screen's `OnBack`"), §15.2. Pause, Revive and GameOver state their back action. HUD, WorldSelect, Shop and Settings do not. FR-2.5 and AC-11 depend on HUD back.

**Fix:** Add a table to §15.1:

| Screen | `OnBack` |
|---|---|
| HUD | `PauseRun()` (a no-op outside Playing, so Crashed ignores it) |
| WorldSelect, Shop, Settings | return to the Main sub-screen (Shop also reverts the preview) |
| Main | nothing |
| Pause | `ResumeRun()` |
| Revive | Skip |
| GameOver | Home, through the same interstitial path as the button |

### 7. NIT: §4.5 still says "Each `TrackManager.Update`"

**Where:** §4.5, which conflicts with §19 ("`TrackManager` … has no `Update`") and with the §20.3 grep, which fails if `TrackManager.cs` declares `Update`.

**Fix:** Change it to "Each `TrackManager.Tick` (called from `GameController.Update`)".

### 8. NIT: The `AdMobAdService` constructor takes `MonoBehaviour` but has to set `AdCoroutineHost.Tick`

**Where:** §12.3: "Construction: `AdMobAdService(AdIds ids, MonoBehaviour coroutineHost, TimeController time)`" and "the `AdMobAdService` constructor sets [`Tick`] once".

**Fix:** Change the signature to `AdMobAdService(AdIds ids, AdCoroutineHost host, TimeController time)`. §12.1's factory already passes `host.AddComponent<AdCoroutineHost>()`.

### 9. NIT: The AdMob deprecation statement says v9 is no longer listed, but it is

**Where:** §12.3: "v9 is no longer listed".

**Problem:** Google's page (fetched for this review) lists "v9.0.0 - 9.6.0 Deprecated, February 17, 2026, sunset Q2 2027". The current v11 release is 11.8.0 (quick-start OpenUPM snippet).

**Fix:** Change it to "v9.x is Deprecated (sunset Q2 2027)". Nothing else changes.

### 10. NIT: The sand-spray emission formula is garbled

**Where:** §11.5: "`count = round(speed·dt·1.2·accum)`, carried over as a fraction".

**Fix:** `emitAccum += speed * dt * 1.2f; int count = (int)emitAccum; emitAccum -= count; if (count > 0) ps.Emit(emitParams, count);`, only while grounded. Reset `emitAccum = 0` in `ResetWorld` (finding 2).

### 11. NIT: The Double Coins button is evaluated only in `GameOverScreen.OnShow`

**Where:** §12.5 ("interactable when `IsRewardedReady`"), §12.4 (`OnShow` "re-evaluates the Double Coins button").

**Problem:** After an ad revive, the AdMob service reloads the rewarded ad asynchronously. Reaching Game Over within a few seconds shows a dead button that never becomes interactable.

**Fix:** In `GameOverScreen.Tick(unscaledDt)`, re-poll every 0.5 s unscaled, the same way `ReviveScreen` does. While visible but not ready, label the button "AD LOADING...".

### 12. NIT: The package versions in the manifest are now known to be below 6000.7.1f1's minimums

**Where:** §1 stack table and §25 "Package versions".

**Problem:** The editor's package registry gives `com.unity.ugui` `minimumVersion` 2.7.0, `com.unity.test-framework` 1.9.0, and `com.unity.ext.nunit` 2.1.1, which provides `nunit.framework.dll`. The manifest's 2.0.0 and 1.4.5 will be raised on first open, and `manifest.json` rewritten. The design already predicts this. Keeping the lower versions is the right call for 6000.0 compatibility.

**Fix:** In §25, replace "advisory" with the measured numbers. In the README, say that Unity rewrites `Packages/manifest.json` on first open in 6000.7.1f1, that the rewrite should be committed, and that AC-1 still holds afterwards (no TextMeshPro, Input System, URP or HDRP entries). TextMeshPro is inside ugui 2.x and the separate package is marked deprecated in the registry.

### 13. NIT: Small ownership gaps

**Where:** §2 `RunSession.maxS`, §8 (`dist = maxS − runStartS`), §9 (`DistancePoints = floor(maxDist)`), §12.3 retry `attempt`.

**Fix:**
- State that `RiderController` sets `session.maxS = Mathf.Max(session.maxS, st.s)` after every Playing sub-step, and that `maxDist = maxS − runStartS`.
- Use separate counters, `rewardedAttempt` and `interstitialAttempt`. Each is incremented on its own load failure, before computing `delay = min(64, 1 << attempt)`, and reset to 0 on success.

### 14. NIT: The Input Manager deprecation notice is confirmed as a string, but where it appears is not

**Where:** AC-5 exception list, §24, §25.

**Problem:** The editor binary contains "This project uses Input Manager, which is marked for deprecation. To manage input in your project, use the Input System package instead." I could not find a matching string for the Built-In Render Pipeline notice, and I could not tell whether either one goes to the Console or only to Player Settings.

**Fix:** In the README, quote the Input Manager text above verbatim. Phrase the BiRP item as "a Built-In Render Pipeline deprecation notice, if shown", so AC-5 does not depend on its exact wording.

---

## Verified Assumptions

| Claim | How verified | Result |
|---|---|---|
| `GetInstanceID` is removed in 6000.7 | Compiled a call against 6000.7 `UnityEngine.CoreModule.dll` | Correct: error CS0619 "Use GetEntityId instead" |
| `FindFirstObjectByType` and every `FindObjectsByType` overload taking a sort mode are obsolete | Same probe | Correct: warning CS0618 for both overloads and for `FindObjectsSortMode` itself. `FindAnyObjectByType` is not obsolete (the design bans it anyway, which is harmless) |
| `Camera.main` is still current | Same probe | Not obsolete. The ban is a performance choice, not a compile issue |
| Runtime APIs: `Scene.GetRootGameObjects(List)`, `GetComponentsInChildren<T>(bool, List<T>)`, `RuntimeInitializeLoadType.SubsystemRegistration`/`AfterSceneLoad`, `Input.GetTouch`/`touchCount`/`touchSupported`/`mousePresent`/`GetMouseButton*`/`GetKeyDown`, `TouchPhase.Canceled`, `Handheld.Vibrate`, `Screen.safeArea`/`orientation`/`sleepTimeout`, `Time.timeScale`, `AudioListener.pause`, `ParticleSystem` Custom simulation space and `Emit(EmitParams, int)`, `Mesh.SetVertices/SetNormals/SetColors(Color32[])/SetTriangles(int[],int,bool)/MarkDynamic`, `Resources.GetBuiltinResource<Font>`, `RenderSettings` fog and `AmbientMode.Flat`, `Material.enableInstancing/renderQueue/mainTexture`, `Sprite.Create(…, Vector4 border)`, `RenderTexture(512,512,16)`, `Camera.targetTexture/cullingMask`, `Light.cullingMask`, `JsonUtility`, `ScriptableObject` `Instantiate`, `WaitForSecondsRealtime` | Runtime probe against the 6000.7 reference assemblies | All compile with no warnings |
| uGUI APIs: `PointerEventData(EventSystem)`, `BaseEventData.Reset`, `EventSystem.RaycastAll(ped, List<RaycastResult>)`, `StandaloneInputModule`, `Text`, `Outline`, `CanvasScaler` ScaleWithScreenSize, `GraphicRaycaster`, `Image.Type.Sliced/Filled`, `RawImage.uvRect`, `ScrollRect`, `VerticalLayoutGroup`, `ContentSizeFitter`, `GridLayoutGroup`, `CanvasGroup` | UI probe against `UnityEngine.UI.dll` built from bundled ugui 2.7.0 | All compile with no warnings. `Text` and `StandaloneInputModule` are not obsolete |
| Editor APIs in §17: `NamedBuildTarget` overloads, `UIOrientation.Portrait`, the `allowedAutorotateTo*` properties, `AndroidArchitecture.ARM64`, `(AndroidSdkVersions)26` cast, `colorSpace`, `SetManagedStrippingLevel`, `SaveCurrentModifiedScenesIfUserWantsTo`, `NewScene(EmptyScene, Single/Additive)`, `SetActiveScene`, `SaveScene`, `CloseScene`, `EditorBuildSettingsScene`, `GraphicsSettings.GetGraphicsSettings`, `LoadAllAssetsAtPath`, `SerializedProperty.InsertArrayElementAtIndex`, `BuildPipeline.BuildPlayer(BuildPlayerOptions)`, `report.summary.result`, `EditorApplication.Exit` | Editor probe against `UnityEditor.*Module.dll` | All compile with no warnings |
| `AndroidSdkVersions` starts at 26 in 6000.7 | `UnityEditor.CoreModule.xml` lists `AndroidApiLevel26` … `AndroidApiLevel37` and `AndroidApiLevelAuto` | Correct |
| The setup's serialized property names exist in 6000.7 | `strings` on the 6000.7.1f1 editor binary: `activeInputHandler`, `m_FogStripping`, `m_FogKeepLinear`, `m_InstancingStripping`, `m_AlwaysIncludedShaders` all present | Correct |
| `LegacyRuntime.ttf` is a built-in resource in 6000.7 | `LegacyRuntime` is present in both the editor's and the Android player's `unity default resources` | Correct (the round-2 review left this unverified) |
| `Mobile/VertexLit` is not guaranteed in player builds | Not in `unity default resources`. It lives in built-in extras and is included only when referenced | Matches the §11.1 null-shader handling |
| The asmdef names `UnityEngine.UI`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner` and the precompiled `nunit.framework.dll` | asmdefs and the DLL in the bundled `com.unity.ugui`, `com.unity.test-framework` 1.9.0 and `com.unity.ext.nunit` 2.1.1 | Correct |
| ugui needs `com.unity.modules.uielements` | Bundled `UnityEngine.UI.asmdef` references `UnityEngine.UIElementsModule` | The manifest's module list includes it. Correct |
| Input System is not auto-added to projects | Editor package registry: `com.unity.inputsystem` 6.7.0 has no `isDefault` flag. TextMeshPro is marked deprecated (merged into ugui) | Correct. A hand-written manifest stays free of both (AC-1) |
| `Gamma` colour space is still accepted | `PlayerSettings.colorSpace = ColorSpace.Gamma` compiles clean. No deprecation text in the XML docs | Correct |
| AdMob v11.x is Supported, and the plugin needs Android API 24+ and target API 35+ | Google's deprecation page and Unity quick-start, fetched 2026-12-19 | Correct (v9 status misquoted, finding 9) |
| AdMob API names (`RewardedAd.Load`, `CanShowAd`, `Show` with a reward callback, `OnAdFullScreenContentClosed/Failed(AdError)`, `Destroy`, `MobileAds.Initialize`, `RaiseAdEventsOnUnityMainThread`) and the 1-hour ad expiry | Google's Unity rewarded, interstitial and global-settings pages | Correct |
| The six AdMob test IDs | `ca-app-pub-3940256099942544/5224354917`, `/1033173712`, `/1712485313` and `/4411468910` are on the Unity test-ads page; `~3347511713` and `~1458002511` are on the Android and iOS quick-starts | All present |
| README EDM step | Quick-start: since 11.7.0 the plugin installs `com.unity.external-dependency-manager`, and iOS resolves through Swift Package Manager by default | Consistent with §24 |
| The §20.3 mutable-static grep | Ran P1/P2 with BSD grep 2.6.0 on a sample with fields, an auto-property with a setter, `static readonly`, `const`, expression-bodied members, methods and an extension method | It flags exactly the mutable fields and the settable property (and also `static event`). It ignores readonly, const, methods and `=>` members. Correct |
| Locked worlds cannot start | Every start path goes through `TryStartRun`, which checks `CanStart` (ordinal array scan, null-safe) before any reset. `lastWorld` is sanitized to a playable world | Correct |
| Coins never go negative, and a purchase cannot double-charge | §14.2 order: catalog lookup, then owned check, then `TrySpend`, then grant, then save. `Wallet` is the sole mutator. Price comes from the catalog, not the UI. A repeat tap returns `AlreadyOwned` | Correct |
| Save v0 detection, migration and the backup rule | §13.1 `version` has no initializer and `CreateDefault()` exists; §13.3 `mainValid` and the main → tmp → bak → defaults read order | Correct |
| Ad pacing | §12.4 policy and §3.5 counter updates: first interstitial after run 3, then every 3 runs; resets only when shown; skipped after a rewarded watch | Matches FR-9.5 and AC-13 |
| Ad revive time and audio order | §3.3 `TimeController` with push and pop before callbacks | Correct |
| Revive geometry | Rewind 10 m within `keepBehind` 60 and despawn-behind 10; `RewindHeads` re-arms coins and ramps; clears `[s−2, s+50]`; invulnerability covers the 0.6 × base speed ramp-up | Correct |
| State machine | 13 rows, 12 unique legal pairs, 37 illegal of 49 | Correct |
| Forbidden titles | Reversed-string `grep -rniE` over the working tree (including `.agents/`); no commits exist | No matches. This review refers to them only as "the forbidden titles" |

## Unverified / Wrong Assumptions

| Claim in design | Status |
|---|---|
| A crash leaves the rider state ready for the next crash | **Wrong as written.** `tumbleDoneRaised` is never reset, and the sub-step loop does not stop on a crash (finding 1) |
| `TryStartRun` and `GoHome` fully reset the world | **Wrong as written.** Ground origin, scenery, rider tumble, blink and trail, camera, spray and `xOffset` are not reset (finding 2) |
| A chunk can be meshed from its own 40 samples | **Wrong.** The last row needs sample +40, and the fwd fallback opens seams (finding 3) |
| `Shader.Find` succeeds when `AutoRun` first fires on a fresh project | Unverified, and the retry condition does not cover a failure (finding 4) |
| No compiler is available, and the editor folder is empty | **Outdated.** 6000.7.1f1, with Android and iOS support, was installed at 16:46–16:50, and its bundled mono `csc` compiles against the 6000.7 assemblies (finding 5) |
| The batch-mode steps in §20.3 can run here | Unlikely for now: no Unity license file exists. The design's fallback applies, and finding 5 adds a compile gate that needs no license |
| "v9 is no longer listed" on Google's deprecation page | **Wrong.** v9 is listed as Deprecated (finding 9) |
| The BiRP deprecation notice is logged to the Console | Unverified. Only the Input Manager notice text was found in the editor binary (finding 14) |
| The default `activeInputHandler` for a project with no `ProjectSettings.asset` in 6000.7 | Unverified. Setup step 7 and the restart prompt cover either default |
| `JsonUtility.FromJson` runs field initializers for missing fields | Not testable without running the editor. It is long-standing Unity behaviour, and `SaveSerializerTests` (`{}` is v0, missing settings read as true) will catch a change |
| The untitled scene's `name` is `""` during Play | Not testable without running the editor. It is standard Unity behaviour. The §20.2 untitled-scene check covers it |
| The v11 plugin ships auto-referenced precompiled DLLs rather than an asmdef | Unverified. The §25 contingency (add the asmdef name to `references`) covers it |
