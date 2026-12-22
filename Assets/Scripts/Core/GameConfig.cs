using UnityEngine;

namespace RealmBreaker
{
    /// <summary>Tüm ayarlanabilir oynanış değerleri; Inspector'dan değiştirilebilir (GameManager üzerinden).</summary>
    [System.Serializable]
    public sealed class GameConfig
    {
        [Header("Oyuncu")]
        public int playerMaxHealth = 100;
        public float playerInvulnerabilityTime = 0.9f;
        public float playerDamagePerHit = 8f;
        public float monsterAttackRange = 0.22f;
        public float monsterAttackInterval = 1.1f;

        [Header("Saldırılar")]
        public float purpleDamage = 25f;
        public float purpleCooldown = 0.35f;
        public float purpleProjectileSpeed = 4.5f;
        public float purpleProjectileLife = 1.6f;
        public float blastDamage = 55f;
        public float blastRadius = 1.4f;
        public float blastCooldown = 6f;
        public float freezeDuration = 3.5f;
        public float freezeCooldown = 5f;
        public float freezeRadius = 1.2f;
        public float freezeProjectileSpeed = 4.0f;
        public float freezeProjectileLife = 1.4f;

        [Header("Portal / Üretim")]
        public float portalOpenTime = 1.6f;
        public int maxAliveMonsters = 10;
        public float spawnRingRadius = 0.12f;
        public float spawnRingJitter = 0.25f;
        public float spawnIntervalSmall = 1.6f;
        public float spawnIntervalLarge = 3.5f;
        public float bossSpawnDelay = 1.2f;

        [Header("Canavar İstatistikleri")]
        public float smallHealth = 30f;
        public float smallSpeed = 0.26f;
        public float smallDamage = 6f;
        public float smallRadius = 0.075f;

        public float largeHealth = 90f;
        public float largeSpeed = 0.16f;
        public float largeDamage = 14f;
        public float largeRadius = 0.15f;

        public float bossHealth = 420f;
        public float bossSpeed = 0.13f;
        public float bossDamage = 20f;
        public float bossRadius = 0.26f;

        [Header("Kristaller")]
        public float crystalHealth = 20f;
        public float crystalSpawnInterval = 6f;
        public int crystalsPerWave = 2;
        public int maxCrystals = 5;
        public float crystalSpawnRadiusMin = 0.35f;
        public float crystalSpawnRadiusMax = 0.9f;

        [Header("Dalgalar")]
        public int stage1SmallCount = 5;
        public float stage1SpawnDelay = 0.9f;
        public int stage2SmallCount = 8;
        public int stage2LargeCount = 3;
        public float stage2SpawnDelay = 1.0f;

        [Header("Diğer")]
        public int scorePerSmall = 10;
        public int scorePerLarge = 20;
        public int scorePerCrystal = 5;
        public int scorePerBoss = 50;
        public bool verboseLogging = true;
    }
}
