using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Visuel 2D du joueur : orientation du sprite, teinte selon l'état, clignotement pendant
    /// l'invincibilité du bouclier. Point d'entrée pour brancher un Animator plus tard (lire controller.State).
    /// Mettre les couleurs en blanc pour garder les couleurs d'origine du sprite.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController controller;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Color normalColor = new(0.95f, 0.35f, 0.4f);
        [SerializeField] Color wallSlideColor = new(1f, 0.6f, 0.45f);
        [SerializeField] Color dashColor = new(1f, 1f, 1f);
        [SerializeField] Color glideColor = new(0.75f, 0.6f, 1f);
        [Tooltip("Vitesse de clignotement pendant l'invincibilité du bouclier.")]
        [SerializeField] float blinkSpeed = 20f;

        PlayerRespawn _respawn;

        void Reset()
        {
            controller = GetComponentInParent<PlayerController>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Awake()
        {
            if (controller != null) _respawn = controller.GetComponent<PlayerRespawn>();
        }

        void LateUpdate()
        {
            if (controller == null || spriteRenderer == null) return;
            spriteRenderer.flipX = controller.FacingLeft;
            var c = controller.State switch
            {
                PlayerState.Dashing => dashColor,
                PlayerState.WallSliding => wallSlideColor,
                PlayerState.Gliding => glideColor,
                _ => normalColor,
            };
            if (_respawn != null && _respawn.IsInvulnerable)
                c.a = Mathf.Sin(Time.time * blinkSpeed) > 0f ? 1f : 0.25f;
            spriteRenderer.color = c;
        }
    }
}
