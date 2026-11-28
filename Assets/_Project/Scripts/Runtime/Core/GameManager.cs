using System;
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
    /// gère la sauvegarde automatique et le revenu hors ligne. Un seul par scène.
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
        PlayerRespawn _respawn;
        float _autosaveTimer;
        bool _dirty;
        bool _resetting;

        public Progression Progression { get; private set; }
        /// <summary>Score gagné pendant l'absence du joueur (affiché au lancement par le HUD).</summary>
        public double OfflineIncomeOnStart { get; private set; }

        /// <summary>Score, upgrades ou record ont changé.</summary>
        public event Action Changed;
        public event Action<LapResult> LapCompleted;
        public event Action<UpgradeDefinition> UpgradeBought;
        /// <summary>Achat impossible (pas assez de score ou niveau max).</summary>
        public event Action<UpgradeDefinition> UpgradeRefused;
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

            Application.targetFrameRate = config.targetFrameRate;
            Time.timeScale = 1f; // au cas où on recharge la scène depuis le menu pause
            Progression = Progression.FromConfig(config);
            if (config.sounds != null) AudioManager.Create(config.sounds, transform);
            if (UseSaveFile)
            {
                var data = SaveSystem.Load();
                Progression.Load(data);
                GrantOfflineIncome(data);
            }

            if (playerStats != null) _respawn = playerStats.GetComponent<PlayerRespawn>();
            if (_respawn != null) _respawn.Died += OnPlayerDied;
            ApplyUpgrades();
        }

        void OnDestroy()
        {
            if (_respawn != null) _respawn.Died -= OnPlayerDied;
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

        void OnPlayerDied()
        {
            Progression.BreakStreak();
            Changed?.Invoke();
        }

        void GrantOfflineIncome(SaveData data)
        {
            if (data == null || data.savedAtUtcTicks <= 0) return;
            double seconds = (DateTime.UtcNow - new DateTime(data.savedAtUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            OfflineIncomeOnStart = Progression.ComputeOfflineIncome(seconds);
            Progression.AddScore(OfflineIncomeOnStart);
        }

        // ---------------------------------------------------------------- API gameplay

        public void CompleteLap(LapResult result)
        {
            Progression.RegisterLap(result);
            Save();
            LapCompleted?.Invoke(result);
            Changed?.Invoke();
        }

        /// <summary>Appelé par le CloneManager quand un clone termine un tour.</summary>
        public void AddCloneLapScore(int loop = 0, bool champion = false)
        {
            double amount = champion ? Progression.ChampionScorePerLap : Progression.CloneScorePerLapFor(loop);
            Progression.AddScore(amount);
            _dirty = true;
            CloneLapCompleted?.Invoke(amount);
            Changed?.Invoke();
        }

        public bool TryBuy(UpgradeDefinition def)
        {
            if (!Progression.TryBuy(def))
            {
                UpgradeRefused?.Invoke(def);
                return false;
            }
            OnUpgradesChanged();
            UpgradeBought?.Invoke(def);
            return true;
        }

        /// <summary>Debug (Tools > Game > Debug) : fixe le niveau d'un upgrade sans le payer.</summary>
        public void DebugSetLevel(UpgradeDefinition def, int level)
        {
            Progression.SetLevel(def, level);
            OnUpgradesChanged();
        }

        /// <summary>Debug : ajoute du score gratuitement.</summary>
        public void DebugAddScore(double amount)
        {
            Progression.AddScore(amount);
            Save();
            Changed?.Invoke();
        }

        void OnUpgradesChanged()
        {
            ApplyUpgrades();
            if (_respawn != null) _respawn.RefillShields();
            Save();
            Changed?.Invoke();
        }

        /// <summary>Recopie les valeurs des upgrades sur les composants du joueur.</summary>
        void ApplyUpgrades()
        {
            var p = Progression;
            if (playerAbilities != null)
            {
                playerAbilities.wallJump = p.HasWallJump;
                playerAbilities.dash = p.HasDash;
                playerAbilities.airJumps = p.AirJumps;
                playerAbilities.dashCharges = 1 + p.ExtraDashes;
                playerAbilities.directionalDash = p.HasDirectionalDash;
                playerAbilities.wallSlideMultiplier = p.WallSlideMultiplier;
                playerAbilities.glide = p.HasGlide;
            }
            if (playerStats != null)
            {
                playerStats.moveSpeedBonus = p.MoveSpeedBonus;
                playerStats.jumpHeightBonus = p.JumpHeightBonus;
            }
            if (_respawn != null)
            {
                _respawn.shieldsPerLap = p.ShieldsPerLap;
                _respawn.respawnDelayMultiplier = p.RespawnDelayMultiplier;
            }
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
