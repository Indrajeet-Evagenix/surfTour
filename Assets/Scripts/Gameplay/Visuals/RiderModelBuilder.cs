using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Adventurer with goggles and a backpack, combined into one static mesh (design 11.2, 19).</summary>
    public static class RiderModelBuilder
    {
        public const float NeckHeight = 1.62f;
        public const float FeetHeight = 0.08f;

        public static Mesh Build(MeshBuilder b, RiderDef d)
        {
            b.Clear();
            float f = FeetHeight;
            var I = Matrix4x4.identity;
            // legs (sandboard stance: feet along the board)
            b.AddBox(new Vector3(0.0f, f + 0.38f, 0.26f), new Vector3(0.2f, 0.76f, 0.22f), d.pants, MeshBuilder.TRS(Vector3.zero, new Vector3(-8, 0, 0), Vector3.one));
            b.AddBox(new Vector3(0.0f, f + 0.38f, -0.26f), new Vector3(0.2f, 0.76f, 0.22f), d.pants, MeshBuilder.TRS(Vector3.zero, new Vector3(8, 0, 0), Vector3.one));
            b.AddBox(new Vector3(0.0f, f + 0.05f, 0.3f), new Vector3(0.22f, 0.1f, 0.32f), DesertPalette.Hex(0x4A3020), I);  // boots
            b.AddBox(new Vector3(0.0f, f + 0.05f, -0.3f), new Vector3(0.22f, 0.1f, 0.32f), DesertPalette.Hex(0x4A3020), I);
            // pelvis + belt
            b.AddBox(new Vector3(0, f + 0.84f, 0), new Vector3(0.42f, 0.22f, 0.32f), d.pants, I);
            b.AddBox(new Vector3(0, f + 0.96f, 0), new Vector3(0.44f, 0.06f, 0.34f), d.trim, I);
            // torso
            b.AddFrustum(0.2f, 0.27f, 0.6f, 8, d.outfit, MeshBuilder.TRS(new Vector3(0, f + 0.95f, 0), Vector3.zero, new Vector3(1f, 1f, 0.75f)));
            // backpack
            b.AddBox(new Vector3(0, f + 1.25f, -0.25f), new Vector3(0.34f, 0.4f, 0.16f), d.trim, I);
            // arms out for balance
            b.AddBox(new Vector3(0.45f, 0, 0), new Vector3(0.6f, 0.14f, 0.14f), d.outfit, MeshBuilder.TRS(new Vector3(0.1f, f + 1.45f, 0), new Vector3(0, 0, -25), Vector3.one));
            b.AddBox(new Vector3(-0.45f, 0, 0), new Vector3(0.6f, 0.14f, 0.14f), d.outfit, MeshBuilder.TRS(new Vector3(-0.1f, f + 1.45f, 0), new Vector3(0, 0, 25), Vector3.one));
            b.AddSphere(0.08f, 3, 6, d.skin, MeshBuilder.T(new Vector3(0.86f, f + 1.2f, 0)));
            b.AddSphere(0.08f, 3, 6, d.skin, MeshBuilder.T(new Vector3(-0.86f, f + 1.2f, 0)));
            // neck + head
            b.AddCylinder(0.08f, 0.12f, 6, d.skin, MeshBuilder.T(new Vector3(0, f + 1.55f, 0)));
            b.AddSphere(0.2f, 4, 8, d.skin, MeshBuilder.T(new Vector3(0, f + 1.82f, 0)));
            // goggles
            b.AddBox(new Vector3(0, f + 1.86f, 0), new Vector3(0.42f, 0.08f, 0.42f), DesertPalette.Hex(0x2A2A2A), I);
            b.AddCylinder(0.07f, 0.04f, 8, d.lens, MeshBuilder.TRS(new Vector3(0.08f, f + 1.86f, 0.2f), new Vector3(90, 0, 0), Vector3.one));
            b.AddCylinder(0.07f, 0.04f, 8, d.lens, MeshBuilder.TRS(new Vector3(-0.08f, f + 1.86f, 0.2f), new Vector3(90, 0, 0), Vector3.one));
            // hat
            b.AddCylinder(0.34f, 0.04f, 10, d.trim, MeshBuilder.T(new Vector3(0, f + 1.96f, 0)));
            b.AddFrustum(0.2f, 0.17f, 0.16f, 8, d.trim, MeshBuilder.T(new Vector3(0, f + 1.99f, 0)));
            return b.ToMesh("Rider_" + d.id);
        }
    }
}
