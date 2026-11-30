using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Disposition des commandes tactiles.</summary>
    public enum TouchLayout
    {
        [InspectorName("Joystick")] Joystick = 0,
        [InspectorName("Flèches")] Arrows = 1,
    }

    /// <summary>Quand afficher les commandes tactiles.</summary>
    public enum TouchVisibility
    {
        [InspectorName("Auto (écran tactile)")] Auto = 0,
        [InspectorName("Toujours")] Always = 1,
        [InspectorName("Jamais")] Never = 2,
    }

    /// <summary>
    /// Options choisies par le joueur (menu Options), gardées sur l'appareil (PlayerPrefs) :
    /// volumes, disposition et affichage des commandes tactiles. Séparées de la sauvegarde de progression :
    /// réinitialiser la progression ne touche pas aux options.
    /// </summary>
    public static class GameSettings
    {
        const string MusicKey = "settings.musicVolume";
        const string SfxKey = "settings.sfxVolume";
        const string LayoutKey = "settings.touchLayout";
        const string VisibilityKey = "settings.touchVisibility";

        /// <summary>Une option a changé (les volumes, les commandes...).</summary>
        public static event Action Changed;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 1f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Notify(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 1f);
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Notify(); }
        }

        /// <summary>Disposition choisie par le joueur, ou celle par défaut (réglée sur le prefab TouchControls).</summary>
        public static TouchLayout GetTouchLayout(TouchLayout defaultLayout) =>
            PlayerPrefs.HasKey(LayoutKey) ? (TouchLayout)PlayerPrefs.GetInt(LayoutKey) : defaultLayout;

        public static void SetTouchLayout(TouchLayout layout)
        {
            PlayerPrefs.SetInt(LayoutKey, (int)layout);
            Notify();
        }

        public static TouchVisibility TouchVisibility
        {
            get => (TouchVisibility)PlayerPrefs.GetInt(VisibilityKey, (int)TouchVisibility.Auto);
            set { PlayerPrefs.SetInt(VisibilityKey, (int)value); Notify(); }
        }

        /// <summary>
        /// Faut-il afficher les commandes tactiles ? Auto : sur téléphone ou tablette, dans le Device Simulator,
        /// et dès qu'un écran tactile est branché (Unity Remote, PC à écran tactile).
        /// </summary>
        public static bool ShowTouchControls => TouchVisibility switch
        {
            TouchVisibility.Always => true,
            TouchVisibility.Never => false,
            // UnityEngine.Device (et pas UnityEngine.Application) : c'est cette version que le Device Simulator simule.
            // Touchscreen.current : l'Input System crée un écran tactile quand l'app Unity Remote est connectée.
            _ => UnityEngine.Device.Application.isMobilePlatform || UnityEngine.InputSystem.Touchscreen.current != null,
        };

        static void Notify()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static string Label(TouchLayout l) => l == TouchLayout.Arrows ? "Flèches" : "Joystick";

        public static string Label(TouchVisibility v) => v switch
        {
            TouchVisibility.Always => "Toujours",
            TouchVisibility.Never => "Jamais",
            _ => "Auto",
        };
    }
}
