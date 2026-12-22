using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Boss faz takibi: sağlık yüzdesine göre faz değişimi olayını tetikler
    /// ve MonsterController'ın can barını besler. Ayrı faz state'i buradadır.
    /// </summary>
    public sealed class BossController : MonoBehaviour
    {
        MonsterController _monster;
        float _lastPhase = 1f;
        bool _warned50;

        public void Attach(MonsterController monster)
        {
            _monster = monster;
            if (_monster != null && _monster.Type == MonsterType.Boss)
            {
                var gm = GameManager.Instance;
                if (gm != null)
                    gm.Events.MonsterHealthChanged += OnHealth;
                ReportPhase();
            }
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.Events.MonsterHealthChanged -= OnHealth;
        }

        void OnHealth(MonsterType type, float current, float max)
        {
            if (type != MonsterType.Boss || _monster == null) return;
            ReportPhase();
            float ratio = max > 0f ? current / max : 0f;
            if (!_warned50 && ratio < 0.5f)
            {
                _warned50 = true;
                var gm = GameManager.Instance;
                if (gm != null) gm.Events.RaiseToast("Boss öfkelendi! Saldırı hızı arttı.");
                AudioBank.Play("boss_roar", 0.5f);
            }
        }

        void ReportPhase()
        {
            if (_monster == null || _monster.MaxHealth <= 0f) return;
            float ratio = _monster.CurrentHealth / _monster.MaxHealth;
            if (Mathf.Abs(ratio - _lastPhase) > 0.02f) _lastPhase = ratio;
            var gm = GameManager.Instance;
            if (gm != null) gm.Events.RaiseBossPhaseChanged(ratio);
        }
    }
}
