using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// État global de la boucle incrémentale : monnaie, niveaux d'upgrades, application des effets.
    /// Squelette de départ — la sauvegarde (PlayerPrefs / JSON) reste à brancher.
    /// </summary>
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        [SerializeField] PlayerStats player;
        [SerializeField] List<UpgradeDefinition> upgrades = new();

        public double Currency { get; private set; }
        public double CurrencyMultiplier { get; private set; } = 1;

        public event Action<double> CurrencyChanged;
        public event Action<UpgradeDefinition, int> UpgradePurchased;

        readonly Dictionary<string, int> _levels = new();
        PlayerStats _baseStats;

        public IReadOnlyList<UpgradeDefinition> Upgrades => upgrades;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (player != null)
            {
                // Copie des valeurs de base pour recalculer proprement après chaque achat.
                _baseStats = new GameObject("BaseStats (runtime)") { hideFlags = HideFlags.HideAndDontSave }
                    .AddComponent<PlayerStats>();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(player), _baseStats);
            }
        }

        public void AddCurrency(double amount)
        {
            Currency += amount * CurrencyMultiplier;
            CurrencyChanged?.Invoke(Currency);
        }

        public int GetLevel(UpgradeDefinition def) => _levels.TryGetValue(def.id, out int l) ? l : 0;

        public bool CanBuy(UpgradeDefinition def)
        {
            int lvl = GetLevel(def);
            return !def.IsMaxed(lvl) && Currency >= def.CostForLevel(lvl);
        }

        public bool TryBuy(UpgradeDefinition def)
        {
            if (!CanBuy(def)) return false;
            int lvl = GetLevel(def);
            Currency -= def.CostForLevel(lvl);
            _levels[def.id] = lvl + 1;
            ApplyUpgrades();
            CurrencyChanged?.Invoke(Currency);
            UpgradePurchased?.Invoke(def, lvl + 1);
            return true;
        }

        void ApplyUpgrades()
        {
            CurrencyMultiplier = 1;
            if (player != null && _baseStats != null)
            {
                player.moveSpeed = _baseStats.moveSpeed;
                player.jumpHeight = _baseStats.jumpHeight;
                player.maxJumps = _baseStats.maxJumps;
            }

            foreach (var def in upgrades)
            {
                int lvl = GetLevel(def);
                if (lvl == 0) continue;
                float total = def.valuePerLevel * lvl;
                switch (def.stat)
                {
                    case UpgradeStat.MoveSpeed: if (player) player.moveSpeed += total; break;
                    case UpgradeStat.JumpHeight: if (player) player.jumpHeight += total; break;
                    case UpgradeStat.MaxJumps: if (player) player.maxJumps += Mathf.RoundToInt(total); break;
                    case UpgradeStat.CurrencyMultiplier: CurrencyMultiplier += total; break;
                }
            }
        }
    }
}
