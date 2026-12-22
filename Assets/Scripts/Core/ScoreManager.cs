using System;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>Puan ve istatistiklerin tek kaynağı. Aynı nesne ilk kez yok edildiğinde bir kez puan verir.</summary>
    public sealed class ScoreManager : MonoBehaviour
    {
        public int Total { get; private set; }
        public GameStats Stats { get; private set; } = new GameStats();

        /// <summary>(yeni toplam, eklenen puan)</summary>
        public event Action<int, int> ScoreChanged;

        public void ResetAll()
        {
            Total = 0;
            Stats = new GameStats();
            ScoreChanged?.Invoke(Total, 0);
        }

        public void RegisterMonsterKill(MonsterType type)
        {
            int delta;
            switch (type)
            {
                case MonsterType.Small:
                    Stats.smallKilled++;
                    delta = ScoreRules.SmallMonster;
                    break;
                case MonsterType.Large:
                    Stats.largeKilled++;
                    delta = ScoreRules.LargeMonster;
                    break;
                case MonsterType.Boss:
                    Stats.bossKilled++;
                    delta = ScoreRules.Boss;
                    break;
                default:
                    return;
            }
            AddScore(delta);
        }

        public void RegisterCrystalBroken()
        {
            Stats.crystalsBroken++;
            AddScore(ScoreRules.Crystal);
        }

        public void AddScore(int delta)
        {
            if (delta == 0) return;
            Total += delta;
            ScoreChanged?.Invoke(Total, delta);
        }
    }
}
