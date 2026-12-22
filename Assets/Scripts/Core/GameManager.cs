using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using RealmBreaker.Logic;

namespace RealmBreaker
{
    /// <summary>
    /// Oyunun merkezi yöneticisi: fazlar, dalgalar, oyuncu canı, skor köprüsü.
    /// AR ve simülasyon (masaüstü) sürümlerinde aynı çekirdek çalışır.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] public GameConfig config = new GameConfig();
        [SerializeField] public bool useArPlacement = true;
        [SerializeField] public bool allowFallbackPlacement = true;
        [SerializeField] public bool verbose = true;

        public GameEvents Events { get; private set; }
        public ScoreManager Score { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        public int PlayerHealth { get; private set; }
        public bool IsPlaying => Phase == GamePhase.Stage1 || Phase == GamePhase.Stage2 || Phase == GamePhase.Boss;

        public ARPlacementManager Placement { get; private set; }
        public PortalController Portal { get; private set; }
        public Camera ArCamera { get; private set; }

        GameInput _input;
        readonly CooldownTracker _cooldowns = new CooldownTracker();
        AbilityType _selectedAbility = AbilityType.PurpleBolt;
        float _playerInvulnUntil;
        bool _bossSpawnRequested;
        bool _built;

        readonly Queue<MonsterType> _spawnQueue = new Queue<MonsterType>();
        float _stageSpawnTimer;
        bool _crystalTimerRunning;
        float _crystalTimer;
        int _crystalsSpawnedThisWave;

        readonly List<IDamageable> _targets = new List<IDamageable>();

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (Events == null) { var go = new GameObject("GameEvents"); Events = go.AddComponent<GameEvents>(); }
            if (Score == null) { var go2 = new GameObject("ScoreManager"); Score = go2.AddComponent<ScoreManager>(); }

            _cooldowns.SetDuration((int)AbilityType.PurpleBolt, config.purpleCooldown);
            _cooldowns.SetDuration((int)AbilityType.Freeze, config.freezeCooldown);
            _cooldowns.SetDuration((int)AbilityType.Blast, config.blastCooldown);

            PlayerHealth = config.playerMaxHealth;
            ArCamera = Camera.main;
            Placement = FindFirstObjectByType<ARPlacementManager>();
            if (Placement == null && useArPlacement)
            {
                Placement = gameObject.AddComponent<ARPlacementManager>();
                if (!Placement.Initialize(this)) Placement = null;
            }
            if (ArCamera == null)
            {
                var xr = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (xr != null) ArCamera = xr.Camera;
            }
            if (ArCamera == null) ArCamera = Camera.main;

            if (_input == null) _input = gameObject.AddComponent<GameInput>();
            if (FindFirstObjectByType<SceneBootstrapper>() == null) gameObject.AddComponent<SceneBootstrapper>();
            _input.ScreenTapped += OnScreenTapped;
            Score.ScoreChanged += OnScoreChanged;
            _built = true;
        }

        void Start()
        {
            if (!_built) return;
            SetPhase(GamePhase.Scanning);
            if (Placement != null) Placement.SetScanning(true);
            HighlightTargets();
        }

        void OnDestroy()
        {
            if (_input != null) _input.ScreenTapped -= OnScreenTapped;
            if (Score != null) Score.ScoreChanged -= OnScoreChanged;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!_built) return;
            if (_input != null && _input.TryGetAbilityKey(out var ab))
                SelectAbility(ab);

            // Cooldown olaylarını UI'a bildir
            float now = Time.time;
            foreach (AbilityType t in new[] { AbilityType.PurpleBolt, AbilityType.Freeze, AbilityType.Blast })
            {
                float total = TotalCooldown(t);
                float rem = _cooldowns.Remaining((int)t, now);
                Events.RaiseAbilityCooldownChanged(t, rem, total);
            }

            if (!IsPlaying) return;

            // Üretim
            if (_spawnQueue.Count > 0 && Portal != null && Portal.IsOpen)
            {
                _stageSpawnTimer -= Time.deltaTime;
                float interval = NextSpawnInterval();
                if (_stageSpawnTimer <= 0f)
                {
                    TrySpawnNext();
                    _stageSpawnTimer = interval;
                }
            }
            else if ((Phase == GamePhase.Stage1 || Phase == GamePhase.Stage2) && _spawnQueue.Count == 0 && AliveMonstersOfPhase() == 0)
            {
                AdvancePhase();
            }

            // Kristaller
            if (_crystalTimerRunning)
            {
                _crystalTimer -= Time.deltaTime;
                if (_crystalTimer <= 0f)
                {
                    SpawnCrystalAroundPortal();
                    _crystalTimer = config.crystalSpawnInterval;
                }
            }

            HighlightTargets();
        }

        // ---------- Faz akışı ----------

        public void ToMenu()
        {
            SetPhase(GamePhase.Menu);
            if (Portal != null) Portal.CloseImmediately();
            _spawnQueue.Clear();
            _crystalTimerRunning = false;
            if (Placement != null) Placement.ClearPlacement();
            Events.RaiseToast("Ana menü");
        }

        public void StartGame()
        {
            Score.ResetAll();
            PlayerHealth = config.playerMaxHealth;
            Events.RaisePlayerHealthChanged(PlayerHealth, config.playerMaxHealth);
            _cooldowns.ResetAll();
            _spawnQueue.Clear();
            _bossSpawnRequested = false;
            _crystalsSpawnedThisWave = 0;
            _crystalTimerRunning = false;
            if (Portal != null) Portal.CloseImmediately();

            if (Placement != null)
            {
                SetPhase(GamePhase.Scanning);
                Events.RaiseToast("Zemini tarayın, sonra ekrana dokunarak portalı yerleştirin.");
                Placement.SetScanning(true);
                Placement.SetPlacementMode(true);
            }
            else
            {
                // Masaüstü: hazırlık bittiğinde otomatik yerleştir (2.5 m ön, 1.2 m aşağı eğim)
                PlacePortalFallback();
            }
            Events.RaiseGameStarted();
        }

        public void OnPortalPlaced()
        {
            if (Portal == null)
            {
                Portal = new GameObject("Portal").AddComponent<PortalController>();
                Portal.Initialize(this);
            }
            else
            {
                Portal.CloseImmediately();
            }
            if (Placement != null && Placement.PlacedPose.HasValue)
            {
                Portal.PlaceAt(PoseToGround(Placement.PlacedPose.Value));
            }
            else
            {
                // AR poz yokken OnPortalPlaced doğrudan çağrıldı: fallback pozunu yaz, sonra yerleştir
                Vector3 fbPos = FallbackPortalPosition(out Quaternion fbRot);
                var fbPose = new Pose(fbPos, fbRot);
                if (Placement != null) Placement.SetPlacedPose(fbPose);
                Portal.PlaceAt(new GroundPlane(fbPos, Vector3.up));
            }
            SetPhase(GamePhase.Stage1);
            Portal.BeginOpen();
            _spawnQueue.Clear();
            foreach (var t in WaveSchedule.BuildStage1(config.stage1SmallCount)) _spawnQueue.Enqueue(t);
            _stageSpawnTimer = 0.2f;
            Events.RaiseWaveChanged();
            Events.RaiseToast("Portal açılıyor! Küçük yaratıklar geliyor!");
            if (verbose) Debug.Log("[RB] Stage1 başladı, kuyruk: " + _spawnQueue.Count);
            _crystalTimerRunning = true;
            _crystalTimer = config.crystalSpawnInterval;
        }

        public void OnPortalOpened()
        {
            Events.RaisePortalOpened();
            if (IsPlaying) _stageSpawnTimer = 0f;
        }

        GroundPlane PoseToGround(Pose pose)
        {
            var up = pose.rotation * Vector3.up;
            if (up.sqrMagnitude < 0.01f) up = Vector3.up;
            return new GroundPlane(pose.position, up);
        }

        Vector3 FallbackPortalPosition(out Quaternion rot)
        {
            rot = Quaternion.identity;
            if (ArCamera != null)
            {
                var fwd = ArCamera.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 pos = ArCamera.transform.position + fwd * 1.6f + Vector3.down * 0.8f;
                var look = ArCamera.transform.position - pos; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(look.normalized, Vector3.up);
                return pos;
            }
            return new Vector3(0f, 0f, 2f);
        }

        void PlacePortalFallback()
        {
            Vector3 pos = FallbackPortalPosition(out Quaternion rot);
            var pose = new Pose(pos, rot);
            if (Placement != null) Placement.SetPlacedPose(pose);
            OnPortalPlaced();
        }

        void AdvancePhase()
        {
            if (Phase == GamePhase.Stage1)
            {
                SetPhase(GamePhase.Stage2);
                _spawnQueue.Clear();
                foreach (var t in WaveSchedule.BuildStage2(config.stage2SmallCount, config.stage2LargeCount)) _spawnQueue.Enqueue(t);
                _stageSpawnTimer = 0.3f;
                _crystalsSpawnedThisWave = 0;
                Events.RaiseWaveChanged();
                Events.RaiseToast("2. AŞAMA – YARATIK İSTİLÂSI! Büyük yaratıklar ve kristaller!");
                if (verbose) Debug.Log("[RB] Stage2 başlıyor, kuyruk: " + _spawnQueue.Count);
                SpawnCrystalAroundPortal();
                SpawnCrystalAroundPortal();
            }
            else if (Phase == GamePhase.Stage2)
            {
                SetPhase(GamePhase.Boss);
                _spawnQueue.Clear();
                _bossSpawnRequested = false;
                _crystalTimerRunning = false;
                Invoke(nameof(SpawnBoss), config.bossSpawnDelay);
                Events.RaiseWaveChanged();
                Events.RaiseToast("SON SAVAŞ! Boss geliyor!");
            }
        }

        void SpawnBoss()
        {
            if (Phase != GamePhase.Boss || _bossSpawnRequested) return;
            _bossSpawnRequested = true;
            SpawnMonster(MonsterType.Boss);
        }

        public void OnMonsterDied(MonsterType type)
        {
            Score.RegisterMonsterKill(type);
            if (type == MonsterType.Boss)
            {
                Victory();
            }
            else if (IsPlaying && TypeCount(type) == 0)
            {
                // Aşama ilerlemesi Update'de kontrol ediliyor (hedefler boşalınca)
            }
        }

        void Victory()
        {
            if (Phase == GamePhase.Victory) return;
            SetPhase(GamePhase.Victory);
            if (Portal != null) Portal.BeginClose();
            Invoke(nameof(ShowVictoryToast), 0.8f);
        }

        void ShowVictoryToast() { Events.RaiseToast("Portal kapatıldı! Zafer!"); }

        public void OnCrystalBroken(Vector3 pos)
        {
            Score.RegisterCrystalBroken();
        }

        public void DamagePlayer(float amount)
        {
            if (Time.time < _playerInvulnUntil) return;
            if (!IsPlaying) return;
            _playerInvulnUntil = Time.time + config.playerInvulnerabilityTime;
            PlayerHealth = Mathf.Max(0, PlayerHealth - Mathf.RoundToInt(amount));
            Events.RaisePlayerHealthChanged(PlayerHealth, config.playerMaxHealth);
            if (PlayerHealth <= 0)
            {
                SetPhase(GamePhase.Defeat);
                Events.RaiseToast("Yenildiniz. Tekrar Deneyin!");
                if (Portal != null) Portal.BeginClose();
            }
        }

        // ---------- Yetenekler ----------

        public AbilityType SelectedAbility => _selectedAbility;
        public bool IsAbilityReady(AbilityType t) => _cooldowns.IsReady((int)t, Time.time);
        public float AbilityRemaining(AbilityType t) => _cooldowns.Remaining((int)t, Time.time);
        public float TotalCooldown(AbilityType t)
        {
            switch (t)
            {
                case AbilityType.PurpleBolt: return config.purpleCooldown;
                case AbilityType.Freeze: return config.freezeCooldown;
                case AbilityType.Blast: return config.blastCooldown;
                default: return 0f;
            }
        }

        public void SelectAbility(AbilityType t)
        {
            _selectedAbility = t;
            Events.RaiseAbilitySelected(t);
        }

        public bool TryUseAbility(AbilityType t)
        {
            if (!IsPlaying) return false;
            return _cooldowns.TryUse((int)t, Time.time);
        }

        void OnScreenTapped(Vector2 screenPos)
        {
            if (Phase == GamePhase.Scanning && Placement != null)
            {
                if (Placement.TryPlaceAtScreenPoint(screenPos))
                {
                    OnPortalPlaced();
                    return;
                }
                Events.RaiseToast("Zemin bulunamadı. Kamerayı hafifçe hareket ettirip tekrar deneyin.");
                return;
            }
            if (IsPlaying)
            {
                // Cooldown kontrolü GauntletController'da (çift tüketimi önlemek için burada değil)
                AttackWithSelected(screenPos);
            }
        }

        void AttackWithSelected(Vector2 screenPos)
        {
            var gauntlet = GauntletController.Instance;
            if (gauntlet == null) return;
            switch (_selectedAbility)
            {
                case AbilityType.PurpleBolt:
                    gauntlet.FirePurple(screenPos);
                    break;
                case AbilityType.Freeze:
                    gauntlet.FireFreeze(screenPos);
                    break;
                case AbilityType.Blast:
                    gauntlet.FireBlast(screenPos);
                    break;
            }
        }

        // ---------- Hedef yönetimi ----------

        public void RegisterTarget(IDamageable t)
        {
            if (t == null) return;
            if (!_targets.Contains(t)) _targets.Add(t);
        }

        public void UnregisterTarget(IDamageable t)
        {
            if (t != null) _targets.Remove(t);
        }

        public IReadOnlyList<IDamageable> Targets => _targets;

        public IDamageable FindTargetNearRay(Vector3 rayOrigin, Vector3 rayDir, float maxDist, float aimTolerance)
        {
            IDamageable best = null;
            float bestScore = float.MaxValue;
            foreach (var t in _targets)
            {
                if (t == null || !t.IsAlive) continue;
                Vector3 toTarget = t.AimPoint - rayOrigin;
                float proj = Vector3.Dot(toTarget, rayDir);
                if (proj < 0.2f || proj > maxDist) continue;
                Vector3 closest = rayOrigin + rayDir * proj;
                float dist = Vector3.Distance(closest, t.AimPoint);
                float score = dist - t.HitRadius * 0.5f;
                if (dist <= t.HitRadius + aimTolerance && score < bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        public void ForEachTargetInRadius(Vector3 center, float radius, Action<IDamageable> action)
        {
            if (action == null) return;
            var copy = new List<IDamageable>(_targets);
            foreach (var t in copy)
            {
                if (t == null || !t.IsAlive) continue;
                if (Vector3.Distance(t.AimPoint, center) <= radius + t.HitRadius) action(t);
            }
        }

        void HighlightTargets()
        {
            // (VFX tarafı: hedefler kendi başlarına parlar; burada ek iş yok.)
        }

        // ---------- Üretim ----------

        float NextSpawnInterval()
        {
            if (_spawnQueue.Count == 0) return 1f;
            var next = _spawnQueue.Peek();
            return next == MonsterType.Large ? config.spawnIntervalLarge : config.spawnIntervalSmall;
        }

        void TrySpawnNext()
        {
            if (_spawnQueue.Count == 0) { return; }
            if (AliveMonsters() >= config.maxAliveMonsters) return;
            var type = _spawnQueue.Dequeue();
            SpawnMonster(type);
        }

        public MonsterController SpawnMonster(MonsterType type)
        {
            if (Portal == null) return null;
            Vector3 pos = Portal.GetSpawnPoint(type);
            var go = MonsterFactory.Create(type, pos, Portal.GroundNormal);
            if (go == null) return null;
            var mc = go.GetComponent<MonsterController>();
            if (mc != null)
            {
                mc.Initialize(this, type);
                RegisterTarget(mc);
                if (type == MonsterType.Boss)
                {
                    Events.RaiseToast("BOSS: Büyük Leechaborn geliyor!");
                }
                Events.RaiseMonsterSpawned(type, pos);
            }
            return mc;
        }

        void SpawnCrystalAroundPortal()
        {
            if (Portal == null) return;
            if (_crystalsSpawnedThisWave >= config.maxCrystals) return;
            Vector3 pos = Portal.GetCrystalPoint();
            if (pos == Vector3.zero) return;
            var go = CrystalFactory.Create(pos, Portal.GroundNormal);
            if (go == null) return;
            var cc = go.GetComponent<CrystalController>();
            if (cc != null)
            {
                cc.Initialize(this);
                RegisterTarget(cc);
                _crystalsSpawnedThisWave++;
                Events.RaiseCrystalSpawned(pos);
            }
        }

        int AliveMonsters() => TypeCount(MonsterType.Small) + TypeCount(MonsterType.Large) + TypeCount(MonsterType.Boss);
        int AliveMonstersOfPhase() => AliveMonsters();

        int TypeCount(MonsterType type)
        {
            int n = 0;
            foreach (var t in _targets)
            {
                if (t is MonsterController mc && mc.IsAlive && mc.Type == type) n++;
            }
            return n;
        }

        void OnScoreChanged(int total, int delta)
        {
            if (verbose && delta != 0) Debug.Log("[RB] Skor: " + total + " (+" + delta + ")");
        }

        void SetPhase(GamePhase p)
        {
            if (Phase == p) return;
            Phase = p;
            Events.RaisePhaseChanged(p);
            if (verbose) Debug.Log("[RB] Faz: " + p);
        }
    }
}
