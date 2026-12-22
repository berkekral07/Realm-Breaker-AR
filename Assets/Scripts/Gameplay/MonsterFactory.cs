using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Prosedürel yaratık görselleri: yarı sülük, yarı uzaylı, organik gövde.
    /// Küçük / Büyük / Boss üç tip; primitifler + prosedürel mesh'ler.
    /// </summary>
    public static class MonsterFactory
    {
        static readonly MaterialBank Bank = MaterialBank.Shared;

        public static GameObject Create(MonsterType type, Vector3 position, Vector3 groundNormal)
        {
            var cfg = GameManager.Instance != null ? GameManager.Instance.config : new GameConfig();
            var go = new GameObject("Monster_" + type);
            go.transform.position = position;
            if (groundNormal.sqrMagnitude > 0.01f)
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, groundNormal.normalized);
            var mc = go.AddComponent<MonsterController>();

            float scale;
            float health, speed, damage, radius;
            switch (type)
            {
                case MonsterType.Large:
                    scale = 1.15f; health = cfg.largeHealth; speed = cfg.largeSpeed; damage = cfg.largeDamage; radius = cfg.largeRadius;
                    break;
                case MonsterType.Boss:
                    scale = 2.1f; health = cfg.bossHealth; speed = cfg.bossSpeed; damage = cfg.bossDamage; radius = cfg.bossRadius;
                    break;
                default:
                    scale = 0.62f; health = cfg.smallHealth; speed = cfg.smallSpeed; damage = cfg.smallDamage; radius = cfg.smallRadius;
                    break;
            }

            mc.Configure(type, Mathf.RoundToInt(health), speed, damage, radius, new GroundPlane(position, groundNormal));
            if (type == MonsterType.Boss)
            {
                var bc = go.AddComponent<BossController>();
                bc.Attach(mc);
            }
            var root = new GameObject("BodyRoot");
            root.transform.SetParent(go.transform, false);
            mc.SetBodyRoot(root.transform);

            BuildBody(root.transform, type, scale, radius);
            go.transform.localScale = Vector3.one;
            // gövde kökü zemin üzerinde: merkez = yarıçap kadar yukarı
            root.transform.localPosition = groundNormal * (radius * 0.85f);
            return go;
        }

        static void BuildBody(Transform root, MonsterType type, float scale, float radius)
        {
            var bodyMat = Bank.MonsterBody;
            var bellyMat = Bank.MonsterBelly;
            var spikeMat = Bank.MonsterSpike;
            var eyeMat = Bank.Eye;

            // Ana gövde: uzatılmış küre (sülük gövdesi)
            var body = AddPart(root, PrimitiveType.Sphere, bodyMat, scale, new Vector3(0f, 0f, 0f), new Vector3(1.15f, 0.8f, 1.5f));
            // Karın: alt/ön taraf parlak
            AddPart(root, PrimitiveType.Sphere, bellyMat, scale, new Vector3(0f, -0.22f * scale, 0.18f * scale), new Vector3(0.85f, 0.55f, 1.15f));
            // Baş: önde yükselen kubbe
            AddPart(root, PrimitiveType.Sphere, bodyMat, scale, new Vector3(0f, 0.28f * scale, 0.55f * scale), new Vector3(0.75f, 0.7f, 0.85f));
            // Ağız çukuru: koyu halka
            var mouth = AddPart(root, PrimitiveType.Cylinder, bellyMat, scale, new Vector3(0f, 0.05f * scale, 0.95f * scale), new Vector3(0.45f, 0.12f, 0.45f));
            mouth.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Gözler
            AddEye(root, scale, -0.32f, 0.52f, 0.72f);
            AddEye(root, scale, 0.32f, 0.52f, 0.72f);
            if (type == MonsterType.Large || type == MonsterType.Boss)
                AddEye(root, scale, 0f, 0.72f, 0.6f, 0.7f);
            // Omurga dikenleri (konik)
            AddSpike(root, scale, 0f, 0.72f, 0.25f, 0.5f);
            AddSpike(root, scale, 0f, 0.68f, -0.25f, 0.42f);
            AddSpike(root, scale, 0f, 0.55f, -0.68f, 0.34f);
            if (type == MonsterType.Boss)
            {
                AddSpike(root, scale, -0.34f, 0.55f, 0.1f, 0.4f);
                AddSpike(root, scale, 0.34f, 0.55f, 0.1f, 0.4f);
                // Taç boynuzları
                AddSpike(root, scale, -0.45f, 0.85f, 0.45f, 0.55f, tiltZ: 35f);
                AddSpike(root, scale, 0.45f, 0.85f, 0.45f, 0.55f, tiltZ: -35f);
            }
            // Yan dokungaçlar (sarkık silindirler)
            AddTentacle(root, scale, -0.75f, -0.1f, 0.15f, -20f);
            AddTentacle(root, scale, 0.75f, -0.1f, 0.15f, 20f);
            AddTentacle(root, scale, -0.55f, -0.15f, -0.5f, -12f);
            AddTentacle(root, scale, 0.55f, -0.15f, -0.5f, 12f);
            // Kuyruk ucu sivri
            AddSpike(root, scale, 0f, 0.1f, -1.05f, 0.3f, tiltX: -80f);
        }

        static GameObject AddPart(Transform parent, PrimitiveType kind, Material mat, float s,
            Vector3 pos, Vector3 scaleVec)
        {
            var go = GameObject.CreatePrimitive(kind);
            go.name = kind.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scaleVec.x * s, scaleVec.y * s, scaleVec.z * s);
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var mr = go.GetComponent<Renderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        static void AddEye(Transform parent, float s, float x, float y, float z, float scaleMul = 1f)
        {
            var eye = AddPart(parent, PrimitiveType.Sphere, Bank.Eye, s, new Vector3(x * s, y * s, z * s),
                new Vector3(0.22f, 0.22f, 0.22f) * scaleMul);
            eye.name = "Eye";
        }

        static void AddSpike(Transform parent, float s, float x, float y, float z, float len, float tiltX = 0f, float tiltZ = 0f)
        {
            var go = new GameObject("Spike");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x * s, y * s, z * s);
            go.transform.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
            var meshGo = new GameObject("SpikeMesh");
            meshGo.transform.SetParent(go.transform, false);
            meshGo.transform.localScale = new Vector3(0.16f * s, len * s, 0.16f * s);
            var mf = meshGo.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralMeshes.Cone;
            var mr = meshGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Bank.MonsterSpike;
        }

        static void AddTentacle(Transform parent, float s, float x, float y, float z, float tiltZ)
        {
            var go = new GameObject("Tentacle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x * s, y * s, z * s);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            var meshGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            meshGo.transform.SetParent(go.transform, false);
            meshGo.transform.localPosition = new Vector3(0f, -0.28f * s, 0f);
            meshGo.transform.localScale = new Vector3(0.14f * s, 0.55f * s, 0.14f * s);
            var col = meshGo.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var mr = meshGo.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = Bank.MonsterBelly;
        }
    }
}
