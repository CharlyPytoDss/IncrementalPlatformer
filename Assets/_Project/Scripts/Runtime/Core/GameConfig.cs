using System.Collections.Generic;
using Game.Incremental;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Réglages de game design de l'économie, dans un asset modifiable :
    /// Assets/_Project/Data/Config/GameConfig.asset (menu Tools > Game > Config du jeu).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Économie")]
        [Tooltip("Score gagné à chaque tour terminé, avant les upgrades.")]
        [Min(0f)] public double baseScorePerLap = 10;

        [Tooltip("Part du score par tour gagnée par un clone à chaque tour qu'il termine (0.1 = 10 %).")]
        [Min(0f)] public double baseCloneMultiplier = 0.2;

        [Header("Réglages des upgrades")]
        [Tooltip("Upgrade 'Série' : bonus ajouté par tour sans mort d'affilée (0.05 = +5 % par tour), jusqu'au plafond acheté.")]
        [Min(0f)] public double streakStepPerLap = 0.05;

        [Tooltip("Upgrade 'Pièces' : bonus de score du tour pour chaque pièce ramassée (0.2 = +20 %).")]
        [Min(0f)] public double coinScoreBonus = 0.2;

        [Tooltip("Upgrade 'Clone champion' : part du score par tour gagnée par le clone champion (1 = 100 %).")]
        [Min(0f)] public double championCloneMultiplier = 1.0;

        [Tooltip("Upgrade 'Revenu hors ligne' : durée maximale d'absence prise en compte (heures).")]
        [Min(0f)] public float offlineMaxHours = 8f;

        [Tooltip("Réduction de prix maximale, toutes réductions cumulées (0.9 = −90 %).")]
        [Range(0f, 0.99f)] public float maxPriceDiscount = 0.9f;

        [Header("Upgrades")]
        [Tooltip("TOUS les upgrades du jeu, y compris ceux vendus dans d'autres niveaux. " +
                 "Un upgrade absent de cette liste n'a aucun effet, même s'il est acheté.")]
        public List<UpgradeDefinition> upgrades = new();

        [Header("Sons")]
        [Tooltip("Sons et musique du jeu (Tools > Game > Sons du jeu). Vide = jeu muet.")]
        public GameAudioConfig sounds;

        [Header("Mobile")]
        [Tooltip("Images par seconde visées. Sur téléphone, Unity limite à 30 par défaut : 60 rend le jeu bien plus fluide " +
                 "(mais consomme plus de batterie). -1 = réglage par défaut de la plateforme.")]
        public int targetFrameRate = 60;

        [Header("Sauvegarde")]
        [Tooltip("Décocher pour tester sans sauvegarde (chaque Play repart de zéro).")]
        public bool useSaveFile = true;

        [Tooltip("Intervalle de la sauvegarde automatique (secondes) quand les clones font gagner du score.")]
        [Min(1f)] public float autosaveInterval = 15f;
    }
}
