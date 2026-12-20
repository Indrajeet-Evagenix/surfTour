using SurfTour.Ads;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Gameplay.Visuals;
using SurfTour.Save;
using SurfTour.Shop;
using SurfTour.UI;
using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>Plain container that hands references to screens and views (design 2).</summary>
    public sealed class GameContext
    {
        public GameTuning tuning;
        public SaveManager save;
        public Wallet wallet;
        public ShopService shop;
        public IAdService ads;
        public AudioManager audio;
        public GameController controller;
        public MaterialLibrary materials;
        public VisualFactory visuals;
        public ProceduralTextures textures;
        public WorldShift worldShift;
        public TimeController time;
        public ReviveService revive;
        public UIFactory ui;
        public UIRoot uiRoot;
        public Transform root;
    }
}
