using System;
using RealmBreaker;

namespace RealmBreaker.Logic
{
    /// <summary>Puan ve istatistik defteri (UnityEngine'den bağımsız saf mantık).</summary>
    public sealed class ScoreLedger
    {
        public int Total { get; private set; }
        public int SmallKilled { get; private set; }
        public int LargeKilled { get; private set; }
        public int CrystalsBroken { get; private set; }
        public int BossKilled { get; private set; }

        public void Reset()
        {
            Total = 0;
            SmallKilled = 0;
            LargeKilled = 0;
            CrystalsBroken = 0;
            BossKilled = 0;
        }

        public int RegisterMonsterKill(MonsterType type)
        {
            switch (type)
            {
                case MonsterType.Small:
                    SmallKilled++;
                    return Add(ScoreRules.SmallMonster);
                case MonsterType.Large:
                    LargeKilled++;
                    return Add(ScoreRules.LargeMonster);
                case MonsterType.Boss:
                    BossKilled++;
                    return Add(ScoreRules.Boss);
                default:
                    return 0;
            }
        }

        public int RegisterCrystalBreak()
        {
            CrystalsBroken++;
            return Add(ScoreRules.Crystal);
        }

        public int Add(int delta)
        {
            if (delta == 0) return 0;
            Total += delta;
            return delta;
        }
    }
}
