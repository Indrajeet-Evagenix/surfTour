using UnityEngine;
using UnityEngine.Rendering;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Shared unlit material configuration used by editor setup and runtime (design 11.1).</summary>
    public static class MaterialSetup
    {
        public const string LitShader = "SurfTour/VertexColorLit";
        public const string UnlitShader = "SurfTour/UnlitVertexColor";

        public static void ConfigureUnlit(Material m, bool alpha)
        {
            m.SetFloat("_SrcBlend", (float)(alpha ? BlendMode.SrcAlpha : BlendMode.One));
            m.SetFloat("_DstBlend", (float)(alpha ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)(alpha ? CullMode.Off : CullMode.Front));
            m.renderQueue = alpha ? 3000 : 1000;
            m.color = Color.white;
        }
    }
}
