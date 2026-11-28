using System;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Ce que fait un upgrade. "valeur" = Value Per Level × niveau acheté.
    /// ⚠️ Ajouter les nouveaux effets À LA FIN : les assets enregistrent l'effet par son numéro.
    /// </summary>
    public enum UpgradeEffect
    {
        // --- Économie (base) -------------------------------------------------
        [Tooltip("+valeur au score gagné à chaque tour.")]
        ScorePerLap = 0,
        [Tooltip("+valeur clone(s).")]
        AddClone = 1,
        [Tooltip("+valeur au multiplicateur de score des clones (base 0.1).")]
        CloneMultiplier = 2,
        UnlockWallJump = 3,
        UnlockDash = 4,
        [Tooltip("+valeur à la vitesse de course.")]
        MoveSpeed = 5,

        // --- Économie --------------------------------------------------------
        [Tooltip("+valeur × 100 % au score par tour (0.1 = +10 %).")]
        ScoreMultiplier = 6,
        [Tooltip("Un tour sans mort rapporte +valeur × 100 % (0.1 = +10 %).")]
        PerfectLapBonus = 7,
        [Tooltip("Battre son record rapporte en plus valeur × le score par tour.")]
        RecordBonus = 8,
        [Tooltip("Plafond du bonus de série (0.1 = +10 % max). Chaque tour sans mort d'affilée ajoute le pas défini dans GameConfig.")]
        StreakBonus = 9,
        [Tooltip("Réduction de tous les prix (0.05 = −5 %).")]
        PriceDiscount = 10,
        [Tooltip("Les clones rapportent valeur × 100 % de leur gain pendant que le jeu est fermé.")]
        OfflineIncome = 11,
        [Tooltip("Nombre de pièces actives sur la boucle (chacune donne le bonus défini dans GameConfig).")]
        Coins = 12,
        [Tooltip("Rayon (unités) dans lequel les pièces sont attirées par le joueur.")]
        MagnetRange = 13,

        // --- Clones ----------------------------------------------------------
        [Tooltip("Les clones rejouent le tour plus vite (0.1 = +10 %).")]
        CloneSpeed = 14,
        [Tooltip("Ajoute un clone champion qui rapporte le multiplicateur 'champion' de GameConfig (1 = 100 %).")]
        ChampionClone = 15,

        // --- Mouvement -------------------------------------------------------
        [Tooltip("Nombre de sauts supplémentaires en l'air (1 = double saut).")]
        AirJump = 16,
        [Tooltip("Dashs supplémentaires avant de toucher le sol ou un mur.")]
        ExtraDash = 17,
        [Tooltip("Le dash fonctionne dans les 8 directions.")]
        DirectionalDash = 18,
        [Tooltip("Réduction de la vitesse de glissade au mur (0.5 = 2× plus lent, 1 = on reste accroché).")]
        WallGrip = 19,
        [Tooltip("Maintenir Saut en tombant fait planer.")]
        Glide = 20,
        [Tooltip("+valeur à la hauteur de saut. ⚠️ Peut casser le level design.")]
        JumpHeight = 21,

        // --- Survie / niveau -------------------------------------------------
        [Tooltip("Coups absorbés par tour (le tour reste 'sans mort').")]
        Shield = 22,
        [Tooltip("Réduction du délai de réapparition (0.5 = 2× plus rapide, 1 = instantané).")]
        FastRespawn = 23,
        [Tooltip("Aucun effet direct : sert aux objets 'UpgradeUnlockable' du niveau (portes de raccourci…).")]
        Unlock = 24,
    }

    /// <summary>
    /// Définition d'un upgrade achetable dans une boîte de la boutique.
    /// Créer via clic droit > Create > Game > Upgrade, puis l'ajouter à la liste du GameConfig.
    /// Coût du niveau n (n = niveau actuel, 0 au départ) = arrondi(baseCost × costGrowth^n), avant réductions.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Upgrade", fileName = "Upgrade_")]
    public class UpgradeDefinition : ScriptableObject
    {
        [Tooltip("Identifiant unique utilisé par la sauvegarde. Ne pas le changer une fois le jeu publié.")]
        public string id = "upgrade_id";
        [Tooltip("Texte affiché sur la boîte.")]
        public string displayName = "Upgrade";
        [TextArea] public string description;
        public Sprite icon;

        [Header("Effet")]
        [Tooltip("Ce que fait l'upgrade (survole les valeurs de la liste pour leur explication dans le code).")]
        public UpgradeEffect effect;
        [Tooltip("Valeur ajoutée par niveau acheté.")]
        public float valuePerLevel = 1f;

        [Header("Coût")]
        [Min(0f)] public double baseCost = 10;
        [Tooltip("Multiplicateur du coût à chaque niveau acheté (1 = prix fixe).")]
        [Min(1f)] public double costGrowth = 1.5;
        [Tooltip("Nombre max d'achats. 0 = illimité.")]
        [Min(0)] public int maxLevel;

        public double CostForLevel(int currentLevel) =>
            Math.Round(baseCost * Math.Pow(costGrowth, Math.Max(0, currentLevel)));

        public bool IsMaxed(int currentLevel) => maxLevel > 0 && currentLevel >= maxLevel;
    }
}
