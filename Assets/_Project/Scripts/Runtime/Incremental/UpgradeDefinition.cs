using UnityEngine;

namespace Game.Incremental
{
    public enum UpgradeStat
    {
        MoveSpeed,
        JumpHeight,
        MaxJumps,
        CurrencyMultiplier,
    }

    /// <summary>
    /// Définition data-driven d'une upgrade. Créer via Assets > Create > Game > Upgrade.
    /// Coût du niveau n = baseCost * costGrowth^n.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Upgrade", fileName = "Upgrade_")]
    public class UpgradeDefinition : ScriptableObject
    {
        public string id = "upgrade_id";
        public string displayName = "Upgrade";
        [TextArea] public string description;
        public Sprite icon;

        [Header("Coût")]
        public double baseCost = 10;
        public double costGrowth = 1.5;
        [Tooltip("0 = illimité")]
        public int maxLevel = 0;

        [Header("Effet")]
        public UpgradeStat stat;
        [Tooltip("Ajouté par niveau.")]
        public float valuePerLevel = 1f;

        public double CostForLevel(int currentLevel) => baseCost * System.Math.Pow(costGrowth, currentLevel);
        public bool IsMaxed(int currentLevel) => maxLevel > 0 && currentLevel >= maxLevel;
    }
}
