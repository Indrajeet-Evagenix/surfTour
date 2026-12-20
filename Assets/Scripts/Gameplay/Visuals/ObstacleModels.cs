using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Procedural obstacle, ramp and coin meshes (design 6.1). Local +Z = track forward, +Y = surface normal.</summary>
    public static class ObstacleModels
    {
        public static Mesh Cactus(MeshBuilder b)
        {
            b.Clear();
            var g = DesertPalette.CactusGreen; var dk = DesertPalette.CactusDark;
            b.AddCylinder(0.35f, 2.2f, 8, g, Matrix4x4.identity);
            b.AddSphere(0.35f, 3, 8, g, MeshBuilder.T(new Vector3(0, 2.2f, 0)));
            // right arm
            b.AddCylinder(0.2f, 0.55f, 6, dk, MeshBuilder.TRS(new Vector3(0.2f, 1.1f, 0), new Vector3(0, 0, -90), Vector3.one));
            b.AddCylinder(0.2f, 0.7f, 6, g, MeshBuilder.T(new Vector3(0.72f, 1.0f, 0)));
            b.AddSphere(0.2f, 3, 6, g, MeshBuilder.T(new Vector3(0.72f, 1.7f, 0)));
            // left arm
            b.AddCylinder(0.18f, 0.5f, 6, dk, MeshBuilder.TRS(new Vector3(-0.2f, 1.45f, 0), new Vector3(0, 0, 90), Vector3.one));
            b.AddCylinder(0.18f, 0.55f, 6, g, MeshBuilder.T(new Vector3(-0.66f, 1.35f, 0)));
            b.AddSphere(0.18f, 3, 6, g, MeshBuilder.T(new Vector3(-0.66f, 1.9f, 0)));
            return b.ToMesh("Cactus");
        }

        public static Mesh StoneBlock(MeshBuilder b)
        {
            b.Clear();
            b.AddBox(new Vector3(0, 0.5f, 0), new Vector3(2.0f, 1.0f, 1.6f), DesertPalette.Stone, Matrix4x4.identity);
            b.AddBox(new Vector3(0, 0.55f, -0.81f), new Vector3(1.7f, 0.22f, 0.04f), DesertPalette.Hieroglyph, Matrix4x4.identity);
            b.AddBox(new Vector3(0.7f, 1.0f, 0.3f), new Vector3(0.5f, 0.12f, 0.6f), DesertPalette.StoneDark, Matrix4x4.identity);
            return b.ToMesh("StoneBlock");
        }

        public static Mesh Pillar(MeshBuilder b)
        {
            b.Clear();
            b.AddBox(new Vector3(0, 0.15f, 0), new Vector3(1.8f, 0.3f, 1.8f), DesertPalette.StoneDark, Matrix4x4.identity);
            b.AddCylinder(0.7f, 2.7f, 10, DesertPalette.Stone, MeshBuilder.T(new Vector3(0, 0.3f, 0)));
            b.AddFrustum(0.7f, 0.35f, 0.4f, 5, DesertPalette.Stone, MeshBuilder.TRS(new Vector3(0.1f, 3.0f, 0), new Vector3(8, 20, 12), Vector3.one));
            return b.ToMesh("Pillar");
        }

        public static Mesh Ramp(MeshBuilder b, bool big)
        {
            b.Clear();
            float h = big ? 1.8f : 1.2f;
            b.AddWedge(3.6f, h, 6f, big ? DesertPalette.RampBig : DesertPalette.RampSand, Matrix4x4.identity);
            b.AddBox(new Vector3(0, h + 0.03f, 2.95f), new Vector3(3.6f, 0.08f, 0.12f), DesertPalette.SandstoneSeam, Matrix4x4.identity);
            return b.ToMesh(big ? "RampBig" : "RampSmall");
        }

        /// <summary>Golden scarab, about 0.8 m, centred on its origin.</summary>
        public static Mesh Coin(MeshBuilder b)
        {
            b.Clear();
            var gold = DesertPalette.Gold; var dk = DesertPalette.GoldDark;
            b.AddSphere(0.36f, 4, 8, gold, MeshBuilder.TRS(Vector3.zero, Vector3.zero, new Vector3(1f, 0.55f, 1.25f)));
            b.AddSphere(0.16f, 3, 6, dk, MeshBuilder.T(new Vector3(0, 0.02f, 0.48f)));
            b.AddBox(new Vector3(0, 0.2f, 0), new Vector3(0.04f, 0.04f, 0.8f), dk, Matrix4x4.identity);
            for (int i = 0; i < 3; i++)
            {
                float z = -0.2f + i * 0.2f;
                b.AddBox(new Vector3(0.4f, -0.08f, z), new Vector3(0.28f, 0.05f, 0.05f), dk, MeshBuilder.TRS(Vector3.zero, new Vector3(0, 0, -15), Vector3.one));
                b.AddBox(new Vector3(-0.4f, -0.08f, z), new Vector3(0.28f, 0.05f, 0.05f), dk, MeshBuilder.TRS(Vector3.zero, new Vector3(0, 0, 15), Vector3.one));
            }
            return b.ToMesh("Coin");
        }
    }
}
