using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Réglages du mouvement du joueur (le "game feel"), dans un asset modifiable :
    /// Assets/_Project/Data/Config/PlayerMovement.asset (menu Tools > Game > Config du mouvement).
    /// Astuce : modifié pendant le Play, un asset GARDE ses valeurs à l'arrêt (contrairement à la scène).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player Movement Config", fileName = "PlayerMovement")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Course")]
        [Tooltip("Vitesse max au sol (unités/seconde). L'upgrade Vitesse s'ajoute à cette valeur.")]
        [Min(0f)] public float moveSpeed = 7f;
        [Tooltip("Accélération quand on appuie sur une direction.")]
        [Min(0f)] public float acceleration = 70f;
        [Tooltip("Freinage quand on lâche la direction.")]
        [Min(0f)] public float deceleration = 80f;
        [Tooltip("Contrôle en l'air (1 = autant qu'au sol, 0 = aucun).")]
        [Range(0f, 1f)] public float airControl = 0.75f;

        [Header("Saut")]
        [Tooltip("Hauteur max du saut (unités) en maintenant la touche.")]
        [Min(0f)] public float jumpHeight = 2.6f;
        [Tooltip("Gravité multipliée quand on relâche Saut pendant la montée : relâcher tôt = saut plus court.")]
        [Min(1f)] public float jumpCutGravityMultiplier = 2.5f;
        [Tooltip("Délai pendant lequel on peut encore sauter après avoir quitté un bord (secondes).")]
        [Min(0f)] public float coyoteTime = 0.15f;
        [Tooltip("Une pression de Saut un peu trop tôt est mémorisée pendant ce délai (secondes).")]
        [Min(0f)] public float inputBufferTime = 0.18f;

        [Tooltip("Hauteur d'un saut en l'air (upgrade 'Saut en l'air').")]
        [Min(0f)] public float airJumpHeight = 2.0f;

        [Header("Gravité")]
        [Tooltip("Multiplicateur de la gravité de Unity (-9.81). Plus haut = saut plus nerveux.")]
        [Min(0.1f)] public float gravityScale = 2.5f;
        [Min(0f)] public float maxFallSpeed = 22f;
        [Tooltip("Vitesse de chute max en planant (upgrade 'Planer').")]
        [Min(0f)] public float glideFallSpeed = 2.5f;

        [Header("Mur")]
        [Tooltip("Vitesse de glissade quand on se plaque contre un mur.")]
        [Min(0f)] public float wallSlideSpeed = 2f;
        [Tooltip("Hauteur d'un wall jump (unités).")]
        [Min(0f)] public float wallJumpHeight = 2.2f;
        [Tooltip("Vitesse horizontale donnée par le wall jump (vers l'opposé du mur).")]
        [Min(0f)] public float wallJumpPush = 7.5f;
        [Tooltip("Durée pendant laquelle le contrôle horizontal est réduit après un wall jump (secondes).")]
        [Min(0f)] public float wallJumpControlLock = 0.15f;

        [Header("Dash (horizontal)")]
        [Min(0f)] public float dashSpeed = 20f;
        [Tooltip("Durée du dash (secondes). Distance ≈ dashSpeed × dashDuration.")]
        [Min(0f)] public float dashDuration = 0.15f;
        [Min(0f)] public float dashCooldown = 0.1f;
        [Tooltip("Après un dash vers le haut, part de la vitesse verticale conservée (0 = on s'arrête net, 1 = tout).")]
        [Range(0f, 1f)] public float upDashMomentumKept = 0.4f;
    }
}
