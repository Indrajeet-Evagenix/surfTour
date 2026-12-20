using System;
using SurfTour.Ads;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Gameplay.Visuals;
using SurfTour.Save;
using SurfTour.Shop;
using SurfTour.Track;
using SurfTour.UI;
using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>Composition root: owns every service, the state machine and the frame order (design 2, 3, 19).</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        GameContext ctx;
        GameTuning tuning;
        GameStateMachine fsm;
        TimeController time;
        SaveManager save;
        Wallet wallet;
        ShopService shop;
        IAdService ads;
        AudioManager audioMgr;
        MaterialLibrary materials;
        VisualFactory visuals;
        ProceduralTextures textures;
        WorldShift worldShift;
        DifficultyCurve diff;
        ScoreKeeper scoreKeeper;
        ReviveService revive;
        InputRouter input;
        TrackManager track;
        SpawnManager spawn;
        SceneryManager scenery;
        EnvironmentBuilder environment;
        SandSprayFx spray;
        CameraRig cameraRig;
        RiderController rider;
        RiderView riderView;
        UIRoot uiRoot;
        RunSession session;
        Vector3 lastRiderWorldPos;
        readonly System.Random fxRng = new System.Random(4242);
        bool built;

        public GameState State => fsm != null ? fsm.State : GameState.Boot;
        public RunSession Session => session;
        public GameContext Context => ctx;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 70f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;

            var loaded = Resources.Load<GameTuning>("Config/GameTuning");
            if (loaded != null) tuning = Instantiate(loaded);
            else { GameLog.Info("Tuning asset missing; using code defaults"); tuning = GameTuning.CreateDefault(); }
            tuning.Sanitize();

            time = new TimeController();
            save = new SaveManager(new SaveStore(new FileSaveStorage()));
            save.Load();
            wallet = new Wallet(save);
            shop = new ShopService(save, wallet);
            fsm = new GameStateMachine();
            worldShift = new WorldShift(tuning.track.shiftThreshold);
            diff = new DifficultyCurve(tuning.difficulty);
            scoreKeeper = new ScoreKeeper(tuning.score);
            revive = new ReviveService(tuning.revive);
            input = new InputRouter(tuning.input);

            audioMgr = gameObject.AddComponent<AudioManager>();
            audioMgr.Init(save.Data.settings.sound, save.Data.settings.music);

            materials = new MaterialLibrary();
            var templates = new GameObject("Templates").transform;
            templates.SetParent(transform, false);
            visuals = new VisualFactory(materials, templates);
            textures = new ProceduralTextures();

            ads = AdServiceFactory.Create(gameObject, tuning.ads, time);

            ctx = new GameContext
            {
                tuning = tuning, save = save, wallet = wallet, shop = shop, ads = ads, audio = audioMgr, controller = this,
                materials = materials, visuals = visuals, textures = textures, worldShift = worldShift, time = time,
                revive = revive, root = transform,
            };

            BuildWorld();
            BuildUi();

            fsm.Changed += OnStateChanged;
            shop.EquipChanged += _ => ApplyLook();

            ads.Initialize();
            ResetWorld(NewSeed(), false);
            built = true;
            fsm.TryTransition(GameState.Menu);
        }

        void BuildWorld()
        {
            var trackGo = new GameObject("Track");
            trackGo.transform.SetParent(transform, false);
            track = trackGo.AddComponent<TrackManager>();
            var sandMat = materials.CreateTextured(materials.Lit, textures.Sand());
            track.Init(tuning, diff, sandMat != null ? sandMat : materials.Lit);

            var envGo = new GameObject("Environment");
            envGo.transform.SetParent(transform, false);
            environment = envGo.AddComponent<EnvironmentBuilder>();
            environment.Init(tuning, materials, textures, track.Generator);

            var spawnGo = new GameObject("Spawned");
            spawnGo.transform.SetParent(transform, false);
            spawn = spawnGo.AddComponent<SpawnManager>();
            spawn.Init(tuning, diff, visuals, track.Path);

            var sceneryGo = new GameObject("Scenery");
            sceneryGo.transform.SetParent(transform, false);
            scenery = sceneryGo.AddComponent<SceneryManager>();
            scenery.Init(tuning, visuals, track);

            track.ChunkGenerated += spawn.OnChunkGenerated;
            track.ChunkGenerated += scenery.OnChunkGenerated;

            var riderGo = new GameObject("Rider");
            riderGo.transform.SetParent(transform, false);
            riderView = riderGo.AddComponent<RiderView>();
            riderView.Init(visuals, materials, textures);

            var sprayGo = new GameObject("SandSpray");
            sprayGo.transform.SetParent(transform, false);
            spray = sprayGo.AddComponent<SandSprayFx>();
            spray.Init(materials, textures);

            var camGo = new GameObject("MainCamera");
            camGo.transform.SetParent(transform, false);
            cameraRig = camGo.AddComponent<CameraRig>();
            cameraRig.Init(tuning);

            rider = new RiderController(tuning, diff, track.Path, spawn, scoreKeeper);
            rider.Crashed += OnCrash;
            rider.TumbleDone += OnTumbleDone;
            rider.Jumped += () => audioMgr.Play(Sfx.Jump);
            rider.Launched += () => audioMgr.Play(Sfx.Whoosh);
            rider.Landed += OnPlainLanding;
            rider.FlipLanded += OnFlipLanded;
            rider.CoinCollected += () => audioMgr.PlayCoin();

            // Floating-origin listeners, in the documented order.
            worldShift.Add(track);
            worldShift.Add(spawn);
            worldShift.Add(scenery);
            worldShift.Add(cameraRig);
            worldShift.Add(spray);
            worldShift.Add(riderView);

            ApplyLook();
        }

        void BuildUi()
        {
            var uiGo = new GameObject("UI");
            uiGo.transform.SetParent(transform, false);
            uiRoot = uiGo.AddComponent<UIRoot>();
            uiRoot.Build(ctx);
        }

        void ApplyLook()
        {
            var r = ShopCatalog.FindRider(save.Data.equippedRider) ?? ShopCatalog.FindRider(ShopCatalog.DefaultRider);
            var b = ShopCatalog.FindBoard(save.Data.equippedBoard) ?? ShopCatalog.FindBoard(ShopCatalog.DefaultBoard);
            riderView.SetLook(r, b);
        }

        int NewSeed() => Environment.TickCount ^ (save.Data.stats.totalRuns * 7919);

        /// <summary>The single world reset for Boot, Home and run start (design 28 finding 2).</summary>
        void ResetWorld(int seed, bool forRun)
        {
            spawn.ResetForRun(seed, RunSession.RunStartS, forRun);
            scenery.ResetForRun(seed, RunSession.RunStartS);
            track.ResetForRun(seed, RunSession.RunStartS);
            rider.ResetForRun(forRun ? session : null, RunSession.RunStartS);
            riderView.ResetView();
            spray.Clear();
            scoreKeeper.Reset();
            lastRiderWorldPos = riderView.Apply(rider.State, track.Path, tuning.track.pipeRadius, 0f, Time.unscaledTime);
            cameraRig.Snap(rider.State, track.Path, lastRiderWorldPos);
            environment.Follow(cameraRig.transform.position);
        }

        // ---------------------------------------------------------------- run entry points

        public bool TryStartRun(string worldId)
        {
            if (!WorldCatalog.CanStart(worldId)) { GameLog.Warn("Refused to start locked world '" + worldId + "'"); return false; }
            var st = fsm.State;
            if (st != GameState.Menu && st != GameState.Paused && st != GameState.GameOver)
            {
                GameLog.Warn("TryStartRun ignored in state " + st);
                return false;
            }
            if (session != null && !session.Ended) EndRun(EndReason.Abandoned);
            session = new RunSession(worldId, NewSeed());
            ResetWorld(session.seed, true);
            save.Data.lastWorld = worldId;
            uiRoot.Hud.OnRunStarted(save.Data.firstRunHintsShown < 3);
            return fsm.TryTransition(GameState.Playing);
        }

        public void RestartRun() { if (session != null) TryStartRun(session.worldId); }
        public void RetryRun() { if (session != null) TryStartRun(session.worldId); }

        public void PauseRun()
        {
            if (fsm.State != GameState.Playing) return;
            save.SaveNow();
            fsm.TryTransition(GameState.Paused);
        }

        public void ResumeRun()
        {
            if (fsm.State != GameState.Paused) return;
            fsm.TryTransition(GameState.Playing);
        }

        public void GoHome()
        {
            var st = fsm.State;
            if (st != GameState.Paused && st != GameState.GameOver) return;
            if (st == GameState.Paused && session != null && !session.Ended) EndRun(EndReason.Abandoned);
            ResetWorld(NewSeed(), false);
            fsm.TryTransition(GameState.Menu);
        }

        void OnCrash()
        {
            if (fsm.State != GameState.Playing) return;
            riderView.BeginTumble(fxRng);
            cameraRig.Shake();
            Haptics.Crash(save.Data.settings.haptics);
            audioMgr.Play(Sfx.Crash);
            fsm.TryTransition(GameState.Crashed);
        }

        void OnTumbleDone()
        {
            if (fsm.State != GameState.Crashed) return;
            if (revive.HasAnyOffer(session, wallet, ads)) fsm.TryTransition(GameState.ReviveOffer);
            else FinishRun();
        }

        public void FinishRun()
        {
            var st = fsm.State;
            if (st != GameState.Crashed && st != GameState.ReviveOffer) return;
            EndRun(EndReason.GameOver);
            fsm.TryTransition(GameState.GameOver);
        }

        public void ApplyRevive()
        {
            if (fsm.State != GameState.ReviveOffer || session == null || session.Ended) return;
            revive.Apply(ref rider.State, session, rider.BaseSpeedNow, out float from, out float to);
            spawn.ClearObstacles(from, to);
            spawn.RewindHeads(rider.State.s);
            scoreKeeper.ResetCombo();
            riderView.EndTumble();
            audioMgr.Play(Sfx.Revive);
            if (fsm.TryTransition(GameState.Playing)) uiRoot.Hud.ShowGo();
        }

        void EndRun(EndReason reason)
        {
            if (session == null || session.Ended) return;
            session.Ended = true;
            var d = save.Data;
            if (session.coinsThisRun > 0) wallet.Add(session.coinsThisRun);
            int total = scoreKeeper.Total;
            session.finalScore = total;
            session.previousBest = d.bestScore;
            session.isNewBest = total > session.previousBest;
            if (session.isNewBest) d.bestScore = total;
            int dist = Mathf.FloorToInt(session.MaxDistance);
            if (dist > d.bestDistance) d.bestDistance = dist;
            d.stats.totalRuns = Wallet.SatAdd(d.stats.totalRuns, 1);
            d.stats.totalFlips = Wallet.SatAdd(d.stats.totalFlips, session.flipsThisRun);
            d.stats.totalCoinsEarned = Wallet.SatAdd(d.stats.totalCoinsEarned, session.coinsThisRun);
            d.ads.lifetimeRuns = Wallet.SatAdd(d.ads.lifetimeRuns, 1);
            d.ads.runsSinceInterstitial = Wallet.SatAdd(d.ads.runsSinceInterstitial, 1);
            if (d.firstRunHintsShown < 3) d.firstRunHintsShown++;
            save.MarkDirty();
            save.SaveNow();
            GameLog.Verbose("Run ended (" + reason + ") score " + total);
        }

        void OnStateChanged(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.Menu: time.SetStateScale(1f); Screen.sleepTimeout = SleepTimeout.SystemSetting; break;
                case GameState.Playing: time.SetStateScale(1f); Screen.sleepTimeout = SleepTimeout.NeverSleep; input.ResetForPlay(); break;
                case GameState.Paused: time.SetStateScale(0f); Screen.sleepTimeout = SleepTimeout.SystemSetting; break;
                case GameState.Crashed: time.SetStateScale(1f); Screen.sleepTimeout = SleepTimeout.NeverSleep; break;
                case GameState.ReviveOffer: time.SetStateScale(0f); Screen.sleepTimeout = SleepTimeout.NeverSleep; break;
                case GameState.GameOver: time.SetStateScale(0f); Screen.sleepTimeout = SleepTimeout.SystemSetting; break;
            }
            riderView.MenuIdle = to == GameState.Menu;
            uiRoot.ShowForState(to);
        }

        // ---------------------------------------------------------------- landing feedback

        void OnPlainLanding()
        {
            audioMgr.Play(Sfx.Land);
        }

        void OnFlipLanded(LandingResult r)
        {
            audioMgr.Play(r.perfect ? Sfx.Perfect : Sfx.Flip);
            cameraRig.LandingKick();
            track.Path.GetFrame(rider.State.s, out TrackFrame f);
            Vector3 n = CrossSection.Normal(f, rider.State.theta);
            spray.Burst(riderView.BoardWorldPos, f.fwd, n, f.right);
            string line2 = r.perfect ? ScoreKeeper.PerfectText : ScoreKeeper.ComboLabel(scoreKeeper.Chain);
            uiRoot.Hud.Combo.Show(ScoreKeeper.FlipLabel(r.flips), line2);
        }

        // ---------------------------------------------------------------- frame order

        void Update()
        {
            if (!built) return;
            var tp = TickPolicy.For(fsm.State);
            float dt = Time.deltaTime;

            var ri = input.Poll(tp.feedGestures);
            switch (tp.rider)
            {
                case RiderTick.Physics: rider.Tick(ri, dt, Time.time); break;
                case RiderTick.Tumble: rider.TickTumble(dt); break;
                case RiderTick.Idle: rider.IdlePose(); break;
            }

            if (tp.trackGenerate)
            {
                track.Tick(rider.State.s);
                scenery.Tick(rider.State.s, lastRiderWorldPos);
            }
            spawn.Tick(tp.spawn, rider.State.s, dt);

            if (fsm.State == GameState.Playing && rider.State.grounded && dt > 0f)
            {
                track.Path.GetFrame(rider.State.s, out TrackFrame f);
                Vector3 n = CrossSection.Normal(f, rider.State.theta);
                spray.Trail(riderView.BoardWorldPos, f.fwd, n, f.right, rider.State.speed, dt);
            }
        }

        void LateUpdate()
        {
            if (!built) return;
            worldShift.Check(lastRiderWorldPos);
            var tp = TickPolicy.For(fsm.State);
            float dt = Time.deltaTime;
            lastRiderWorldPos = riderView.Apply(rider.State, track.Path, tuning.track.pipeRadius, dt, Time.unscaledTime);
            cameraRig.Tick(tp.camera, rider.State, track.Path, lastRiderWorldPos, dt, Time.unscaledTime);
            environment.Follow(cameraRig.transform.position);
            int coins = session != null ? session.coinsThisRun : 0;
            int dist = session != null ? Mathf.FloorToInt(session.MaxDistance) : 0;
            float boost01 = tuning.rider.boostMax > 0f ? rider.State.boost / tuning.rider.boostMax : 0f;
            uiRoot.Hud.Refresh(scoreKeeper.Total, dist, coins, rider.State.speed, boost01, scoreKeeper.Chain, Time.unscaledDeltaTime);
        }

        void OnApplicationPause(bool paused)
        {
            if (!built) return;
            if (paused) { PauseRun(); save.SaveNow(); }
        }

        void OnApplicationQuit()
        {
            if (built) save.SaveNow();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (!built) return;
            time.SetStateScale(1f);
            while (time.EffectiveScale == 0f && time.AudioPaused) time.PopAdPause();
            materials.Dispose();
            visuals.Dispose();
            textures.Dispose();
            if (tuning != null) Destroy(tuning);
        }
    }
}
