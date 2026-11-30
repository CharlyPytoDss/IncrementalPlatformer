using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Visuel 2D du joueur : animations (Animator), orientation du sprite, teinte selon l'état,
    /// clignotement pendant l'invincibilité du bouclier.
    ///
    /// Animations : un composant Animator, sur le même objet que le Sprite Renderer, avec un Animator Controller
    /// (exemple : Art/Characters/Animations/Player.controller). Ce script lui envoie à chaque image les paramètres
    /// State, SpeedX, SpeedY, Grounded et RunSpeed (voir <see cref="CharacterAnimatorDriver"/>).
    /// Mettre les couleurs en blanc pour garder les couleurs d'origine du sprite.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController controller;
        [SerializeField] SpriteRenderer spriteRenderer;

        [Header("Animations")]
        [Tooltip("L'Animator du personnage (vide = celui de cet objet). Les clones utilisent le même Animator Controller, " +
                 "sauf si leur prefab a son propre Animator.")]
        [SerializeField] Animator animator;
        [Tooltip("Vitesse de course à laquelle l'animation de course joue à sa vitesse normale (paramètre RunSpeed = 1).")]
        [Min(0.1f)] [SerializeField] float referenceRunSpeed = 7f;

        [Header("Teintes (blanc = couleurs d'origine du sprite)")]
        [SerializeField] Color normalColor = new(0.95f, 0.35f, 0.4f);
        [SerializeField] Color wallSlideColor = new(1f, 0.6f, 0.45f);
        [SerializeField] Color dashColor = new(1f, 1f, 1f);
        [SerializeField] Color glideColor = new(0.75f, 0.6f, 1f);
        [Tooltip("Vitesse de clignotement pendant l'invincibilité du bouclier.")]
        [SerializeField] float blinkSpeed = 20f;

        CharacterAnimatorDriver _driver;
        PlayerRespawn _respawn;

        /// <summary>Animator Controller du joueur (les clones s'en servent si leur prefab n'a pas d'Animator).</summary>
        public RuntimeAnimatorController AnimatorController => animator != null ? animator.runtimeAnimatorController : null;

        public float ReferenceRunSpeed => referenceRunSpeed;

        void Reset()
        {
            controller = GetComponentInParent<PlayerController>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
        }

        void Awake()
        {
            if (controller != null) _respawn = controller.GetComponent<PlayerRespawn>();
            if (animator == null) animator = GetComponent<Animator>();
            _driver = new CharacterAnimatorDriver(animator);
        }

        void LateUpdate()
        {
            if (controller == null) return;
            var state = controller.State;
            _driver.Apply(state, controller.Velocity, referenceRunSpeed);

            // Orientation et teinte : seulement pour un personnage en sprite (un modèle 3D se tourne autrement).
            if (spriteRenderer == null) return;

            spriteRenderer.flipX = controller.FacingLeft;
            var c = state switch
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
