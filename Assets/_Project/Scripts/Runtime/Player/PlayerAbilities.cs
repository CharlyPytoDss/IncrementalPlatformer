using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Capacités débloquées. Le GameManager les met à jour selon les upgrades achetés au lancement et à
    /// chaque achat ; pour tester, on peut aussi les modifier dans l'Inspector pendant le Play
    /// (ou utiliser Tools > Game > Debug).
    /// </summary>
    public class PlayerAbilities : MonoBehaviour
    {
        [Header("Mur")]
        [Tooltip("Se plaquer contre un mur pour glisser lentement. Disponible dès le départ.")]
        public bool wallGrip = true;
        [Tooltip("Multiplicateur de la vitesse de glissade (1 = normal, 0.5 = 2× plus lent, 0 = on reste accroché).")]
        [Range(0f, 1f)] public float wallSlideMultiplier = 1f;
        public bool wallJump;

        [Header("Saut")]
        [Tooltip("Sauts supplémentaires en l'air (1 = double saut, 2 = triple saut).")]
        [Min(0)] public int airJumps;
        [Tooltip("Maintenir Saut en tombant fait planer.")]
        public bool glide;

        [Header("Dash")]
        public bool dash;
        [Tooltip("Nombre de dashs avant de devoir toucher le sol ou un mur.")]
        [Min(1)] public int dashCharges = 1;
        [Tooltip("Le dash suit la direction tenue (8 directions) au lieu d'être horizontal.")]
        public bool directionalDash;
    }
}
