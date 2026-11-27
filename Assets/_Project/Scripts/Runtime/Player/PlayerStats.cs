using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Valeurs de déplacement du joueur. Les upgrades de l'incremental modifient ces valeurs
    /// au runtime ; le PlayerController les relit à chaque frame.
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [Header("Horizontal")]
        public float moveSpeed = 6f;
        public float acceleration = 60f;
        public float deceleration = 70f;
        [Range(0f, 1f)] public float airControl = 0.8f;

        [Header("Saut")]
        public float jumpHeight = 2.2f;
        public int maxJumps = 1;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;

        [Header("Gravité")]
        public float gravityScale = 2.5f;
        [Tooltip("Multiplicateur de gravité quand on relâche saut en montée (saut variable).")]
        public float lowJumpMultiplier = 2f;
        public float maxFallSpeed = 25f;
    }
}
