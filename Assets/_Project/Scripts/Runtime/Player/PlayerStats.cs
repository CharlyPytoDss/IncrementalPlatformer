using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Relie le joueur à son asset de réglages (<see cref="PlayerMovementConfig"/>) et porte les bonus
    /// apportés par les upgrades pendant la partie (ils ne modifient jamais l'asset).
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [Tooltip("Asset de réglages du mouvement (Assets/_Project/Data/Config/PlayerMovement.asset).")]
        [SerializeField] PlayerMovementConfig config;

        [Tooltip("Bonus de vitesse donné par les upgrades (calculé par le GameManager, lecture seule).")]
        public float moveSpeedBonus;
        [Tooltip("Bonus de hauteur de saut donné par les upgrades (calculé par le GameManager, lecture seule).")]
        public float jumpHeightBonus;

        PlayerMovementConfig _fallback;

        public PlayerMovementConfig Config
        {
            get
            {
                if (config != null) return config;
                if (_fallback == null)
                {
                    Debug.LogWarning($"[PlayerStats] Aucun PlayerMovementConfig assigné sur {name} : valeurs par défaut utilisées.", this);
                    _fallback = ScriptableObject.CreateInstance<PlayerMovementConfig>();
                }
                return _fallback;
            }
            set => config = value;
        }

        public float MoveSpeed => Config.moveSpeed + moveSpeedBonus;
        public float JumpHeight => Config.jumpHeight + jumpHeightBonus;
    }
}
