using Game.Core;
using UnityEngine;

namespace Game.Incremental
{
    /// <summary>
    /// Affiche ou cache des objets selon le niveau d'un upgrade. Exemple : une porte qui disparaît quand
    /// on achète "Porte de raccourci", ou une plateforme qui apparaît avec un upgrade.
    /// Fonctionne avec n'importe quel upgrade (souvent d'effet "Unlock").
    /// </summary>
    public class UpgradeUnlockable : MonoBehaviour
    {
        [Tooltip("Upgrade qui débloque cet objet.")]
        [SerializeField] UpgradeDefinition upgrade;
        [Tooltip("Niveau minimum de l'upgrade pour débloquer.")]
        [SerializeField, Min(1)] int requiredLevel = 1;
        [Tooltip("Objets visibles tant que c'est VERROUILLÉ (ex. la porte).")]
        [SerializeField] GameObject[] activeWhenLocked;
        [Tooltip("Objets visibles une fois DÉBLOQUÉ (ex. un pont).")]
        [SerializeField] GameObject[] activeWhenUnlocked;

        bool? _unlocked;

        public UpgradeDefinition Upgrade { get => upgrade; set => upgrade = value; }

        void Update()
        {
            var gm = GameManager.Instance;
            bool unlocked = gm != null && upgrade != null && gm.Progression.GetLevel(upgrade) >= requiredLevel;
            if (_unlocked == unlocked) return;
            _unlocked = unlocked;
            foreach (var go in activeWhenLocked) if (go != null) go.SetActive(!unlocked);
            foreach (var go in activeWhenUnlocked) if (go != null) go.SetActive(unlocked);
        }
    }
}
