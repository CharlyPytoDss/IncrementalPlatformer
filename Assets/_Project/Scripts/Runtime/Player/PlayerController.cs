using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Contrôleur de plateforme 2,5D : physique 3D, mouvement verrouillé sur le plan X/Y (Z = 0).
    /// Le visuel est un SpriteRenderer 2D enfant ; le monde est en 3D.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(PlayerStats))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] SpriteRenderer visual;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float groundCheckDistance = 0.08f;

        Rigidbody _rb;
        CapsuleCollider _col;
        PlayerStats _stats;

        InputAction _move;
        InputAction _jump;

        float _lastGroundedTime = float.NegativeInfinity;
        float _lastJumpPressedTime = float.NegativeInfinity;
        int _jumpsUsed;
        bool _grounded;

        public bool IsGrounded => _grounded;
        public Vector3 Velocity => _rb.linearVelocity;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<CapsuleCollider>();
            _stats = GetComponent<PlayerStats>();

            _rb.useGravity = false; // gravité gérée ici pour un feeling plateforme
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

            // Actions définies en code pour démarrer vite ; à remplacer par un .inputactions si besoin.
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            _move.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/q")
                .With("Positive", "<Keyboard>/d");
            _move.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick/x");
            _move.AddBinding("<Gamepad>/dpad/x");

            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Keyboard>/z");
            _jump.AddBinding("<Keyboard>/w");
            _jump.AddBinding("<Keyboard>/upArrow");
            _jump.AddBinding("<Gamepad>/buttonSouth");
        }

        void OnEnable() { _move.Enable(); _jump.Enable(); }
        void OnDisable() { _move.Disable(); _jump.Disable(); }
        void OnDestroy() { _move.Dispose(); _jump.Dispose(); }

        void Update()
        {
            if (_jump.WasPressedThisFrame())
                _lastJumpPressedTime = Time.time;

            float x = _move.ReadValue<float>();
            if (visual != null && Mathf.Abs(x) > 0.01f)
                visual.flipX = x < 0f;
        }

        void FixedUpdate()
        {
            UpdateGrounded();

            Vector3 v = _rb.linearVelocity;
            float dt = Time.fixedDeltaTime;

            // Horizontal
            float input = _move.ReadValue<float>();
            float target = input * _stats.moveSpeed;
            float rate = Mathf.Abs(target) > 0.01f ? _stats.acceleration : _stats.deceleration;
            if (!_grounded) rate *= _stats.airControl;
            v.x = Mathf.MoveTowards(v.x, target, rate * dt);

            // Saut (coyote time + buffer + sauts multiples)
            bool buffered = Time.time - _lastJumpPressedTime <= _stats.jumpBufferTime;
            bool coyote = Time.time - _lastGroundedTime <= _stats.coyoteTime;
            if (buffered && (coyote || _jumpsUsed < _stats.maxJumps))
            {
                if (!coyote && _jumpsUsed == 0) _jumpsUsed = 1; // tombé d'un bord : le 1er saut est consommé
                if (_jumpsUsed < _stats.maxJumps || coyote)
                {
                    float g = Mathf.Abs(Physics.gravity.y) * _stats.gravityScale;
                    v.y = Mathf.Sqrt(2f * g * _stats.jumpHeight);
                    _jumpsUsed++;
                    _lastJumpPressedTime = float.NegativeInfinity;
                    _lastGroundedTime = float.NegativeInfinity;
                }
            }

            // Gravité
            float gravity = Physics.gravity.y * _stats.gravityScale;
            if (v.y > 0f && !_jump.IsPressed()) gravity *= _stats.lowJumpMultiplier;
            v.y = Mathf.Max(v.y + gravity * dt, -_stats.maxFallSpeed);

            v.z = 0f;
            _rb.linearVelocity = v;
        }

        void UpdateGrounded()
        {
            float radius = _col.radius * 0.95f;
            Vector3 origin = transform.position + _col.center + Vector3.down * (_col.height * 0.5f - _col.radius - 0.02f);
            bool hit = Physics.SphereCast(origin, radius, Vector3.down, out _, groundCheckDistance + 0.02f,
                groundMask, QueryTriggerInteraction.Ignore);

            _grounded = hit && _rb.linearVelocity.y <= 0.01f;
            if (_grounded)
            {
                _lastGroundedTime = Time.time;
                _jumpsUsed = 0;
            }
        }
    }
}
