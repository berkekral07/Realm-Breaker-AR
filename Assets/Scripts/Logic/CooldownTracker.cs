using System.Collections.Generic;

namespace RealmBreaker.Logic
{
    /// <summary>Yetenek bekleme sürelerini yönetir (saf mantık, test edilebilir).</summary>
    public sealed class CooldownTracker
    {
        readonly Dictionary<int, float> _readyAt = new Dictionary<int, float>();
        readonly Dictionary<int, float> _duration = new Dictionary<int, float>();

        public void SetDuration(int key, float seconds)
        {
            _duration[key] = seconds < 0f ? 0f : seconds;
        }

        /// <summary>Şu anda kullanılabilir mi? (now: oyun içi zaman)</summary>
        public bool IsReady(int key, float now)
        {
            float readyAt;
            return !_readyAt.TryGetValue(key, out readyAt) || now >= readyAt;
        }

        /// <summary>Kullanılabiliyorsa başlat ve true döndür.</summary>
        public bool TryUse(int key, float now)
        {
            if (!IsReady(key, now)) return false;
            float dur;
            _duration.TryGetValue(key, out dur);
            _readyAt[key] = now + dur;
            return true;
        }

        public float Remaining(int key, float now)
        {
            float readyAt;
            if (!_readyAt.TryGetValue(key, out readyAt)) return 0f;
            float rem = readyAt - now;
            return rem > 0f ? rem : 0f;
        }

        /// <summary>0..1 arası doluluk (1 = hazır).</summary>
        public float Normalized(int key, float now)
        {
            float dur;
            if (!_duration.TryGetValue(key, out dur) || dur <= 0f) return 1f;
            float rem = Remaining(key, now);
            return 1f - (rem / dur);
        }

        public void ResetAll()
        {
            _readyAt.Clear();
        }
    }
}
