using SurfTour.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurfTour.UI
{
    public enum MenuSub { Main, Worlds, Shop, Settings }

    /// <summary>Builds the EventSystem, canvas and every screen; the only UI Update (design 15.1).</summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public UIAnim Anim { get; } = new UIAnim();
        public Toast Toast { get; private set; }
        public UIFactory Factory { get; private set; }

        public MainMenuScreen MainMenu { get; private set; }
        public WorldSelectScreen Worlds { get; private set; }
        public ShopScreen Shop { get; private set; }
        public SettingsScreen Settings { get; private set; }
        public HudScreen Hud { get; private set; }
        public PauseScreen Pause { get; private set; }
        public ReviveScreen Revive { get; private set; }
        public GameOverScreen GameOver { get; private set; }

        ScreenBase[] all;
        ScreenBase[] backOrder;
        SafeAreaFitter safeArea;
        GameContext ctx;

        public void Build(GameContext context)
        {
            ctx = context;
            ctx.uiRoot = this;
            Factory = new UIFactory(ctx.textures, ctx.audio);
            ctx.ui = Factory;

            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var canvasGo = new GameObject("UICanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var fullBleed = UIFactory.Rect("FullBleed", canvasGo.transform);
            UIFactory.Stretch(fullBleed);
            var safe = UIFactory.Rect("SafeArea", canvasGo.transform);
            UIFactory.Stretch(safe);
            safeArea = safe.gameObject.AddComponent<SafeAreaFitter>();
            safeArea.Tick();

            MainMenu = Make<MainMenuScreen>("MainMenu", safe, fullBleed);
            Worlds = Make<WorldSelectScreen>("WorldSelect", safe, fullBleed);
            Shop = Make<ShopScreen>("Shop", safe, fullBleed);
            Settings = Make<SettingsScreen>("Settings", safe, fullBleed);
            Hud = Make<HudScreen>("Hud", safe, fullBleed);
            Pause = Make<PauseScreen>("Pause", safe, fullBleed);
            Revive = Make<ReviveScreen>("Revive", safe, fullBleed);
            GameOver = Make<GameOverScreen>("GameOver", safe, fullBleed);

            var toastRt = UIFactory.Rect("Toast", safe);
            Toast = toastRt.gameObject.AddComponent<Toast>();
            Toast.Build(Factory);

            all = new ScreenBase[] { MainMenu, Worlds, Shop, Settings, Hud, Pause, Revive, GameOver };
            backOrder = new ScreenBase[] { GameOver, Revive, Pause, Settings, Shop, Worlds, MainMenu, Hud };
        }

        T Make<T>(string name, Transform safe, Transform fullBleed) where T : ScreenBase
        {
            var rt = UIFactory.Rect(name, safe);
            var s = rt.gameObject.AddComponent<T>();
            s.Build(ctx, Factory, fullBleed);
            return s;
        }

        public void HideAll() { for (int i = 0; i < all.Length; i++) all[i].Hide(); }

        public void ShowForState(GameState s)
        {
            switch (s)
            {
                case GameState.Menu: ShowMenuSub(MenuSub.Main); break;
                case GameState.Playing: Only(Hud); break;
                case GameState.Paused: Only(Pause); break;
                case GameState.Crashed: Only(Hud); break;
                case GameState.ReviveOffer: Only(Revive); break;
                case GameState.GameOver: Only(GameOver); break;
                default: HideAll(); break;
            }
        }

        void Only(ScreenBase target)
        {
            for (int i = 0; i < all.Length; i++) if (all[i] != target) all[i].Hide();
            target.Show();
        }

        public void ShowMenuSub(MenuSub sub)
        {
            switch (sub)
            {
                case MenuSub.Main: Only(MainMenu); break;
                case MenuSub.Worlds: Only(Worlds); break;
                case MenuSub.Shop: Only(Shop); break;
                case MenuSub.Settings: Only(Settings); break;
            }
        }

        public void ShowToast(string msg) { Toast.Show(msg); }

        bool AnyAwaiting()
        {
            for (int i = 0; i < all.Length; i++) if (all[i].AwaitingCallback) return true;
            return false;
        }

        void Update()
        {
            if (all == null) return;
            float udt = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape) && !(ctx.ads != null && ctx.ads.IsShowing) && !AnyAwaiting())
            {
                for (int i = 0; i < backOrder.Length; i++)
                {
                    if (!backOrder[i].IsVisible) continue;
                    backOrder[i].OnBack();
                    break;
                }
            }
            safeArea.Tick();
            Anim.Tick(udt);
            Toast.Tick(udt);
            for (int i = 0; i < all.Length; i++) if (all[i].IsVisible) all[i].Tick(udt);
        }
    }
}
