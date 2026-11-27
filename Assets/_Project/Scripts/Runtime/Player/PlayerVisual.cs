using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Visuel 2D du joueur : orientation du sprite et teinte selon l'état.
    /// Point d'entrée pour brancher un Animator plus tard (lire controller.State).
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController controller;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Color normalColor = new(0.95f, 0.35f, 0.4f);
        [SerializeField] Color wallSlideColor = new(1f, 0.6f, 0.45f);
        [SerializeField] Color dashColor = new(1f, 1f, 1f);

        void Reset()
        {
            controller = GetComponentInParent<PlayerController>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            if (controller == null || spriteRenderer == null) return;
            spriteRenderer.flipX = controller.FacingLeft;
            spriteRenderer.color = controller.State switch
            {
                PlayerState.Dashing => dashColor,
                PlayerState.WallSliding => wallSlideColor,
                _ => normalColor,
            };
        }
    }
}
