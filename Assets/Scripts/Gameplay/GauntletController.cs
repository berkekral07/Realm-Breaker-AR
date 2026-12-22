using System.Collections;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Enerji Eldiveni: ekranın sağ-alt köşesinde hafif 3B eldiven görseli.
    /// Mor mermi, mavi dondurma mermisi, kırmızı alan patlaması.
    /// </summary>
    public sealed class GauntletController : MonoBehaviour
    {
        public static GauntletController Instance { get; private set; }

        [SerializeField] float fireSpreadDeg = 1.2f;
        [SerializeField] float blastPreviewTime = 0.12f;

        GameManager _game;
        Camera _cam;
        Transform _handRoot;
        Transform _muzzle;
        float _recoil;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _game = GameManager.Instance;
            _cam = _game != null ? _game.ArCamera : Camera.main;
            BuildHand();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void BuildHand()
        {
            var root = new GameObject("Gauntlet");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0.22f, -0.18f, 0.55f);
            root.transform.localRotation = Quaternion.Euler(-18f, -24f, 8f);
            root.transform.localScale = Vector3.one * 0.09f;
            _handRoot = root.transform;

            var bank = MaterialBank.Shared;
            // Eldiven gövdesi (metal koyu)
            AddPart(root.transform, PrimitiveType.Cylinder, bank.Dark, new Vector3(0f, 0f, 0f),
                new Vector3(0.55f, 0.9f, 0.55f), Quaternion.Euler(90f, 0f, 0f));
            // Sırt plaka
            AddPart(root.transform, PrimitiveType.Cube, bank.Purple, new Vector3(0f, 0.12f, -0.05f),
                new Vector3(0.7f, 0.18f, 0.9f), Quaternion.identity);
            // Enerji damarları (ince parlak silindirler)
            for (int i = -1; i <= 1; i++)
            {
                AddPart(root.transform, PrimitiveType.Cylinder, i == 0 ? bank.Purple : bank.Cyan,
                    new Vector3(i * 0.22f, 0.22f, 0.05f), new Vector3(0.09f, 0.55f, 0.09f), Quaternion.Euler(78f, 0f, i * 8f));
            }
            // Güç çekirdeği (göğüs kristali)
            var core = new GameObject("PowerCore");
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.3f, 0.28f);
            core.transform.localScale = new Vector3(0.22f, 0.3f, 0.22f);
            var cmf = core.AddComponent<MeshFilter>();
            cmf.sharedMesh = ProceduralMeshes.Octahedron;
            var cmr = core.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = bank.Magenta;
            // Parmak uçları (namlu halkası)
            var muzzleGo = new GameObject("Muzzle");
            muzzleGo.transform.SetParent(root.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.08f, 0.62f);
            _muzzle = muzzleGo.transform;
            var ring = new GameObject("MuzzleRing");
            ring.transform.SetParent(muzzleGo.transform, false);
            var rmf = ring.AddComponent<MeshFilter>();
            rmf.sharedMesh = ProceduralMeshes.Torus;
            var rmr = ring.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = bank.Purple;
            ring.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            // Bileklik ışık şeridi
            AddPart(root.transform, PrimitiveType.Cylinder, bank.Cyan, new Vector3(0f, -0.35f, -0.15f),
                new Vector3(0.62f, 0.14f, 0.62f), Quaternion.identity);
            // Baş parmak silindiri
            AddPart(root.transform, PrimitiveType.Cylinder, bank.Dark, new Vector3(0.42f, 0.05f, 0.25f),
                new Vector3(0.2f, 0.5f, 0.2f), Quaternion.Euler(55f, 0f, -30f));
        }

        GameObject AddPart(Transform parent, PrimitiveType kind, Material mat, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            var go = GameObject.CreatePrimitive(kind);
            go.name = kind.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<Renderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = GameManager.Instance != null ? GameManager.Instance.ArCamera : Camera.main;
            if (_cam == null || _handRoot == null) return;

            // Eldiven kameraya yapışık: sağ-alt köşe, hafif sallanma
            Transform camT = _cam.transform;
            float bob = Mathf.Sin(Time.time * 1.7f) * 0.004f;
            Vector3 local = new Vector3(0.24f + bob, -0.20f + bob * 0.5f, 0.55f);
            Vector3 worldPos = camT.TransformPoint(local);
            transform.position = worldPos;
            transform.rotation = camT.rotation * Quaternion.Euler(-8f, -14f, 0f);

            _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime * 6f);
            if (_handRoot != null)
                _handRoot.localPosition = new Vector3(0f, 0f, -_recoil * 0.05f);
        }

        Vector3 MuzzleWorldPos()
        {
            if (_muzzle != null) return _muzzle.position;
            return _cam != null ? _cam.transform.position + _cam.transform.forward * 0.5f : transform.position;
        }

        Ray GetAimRay(Vector2 screenPos)
        {
            var cam = _cam != null ? _cam : Camera.main;
            if (cam == null) return new Ray(Vector3.zero, Vector3.forward);
            return cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
        }

        Vector3 SpreadDirection(Vector3 dir)
        {
            float r = Mathf.Deg2Rad * fireSpreadDeg;
            return (dir + (Random.insideUnitSphere * r)).normalized;
        }

        public bool FirePurple(Vector2 screenPos)
        {
            if (_game == null || !_game.IsPlaying) return false;
            if (!_game.TryUseAbility(AbilityType.PurpleBolt)) return false;
            var ray = GetAimRay(screenPos);
            Vector3 dir = SpreadDirection(ray.direction);
            FireProjectile(MuzzleWorldPos(), dir, _game.config.purpleProjectileSpeed, _game.config.purpleProjectileLife,
                _game.config.purpleDamage, AbilityType.PurpleBolt, 0.03f, MaterialBank.Shared.Purple);
            AudioBank.Play("purple_shot", 0.35f);
            _recoil = 1f;
            _game.Events.RaiseAbilityUsed(AbilityType.PurpleBolt, _game.config.purpleCooldown);
            return true;
        }

        public bool FireFreeze(Vector2 screenPos)
        {
            if (_game == null || !_game.IsPlaying) return false;
            if (!_game.TryUseAbility(AbilityType.Freeze)) return false;
            var ray = GetAimRay(screenPos);
            Vector3 dir = SpreadDirection(ray.direction);
            FireProjectile(MuzzleWorldPos(), dir, _game.config.freezeProjectileSpeed, _game.config.freezeProjectileLife,
                5f, AbilityType.Freeze, 0.05f, MaterialBank.Shared.Cyan);
            AudioBank.Play("freeze_shot", 0.4f);
            _recoil = 0.8f;
            _game.Events.RaiseAbilityUsed(AbilityType.Freeze, _game.config.freezeCooldown);
            return true;
        }

        public bool FireBlast(Vector2 screenPos)
        {
            if (_game == null || !_game.IsPlaying) return false;
            if (!_game.TryUseAbility(AbilityType.Blast)) return false;
            var ray = GetAimRay(screenPos);
            StartCoroutine(BlastSequence(ray));
            _game.Events.RaiseAbilityUsed(AbilityType.Blast, _game.config.blastCooldown);
            return true;
        }

        IEnumerator BlastSequence(Ray ray)
        {
            // Kısa "şarj" gecikmesi: nişan halkası
            yield return new WaitForSeconds(blastPreviewTime);
            if (_game == null) yield break;
            Vector3 center = ray.origin + ray.direction * 1.4f;
            // En yakın hedefe kilitlen (varsa daha iyi his)
            var target = _game.FindTargetNearRay(ray.origin, ray.direction, 6f, 0.6f);
            if (target != null) center = target.AimPoint;

            // Patlama halkası + parçacıklar
            SpawnBlastVisual(center);
            AudioBank.Play("blast", 0.6f);
            _recoil = 1.4f;

            var affected = new System.Collections.Generic.List<IDamageable>();
            _game.ForEachTargetInRadius(center, _game.config.blastRadius, t => affected.Add(t));
            foreach (var t in affected)
            {
                t.ApplyHit(new DamageInfo(_game.config.blastDamage, DamageSource.Blast, t.AimPoint));
            }
        }

        void SpawnBlastVisual(Vector3 center)
        {
            var go = new GameObject("BlastFX");
            go.transform.position = center;
            go.transform.rotation = _cam != null ? _cam.transform.rotation : Quaternion.identity;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BlastRing";
            ring.transform.SetParent(go.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(1f, 0.06f, 1f);
            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = ring.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = MaterialBank.Shared.Red;

            var psGo = new GameObject("BlastParticles");
            psGo.transform.SetParent(go.transform, false);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = 0.6f; main.startSpeed = 2.2f; main.startSize = 0.05f;
            main.maxParticles = 40; main.gravityModifier = 0.3f;
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)36) });
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (rend != null) rend.sharedMaterial = MaterialBank.Shared.Red;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();

            StartCoroutine(BlastRingAnim(go, ring.transform));
            Destroy(go, 0.9f);
        }

        IEnumerator BlastRingAnim(GameObject root, Transform ring)
        {
            float radius = _game != null ? _game.config.blastRadius : 1.4f;
            float t = 0f;
            while (t < 1f && root != null)
            {
                t += Time.deltaTime * 3.5f;
                float k = Mathf.Clamp01(t);
                float r = Mathf.Lerp(0.08f, radius, 1f - Mathf.Pow(1f - k, 2f));
                if (ring != null) ring.localScale = new Vector3(r, 0.06f, r);
                yield return null;
            }
            if (ring != null) ring.gameObject.SetActive(false);
        }

        void FireProjectile(Vector3 origin, Vector3 dir, float speed, float life, float damage, AbilityType kind, float radius, Material mat)
        {
            var go = new GameObject("EnergyProjectile_" + kind);
            var proj = go.AddComponent<EnergyProjectile>();
            proj.Launch(origin, dir, speed, life, damage, kind, radius, mat);
        }
    }
}
