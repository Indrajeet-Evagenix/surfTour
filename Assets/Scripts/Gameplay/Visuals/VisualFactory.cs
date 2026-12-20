using System.Collections.Generic;
using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>
    /// Pool templates: Resources/Art/Sand/{key} prefab first, procedural mesh second (design 11.2).
    /// Instance owned by GameController; caches die with it.
    /// </summary>
    public sealed class VisualFactory
    {
        public const string Cactus = "Cactus", StoneBlock = "StoneBlock", Pillar = "Pillar", RampSmall = "RampSmall", RampBig = "RampBig",
            Coin = "Coin", Palm = "Palm", Column = "Column", Arch = "Arch", Dune = "Dune", Pyramid = "Pyramid", Sphinx = "Sphinx",
            Oasis = "Oasis", RuinArches = "RuinArches";

        readonly MaterialLibrary mats;
        readonly Transform templateRoot;
        readonly MeshBuilder builder = new MeshBuilder();
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(32);
        readonly List<Object> owned = new List<Object>(32);

        public VisualFactory(MaterialLibrary mats, Transform templateRoot)
        {
            this.mats = mats; this.templateRoot = templateRoot;
        }

        public MeshBuilder Builder => builder;

        Mesh BuildMesh(string key)
        {
            if (meshes.TryGetValue(key, out var m)) return m;
            switch (key)
            {
                case Cactus: m = ObstacleModels.Cactus(builder); break;
                case StoneBlock: m = ObstacleModels.StoneBlock(builder); break;
                case Pillar: m = ObstacleModels.Pillar(builder); break;
                case RampSmall: m = ObstacleModels.Ramp(builder, false); break;
                case RampBig: m = ObstacleModels.Ramp(builder, true); break;
                case Coin: m = ObstacleModels.Coin(builder); break;
                case Palm: m = SceneryModels.Palm(builder); break;
                case Column: m = SceneryModels.Column(builder); break;
                case Arch: m = SceneryModels.Arch(builder, false); break;
                case Dune: m = SceneryModels.Dune(builder); break;
                case Pyramid: m = SceneryModels.PyramidGroup(builder); break;
                case Sphinx: m = SceneryModels.Sphinx(builder); break;
                case Oasis: m = SceneryModels.Oasis(builder); break;
                case RuinArches: m = SceneryModels.RuinArches(builder); break;
                default: m = ObstacleModels.StoneBlock(builder); break;
            }
            meshes[key] = m;
            owned.Add(m);
            return m;
        }

        /// <summary>Returns an inactive template GameObject for the key.</summary>
        public GameObject CreateTemplate(string key)
        {
            var art = Resources.Load<GameObject>("Art/Sand/" + key);
            if (art != null)
            {
                if (art.GetComponentInChildren<Renderer>(true) != null)
                {
                    var inst = Object.Instantiate(art, templateRoot, false);
                    inst.name = key + "_Template";
                    inst.SetActive(false);
                    return inst;
                }
                GameLog.Warn("Art override " + key + " has no Renderer; using procedural model");
            }
            var go = new GameObject(key + "_Template");
            go.transform.SetParent(templateRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = BuildMesh(key);
            var mr = go.AddComponent<MeshRenderer>();
            bool far = key == Pyramid || key == Sphinx || key == RuinArches || key == Oasis;
            mr.shadowCastingMode = far ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = !far;
            if (mats.Lit != null) mr.sharedMaterial = mats.Lit;
            go.SetActive(false);
            return go;
        }

        public Mesh RiderMesh(RiderDef d)
        {
            string key = "rider:" + d.id;
            if (meshes.TryGetValue(key, out var m)) return m;
            m = RiderModelBuilder.Build(builder, d);
            meshes[key] = m; owned.Add(m);
            return m;
        }

        public Mesh BoardMesh(BoardDef d)
        {
            string key = "board:" + d.id;
            if (meshes.TryGetValue(key, out var m)) return m;
            m = BoardModelBuilder.Build(builder, d);
            meshes[key] = m; owned.Add(m);
            return m;
        }

        public Mesh KeyMesh(string key) => BuildMesh(key);

        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) Object.Destroy(owned[i]);
            owned.Clear(); meshes.Clear();
        }
    }
}
