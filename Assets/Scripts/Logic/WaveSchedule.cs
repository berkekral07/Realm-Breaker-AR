using System.Collections.Generic;

namespace RealmBreaker.Logic
{
    /// <summary>Aşama 3 (boss) öncesi üretim sıralarını üretir.</summary>
    public static class WaveSchedule
    {
        /// <summary>Aşama 1: sırayla küçük canavarlar.</summary>
        public static List<MonsterType> BuildStage1(int smallCount)
        {
            var list = new List<MonsterType>(smallCount < 0 ? 0 : smallCount);
            for (int i = 0; i < smallCount; i++) list.Add(MonsterType.Small);
            return list;
        }

        /// <summary>Aşama 2: küçük ve büyük canavarlar dönüşümlü karışık.</summary>
        public static List<MonsterType> BuildStage2(int smallCount, int largeCount)
        {
            var list = new List<MonsterType>(smallCount + largeCount);
            int s = smallCount < 0 ? 0 : smallCount;
            int l = largeCount < 0 ? 0 : largeCount;
            while (s > 0 || l > 0)
            {
                if (l > 0) { list.Add(MonsterType.Large); l--; }
                if (s > 0) { list.Add(MonsterType.Small); s--; }
                if (s > 0) { list.Add(MonsterType.Small); s--; }
            }
            return list;
        }
    }
}
