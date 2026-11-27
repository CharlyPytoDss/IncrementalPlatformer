using System;
using System.Collections.Generic;
using Game.Incremental;
using Game.Loop;
using Game.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// Point central du jeu : possède la <see cref="Progression"/>, applique les upgrades au joueur,
    /// gère la sauvegarde automatique. Un seul par scène.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Réglages d'économie et liste des upgrades (Assets/_Project/Data/Config/GameConfig.asset).")]
        [SerializeField] GameConfig config;

        [Header("Joueur")]
        [SerializeField] PlayerStats playerStats;
        [SerializeField] PlayerAbilities playerAbilities;

        [Header("Debug")]
        [Tooltip("En éditeur ou build de développement : F9 efface la sauvegarde et recharge la scène.")]
        [SerializeField] bool debugResetKey = true;

        bool UseSaveFile => config != null && config.useSaveFile;
        float _autosaveTimer;
        bool _dirty;
        bool _resetting;

        public Progression Progression { get; private set; }

        /// <summary>Score, upgrades ou record ont changé.</summary>
        public event Action Changed;
        public event Action<LapResult> LapCompleted;
        public event Action<UpgradeDefinition> UpgradeBought;
        public event Action<double> CloneLapCompleted;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (config == null)
            {
                Debug.LogError("[GameManager] Aucun GameConfig assigné : valeurs par défaut utilisées, sans upgrades.", this);
                config = ScriptableObject.CreateInstance<GameConfig>();
                config.useSaveFile = false;
            }

            Progression = new Progression(config.upgrades, config.baseScorePerLap, config.baseCloneMultiplier);
            if (UseSaveFile) Progression.Load(SaveSystem.Load());
            ApplyUpgrades();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (UseSaveFile && _dirty)
            {
                _autosaveTimer += Time.unscaledDeltaTime;
                if (_autosaveTimer >= config.autosaveInterval) Save();
            }

            if (debugResetKey && (Application.isEditor || Debug.isDebugBuild) &&
                Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
                ResetProgress();
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();

        // ---------------------------------------------------------------- API gameplay

        public void CompleteLap(LapResult result)
        {
            Progression.RegisterLap(result);
            Save();
            LapCompleted?.Invoke(result);
            Changed?.Invoke();
        }

        public void AddCloneLapScore()
        {
            double amount = Progression.CloneScorePerLap;
            Progression.AddScore(amount);
            _dirty = true;
            CloneLapCompleted?.Invoke(amount);
            Changed?.Invoke();
        }

        public bool TryBuy(UpgradeDefinition def)
        {
            if (!Progression.TryBuy(def)) return false;
            ApplyUpgrades();
            Save();
            UpgradeBought?.Invoke(def);
            Changed?.Invoke();
            return true;
        }

        void ApplyUpgrades()
        {
            if (playerAbilities != null)
            {
                playerAbilities.wallJump = Progression.HasWallJump;
                playerAbilities.dash = Progression.HasDash;
            }
            if (playerStats != null) playerStats.moveSpeedBonus = Progression.MoveSpeedBonus;
        }

        // ---------------------------------------------------------------- Sauvegarde

        public void Save()
        {
            _dirty = false;
            _autosaveTimer = 0f;
            if (!UseSaveFile || _resetting || Progression == null) return;
            SaveSystem.Save(Progression.ToSaveData());
        }

        [ContextMenu("Effacer la sauvegarde et recharger")]
        public void ResetProgress()
        {
            _resetting = true;
            SaveSystem.Delete();
            Debug.Log("[Save] Sauvegarde effacée.");
            if (Application.isPlaying) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
