using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Réglages du mouvement (le "game feel"). Tout est modifiable dans l'Inspector, même en Play.
    /// La vitesse de base est augmentée par l'upgrade "Vitesse" (voir GameManager).
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        [Header("Course")]
        public float moveSpeed = 7f;
        public float acceleration = 70f;
        public float deceleration = 80f;
        [Tooltip("Multiplicateur d'accélération en l'air (1 = autant de contrôle qu'au sol).")]
        [Range(0f, 1f)] public float airControl = 0.75f;

        [Header("Saut")]
        public float jumpHeight = 2.6f;
        [Tooltip("Gravité multipliée quand on relâche Saut pendant la montée : relâcher tôt = saut plus court.")]
        public float jumpCutGravityMultiplier = 2.5f;
        [Tooltip("Délai pendant lequel on peut encore sauter après avoir quitté un bord.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Une pression de Saut/Dash un peu trop tôt est mémorisée pendant ce délai.")]
        public float inputBufferTime = 0.12f;

        [Header("Gravité")]
        public float gravityScale = 2.5f;
        public float maxFallSpeed = 22f;

        [Header("Mur")]
        [Tooltip("Vitesse de glissade quand on se plaque contre un mur.")]
        public float wallSlideSpeed = 2f;
        public float wallJumpHeight = 2.2f;
        [Tooltip("Vitesse horizontale donnée par le wall jump (vers l'opposé du mur).")]
        public float wallJumpPush = 7.5f;
        [Tooltip("Durée pendant laquelle le contrôle horizontal est réduit après un wall jump.")]
        public float wallJumpControlLock = 0.15f;

        [Header("Dash (horizontal)")]
        public float dashSpeed = 20f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 0.1f;
    }
}
