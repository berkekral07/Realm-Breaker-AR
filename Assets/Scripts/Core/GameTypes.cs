using UnityEngine;

namespace RealmBreaker
{
    public enum GamePhase
    {
        Menu,
        Scanning,
        Stage1,
        Stage2,
        Boss,
        Victory,
        Defeat
    }

    public enum MonsterType
    {
        Small,
        Large,
        Boss
    }

    public enum AbilityType
    {
        PurpleBolt = 0,
        Freeze = 1,
        Blast = 2
    }

    public sealed class GameStats
    {
        public int smallKilled;
        public int largeKilled;
        public int crystalsBroken;
        public int bossKilled;
    }

    public enum DamageSource
    {
        PurpleBolt,
        Blast,
        Debug
    }

    /// <summary>Bir hedefe verilen hasar paketi.</summary>
    public struct DamageInfo
    {
        public float amount;
        public DamageSource source;
        public Vector3 point;

        public DamageInfo(float amount, DamageSource source, Vector3 point)
        {
            this.amount = amount;
            this.source = source;
            this.point = point;
        }
    }

    /// <summary>Enerji saldırılarıyla vurulabilen her şey (canavar, kristal...).</summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        float HitRadius { get; }
        Vector3 AimPoint { get; }
        void ApplyHit(DamageInfo info);
    }

    /// <summary>Dondurulabilen hedefler (canavarlar).</summary>
    public interface IFreezable
    {
        bool IsFrozen { get; }
        void ApplyFreeze(float duration);
    }

    /// <summary>AR zemin düzlemi: nokta + normal. Tüm dünya-üstü hareketler bu düzleme izdüşürülür.</summary>
    public readonly struct GroundPlane
    {
        public readonly Vector3 Point;
        public readonly Vector3 Normal;

        public GroundPlane(Vector3 point, Vector3 normal)
        {
            Point = point;
            Normal = normal.sqrMagnitude < 1e-4f ? Vector3.up : normal.normalized;
        }

        public Vector3 Project(Vector3 p) => p - Normal * Vector3.Dot(p - Point, Normal);

        public Vector3 Flat(Vector3 v) => v - Normal * Vector3.Dot(v, Normal);

        public float Distance(Vector3 a, Vector3 b) => Vector3.Distance(Project(a), Project(b));

        public bool IsValid => Normal.sqrMagnitude > 0.5f;
    }

    public static class ScoreRules
    {
        public const int SmallMonster = 10;
        public const int LargeMonster = 20;
        public const int Crystal = 5;
        public const int Boss = 50;
    }

    /// <summary>Oyunun görsel paleti (koyu bilim kurgu, mor enerji teması).</summary>
    public static class Palette
    {
        public static readonly Color Purple = new Color(0.66f, 0.25f, 1.00f, 1f);
        public static readonly Color Magenta = new Color(1.00f, 0.20f, 0.85f, 1f);
        public static readonly Color Cyan = new Color(0.25f, 0.85f, 1.00f, 1f);
        public static readonly Color Red = new Color(1.00f, 0.22f, 0.25f, 1f);
        public static readonly Color Violet = new Color(0.42f, 0.16f, 0.75f, 1f);
        public static readonly Color MonsterBody = new Color(0.20f, 0.10f, 0.30f, 1f);
        public static readonly Color MonsterBelly = new Color(0.42f, 0.16f, 0.48f, 1f);
        public static readonly Color MonsterSpike = new Color(0.10f, 0.55f, 0.42f, 1f);
        public static readonly Color Eye = new Color(1.00f, 0.86f, 0.20f, 1f);
        public static readonly Color Crystal = new Color(0.35f, 0.95f, 1.00f, 1f);
        public static readonly Color UiDark = new Color(0.04f, 0.03f, 0.09f, 0.86f);
        public static readonly Color UiPanel = new Color(0.09f, 0.06f, 0.17f, 0.92f);
        public static readonly Color UiAccent = new Color(0.72f, 0.36f, 1.00f, 1f);
        public static readonly Color UiText = new Color(0.94f, 0.92f, 1.00f, 1f);
    }
}
