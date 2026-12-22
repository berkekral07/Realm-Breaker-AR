using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// AR sahnesindeki GameManager GameObject'ine eklenmişse (veya sahne kökünde yoksa)
    /// Gauntlet + UI'ı runtime'da kurar. GameManager.Awake sırasına karşı dayanıklıdır.
    /// </summary>
    public sealed class SceneBootstrapper : MonoBehaviour
    {
        void Awake()
        {
            var gm = GameManager.Instance;
            if (gm == null) gm = FindFirstObjectByType<GameManager>();
            if (gm == null)
            {
                var go = new GameObject("GameManager");
                gm = go.AddComponent<GameManager>();
            }
            if (FindFirstObjectByType<GauntletController>() == null)
            {
                var gGo = new GameObject("GauntletController");
                gGo.AddComponent<GauntletController>();
            }
            if (FindFirstObjectByType<UIManager>() == null)
            {
                var uGo = new GameObject("UIManager");
                uGo.AddComponent<UIManager>();
            }
        }
    }
}
