using UnityEngine;

namespace LowPolyWater
{
    /// <summary>
    /// Low poly waves: every triangle has its own vertices, moved up and down by a sine wave that spreads from
    /// <see cref="waveOriginPosition"/>.
    /// Changed from the original asset:
    /// - It works on a copy of the mesh. The original changed the shared mesh, so playing in the Editor rewrote the mesh
    ///   asset on disk.
    /// - The phase of each vertex depends only on where it is on the plane, so it is computed once.
    /// - Normals are one cross product per triangle instead of RecalculateNormals.
    /// - Nothing runs while no camera sees the water.
    /// </summary>
    public class LowPolyWater : MonoBehaviour
    {
        public float waveHeight = 0.5f;
        public float waveFrequency = 0.5f;
        public float waveLength = 0.75f;

        //Position where the waves originate from
        public Vector3 waveOriginPosition = new Vector3(0.0f, 0.0f, 0.0f);

        MeshFilter meshFilter;
        Renderer meshRenderer;
        Mesh mesh;
        Vector3[] vertices;
        Vector3[] normals;
        float[] phases;     // Radians added to the wave at each vertex

        private void Awake()
        {
            //Get the Mesh Filter of the gameobject
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<Renderer>();
        }

        void Start()
        {
            CreateMeshLowPoly(meshFilter);
        }

        void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }

        /// <summary>
        /// Gives every triangle its own vertices, to create a 'low poly' effect, on a copy of the mesh
        /// </summary>
        void CreateMeshLowPoly(MeshFilter mf)
        {
            Mesh source = mf.sharedMesh;
            Vector3[] originalVertices = source.vertices;
            int[] triangles = source.triangles;

            vertices = new Vector3[triangles.Length];
            normals = new Vector3[triangles.Length];
            phases = new float[triangles.Length];
            for (int i = 0; i < triangles.Length; i++)
            {
                Vector3 v = originalVertices[triangles[i]];
                v.y = 0f;
                vertices[i] = v;
                triangles[i] = i;

                float distance = Vector3.Distance(v, waveOriginPosition);
                phases[i] = Mathf.PI * 2.0f * ((distance % waveLength) / waveLength);
            }

            mesh = new Mesh { name = source.name + " (waves)" };
            if (vertices.Length > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Bounds bounds = mesh.bounds;
            bounds.Expand(new Vector3(0f, waveHeight * 2f, 0f));    // The waves go above and below the flat plane
            mesh.bounds = bounds;
            mf.sharedMesh = mesh;

            GenerateWaves();
        }

        void Update()
        {
            if (meshRenderer != null && !meshRenderer.isVisible)
                return;
            GenerateWaves();
        }

        /// <summary>
        /// Based on the specified wave height and frequency, generate
        /// wave motion originating from waveOriginPosition
        /// </summary>
        void GenerateWaves()
        {
            float time = Time.time * Mathf.PI * 2.0f * waveFrequency;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].y = waveHeight * Mathf.Sin(time + phases[i]);

            // Every triangle has its own three vertices, so its normal is the normal of all three
            for (int i = 0; i + 2 < vertices.Length; i += 3)
            {
                Vector3 normal = Vector3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).normalized;
                normals[i] = normal;
                normals[i + 1] = normal;
                normals[i + 2] = normal;
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
        }

        /// <summary>The mesh the waves move: a copy, never the mesh asset.</summary>
        public Mesh WaveMesh => mesh;
    }
}
