using System.Collections;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>Kırılabilir enerji kristali. İlk kırılışta bir kez puan verir.</summary>
    public sealed class CrystalController : MonoBehaviour, IDamageable
    {
        public bool IsAlive => !_broken;
        public float HitRadius => 0.11f;
        public Vector3 AimPoint => transform.position + Vector3.up * 0.08f;

        GameManager _game;
        bool _broken;
        Transform _spinRoot;
        ParticleSystem _shards;

        public void Initialize(GameManager game)
        {
            _game = game;
            _spinRoot = transform.Find("SpinRoot");
            SpawnSparkle();
        }

        void SpawnSparkle()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Sparkle";
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.08f;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = MaterialBank.Shared.Cyan;
        }

        void Update()
        {
            if (_broken) return;
            if (_spinRoot != null) _spinRoot.Rotate(0f, 45f * Time.deltaTime, 0f, Space.Self);
        }

        public void ApplyHit(DamageInfo info)
        {
            if (_broken) return;
            _broken = true;
            AudioBank.Play("crystal_break", 0.45f);
            ExplodeShards(info.point);
            if (_game != null)
            {
                _game.UnregisterTarget(this);
                _game.Events.RaiseCrystalBroken(transform.position);
                _game.OnCrystalBroken(transform.position);
            }
            StartCoroutine(BreakAnim());
        }

        void ExplodeShards(Vector3 point)
        {
            var go = new GameObject("CrystalShards");
            go.transform.position = point == default ? transform.position : point;
            _shards = go.AddComponent<ParticleSystem>();
            var main = _shards.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.9f;
            main.startSpeed = 1.4f;
            main.startSize = 0.05f;
            main.gravityModifier = 0.6f;
            main.maxParticles = 24;
            var em = _shards.emission;
            em.enabled = true;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)22) });
            var rend = _shards.GetComponent<ParticleSystemRenderer>();
            if (rend != null) rend.sharedMaterial = MaterialBank.Shared.Cyan;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            _shards.Play();
            Destroy(go, 1.6f);
            _shards = null;
        }

        IEnumerator BreakAnim()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 4f;
                float k = 1f - Mathf.Clamp01(t);
                transform.localScale = start * k;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
