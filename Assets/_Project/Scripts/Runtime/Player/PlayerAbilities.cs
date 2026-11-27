using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Capacités débloquées. Le GameManager les met à jour selon les upgrades achetés ;
    /// on peut aussi les cocher à la main dans l'Inspector pour tester.
    /// </summary>
    public class PlayerAbilities : MonoBehaviour
    {
        [Tooltip("Se plaquer contre un mur pour glisser lentement. Disponible dès le départ.")]
        public bool wallGrip = true;
        public bool wallJump;
        public bool dash;
    }
}
