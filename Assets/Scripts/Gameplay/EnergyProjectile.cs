using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Enerji mermisi. Fiziksel collider yerine segment-tabanlı vuruş testi kullanır
    /// (AR'de küçük hedeflerde kaçırma yok). Vuruşta IDamageable.ApplyHit çağırır.
    /// </summary>
    public sealed class EnergyProjectile : MonoBehaviour
    {
        public DamageInfo Damage { get; private set; }
        public AbilityType Kind { get; private set; }
        public float Radius { get; private set; }

        float _life;
        float _speed;
        Vector3 _prevPos;
        ParticleSystem _trail;

        public void Launch(Vector3 from, Vector3 direction, float speed, float life,
            float damageAmount, AbilityType kind, float radius, Material mat)
        {
            transform.position = from;
            Kind = kind;
            _speed = speed;
            _life = life;
            Radius = radius;
            Damage = new DamageInfo(damageAmount, kind == AbilityType.Blast ? DamageSource.Blast : DamageSource.PurpleBolt, from);
            _prevPos = from;
            transform.rotation = direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction.normalized, Vector3.up)
                : Quaternion.identity;
            BuildVisual(mat, kind);
        }

        void BuildVisual(Material mat, AbilityType kind)
        {
            // Temel çekirdek
            var core = GameObject.CreatePrimitive(kind == AbilityType.Freeze ? PrimitiveType.Sphere : PrimitiveType.Sphere);
            core.name = "Core";
            core.transform.SetParent(transform, false);
            core.transform.localScale = Vector3.one * (kind == AbilityType.Freeze ? 0.05f : 0.045f);
            var col = core.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = core.GetComponent<Renderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;

            // İz (trail)
            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(transform, false);
            _trail = trailGo.AddComponent<ParticleSystem>();
            var main = _trail.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.28f;
            main.startSpeed = 0f;
            main.startSize = kind == AbilityType.Freeze ? 0.035f : 0.05f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = _trail.emission;
            em.enabled = true;
            em.rateOverTime = 60f;
            var rend = _trail.GetComponent<ParticleSystemRenderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.alignment = ParticleSystemRenderSpace.View;
            _trail.Play();
        }

        void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) { Despawn(true); return; }

            Vector3 step = transform.forward * (_speed * Time.deltaTime);
            Vector3 next = transform.position + step;

            // Segment (önceki konum -> yeni konum) boyunca hedef kontrolü
            var gm = GameManager.Instance;
            if (gm != null && gm.Targets != null)
            {
                IDamageable best = null;
                float bestT = float.MaxValue;
                foreach (var t in gm.Targets)
                {
                    if (t == null || !t.IsAlive) continue;
                    if (TrySegmentHit(_prevPos, next, t.AimPoint, t.HitRadius * 1.15f + Radius, out float tt) && tt < bestT)
                    {
                        bestT = tt;
                        best = t;
                    }
                }
                if (best != null)
                {
                    Vector3 hitPoint = Vector3.Lerp(_prevPos, next, bestT);
                    var info = Damage;
                    info.point = hitPoint;
                    // Dondurma bu mermiyle taşınır
                    if (Kind == AbilityType.Freeze && best is IFreezable fz)
                        fz.ApplyFreeze(GameManager.Instance.config.freezeDuration);
                    best.ApplyHit(info);
                    Despawn(true);
                    return;
                }
            }

            _prevPos = transform.position;
            transform.position = next;
        }

        static bool TrySegmentHit(Vector3 a, Vector3 b, Vector3 center, float radius, out float t)
        {
            Vector3 ab = b - a;
            Vector3 ac = center - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-8f) { t = 0f; return ac.sqrMagnitude <= radius * radius; }
            t = Mathf.Clamp01(Vector3.Dot(ac, ab) / len2);
            Vector3 closest = a + ab * t;
            return Vector3.Distance(closest, center) <= radius;
        }

        void Despawn(bool withSparks)
        {
            if (withSparks)
            {
                var go = new GameObject("HitSparks");
                go.transform.position = transform.position;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = false; main.playOnAwake = false;
                main.startLifetime = 0.35f; main.startSpeed = 0.7f; main.startSize = 0.035f;
                main.maxParticles = 12; main.gravityModifier = 0.2f;
                var em = ps.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)10) });
                var rend = ps.GetComponent<ParticleSystemRenderer>();
                if (rend != null) rend.sharedMaterial = Kind == AbilityType.Freeze ? MaterialBank.Shared.Cyan : MaterialBank.Shared.Purple;
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                ps.Play();
                Destroy(go, 0.8f);
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_trail != null) Destroy(_trail.gameObject, 0.4f);
        }
    }
}
