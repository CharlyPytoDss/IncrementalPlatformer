using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Commandes tactiles à l'écran pour jouer sur téléphone (prefab Prefabs/UI/TouchControls).
    ///
    /// Elles utilisent les composants "On-Screen Stick" et "On-Screen Button" de l'Input System :
    /// ils imitent une manette (stick gauche, bouton A pour sauter, bouton X pour le dash).
    /// Le joueur n'a donc rien de spécial à faire : le tactile passe par les mêmes entrées que la manette.
    ///
    /// Deux dispositions (choisies dans le menu Options) :
    ///  - Joystick : un stick à gauche (déplacement + visée du dash 8 directions) ;
    ///  - Flèches : ◀ ▶ à gauche, et ▲ ▼ quand le dash 8 directions est débloqué.
    /// Le bouton Dash n'apparaît qu'une fois le dash débloqué.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [Tooltip("Disposition utilisée tant que le joueur n'en a pas choisi une dans les options.")]
        [SerializeField] TouchLayout defaultLayout = TouchLayout.Joystick;

        [Header("Éléments (dans ce prefab)")]
        [SerializeField] GameObject root;
        [SerializeField] GameObject joystick;
        [SerializeField] GameObject arrows;
        [Tooltip("Flèches haut/bas : affichées en disposition Flèches quand le dash 8 directions est débloqué.")]
        [SerializeField] GameObject verticalArrows;
        [SerializeField] GameObject jumpButton;
        [SerializeField] GameObject dashButton;

        PlayerAbilities _abilities;

        public TouchLayout CurrentLayout => GameSettings.GetTouchLayout(defaultLayout);

        void Awake()
        {
            UISupport.EnsureEventSystem();
            _abilities = FindAnyObjectByType<PlayerAbilities>();
        }

        void Update()
        {
            bool show = GameSettings.ShowTouchControls;
            SetActive(root, show);
            if (!show) return;

            bool useArrows = CurrentLayout == TouchLayout.Arrows;
            bool hasDash = _abilities == null || _abilities.dash;
            bool directional = _abilities != null && _abilities.dash && _abilities.directionalDash;

            SetActive(joystick, !useArrows);
            SetActive(arrows, useArrows);
            SetActive(verticalArrows, useArrows && directional);
            SetActive(jumpButton, true);
            SetActive(dashButton, hasDash);
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
