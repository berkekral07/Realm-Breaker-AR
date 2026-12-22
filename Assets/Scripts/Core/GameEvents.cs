using System;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Sistemler arası gevşek bağlı olay veri yolu. Sahne içi tek örnek (GameManager tarafından oluşturulur).
    /// </summary>
    public sealed class GameEvents : MonoBehaviour
    {
        public static GameEvents Instance { get; private set; }

        public event Action<GamePhase> PhaseChanged;
        public event Action<MonsterType, Vector3> MonsterSpawned;
        public event Action<MonsterType, Vector3> MonsterDied;
        public event Action<Vector3> CrystalSpawned;
        public event Action<Vector3> CrystalBroken;
        public event Action<MonsterType, float, float> MonsterHealthChanged;
        public event Action<float> BossPhaseChanged;          // 0..1 (1 = ilk aşama)
        public event Action<int, int> PlayerHealthChanged;
        public event Action<AbilityType, float> AbilityUsed;
        public event Action<AbilityType, float, float> AbilityCooldownChanged; // tür, kalan, toplam
        public event Action<AbilityType> AbilitySelected;
        public event Action<string> ToastRequested;
        public event Action PortalPlaced;
        public event Action PortalOpening;
        public event Action PortalOpened;
        public event Action PortalClosed;
        public event Action WaveChanged;
        public event Action<Vector3> DamageNumberRequested;
        public event Action GameStarted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RaisePhaseChanged(GamePhase p) => PhaseChanged?.Invoke(p);
        public void RaiseMonsterSpawned(MonsterType t, Vector3 pos) => MonsterSpawned?.Invoke(t, pos);
        public void RaiseMonsterDied(MonsterType t, Vector3 pos) => MonsterDied?.Invoke(t, pos);
        public void RaiseCrystalSpawned(Vector3 pos) => CrystalSpawned?.Invoke(pos);
        public void RaiseCrystalBroken(Vector3 pos) => CrystalBroken?.Invoke(pos);
        public void RaiseMonsterHealthChanged(MonsterType t, float cur, float max) => MonsterHealthChanged?.Invoke(t, cur, max);
        public void RaiseBossPhaseChanged(float normalized) => BossPhaseChanged?.Invoke(normalized);
        public void RaisePlayerHealthChanged(int cur, int max) => PlayerHealthChanged?.Invoke(cur, max);
        public void RaiseAbilityUsed(AbilityType t, float cd) => AbilityUsed?.Invoke(t, cd);
        public void RaiseAbilityCooldownChanged(AbilityType t, float remaining, float total) => AbilityCooldownChanged?.Invoke(t, remaining, total);
        public void RaiseAbilitySelected(AbilityType t) => AbilitySelected?.Invoke(t);
        public void RaiseToast(string msg) => ToastRequested?.Invoke(msg);
        public void RaisePortalPlaced() => PortalPlaced?.Invoke();
        public void RaisePortalOpening() => PortalOpening?.Invoke();
        public void RaisePortalOpened() => PortalOpened?.Invoke();
        public void RaisePortalClosed() => PortalClosed?.Invoke();
        public void RaiseWaveChanged() => WaveChanged?.Invoke();
        public void RaiseDamageNumber(Vector3 pos) => DamageNumberRequested?.Invoke(pos);
        public void RaiseGameStarted() => GameStarted?.Invoke();
    }
}
