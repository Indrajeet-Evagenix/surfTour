using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Flattened rounded sandboard (design 11.2). Length along local Z, top at y = 0.08.</summary>
    public static class BoardModelBuilder
    {
        public static Mesh Build(MeshBuilder b, BoardDef d)
        {
            b.Clear();
            float w = d.width, l = d.length;
            b.AddBox(new Vector3(0, 0.04f, 0), new Vector3(w, 0.08f, l - w), d.deck, Matrix4x4.identity);
            b.AddCylinder(w * 0.5f, 0.08f, 10, d.deck, MeshBuilder.T(new Vector3(0, 0, (l - w) * 0.5f)));
            b.AddCylinder(w * 0.5f, 0.08f, 10, d.deck, MeshBuilder.T(new Vector3(0, 0, -(l - w) * 0.5f)));
            b.AddBox(new Vector3(0, 0.09f, 0), new Vector3(w * 0.25f, 0.02f, l * 0.8f), d.stripe, Matrix4x4.identity);
            return b.ToMesh("Board_" + d.id);
        }
    }
}
