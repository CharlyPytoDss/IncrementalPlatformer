using System;
using UnityEngine;

namespace Game.Player
{
    public enum PlayerState : byte
    {
        Grounded = 0,
        Airborne = 1,
        WallSliding = 2,
        Dashing = 3,
    }

    /// <summary>
    /// Contrôleur de plateforme 2,5D : physique 3D, mouvement verrouillé sur le plan X/Y (Z = 0).
    /// Mécaniques : course, saut variable, accroche au mur (glissade), wall jump, dash horizontal.
    /// Les capacités sont activées via <see cref="PlayerAbilities"/>, les réglages via <see cref="PlayerStats"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    [RequireComponent(typeof(PlayerStats), typeof(PlayerAbilities))]
    public class PlayerController : MonoBehaviour
    {
        const float Skin = 0.05f;

        [SerializeField] LayerMask solidMask = ~0;

        Rigidbody _rb;
        CapsuleCollider _col;
        PlayerStats _stats;
        PlayerAbilities _abilities;
        PlayerInputReader _input;

        float _lastGroundedTime = float.NegativeInfinity;
        float _lastWallTime = float.NegativeInfinity;
        float _lastJumpPressedTime = float.NegativeInfinity;
        float _lastDashPressedTime = float.NegativeInfinity;
        float _wallJumpLockUntil;
        float _dashEndTime = float.NegativeInfinity;
        float _dashReadyTime;
        int _lastWallDir;
        int _dashDir;
        bool _dashAvailable = true;
        bool _controlEnabled = true;
        Collider _lastBumped;
        float _lastBumpTime;

        public PlayerState State { get; private set; }
        public bool FacingLeft { get; private set; }
        public Vector3 Velocity => _rb != null ? _rb.linearVelocity : Vector3.zero;
        public bool ControlEnabled => _controlEnabled;

        public event Action Jumped;
        public event Action WallJumped;
        public event Action Dashed;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<CapsuleCollider>();
            _stats = GetComponent<PlayerStats>();
            _abilities = GetComponent<PlayerAbilities>();

            _rb.useGravity = false; // gravité gérée ici pour un feeling plateforme précis
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

            _input = new PlayerInputReader();
        }

        void OnEnable() => _input.Enable();
        void OnDisable() => _input.Disable();
        void OnDestroy() => _input.Dispose();

        void Update()
        {
            if (!_controlEnabled) return;

            if (_input.JumpPressedThisFrame) _lastJumpPressedTime = Time.time;
            if (_input.DashPressedThisFrame) _lastDashPressedTime = Time.time;

            float x = _input.MoveX;
            bool canTurn = State != PlayerState.Dashing && Time.time >= _wallJumpLockUntil;
            if (canTurn && Mathf.Abs(x) > 0.1f) FacingLeft = x < 0f;
        }

        void FixedUpdate()
        {
            if (!_controlEnabled)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            float now = Time.time;
            float dt = Time.fixedDeltaTime;
            Vector3 v = _rb.linearVelocity;
            float input = _input.MoveX;

            bool grounded = CheckGround(v);
            int wallDir = grounded ? 0 : CheckWall();

            if (grounded)
            {
                _lastGroundedTime = now;
                _dashAvailable = true;
            }
            if (wallDir != 0)
            {
                _lastWallTime = now;
                _lastWallDir = wallDir;
            }

            // --- Dash -----------------------------------------------------------------
            bool dashBuffered = now - _lastDashPressedTime <= _stats.inputBufferTime;
            if (_abilities.dash && _dashAvailable && now >= _dashReadyTime && dashBuffered)
            {
                _dashDir = Mathf.Abs(input) > 0.1f ? (int)Mathf.Sign(input) : (FacingLeft ? -1 : 1);
                if (wallDir != 0 && _dashDir == wallDir) _dashDir = -wallDir; // contre un mur : on dash à l'opposé
                _dashEndTime = now + _stats.dashDuration;
                _dashReadyTime = _dashEndTime + _stats.dashCooldown;
                _dashAvailable = false;
                _lastDashPressedTime = float.NegativeInfinity;
                FacingLeft = _dashDir < 0;
                Dashed?.Invoke();
            }

            if (now < _dashEndTime)
            {
                State = PlayerState.Dashing;
                _rb.linearVelocity = new Vector3(_dashDir * _stats.dashSpeed, 0f, 0f);
                return;
            }

            // --- Horizontal -----------------------------------------------------------
            float target = input * _stats.moveSpeed;
            float accel = Mathf.Abs(target) > 0.01f ? _stats.acceleration : _stats.deceleration;
            if (!grounded) accel *= _stats.airControl;
            if (now < _wallJumpLockUntil) accel *= 0.2f;
            v.x = Mathf.MoveTowards(v.x, target, accel * dt);

            // --- Accroche au mur ------------------------------------------------------
            bool pushingIntoWall = wallDir != 0 && input * wallDir > 0.1f;
            bool sliding = _abilities.wallGrip && pushingIntoWall && v.y <= 0f;
            if (sliding) _dashAvailable = true;

            // --- Saut / wall jump -----------------------------------------------------
            bool jumpBuffered = now - _lastJumpPressedTime <= _stats.inputBufferTime;
            if (jumpBuffered)
            {
                if (now - _lastGroundedTime <= _stats.coyoteTime)
                {
                    v.y = JumpVelocity(_stats.jumpHeight);
                    _lastGroundedTime = float.NegativeInfinity;
                    _lastJumpPressedTime = float.NegativeInfinity;
                    sliding = false;
                    Jumped?.Invoke();
                }
                else if (_abilities.wallJump && now - _lastWallTime <= _stats.coyoteTime)
                {
                    v.x = -_lastWallDir * _stats.wallJumpPush;
                    v.y = JumpVelocity(_stats.wallJumpHeight);
                    _wallJumpLockUntil = now + _stats.wallJumpControlLock;
                    FacingLeft = _lastWallDir > 0;
                    _lastWallTime = float.NegativeInfinity;
                    _lastJumpPressedTime = float.NegativeInfinity;
                    sliding = false;
                    WallJumped?.Invoke();
                }
            }

            // --- Gravité (saut variable : relâcher Saut en montée = gravité renforcée) ---
            float gravity = Physics.gravity.y * _stats.gravityScale;
            if (v.y > 0f && !_input.JumpHeld) gravity *= _stats.jumpCutGravityMultiplier;
            v.y += gravity * dt;
            float maxFall = sliding ? _stats.wallSlideSpeed : _stats.maxFallSpeed;
            v.y = Mathf.Max(v.y, -maxFall);

            if (v.y > 0f) CheckHeadBump(ref v, dt);

            v.z = 0f;
            _rb.linearVelocity = v;
            State = grounded ? PlayerState.Grounded : sliding ? PlayerState.WallSliding : PlayerState.Airborne;
        }

        float JumpVelocity(float height) => Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * _stats.gravityScale * height);

        // ---------------------------------------------------------------- Détections

        void GetCapsule(out Vector3 bottom, out Vector3 top, out float radius)
        {
            Vector3 center = _rb.position + _col.center;
            float half = Mathf.Max(0f, _col.height * 0.5f - _col.radius);
            bottom = center + Vector3.down * half;
            top = center + Vector3.up * half;
            radius = _col.radius;
        }

        bool CheckGround(Vector3 velocity)
        {
            if (velocity.y > 0.01f) return false;
            GetCapsule(out var bottom, out _, out float r);
            if (Physics.SphereCast(bottom, r * 0.95f, Vector3.down, out var hit, Skin + 0.05f, solidMask,
                    QueryTriggerInteraction.Ignore))
                return hit.normal.y > 0.6f;
            return false;
        }

        int CheckWall()
        {
            GetCapsule(out var bottom, out var top, out float r);
            Vector3 mid = (bottom + top) * 0.5f;
            Vector3 p1 = Vector3.Lerp(mid, top, 0.8f);
            Vector3 p2 = Vector3.Lerp(mid, bottom, 0.8f);
            float dist = Skin + 0.05f;

            if (Physics.CapsuleCast(p1, p2, r * 0.95f, Vector3.right, out var hitR, dist, solidMask,
                    QueryTriggerInteraction.Ignore) && Mathf.Abs(hitR.normal.x) > 0.7f)
                return 1;
            if (Physics.CapsuleCast(p1, p2, r * 0.95f, Vector3.left, out var hitL, dist, solidMask,
                    QueryTriggerInteraction.Ignore) && Mathf.Abs(hitL.normal.x) > 0.7f)
                return -1;
            return 0;
        }

        void CheckHeadBump(ref Vector3 v, float dt)
        {
            GetCapsule(out _, out var top, out float r);
            if (!Physics.SphereCast(top, r * 0.9f, Vector3.up, out var hit, v.y * dt + Skin, solidMask,
                    QueryTriggerInteraction.Ignore))
                return;

            var bumpable = hit.collider.GetComponentInParent<IHeadBumpable>();
            if (bumpable == null) return;

            // Un seul déclenchement par contact.
            if (hit.collider == _lastBumped && Time.time - _lastBumpTime < 0.2f) return;
            _lastBumped = hit.collider;
            _lastBumpTime = Time.time;
            v.y = 0f;
            bumpable.OnHeadBump(this);
        }

        // ---------------------------------------------------------------- API

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled && _rb != null) _rb.linearVelocity = Vector3.zero;
        }

        /// <summary>Téléporte le joueur et remet son état de mouvement à zéro (respawn).</summary>
        public void Teleport(Vector3 position)
        {
            position.z = 0f;
            _rb.position = position;
            transform.position = position;
            _rb.linearVelocity = Vector3.zero;
            _dashEndTime = float.NegativeInfinity;
            _dashAvailable = true;
            _wallJumpLockUntil = 0f;
            _lastJumpPressedTime = float.NegativeInfinity;
            _lastDashPressedTime = float.NegativeInfinity;
            State = PlayerState.Airborne;
        }
    }
}
