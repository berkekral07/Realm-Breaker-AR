using System.Collections;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Tek bir yaratığın yaşam döngüsü: sağlık, hareket, saldırı, dondurma, ölüm.
    /// Hareket: oyuncuya (kamera) zemin düzlemi üzerinde kontrollü yaklaşma (NavMesh yok).
    /// </summary>
    public sealed class MonsterController : MonoBehaviour, IDamageable, IFreezable
    {
        public MonsterType Type { get; private set; }
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float Speed { get; private set; }
        public float Damage { get; private set; }
        public float Radius { get; private set; }
        public GroundPlane Ground { get; private set; }
        public bool IsFrozen => _frozen;
        public bool IsAlive => !_dead && CurrentHealth > 0f;

        public float HitRadius => Radius * 1.35f;
        public Vector3 AimPoint => transform.position + GroundNormal * (Radius * 0.9f);

        GameManager _game;
        Transform _bodyRoot;
        Material _bodyMat;
        GameObject _iceShell;
        float _frozenUntil;
        bool _frozen;
        bool _dead;
        float _attackCooldown;
        float _wobbleSeed;
        Vector3 _homeCenter;

        public void Initialize(GameManager game, MonsterType type)
        {
            if (_game != null) return; // idempotent (Factory.Configure zaten çağırdı)
            _game = game;
            if (MaxHealth <= 0f)
            {
                var cfg = game != null ? game.config : new GameConfig();
                float h = type == MonsterType.Boss ? cfg.bossHealth : type == MonsterType.Large ? cfg.largeHealth : cfg.smallHealth;
                float sp = type == MonsterType.Boss ? cfg.bossSpeed : type == MonsterType.Large ? cfg.largeSpeed : cfg.smallSpeed;
                float dm = type == MonsterType.Boss ? cfg.bossDamage : type == MonsterType.Large ? cfg.largeDamage : cfg.smallDamage;
                float rd = type == MonsterType.Boss ? cfg.bossRadius : type == MonsterType.Large ? cfg.largeRadius : cfg.smallRadius;
                Configure(type, Mathf.RoundToInt(h), sp, dm, rd, Ground.IsValid ? Ground : new GroundPlane(transform.position, transform.up));
            }
            if (_game != null) _game.Events.RaiseMonsterHealthChanged(Type, CurrentHealth, MaxHealth);
        }

        public void Configure(MonsterType type, int maxHealth, float speed, float damage, float radius, GroundPlane ground)
        {
            Type = type;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            Speed = speed;
            Damage = damage;
            Radius = radius;
            Ground = ground;
            _dead = false;
            _frozen = false;
            _frozenUntil = 0f;
            _attackCooldown = 0.4f;
            _wobbleSeed = Random.Range(0f, 100f);
            _homeCenter = ground.IsValid ? ground.Project(transform.position) : transform.position;
            _bodyMat = MaterialBank.Shared.MonsterBody;
            _game = GameManager.Instance;
            if (_game != null) _game.Events.RaiseMonsterHealthChanged(type, CurrentHealth, MaxHealth);
        }

        public void SetBodyRoot(Transform bodyRoot) { _bodyRoot = bodyRoot; }

        void Start()
        {
            _game = _game != null ? _game : GameManager.Instance;
            if (_game != null) _game.Events.RaiseMonsterHealthChanged(Type, CurrentHealth, MaxHealth);
            StartCoroutine(SpawnPop());
        }

        IEnumerator SpawnPop()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            transform.localScale = start * 0.05f;
            while (t < 1f)
            {
                t += Time.deltaTime * 3.5f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
                transform.localScale = start * (0.05f + 0.95f * e);
                yield return null;
            }
            transform.localScale = start;
        }

        Vector3 GroundNormal => Ground.IsValid ? Ground.Normal : Vector3.up;

        void Update()
        {
            if (_dead) return;
            float now = Time.time;
            if (_frozen && now >= _frozenUntil)
            {
                _frozen = false;
                if (_iceShell != null) _iceShell.SetActive(false);
                if (_game != null && _game.verbose) Debug.Log("[RB] " + Type + " çözüldü.");
            }

            // Yalpalama (organik his)
            if (_bodyRoot != null && !_frozen)
            {
                float wob = Mathf.Sin(now * 3.1f + _wobbleSeed) * 0.06f;
                _bodyRoot.rotation = Quaternion.AngleAxis(wob * 30f, GroundNormal);
            }

            if (_frozen || _game == null || !_game.IsPlaying) return;

            Vector3 playerPos = _game.ArCamera != null ? _game.ArCamera.transform.position : transform.position;
            Vector3 toPlayer = Ground.Project(playerPos) - Ground.Project(transform.position);
            float dist = toPlayer.magnitude;
            float attackRange = _game.config.monsterAttackRange + Radius; // merkez-merkez mesafe

            if (dist > attackRange && Speed > 0f)
            {
                Vector3 dir = toPlayer / Mathf.Max(dist, 0.0001f);
                float step = Speed * Time.deltaTime * (Type == MonsterType.Boss && IsBossEnraged() ? 1.35f : 1f);
                Vector3 next = Ground.Project(transform.position) + dir * step;
                transform.position = next + GroundNormal * 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion target = Quaternion.LookRotation(dir, GroundNormal);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 6f);
                }
                _attackCooldown = Mathf.Max(_attackCooldown, _game.config.monsterAttackInterval * 0.6f);
            }
            else
            {
                _attackCooldown -= Time.deltaTime;
                if (_attackCooldown <= 0f && dist <= attackRange * 1.15f)
                {
                    _game.DamagePlayer(Damage);
                    _attackCooldown = _game.config.monsterAttackInterval;
                    AudioBank.Play("player_hurt", 0.25f);
                    if (_bodyRoot != null) StartCoroutine(Lunge());
                }
            }
        }

        IEnumerator Lunge()
        {
            if (_bodyRoot == null) yield break;
            Vector3 p0 = _bodyRoot.localPosition;
            _bodyRoot.localPosition = p0 + _bodyRoot.forward * (Radius * 0.35f);
            yield return new WaitForSeconds(0.12f);
            _bodyRoot.localPosition = p0;
        }

        bool IsBossEnraged() => Type == MonsterType.Boss && MaxHealth > 0f && CurrentHealth / MaxHealth < 0.35f;

        public void ApplyHit(DamageInfo info)
        {
            if (_dead || CurrentHealth <= 0f) return;
            CurrentHealth -= info.amount;
            if (_game != null)
            {
                _game.Events.RaiseMonsterHealthChanged(Type, Mathf.Max(0f, CurrentHealth), MaxHealth);
                _game.Events.RaiseDamageNumber(info.point);
            }
            AudioBank.Play(Type == MonsterType.Boss ? "boss_hit" : "monster_hit", 0.3f);
            if (CurrentHealth <= 0f) Die();
        }

        public void ApplyFreeze(float duration)
        {
            if (_dead) return;
            _frozen = true;
            _frozenUntil = Time.time + Mathf.Max(0f, duration);
            EnsureIceShell();
            if (_iceShell != null) _iceShell.SetActive(true);
        }

        void EnsureIceShell()
        {
            if (_iceShell != null) return;
            _iceShell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _iceShell.name = "IceShell";
            _iceShell.transform.SetParent(transform, false);
            _iceShell.transform.localScale = Vector3.one * 2.2f;
            var col = _iceShell.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = _iceShell.GetComponent<Renderer>();
            if (mr != null) mr.sharedMaterial = MaterialBank.Shared.Ice;
            _iceShell.SetActive(false);
        }

        void Die()
        {
            if (_dead) return;
            _dead = true;
            AudioBank.Play("monster_die", 0.4f);
            if (_game != null)
            {
                _game.UnregisterTarget(this);
                _game.Events.RaiseMonsterDied(Type, transform.position);
                _game.OnMonsterDied(Type);
            }
            StartCoroutine(DeathAnim());
        }

        IEnumerator DeathAnim()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            if (_bodyRoot != null)
            {
                while (t < 1f)
                {
                    t += Time.deltaTime * 3f;
                    float k = 1f - Mathf.Clamp01(t);
                    transform.localScale = start * k;
                    if (_bodyRoot != null) _bodyRoot.Rotate(0f, 0f, 160f * Time.deltaTime, Space.Self);
                    yield return null;
                }
            }
            Destroy(gameObject);
        }
    }
}
