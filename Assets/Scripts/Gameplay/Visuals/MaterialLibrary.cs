using System.Collections.Generic;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Loads or creates the three shared materials (design 11.1). Instance owned by GameController.</summary>
    public sealed class MaterialLibrary
    {
        public Material Lit { get; private set; }
        public Material UnlitAlpha { get; private set; }
        public Material UnlitOpaque { get; private set; }

        readonly List<Material> owned = new List<Material>(8);

        public MaterialLibrary()
        {
            Lit = LoadOrCreate("VertexColorLit", MaterialSetup.LitShader, false, false);
            UnlitAlpha = LoadOrCreate("UnlitAlpha", MaterialSetup.UnlitShader, true, true);
            UnlitOpaque = LoadOrCreate("UnlitOpaque", MaterialSetup.UnlitShader, true, false);
        }

        Material LoadOrCreate(string name, string shaderName, bool unlit, bool alpha)
        {
            var m = Resources.Load<Material>("Materials/" + name);
            if (m != null) return m;
            var sh = Shader.Find(shaderName);
            if (sh == null && !unlit) sh = Shader.Find("Mobile/VertexLit");
            if (sh == null)
            {
                GameLog.Error("Shader for " + name + " missing; visuals degraded");
                return null;
            }
            m = new Material(sh) { name = name };
            if (unlit) MaterialSetup.ConfigureUnlit(m, alpha);
            else m.enableInstancing = true;
            owned.Add(m);
            return m;
        }

        /// <summary>A separate textured instance of a base material (never the shared one).</summary>
        public Material CreateTextured(Material baseMat, Texture2D tex, int renderQueue = -1)
        {
            if (baseMat == null) return null;
            var m = new Material(baseMat) { mainTexture = tex };
            if (renderQueue >= 0) m.renderQueue = renderQueue;
            owned.Add(m);
            return m;
        }

        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++) if (owned[i] != null) Object.Destroy(owned[i]);
            owned.Clear();
        }
    }
}
