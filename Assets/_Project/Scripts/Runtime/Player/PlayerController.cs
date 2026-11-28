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
        Gliding = 4,
    }

    /// <summary>
    /// Contrôleur de plateforme 2,5D : physique 3D, mouvement verrouillé sur le plan X/Y (Z = 0).
    /// Mécaniques : course, saut variable, accroche au mur (glissade), wall jump, sauts en l'air,
    /// dash (horizontal ou 8 directions, plusieurs charges), planer.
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
        Vector2 _dashDir;
        int _dashesLeft = 1;
        int _airJumpsUsed;
        bool _wasDashing;
        bool _controlEnabled = true;
        Collider _lastBumped;
        float _lastBumpTime;

        PlayerMovementConfig Cfg => _stats.Config;

        public PlayerState State { get; private set; }
        public bool FacingLeft { get; private set; }
        public Vector3 Velocity => _rb != null ? _rb.linearVelocity : Vector3.zero;
        public bool ControlEnabled => _controlEnabled;

        public event Action Jumped;
        public event Action AirJumped;
        public event Action WallJumped;
        public event Action Dashed;
        /// <summary>Le joueur touche le sol après avoir été en l'air (son d'atterrissage…).</summary>
        public event Action Landed;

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
                RefillAirResources();
            }
            if (wallDir != 0)
            {
                _lastWallTime = now;
                _lastWallDir = wallDir;
            }

            // --- Dash -----------------------------------------------------------------
            bool dashBuffered = now - _lastDashPressedTime <= Cfg.inputBufferTime;
            if (_abilities.dash && _dashesLeft > 0 && now >= _dashReadyTime && dashBuffered)
            {
                _dashDir = ComputeDashDirection(input, wallDir);
                _dashEndTime = now + Cfg.dashDuration;
                _dashReadyTime = _dashEndTime + Cfg.dashCooldown;
                _dashesLeft--;
                _lastDashPressedTime = float.NegativeInfinity;
                if (Mathf.Abs(_dashDir.x) > 0.01f) FacingLeft = _dashDir.x < 0;
                Dashed?.Invoke();
            }

            if (now < _dashEndTime)
            {
                State = PlayerState.Dashing;
                _wasDashing = true;
                _rb.linearVelocity = new Vector3(_dashDir.x, _dashDir.y, 0f) * Cfg.dashSpeed;
                return;
            }
            if (_wasDashing)
            {
                // Fin de dash : on ne garde qu'une partie de l'élan vertical (sinon un dash vers le haut envoie très haut).
                _wasDashing = false;
                if (v.y > 0f) v.y *= Cfg.upDashMomentumKept;
            }

            // --- Horizontal -----------------------------------------------------------
            float target = input * _stats.MoveSpeed;
            float accel = Mathf.Abs(target) > 0.01f ? Cfg.acceleration : Cfg.deceleration;
            if (!grounded) accel *= Cfg.airControl;
            if (now < _wallJumpLockUntil) accel *= 0.2f;
            v.x = Mathf.MoveTowards(v.x, target, accel * dt);

            // --- Accroche au mur ------------------------------------------------------
            bool pushingIntoWall = wallDir != 0 && input * wallDir > 0.1f;
            bool sliding = _abilities.wallGrip && pushingIntoWall && v.y <= 0f;
            if (sliding) RefillAirResources();

            // --- Saut : sol (avec coyote time) > wall jump > saut en l'air ------------
            bool jumpBuffered = now - _lastJumpPressedTime <= Cfg.inputBufferTime;
            if (jumpBuffered)
            {
                if (now - _lastGroundedTime <= Cfg.coyoteTime)
                {
                    v.y = JumpVelocity(_stats.JumpHeight);
                    _lastGroundedTime = float.NegativeInfinity;
                    ConsumeJump(ref sliding);
                    Jumped?.Invoke();
                }
                else if (_abilities.wallJump && now - _lastWallTime <= Cfg.coyoteTime)
                {
                    v.x = -_lastWallDir * Cfg.wallJumpPush;
                    v.y = JumpVelocity(Cfg.wallJumpHeight);
                    _wallJumpLockUntil = now + Cfg.wallJumpControlLock;
                    FacingLeft = _lastWallDir > 0;
                    _lastWallTime = float.NegativeInfinity;
                    ConsumeJump(ref sliding);
                    WallJumped?.Invoke();
                }
                else if (_airJumpsUsed < _abilities.airJumps && wallDir == 0)
                {
                    v.y = JumpVelocity(Cfg.airJumpHeight);
                    _airJumpsUsed++;
                    ConsumeJump(ref sliding);
                    AirJumped?.Invoke();
                }
            }

            // --- Gravité (saut variable : relâcher Saut en montée = gravité renforcée) ---
            float gravity = Physics.gravity.y * Cfg.gravityScale;
            if (v.y > 0f && !_input.JumpHeld) gravity *= Cfg.jumpCutGravityMultiplier;
            v.y += gravity * dt;

            bool gliding = _abilities.glide && !grounded && !sliding && v.y < 0f && _input.JumpHeld;
            float maxFall = sliding ? Cfg.wallSlideSpeed * _abilities.wallSlideMultiplier
                : gliding ? Cfg.glideFallSpeed
                : Cfg.maxFallSpeed;
            v.y = Mathf.Max(v.y, -maxFall);

            if (v.y > 0f) CheckHeadBump(ref v, dt);

            v.z = 0f;
            _rb.linearVelocity = v;
            if (grounded && State != PlayerState.Grounded && State != PlayerState.Dashing) Landed?.Invoke();
            State = grounded ? PlayerState.Grounded
                : sliding ? PlayerState.WallSliding
                : gliding ? PlayerState.Gliding
                : PlayerState.Airborne;
        }

        void ConsumeJump(ref bool sliding)
        {
            _lastJumpPressedTime = float.NegativeInfinity;
            sliding = false;
        }

        /// <summary>Recharge les sauts en l'air et les dashs (au sol ou accroché à un mur).</summary>
        void RefillAirResources()
        {
            _airJumpsUsed = 0;
            _dashesLeft = Mathf.Max(1, _abilities.dashCharges);
        }

        Vector2 ComputeDashDirection(float inputX, int wallDir)
        {
            float x = Mathf.Abs(inputX) > 0.3f ? Mathf.Sign(inputX) : 0f;
            float y = 0f;
            if (_abilities.directionalDash)
            {
                float inputY = _input.MoveY;
                y = Mathf.Abs(inputY) > 0.3f ? Mathf.Sign(inputY) : 0f;
            }
            if (x == 0f && y == 0f) x = FacingLeft ? -1f : 1f;
            if (wallDir != 0 && Mathf.Approximately(x, wallDir)) x = -wallDir; // contre un mur : on dash à l'opposé
            return new Vector2(x, y).normalized;
        }

        float JumpVelocity(float height) => Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * Cfg.gravityScale * height);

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
            _wasDashing = false;
            RefillAirResources();
            _wallJumpLockUntil = 0f;
            _lastJumpPressedTime = float.NegativeInfinity;
            _lastDashPressedTime = float.NegativeInfinity;
            State = PlayerState.Airborne;
        }

        /// <summary>Petit rebond vers le haut (utilisé quand un bouclier absorbe un coup).</summary>
        public void Bounce(float height)
        {
            if (_rb == null) return;
            _dashEndTime = float.NegativeInfinity;
            var v = _rb.linearVelocity;
            v.y = JumpVelocity(height);
            _rb.linearVelocity = v;
        }
    }
}
