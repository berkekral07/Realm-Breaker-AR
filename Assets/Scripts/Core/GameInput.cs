using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RealmBreaker
{
    /// <summary>
    /// Dokunmatik/ fare girişlerini soyutlar. UI üzerindeki dokunmalar oyun girdisi sayılmaz.
    /// </summary>
    public sealed class GameInput : MonoBehaviour
    {
        /// <summary>Ekran noktasında (piksel) bir dokunma başladığında tetiklenir.</summary>
        public event Action<Vector2> ScreenTapped;

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            if (!pointer.press.wasPressedThisFrame) return;

            Vector2 pos = pointer.position.ReadValue();
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            ScreenTapped?.Invoke(pos);
        }

        /// <summary>Belirli bir yeteneği seçmek için klavye kısayolu (Editör testi).</summary>
        public bool TryGetAbilityKey(out AbilityType ability)
        {
            ability = AbilityType.PurpleBolt;
            var kb = Keyboard.current;
            if (kb == null) return false;
            if (kb.digit1Key != null && kb.digit1Key.wasPressedThisFrame) { ability = AbilityType.PurpleBolt; return true; }
            if (kb.digit2Key != null && kb.digit2Key.wasPressedThisFrame) { ability = AbilityType.Freeze; return true; }
            if (kb.digit3Key != null && kb.digit3Key.wasPressedThisFrame) { ability = AbilityType.Blast; return true; }
            return false;
        }

        public bool FirePressed =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.spaceKey != null && Keyboard.current.spaceKey.wasPressedThisFrame);
    }
}
