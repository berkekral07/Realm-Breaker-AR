using UnityEngine;

namespace RealmBreaker
{
    /// <summary>Unity primitiflerinde olmayan şekiller için runtime prosedürel mesh'ler.</summary>
    public static class ProceduralMeshes
    {
        static Mesh _cone;
        static Mesh _torus;
        static Mesh _octahedron;
        static Mesh _icosahedron;

        public static Mesh Cone => _cone ?? (_cone = BuildCone(16, 0.5f, 1f));
        public static Mesh Torus => _torus ?? (_torus = BuildTorus(24, 10, 0.35f, 0.16f));
        public static Mesh Octahedron => _octahedron ?? (_octahedron = BuildOctahedron());
        public static Mesh Icosahedron => _icosahedron ?? (_icosahedron = BuildIcosahedron());

        public static Mesh BuildCone(int segments, float radius, float height)
        {
            var mesh = new Mesh { name = "ProcCone" };
            var verts = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            float half = height * 0.5f;
            // yan yüzey
            for (int i = 0; i < segments; i++)
            {
                float a1 = i * Mathf.PI * 2f / segments;
                float a2 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -half, Mathf.Sin(a1) * radius);
                Vector3 p2 = new Vector3(Mathf.Cos(a2) * radius, -half, Mathf.Sin(a2) * radius);
                Vector3 apex = new Vector3(0f, half, 0f);
                AddTri(verts, normals, tris, p1, p2, apex);
            }
            // taban (ters normal)
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, -half, 0f));
            normals.Add(Vector3.down);
            for (int i = 0; i < segments; i++)
            {
                float a1 = i * Mathf.PI * 2f / segments;
                float a2 = (i + 1) * Mathf.PI * 2f / segments;
                verts.Add(new Vector3(Mathf.Cos(a1) * radius, -half, Mathf.Sin(a1) * radius));
                normals.Add(Vector3.down);
                verts.Add(new Vector3(Mathf.Cos(a2) * radius, -half, Mathf.Sin(a2) * radius));
                normals.Add(Vector3.down);
                int b1 = centerIdx + 1 + i * 2;
                int b2 = centerIdx + 2 + i * 2;
                tris.Add(centerIdx); tris.Add(b2); tris.Add(b1);
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0, true);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildTorus(int majorSegs, int minorSegs, float majorR, float minorR)
        {
            var mesh = new Mesh { name = "ProcTorus" };
            var verts = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= majorSegs; i++)
            {
                float u = i * Mathf.PI * 2f / majorSegs;
                Vector3 center = new Vector3(Mathf.Cos(u) * majorR, Mathf.Sin(u) * majorR, 0f);
                Vector3 tubeDir = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= minorSegs; j++)
                {
                    float v = j * Mathf.PI * 2f / minorSegs;
                    Vector3 n = tubeDir * Mathf.Cos(v) + new Vector3(0f, 0f, 1f) * Mathf.Sin(v);
                    verts.Add(center + n * minorR);
                    normals.Add(n);
                }
            }
            for (int i = 0; i < majorSegs; i++)
            {
                for (int j = 0; j < minorSegs; j++)
                {
                    int a = i * (minorSegs + 1) + j;
                    int b = (i + 1) * (minorSegs + 1) + j;
                    int c = b + 1;
                    int d = a + 1;
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(d); tris.Add(b); tris.Add(c);
                }
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0, true);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildOctahedron()
        {
            var mesh = new Mesh { name = "ProcOctahedron" };
            Vector3 t = Vector3.up, b = Vector3.down;
            Vector3[] ring = { Vector3.right, new Vector3(0, 0, 1), Vector3.left, new Vector3(0, 0, -1) };
            var verts = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++)
            {
                AddTri(verts, normals, tris, t, ring[i], ring[(i + 1) % 4]);
                AddTri(verts, normals, tris, b, ring[(i + 1) % 4], ring[i]);
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0, true);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildIcosahedron()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] v =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < v.Length; i++) v[i].Normalize();
            int[,] faces =
            {
                {0,11,5},{0,5,1},{0,1,7},{0,7,10},{0,10,11},
                {1,5,9},{5,11,4},{11,10,2},{10,7,6},{7,1,8},
                {3,9,4},{3,4,2},{3,2,6},{3,6,8},{3,8,9},
                {4,9,5},{2,4,11},{6,2,10},{8,6,7},{9,8,1}
            };
            var verts = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int f = 0; f < 20; f++)
            {
                AddTri(verts, normals, tris, v[faces[f, 0]], v[faces[f, 1]], v[faces[f, 2]]);
            }
            var mesh = new Mesh { name = "ProcIcosahedron" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0, true);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddTri(System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector3> normals,
            System.Collections.Generic.List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-8f) n = Vector3.up; else n.Normalize();
            int baseIdx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
        }
    }
}
