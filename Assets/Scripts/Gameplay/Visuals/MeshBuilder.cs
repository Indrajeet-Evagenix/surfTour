using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SurfTour.Gameplay.Visuals
{
    /// <summary>
    /// Flat-shaded low-poly primitive builder with vertex colours (design 11.2). Used only at build time.
    /// Closed solids get outward-facing triangles automatically.
    /// </summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>(1024);
        readonly List<Vector3> normals = new List<Vector3>(1024);
        readonly List<Color32> colors = new List<Color32>(1024);
        readonly List<Vector2> uvs = new List<Vector2>(1024);
        readonly List<int> tris = new List<int>(1024);

        public int VertexCount => verts.Count;

        public void Clear() { verts.Clear(); normals.Clear(); colors.Clear(); uvs.Clear(); tris.Clear(); }

        void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 col, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            colors.Add(col); colors.Add(col); colors.Add(col);
            uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Triangle oriented so its normal points away from `inside`.</summary>
        void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Color32 col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Vector3 centre = (a + b + c) / 3f;
            if (Vector3.Dot(n, centre - inside) < 0f) { var t = b; b = c; c = t; }
            Tri(a, b, c, col, Vector2.zero, Vector2.zero, Vector2.zero);
        }

        void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, Color32 col)
        {
            TriOut(a, b, c, inside, col);
            TriOut(a, c, d, inside, col);
        }

        public void AddBox(Vector3 center, Vector3 size, Color32 col, Matrix4x4 m)
        {
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var local = center + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                p[i] = m.MultiplyPoint3x4(local);
            }
            Vector3 c = m.MultiplyPoint3x4(center);
            QuadOut(p[0], p[1], p[3], p[2], c, col); // -z
            QuadOut(p[4], p[5], p[7], p[6], c, col); // +z
            QuadOut(p[0], p[1], p[5], p[4], c, col); // -y
            QuadOut(p[2], p[3], p[7], p[6], c, col); // +y
            QuadOut(p[0], p[2], p[6], p[4], c, col); // -x
            QuadOut(p[1], p[3], p[7], p[5], c, col); // +x
        }

        /// <summary>Frustum along local +Y from y=0 (radius r0) to y=h (radius r1).</summary>
        public void AddFrustum(float r0, float r1, float h, int segs, Color32 col, Matrix4x4 m)
        {
            segs = Mathf.Max(3, segs);
            Vector3 inside = m.MultiplyPoint3x4(new Vector3(0, h * 0.5f, 0));
            Vector3 bc = m.MultiplyPoint3x4(Vector3.zero), tc = m.MultiplyPoint3x4(new Vector3(0, h, 0));
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
                Vector3 b0 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0));
                Vector3 b1 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a1) * r0, 0, Mathf.Sin(a1) * r0));
                Vector3 t0 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a0) * r1, h, Mathf.Sin(a0) * r1));
                Vector3 t1 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a1) * r1, h, Mathf.Sin(a1) * r1));
                if (r1 > 1e-4f) QuadOut(b0, b1, t1, t0, inside, col);
                else TriOut(b0, b1, t0, inside, col);
                if (r0 > 1e-4f) TriOut(bc, b0, b1, inside, col);
                if (r1 > 1e-4f) TriOut(tc, t0, t1, inside, col);
            }
        }

        public void AddCylinder(float r, float h, int segs, Color32 col, Matrix4x4 m) => AddFrustum(r, r, h, segs, col, m);
        public void AddCone(float r, float h, int segs, Color32 col, Matrix4x4 m) => AddFrustum(r, 0f, h, segs, col, m);

        /// <summary>Low-poly UV sphere centred at the local origin. Outward winding.</summary>
        public void AddSphere(float r, int lat, int lon, Color32 col, Matrix4x4 m) => AddSphereGradient(r, lat, lon, m, null, col);

        /// <summary>Sphere whose colour per latitude band comes from colorAt(elevation01 in [-1,1]).</summary>
        public void AddSphereGradient(float r, int lat, int lon, Matrix4x4 m, System.Func<float, Color32> colorAt, Color32 fallback)
        {
            lat = Mathf.Max(2, lat); lon = Mathf.Max(3, lon);
            Vector3 c = m.MultiplyPoint3x4(Vector3.zero);
            for (int i = 0; i < lat; i++)
            {
                float v0 = -Mathf.PI / 2f + Mathf.PI * i / lat, v1 = -Mathf.PI / 2f + Mathf.PI * (i + 1) / lat;
                Color32 col = colorAt != null ? colorAt(Mathf.Sin((v0 + v1) * 0.5f)) : fallback;
                for (int j = 0; j < lon; j++)
                {
                    float u0 = Mathf.PI * 2f * j / lon, u1 = Mathf.PI * 2f * (j + 1) / lon;
                    Vector3 p00 = m.MultiplyPoint3x4(SpherePt(r, v0, u0));
                    Vector3 p01 = m.MultiplyPoint3x4(SpherePt(r, v0, u1));
                    Vector3 p10 = m.MultiplyPoint3x4(SpherePt(r, v1, u0));
                    Vector3 p11 = m.MultiplyPoint3x4(SpherePt(r, v1, u1));
                    if (i > 0) TriOut(p00, p01, p11, c, col);
                    if (i < lat - 1) TriOut(p00, p11, p10, c, col);
                }
            }
        }

        static Vector3 SpherePt(float r, float v, float u) => new Vector3(Mathf.Cos(v) * Mathf.Cos(u) * r, Mathf.Sin(v) * r, Mathf.Cos(v) * Mathf.Sin(u) * r);

        /// <summary>Wedge (ramp): footprint w × l on y=0, rising from 0 at -z to h at +z.</summary>
        public void AddWedge(float w, float h, float l, Color32 col, Matrix4x4 m)
        {
            float x = w * 0.5f, z = l * 0.5f;
            Vector3 a = m.MultiplyPoint3x4(new Vector3(-x, 0, -z));
            Vector3 b = m.MultiplyPoint3x4(new Vector3(x, 0, -z));
            Vector3 c = m.MultiplyPoint3x4(new Vector3(x, 0, z));
            Vector3 d = m.MultiplyPoint3x4(new Vector3(-x, 0, z));
            Vector3 e = m.MultiplyPoint3x4(new Vector3(x, h, z));
            Vector3 f = m.MultiplyPoint3x4(new Vector3(-x, h, z));
            Vector3 inside = m.MultiplyPoint3x4(new Vector3(0, h * 0.3f, z * 0.3f));
            QuadOut(a, b, e, f, inside, col);   // slope
            QuadOut(a, b, c, d, inside, col);   // bottom
            QuadOut(d, c, e, f, inside, col);   // back
            TriOut(a, d, f, inside, col);       // left
            TriOut(b, c, e, inside, col);       // right
        }

        /// <summary>Quad on the local XZ plane facing +Y, with 0..1 UVs.</summary>
        public void AddQuad(Vector2 size, Color32 col, Matrix4x4 m)
        {
            float x = size.x * 0.5f, z = size.y * 0.5f;
            Vector3 a = m.MultiplyPoint3x4(new Vector3(-x, 0, -z));
            Vector3 b = m.MultiplyPoint3x4(new Vector3(-x, 0, z));
            Vector3 c = m.MultiplyPoint3x4(new Vector3(x, 0, z));
            Vector3 d = m.MultiplyPoint3x4(new Vector3(x, 0, -z));
            Tri(a, b, c, col, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
            Tri(a, c, d, col, new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0));
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Matrix4x4 TRS(Vector3 p, Vector3 euler, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(euler), s);
        public static Matrix4x4 T(Vector3 p) => Matrix4x4.Translate(p);
    }
}
