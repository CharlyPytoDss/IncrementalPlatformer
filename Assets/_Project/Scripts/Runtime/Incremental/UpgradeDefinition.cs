using System;
using UnityEngine;

namespace Game.Incremental
{
    public enum UpgradeEffect
    {
        /// <summary>+valeur au score gagné à chaque tour.</summary>
        ScorePerLap,
        /// <summary>+valeur clone(s).</summary>
        AddClone,
        /// <summary>+valeur au multiplicateur de score des clones (base 0.1).</summary>
        CloneMultiplier,
        UnlockWallJump,
        UnlockDash,
        /// <summary>+valeur à la vitesse de course.</summary>
        MoveSpeed,
    }

    /// <summary>
    /// Définition d'un upgrade achetable dans une boîte de la boutique.
    /// Créer via clic droit > Create > Game > Upgrade, puis l'assigner au GameManager et à une UpgradeBox.
    /// Coût du niveau n (n = niveau actuel, 0 au départ) = arrondi(baseCost × costGrowth^n).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Upgrade", fileName = "Upgrade_")]
    public class UpgradeDefinition : ScriptableObject
    {
        [Tooltip("Identifiant unique utilisé par la sauvegarde. Ne pas le changer une fois le jeu publié.")]
        public string id = "upgrade_id";
        public string displayName = "Upgrade";
        [TextArea] public string description;
        public Sprite icon;

        [Header("Effet")]
        public UpgradeEffect effect;
        [Tooltip("Valeur ajoutée par niveau.")]
        public float valuePerLevel = 1f;

        [Header("Coût")]
        public double baseCost = 10;
        [Tooltip("Multiplicateur du coût à chaque niveau acheté.")]
        public double costGrowth = 1.5;
        [Tooltip("0 = illimité")]
        public int maxLevel;

        public double CostForLevel(int currentLevel) =>
            Math.Round(baseCost * Math.Pow(costGrowth, Math.Max(0, currentLevel)));

        public bool IsMaxed(int currentLevel) => maxLevel > 0 && currentLevel >= maxLevel;
    }
}
