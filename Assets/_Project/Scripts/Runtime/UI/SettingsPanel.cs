using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Panneau Options (utilisé par le menu pause et l'écran titre) : volume de la musique et des sons,
    /// disposition et affichage des commandes tactiles. Les choix sont gardés sur l'appareil (<see cref="GameSettings"/>).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider musicSlider;
        [SerializeField] Slider sfxSlider;
        [SerializeField] Button layoutButton;
        [SerializeField] TMP_Text layoutLabel;
        [SerializeField] Button visibilityButton;
        [SerializeField] TMP_Text visibilityLabel;
        [SerializeField] Button backButton;

        /// <summary>Le joueur a cliqué sur Retour.</summary>
        public event Action Closed;

        void Awake()
        {
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
            if (layoutButton != null) layoutButton.onClick.AddListener(NextLayout);
            if (visibilityButton != null) visibilityButton.onClick.AddListener(NextVisibility);
            if (backButton != null) backButton.onClick.AddListener(() => Closed?.Invoke());
        }

        void OnEnable() => Refresh();

        static TouchLayout CurrentLayout
        {
            get
            {
                var controls = FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include);
                return controls != null ? controls.CurrentLayout : GameSettings.GetTouchLayout(TouchLayout.Joystick);
            }
        }

        void NextLayout()
        {
            GameSettings.SetTouchLayout(CurrentLayout == TouchLayout.Joystick ? TouchLayout.Arrows : TouchLayout.Joystick);
            Refresh();
        }

        void NextVisibility()
        {
            GameSettings.TouchVisibility = (TouchVisibility)(((int)GameSettings.TouchVisibility + 1) % 3);
            Refresh();
        }

        void Refresh()
        {
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (layoutLabel != null) layoutLabel.text = $"Commandes : {GameSettings.Label(CurrentLayout)}";
            if (visibilityLabel != null) visibilityLabel.text = $"Afficher les commandes : {GameSettings.Label(GameSettings.TouchVisibility)}";
        }
    }
}
