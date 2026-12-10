using System.Collections.Generic;
using UnityEngine;

namespace Showroom.Modeling
{
    /// <summary>
    /// Procedural Mesh API generator (Lecture 02 - Modeling).
    /// Sweeps a circular architectural LED tube cross-section along a De Casteljau BezierCurve,
    /// computing vertices, triangle indices, smooth normals, and continuous UVs in code.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ProceduralCeilingTube : MonoBehaviour
    {
        public BezierCurve pathCurve;
        [Range(16, 160)] public int lengthSegments = 96;
        [Range(6, 24)] public int radialSegments = 12;
        public float tubeRadius = 0.085f;
        public float uvRepeatLength = 12f;

        private void Awake()
        {
            if (GetComponent<MeshFilter>().sharedMesh == null)
            {
                GenerateTubeMesh();
            }
        }

        public Mesh GenerateTubeMesh()
        {
            if (pathCurve == null || pathCurve.SegmentCount == 0) return null;

            int ringCount = lengthSegments + 1;
            int vertsPerRing = radialSegments + 1;

            List<Vector3> vertices = new List<Vector3>(ringCount * vertsPerRing);
            List<Vector3> normals = new List<Vector3>(ringCount * vertsPerRing);
            List<Vector2> uvs = new List<Vector2>(ringCount * vertsPerRing);
            List<int> triangles = new List<int>(lengthSegments * radialSegments * 6);

            for (int i = 0; i < ringCount; i++)
            {
                float u = i / (float)lengthSegments;
                Vector3 centerWS = pathCurve.EvaluateWorld(u);
                Vector3 tangentWS = pathCurve.EvaluateTangentWorld(u);

                Vector3 centerLS = transform.InverseTransformPoint(centerWS);
                Vector3 tangentLS = transform.InverseTransformDirection(tangentWS).normalized;

                // Stable Frenet/Up frame for horizontal ceiling halo & gallery curves
                Vector3 refUp = Mathf.Abs(Vector3.Dot(tangentLS, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
                Vector3 binormal = Vector3.Cross(tangentLS, refUp).normalized;
                Vector3 normal = Vector3.Cross(binormal, tangentLS).normalized;

                for (int j = 0; j < vertsPerRing; j++)
                {
                    float v = j / (float)radialSegments;
                    float angle = v * Mathf.PI * 2f;
                    Vector3 radialDir = (Mathf.Cos(angle) * binormal + Mathf.Sin(angle) * normal).normalized;

                    vertices.Add(centerLS + radialDir * tubeRadius);
                    normals.Add(radialDir);
                    uvs.Add(new Vector2(u * uvRepeatLength, v));
                }
            }

            for (int i = 0; i < lengthSegments; i++)
            {
                for (int j = 0; j < radialSegments; j++)
                {
                    int a = i * vertsPerRing + j;
                    int b = (i + 1) * vertsPerRing + j;
                    int c = (i + 1) * vertsPerRing + (j + 1);
                    int d = i * vertsPerRing + (j + 1);

                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);

                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            Mesh mesh = new Mesh { name = "Procedural_BezierCeilingTube" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            return mesh;
        }
    }
}
