using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>Procedural scenery meshes (design 11.2). Origin at the base on the ground.</summary>
    public static class SceneryModels
    {
        public static void AddPalm(MeshBuilder b, Matrix4x4 root)
        {
            var trunk = DesertPalette.PalmTrunk; var leaf = DesertPalette.PalmLeaf;
            Vector3 p = Vector3.zero; float bend = 0f;
            for (int i = 0; i < 4; i++)
            {
                float r0 = 0.32f - i * 0.05f, r1 = r0 - 0.05f;
                var m = root * MeshBuilder.TRS(p, new Vector3(0, 0, bend), Vector3.one);
                b.AddFrustum(r0, r1, 1.5f, 6, trunk, m);
                p += Quaternion.Euler(0, 0, bend) * new Vector3(0, 1.5f, 0);
                bend -= 4f;
            }
            for (int k = 0; k < 6; k++)
            {
                float yaw = k * 60f;
                var m = root * MeshBuilder.TRS(p, new Vector3(0, yaw, 0), Vector3.one) * MeshBuilder.TRS(new Vector3(0, 0, 1.4f), new Vector3(25, 0, 0), Vector3.one);
                b.AddBox(Vector3.zero, new Vector3(0.7f, 0.08f, 2.8f), leaf, m);
            }
        }

        public static Mesh Palm(MeshBuilder b) { b.Clear(); AddPalm(b, Matrix4x4.identity); return b.ToMesh("Palm"); }

        public static Mesh Column(MeshBuilder b)
        {
            b.Clear();
            b.AddBox(new Vector3(0, 0.2f, 0), new Vector3(1.6f, 0.4f, 1.6f), DesertPalette.StoneDark, Matrix4x4.identity);
            b.AddCylinder(0.55f, 5.0f, 8, DesertPalette.Stone, MeshBuilder.T(new Vector3(0, 0.4f, 0)));
            b.AddBox(new Vector3(0, 5.6f, 0), new Vector3(1.7f, 0.5f, 1.7f), DesertPalette.Sandstone, Matrix4x4.identity);
            return b.ToMesh("Column");
        }

        public static Mesh Arch(MeshBuilder b, bool broken)
        {
            b.Clear();
            var c = DesertPalette.Sandstone;
            b.AddBox(new Vector3(-2.2f, 2.5f, 0), new Vector3(1.2f, 5f, 1.2f), c, Matrix4x4.identity);
            b.AddBox(new Vector3(2.2f, broken ? 1.6f : 2.5f, 0), new Vector3(1.2f, broken ? 3.2f : 5f, 1.2f), c, Matrix4x4.identity);
            if (broken) b.AddBox(new Vector3(-1.2f, 5.4f, 0), new Vector3(3.4f, 0.9f, 1.3f), DesertPalette.Stone, Matrix4x4.identity);
            else b.AddBox(new Vector3(0, 5.4f, 0), new Vector3(6.0f, 0.9f, 1.3f), DesertPalette.Stone, Matrix4x4.identity);
            return b.ToMesh("Arch");
        }

        public static Mesh Dune(MeshBuilder b)
        {
            b.Clear();
            b.AddSphere(1f, 4, 10, DesertPalette.Dune, MeshBuilder.TRS(Vector3.zero, Vector3.zero, new Vector3(10f, 2.6f, 7f)));
            return b.ToMesh("Dune");
        }

        public static Mesh PyramidGroup(MeshBuilder b)
        {
            b.Clear();
            var c = DesertPalette.Pyramid;
            b.AddFrustum(30f, 0f, 38f, 4, c, MeshBuilder.TRS(Vector3.zero, new Vector3(0, 45, 0), Vector3.one));
            b.AddFrustum(20f, 0f, 25f, 4, DesertPalette.Sandstone, MeshBuilder.TRS(new Vector3(-48f, 0, 22f), new Vector3(0, 45, 0), Vector3.one));
            b.AddFrustum(14f, 0f, 17f, 4, c, MeshBuilder.TRS(new Vector3(38f, 0, 30f), new Vector3(0, 45, 0), Vector3.one));
            return b.ToMesh("Pyramid");
        }

        public static Mesh Sphinx(MeshBuilder b)
        {
            b.Clear();
            var c = DesertPalette.Pyramid; var dk = DesertPalette.Sandstone;
            b.AddBox(new Vector3(0, 3.5f, -4f), new Vector3(8f, 7f, 20f), c, Matrix4x4.identity);             // body
            b.AddBox(new Vector3(-2.5f, 1.2f, 9f), new Vector3(2.4f, 2.4f, 8f), dk, Matrix4x4.identity);       // paws
            b.AddBox(new Vector3(2.5f, 1.2f, 9f), new Vector3(2.4f, 2.4f, 8f), dk, Matrix4x4.identity);
            b.AddBox(new Vector3(0, 9.5f, 4f), new Vector3(4.2f, 5f, 4.2f), c, Matrix4x4.identity);           // head
            b.AddFrustum(4.2f, 2.2f, 6f, 4, DesertPalette.Hieroglyph, MeshBuilder.TRS(new Vector3(0, 6.5f, 3f), new Vector3(0, 45, 0), Vector3.one)); // nemes
            b.AddBox(new Vector3(0, 12.6f, 4f), new Vector3(4.6f, 1.2f, 4.6f), DesertPalette.Gold, Matrix4x4.identity);
            return b.ToMesh("Sphinx");
        }

        public static Mesh Oasis(MeshBuilder b)
        {
            b.Clear();
            b.AddCylinder(12f, 0.15f, 16, DesertPalette.Oasis, Matrix4x4.identity);
            b.AddCylinder(13.5f, 0.08f, 16, DesertPalette.PalmLeaf, MeshBuilder.T(new Vector3(0, -0.02f, 0)));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 20f;
                var pos = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 14.5f);
                AddPalm(b, MeshBuilder.TRS(pos, new Vector3(0, a, 0), Vector3.one * 1.4f));
            }
            return b.ToMesh("Oasis");
        }

        public static Mesh RuinArches(MeshBuilder b)
        {
            b.Clear();
            var c = DesertPalette.Sandstone;
            for (int i = 0; i < 4; i++)
            {
                float x = i * 12f - 18f;
                bool broken = i == 2;
                b.AddBox(new Vector3(x - 4f, 7f, 0), new Vector3(2.4f, 14f, 2.4f), c, Matrix4x4.identity);
                b.AddBox(new Vector3(x + 4f, broken ? 4.5f : 7f, 0), new Vector3(2.4f, broken ? 9f : 14f, 2.4f), c, Matrix4x4.identity);
                if (!broken) b.AddBox(new Vector3(x, 15f, 0), new Vector3(11f, 2.2f, 2.6f), DesertPalette.Stone, Matrix4x4.identity);
            }
            return b.ToMesh("RuinArches");
        }
    }
}
