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
        [Min(0f)] public double baseCloneMultiplier = 0.1;

        [Header("Upgrades")]
        [Tooltip("TOUS les upgrades du jeu, y compris ceux vendus dans d'autres niveaux. " +
                 "Un upgrade absent de cette liste n'a aucun effet, même s'il est acheté.")]
        public List<UpgradeDefinition> upgrades = new();

        [Header("Sauvegarde")]
        [Tooltip("Décocher pour tester sans sauvegarde (chaque Play repart de zéro).")]
        public bool useSaveFile = true;

        [Tooltip("Intervalle de la sauvegarde automatique (secondes) quand les clones font gagner du score.")]
        [Min(1f)] public float autosaveInterval = 15f;
    }
}
