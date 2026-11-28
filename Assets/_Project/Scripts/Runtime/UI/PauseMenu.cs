using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Bouton pause et menu pause (prefab Prefabs/UI/PauseMenu) : Reprendre, Options, Recommencer à zéro
    /// (avec confirmation), Menu principal, Quitter.
    /// S'ouvre aussi avec Échap (= bouton Retour sur Android) et quand le jeu passe en arrière-plan sur téléphone.
    /// La pause arrête le temps du jeu (Time.timeScale = 0) : chrono, clones et joueur sont figés.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [Tooltip("Nom de la scène de l'écran titre (doit être dans File > Build Profiles > Scene List). " +
                 "Si elle n'y est pas, le bouton Menu principal est caché.")]
        [SerializeField] string titleScene = "Title";

        [Header("Éléments (dans ce prefab)")]
        [SerializeField] Button pauseButton;
        [Tooltip("Fond sombre, parent de tout le menu.")]
        [SerializeField] GameObject menuPanel;
        [Tooltip("Groupe des boutons du menu (caché quand Options ou la confirmation sont ouverts).")]
        [SerializeField] GameObject buttonsGroup;
        [SerializeField] Button resumeButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button resetButton;
        [SerializeField] Button titleButton;
        [SerializeField] Button quitButton;
        [SerializeField] SettingsPanel settingsPanel;
        [SerializeField] GameObject confirmPanel;
        [SerializeField] Button confirmYesButton;
        [SerializeField] Button confirmNoButton;

        public bool IsPaused { get; private set; }

        void Awake()
        {
            UISupport.EnsureEventSystem();
            Bind(pauseButton, Pause);
            Bind(resumeButton, Resume);
            Bind(settingsButton, () => Show(settings: true));
            Bind(resetButton, () => Show(confirm: true));
            Bind(confirmNoButton, () => Show(menu: true));
            Bind(confirmYesButton, ResetProgress);
            Bind(titleButton, GoToTitle);
            Bind(quitButton, Quit);
            if (settingsPanel != null) settingsPanel.Closed += () => Show(menu: true);

            if (titleButton != null) titleButton.gameObject.SetActive(Application.CanStreamedLevelBeLoaded(titleScene));
            // Sur iPhone, une app ne doit pas se fermer toute seule (règle d'Apple).
            if (quitButton != null) quitButton.gameObject.SetActive(UnityEngine.Device.Application.platform != RuntimePlatform.IPhonePlayer);
            Close();
        }

        static void Bind(Button b, UnityEngine.Events.UnityAction action)
        {
            if (b != null) b.onClick.AddListener(action);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (!IsPaused) Pause();
                else if (buttonsGroup == null || buttonsGroup.activeSelf) Resume();
                else Show(menu: true); // depuis Options ou la confirmation : retour au menu
            }
        }

        // Le jeu passe en arrière-plan (appel, autre app...) : on met en pause pour ne pas mourir pendant ce temps.
        void OnApplicationPause(bool paused)
        {
            if (paused && !IsPaused && UnityEngine.Device.Application.isMobilePlatform) Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            Show(menu: true);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            Close();
        }

        void Close()
        {
            Show();
            if (pauseButton != null) pauseButton.gameObject.SetActive(true);
        }

        void Show(bool menu = false, bool settings = false, bool confirm = false)
        {
            if (menuPanel != null) menuPanel.SetActive(menu || settings || confirm);
            if (buttonsGroup != null) buttonsGroup.SetActive(menu);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(settings);
            if (confirmPanel != null) confirmPanel.SetActive(confirm);
            if (pauseButton != null) pauseButton.gameObject.SetActive(!(menu || settings || confirm));
        }

        void ResetProgress()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.ResetProgress();
            else SaveSystem.Delete();
        }

        void GoToTitle()
        {
            if (GameManager.Instance != null) GameManager.Instance.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(titleScene);
        }

        static void Quit()
        {
            if (GameManager.Instance != null) GameManager.Instance.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
