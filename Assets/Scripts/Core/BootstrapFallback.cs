using UnityEngine;

namespace RealmBreaker
{
    /// <summary>AR olmayan yedek sahnede GameManager'ı kurar.</summary>
    public sealed class BootstrapFallback : MonoBehaviour
    {
        void Awake()
        {
            if (GameManager.Instance == null)
                gameObject.AddComponent<GameManager>();
        }
    }
}
