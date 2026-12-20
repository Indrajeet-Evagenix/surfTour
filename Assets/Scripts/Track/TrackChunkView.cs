using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>One pooled chunk mesh. Holds a reusable Mesh and preallocated arrays.</summary>
    public sealed class TrackChunkView : MonoBehaviour
    {
        public int ChunkIndex { get; private set; } = -1;
        public int StartIndex { get; private set; }
        public int EndIndex { get; private set; }

        Mesh mesh;
        Vector3[] verts, normals;
        Color32[] colors;
        Vector2[] uvs;
        int[] indices;

        public void Init(Material mat, int vertexCount)
        {
            var mf = gameObject.AddComponent<MeshFilter>();
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (mat != null) mr.sharedMaterial = mat;
            mesh = new Mesh { name = "TrackChunk" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            verts = new Vector3[vertexCount];
            normals = new Vector3[vertexCount];
            colors = new Color32[vertexCount];
            uvs = new Vector2[vertexCount];
            indices = new int[vertexCount];
        }

        public void Build(TrackMeshBuilder builder, TrackPath path, int chunkIndex, int chunkLength)
        {
            ChunkIndex = chunkIndex;
            StartIndex = chunkIndex * chunkLength;
            EndIndex = StartIndex + chunkLength;
            builder.Build(path, StartIndex, verts, normals, colors, uvs, indices, out Vector3 origin, out Bounds b);
            transform.position = origin;
            transform.rotation = Quaternion.identity;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = b;
        }

        public void Clear() { ChunkIndex = -1; }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
