using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>Fills preallocated flat-shaded arrays for one chunk (design 4.3, 4.4). No allocation per build.</summary>
    public sealed class TrackMeshBuilder
    {
        public const int ProfilePoints = 23;
        public const int Strips = ProfilePoints - 1;
        const int ArcPoints = 19;

        readonly TrackTuning t;
        readonly Vector2[] fixedProfile = new Vector2[ProfilePoints];
        readonly Vector3[] rowA = new Vector3[ProfilePoints];
        readonly Vector3[] rowB = new Vector3[ProfilePoints];

        public int Rows { get; }
        public int VertexCount { get; }

        public TrackMeshBuilder(TrackTuning t)
        {
            this.t = t;
            int step = Mathf.Max(1, Mathf.RoundToInt(t.rowStep));
            Rows = t.chunkLength / step + 1;
            VertexCount = (Rows - 1) * Strips * 6;
            float rim = t.rimAngle;
            for (int i = 0; i < ArcPoints; i++)
            {
                float th = -rim + i * (2f * rim / (ArcPoints - 1));
                fixedProfile[2 + i] = CrossSection.ArcPoint(th, t.pipeRadius);
            }
            Vector2 rimPt = CrossSection.ArcPoint(rim, t.pipeRadius);
            fixedProfile[1] = new Vector2(-(rimPt.x + t.lipWidth), rimPt.y);
            fixedProfile[21] = new Vector2(rimPt.x + t.lipWidth, rimPt.y);
        }

        public int RowStep => Mathf.Max(1, Mathf.RoundToInt(t.rowStep));

        /// <summary>World-space profile point p of the row at sample index.</summary>
        public void RowPoints(TrackPath path, int sampleIndex, Vector3[] outPts)
        {
            ref TrackSample s = ref path.RefAt(sampleIndex);
            for (int p = 0; p < ProfilePoints; p++)
            {
                Vector2 lp;
                if (p == 0) lp = new Vector2(-t.skirtLateral, -s.groundGap - 0.5f);
                else if (p == ProfilePoints - 1) lp = new Vector2(t.skirtLateral, -s.groundGap - 0.5f);
                else lp = fixedProfile[p];
                outPts[p] = s.pos + s.right * lp.x + s.up * lp.y;
            }
        }

        float ProfileU(int p)
        {
            if (p == 0) return -t.skirtLateral / 4f;
            if (p == ProfilePoints - 1) return t.skirtLateral / 4f;
            return fixedProfile[p].x / 4f;
        }

        static Color32 StripColor(int strip, float s)
        {
            if (strip == 0 || strip == Strips - 1) return DesertPalette.Skirt;
            if (strip == 1 || strip == Strips - 2)
            {
                int block = Mathf.FloorToInt(s / 4f);
                return (block & 1) == 0 ? DesertPalette.Sandstone : DesertPalette.SandstoneSeam;
            }
            if (strip == 10 || strip == 11) return DesertPalette.Groove;
            int band = Mathf.FloorToInt(s / 10f);
            return (band & 1) == 0 ? DesertPalette.Sand : DesertPalette.SandBand;
        }

        /// <summary>
        /// Builds chunk geometry relative to the chunk origin (pos of its first sample).
        /// Arrays must hold VertexCount entries.
        /// </summary>
        public void Build(TrackPath path, int chunkStart, Vector3[] verts, Vector3[] normals, Color32[] colors, Vector2[] uvs, int[] indices,
                          out Vector3 origin, out Bounds bounds)
        {
            origin = path.PositionAt(chunkStart);
            int step = RowStep;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = -min;
            int v = 0;
            RowPoints(path, chunkStart, rowA);
            for (int r = 0; r < Rows - 1; r++)
            {
                int idxB = chunkStart + (r + 1) * step;
                RowPoints(path, idxB, rowB);
                float s = chunkStart + r * step;
                float v0 = ((chunkStart % 400) + r * step) / 4f, v1 = v0 + step / 4f;
                for (int j = 0; j < Strips; j++)
                {
                    Vector3 a = rowA[j] - origin, b = rowA[j + 1] - origin;
                    Vector3 c = rowB[j] - origin, d = rowB[j + 1] - origin;
                    Color32 col = StripColor(j, s);
                    Vector3 n1 = Vector3.Cross(c - a, b - a).normalized;
                    Vector3 n2 = Vector3.Cross(d - c, b - c).normalized;
                    verts[v] = a; verts[v + 1] = c; verts[v + 2] = b;
                    verts[v + 3] = c; verts[v + 4] = d; verts[v + 5] = b;
                    normals[v] = normals[v + 1] = normals[v + 2] = n1;
                    normals[v + 3] = normals[v + 4] = normals[v + 5] = n2;
                    float u0 = ProfileU(j), u1 = ProfileU(j + 1);
                    uvs[v] = new Vector2(u0, v0); uvs[v + 1] = new Vector2(u0, v1); uvs[v + 2] = new Vector2(u1, v0);
                    uvs[v + 3] = new Vector2(u0, v1); uvs[v + 4] = new Vector2(u1, v1); uvs[v + 5] = new Vector2(u1, v0);
                    for (int q = 0; q < 6; q++) { colors[v + q] = col; indices[v + q] = v + q; }
                    min = Vector3.Min(min, Vector3.Min(Vector3.Min(a, b), Vector3.Min(c, d)));
                    max = Vector3.Max(max, Vector3.Max(Vector3.Max(a, b), Vector3.Max(c, d)));
                    v += 6;
                }
                for (int p = 0; p < ProfilePoints; p++) rowA[p] = rowB[p];
            }
            bounds = new Bounds((min + max) * 0.5f, max - min);
        }
    }
}
