using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Game.UI
{
    /// <summary>Petits utilitaires partagés par les menus et les commandes tactiles.</summary>
    public static class UISupport
    {
        /// <summary>
        /// Les boutons et le joystick ont besoin d'un EventSystem (Input System) dans la scène.
        /// On le crée s'il manque, pour que chaque prefab de menu marche seul.
        /// </summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
