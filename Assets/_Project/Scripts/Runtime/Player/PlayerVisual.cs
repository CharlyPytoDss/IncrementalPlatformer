using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Visuel 2D du joueur : animations (images par état), orientation du sprite, teinte selon l'état,
    /// clignotement pendant l'invincibilité du bouclier.
    ///
    /// Animations : glisse un asset "Animations du personnage" (<see cref="SpriteAnimationSet"/>) dans le champ
    /// Animations. Pour les étudiants avancés, un Animator peut être branché à la place (paramètres ci-dessous).
    /// Mettre les couleurs en blanc pour garder les couleurs d'origine du sprite.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController controller;
        [SerializeField] SpriteRenderer spriteRenderer;

        [Header("Animations")]
        [Tooltip("Les images de chaque animation (Create > Game > Animations du personnage). Vide = image fixe du Sprite Renderer.\n" +
                 "Les clones utilisent aussi ces animations.")]
        [SerializeField] SpriteAnimationSet animations;
        [Tooltip("Optionnel, pour aller plus loin : un Animator Unity. Il reçoit les paramètres " +
                 "State (int : 0 Immobile, 1 Course, 2 Saut, 3 Chute, 4 Mur, 5 Dash, 6 Planer), SpeedX (float), SpeedY (float) et Grounded (bool).")]
        [SerializeField] Animator animator;

        [Header("Teintes (blanc = couleurs d'origine du sprite)")]
        [SerializeField] Color normalColor = new(0.95f, 0.35f, 0.4f);
        [SerializeField] Color wallSlideColor = new(1f, 0.6f, 0.45f);
        [SerializeField] Color dashColor = new(1f, 1f, 1f);
        [SerializeField] Color glideColor = new(0.75f, 0.6f, 1f);
        [Tooltip("Vitesse de clignotement pendant l'invincibilité du bouclier.")]
        [SerializeField] float blinkSpeed = 20f;

        static readonly int StateParam = Animator.StringToHash("State");
        static readonly int SpeedXParam = Animator.StringToHash("SpeedX");
        static readonly int SpeedYParam = Animator.StringToHash("SpeedY");
        static readonly int GroundedParam = Animator.StringToHash("Grounded");

        readonly SpriteAnimationPlayer _player = new();
        PlayerRespawn _respawn;

        /// <summary>Animations du joueur (les clones s'en servent si on ne leur en donne pas d'autres).</summary>
        public SpriteAnimationSet Animations => animations;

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
            var state = controller.State;
            Vector2 velocity = controller.Velocity;

            if (animations != null && animations.HasAnyFrame)
            {
                var frame = _player.Tick(animations, state, velocity, Time.deltaTime);
                if (frame != null) spriteRenderer.sprite = frame;
            }
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                var anim = animations != null ? animations.Resolve(state, velocity) : DefaultResolve(state, velocity);
                animator.SetInteger(StateParam, (int)anim);
                animator.SetFloat(SpeedXParam, Mathf.Abs(velocity.x));
                animator.SetFloat(SpeedYParam, velocity.y);
                animator.SetBool(GroundedParam, state == PlayerState.Grounded);
            }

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

        static CharacterAnim DefaultResolve(PlayerState state, Vector2 v) => state switch
        {
            PlayerState.Dashing => CharacterAnim.Dash,
            PlayerState.WallSliding => CharacterAnim.WallSlide,
            PlayerState.Gliding => CharacterAnim.Glide,
            PlayerState.Grounded => Mathf.Abs(v.x) > 0.5f ? CharacterAnim.Run : CharacterAnim.Idle,
            _ => v.y > 0.1f ? CharacterAnim.Jump : CharacterAnim.Fall,
        };
    }
}
