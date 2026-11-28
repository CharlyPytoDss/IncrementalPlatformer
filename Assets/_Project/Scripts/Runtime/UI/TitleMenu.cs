using System.IO;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Écran titre (scène Title, prefab Prefabs/UI/TitleMenu) : Jouer / Continuer, Options, Quitter.
    /// Le titre affiché, les couleurs et le fond se changent directement dans le prefab.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        [Tooltip("Nom de la scène du jeu (doit être dans File > Build Profiles > Scene List).")]
        [SerializeField] string gameScene = "Main";

        [Header("Éléments (dans ce prefab)")]
        [SerializeField] GameObject mainPanel;
        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] TMP_Text progressText;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] SettingsPanel settingsPanel;

        void Awake()
        {
            UISupport.EnsureEventSystem();
            Time.timeScale = 1f;
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => ShowSettings(true));
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
                quitButton.gameObject.SetActive(UnityEngine.Device.Application.platform != RuntimePlatform.IPhonePlayer);
            }
            if (settingsPanel != null) settingsPanel.Closed += () => ShowSettings(false);
            ShowSettings(false);
            ShowProgress();
        }

        void ShowProgress()
        {
            bool hasSave = File.Exists(SaveSystem.FilePath);
            if (playLabel != null) playLabel.text = hasSave ? "Continuer" : "Jouer";
            if (progressText == null) return;
            if (!hasSave) { progressText.text = ""; return; }
            var data = SaveSystem.Load();
            progressText.text = data != null
                ? $"Score : {NumberFormat.Format(data.score)}   •   Record : {NumberFormat.FormatTime(data.bestLapTime)}"
                : "";
        }

        void ShowSettings(bool show)
        {
            if (mainPanel != null) mainPanel.SetActive(!show);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(show);
        }

        void Play() => SceneManager.LoadScene(gameScene);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
