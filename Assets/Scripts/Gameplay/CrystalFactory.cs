using UnityEngine;

namespace RealmBreaker
{
    /// <summary>Prosedürel kristal: oktahedron + yansıyan küçük parçalar.</summary>
    public static class CrystalFactory
    {
        public static GameObject Create(Vector3 position, Vector3 groundNormal)
        {
            var go = new GameObject("EnergyCrystal");
            go.transform.position = position + groundNormal * 0.02f;
            if (groundNormal.sqrMagnitude > 0.01f)
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, groundNormal.normalized);

            var spin = new GameObject("SpinRoot");
            spin.transform.SetParent(go.transform, false);
            spin.transform.localPosition = Vector3.up * 0.10f;

            var main = new GameObject("CrystalMesh");
            main.transform.SetParent(spin.transform, false);
            main.transform.localScale = new Vector3(0.10f, 0.20f, 0.10f);
            main.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var mf = main.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshes.Octahedron;
            var mr = main.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialBank.Shared.Crystal;

            // Etrafında küçük uydu kristalleri
            for (int i = 0; i < 3; i++)
            {
                var sat = new GameObject("Satellite");
                sat.transform.SetParent(spin.transform, false);
                float ang = i * Mathf.PI * 2f / 3f + Random.Range(-0.3f, 0.3f);
                sat.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.11f, -0.05f, Mathf.Sin(ang) * 0.11f);
                sat.transform.localScale = new Vector3(0.045f, 0.09f, 0.045f);
                var smf = sat.AddComponent<MeshFilter>();
                smf.sharedMesh = ProceduralMeshes.Octahedron;
                var smr = sat.AddComponent<MeshRenderer>();
                smr.sharedMaterial = MaterialBank.Shared.Cyan;
            }

            go.AddComponent<CrystalController>();
            return go;
        }
    }
}
