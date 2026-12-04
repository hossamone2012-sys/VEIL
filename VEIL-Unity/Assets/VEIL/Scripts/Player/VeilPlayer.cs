using VEIL.Combat;
using UnityEngine;

namespace VEIL.Player
{
    /// <summary>
    /// HOSS / ABDO movement controller: run accel/decel, jump buffering, coyote time,
    /// variable-height jump, unlockable double jump, dash, wall slide + wall jump,
    /// moving-platform carry, one-way platforms, knockback and i-frame flicker.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public class VeilPlayer : MonoBehaviour
    {
        [SerializeField] private MovementConfig config = new MovementConfig();
        [SerializeField] private CharacterProfile profile;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private LayerMask wallMask = ~0;
        [SerializeField] private Transform groundProbe;
        [SerializeField] private Transform wallProbeFront;
        [SerializeField] private float probeRadius = 0.12f;
        [SerializeField] private float wallProbeOffset = 0.55f;

        public MovementConfig Config => config;
        public CharacterProfile Profile => profile;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public bool IsGrounded { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsWallSliding { get; private set; }
        public int Facing { get; private set; } = 1;
        public int AirJumpsLeft { get; private set; }
        public bool DoubleJumpUnlocked { get; private set; } = true;
        public bool DashUnlocked { get; private set; } = true;
        public Health Health => _health;

        public event System.Action<int, int> HealthChanged;
        public event System.Action Defeated;
        public event System.Action Landed;
        public event System.Action Dashed;
        public event System.Action<int> AirJumped;
        public event System.Action<int> WallJumped;

        private Rigidbody2D _body;
        private CapsuleCollider2D _capsule;
        private Health _health;
        private SpriteRenderer _renderer;
        private Vector2 _moveInput;
        private bool _jumpPressedThisFrame;
        private bool _jumpHeld;
        private bool _dashRequested;
        private float _timeSinceGrounded = 999f;
        private float _timeSinceJumpPressed = 999f;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _knockbackTimer;
        private Vector2 _dashDirection;
        private bool _jumpCutApplied;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _capsule = GetComponent<CapsuleCollider2D>();
            _health = GetComponent<Health>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }
            if (profile == null) profile = CharacterProfile.Default(CharacterKind.HOSS);
            Landed += OnLandedVfx;
            Dashed += OnDashedVfx;
            EnsureProbes();
        }

        private void EnsureProbes()
        {
            if (groundProbe == null)
            {
                var go = new GameObject("GroundProbe");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -_capsule.size.y * 0.5f - 0.02f, 0f);
                groundProbe = go.transform;
            }
            if (wallProbeFront == null)
            {
                var go = new GameObject("WallProbeFront");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(wallProbeOffset, 0f, 0f);
                wallProbeFront = go.transform;
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }
        }

        public void SetProfile(CharacterProfile value)
        {
            profile = value;
            if (_health != null) _health.SetMaxHealth(value.maxHealth);
        }

        /// <summary>Called once per frame by an input driver with the current input snapshot.</summary>
        public void FeedInput(Vector2 move, bool jumpPressed, bool jumpHeld, bool dashPressed)
        {
            _moveInput = move;
            if (jumpPressed) _timeSinceJumpPressed = 0f;
            _jumpHeld = jumpHeld;
            if (dashPressed) _dashRequested = true;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            _timeSinceGrounded += dt;
            _timeSinceJumpPressed += dt;
            _dashCooldownTimer -= dt;

            UpdateGrounded();
            UpdateFacing();
            TickSurfaceAudio();

            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= dt;
                _body.gravityScale = _body.linearVelocity.y < 0f ? config.fallGravityMultiplier : 1f;
                ClampFall();
                return;
            }

            if (IsDashing)
            {
                _dashTimer -= dt;
                _body.linearVelocity = _dashDirection * MovementMath.DashSpeed(config.dashDistance, config.dashDuration);
                if (_dashTimer <= 0f) EndDash();
                return;
            }

            HandleJump();

            float targetX = _moveInput.x * config.runSpeed;
            float accelTime = IsGrounded ? config.groundAccelTime : config.airAccelTime;
            float newX = MovementMath.Accelerate(_body.linearVelocity.x, targetX, accelTime, dt);

            UpdateWallSlide();
            if (IsWallSliding)
            {
                _body.linearVelocity = new Vector2(newX, Mathf.Max(_body.linearVelocity.y, -config.wallSlideSpeed));
            }
            else
            {
                _body.linearVelocity = new Vector2(newX, _body.linearVelocity.y);
            }

            ApplyPlatformCarry();

            if (!_jumpCutApplied && !_jumpHeld && _body.linearVelocity.y > 0f)
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x,
                    MovementMath.JumpCut(_body.linearVelocity.y, config.jumpCutMultiplier));
                _jumpCutApplied = true;
            }

            _body.gravityScale = _body.linearVelocity.y < 0f ? config.fallGravityMultiplier : 1f;
            ClampFall();
            _dashRequested = false;
        }

        private void ClampFall()
        {
            var v = _body.linearVelocity;
            if (v.y < -config.maxFallSpeed) v.y = -config.maxFallSpeed;
            _body.linearVelocity = v;
        }

        private void OnLandedVfx()
        {
            Gameplay.VfxPool.Play("vfx_dust", transform.position + Vector3.down * 0.45f,
                new Color(0.85f, 0.88f, 0.95f, 0.9f), 0.8f, 5, 12f);
            Audio.VeilAudioManager.Play("land");
            Core.CameraRig2DShaker.RequestImpact(_body.linearVelocity.y < -18f ? 0.34f : 0.16f);
        }

        private void OnDashedVfx()
        {
            Gameplay.VfxPool.Play("vfx_dash", transform.position,
                new Color(0.5f, 0.9f, 1f, 0.8f), 1f, 5, 14f);
            Audio.VeilAudioManager.Play("dash");
        }

        private Audio.VeilSurfaceAudio _surface;

        private void TickSurfaceAudio()
        {
            if (_surface == null) _surface = GetComponent<Audio.VeilSurfaceAudio>() ?? gameObject.AddComponent<Audio.VeilSurfaceAudio>();
            string regionKey = null;
            var gm = Core.GameManager.Instance;
            if (gm != null && gm.SceneFlow != null)
            {
                var node = World.VeilRoomGraph.Get(gm.SceneFlow.CurrentSceneName);
                if (node != null) regionKey = node.RegionKey;
            }
            bool sprinting = Mathf.Abs(_moveInput.x) > 0.85f;
            _surface.Tick(IsGrounded, sprinting, regionKey);
        }

        private void UpdateGrounded()
        {
            bool wasGrounded = IsGrounded;
            IsGrounded = Physics2D.OverlapCircle(groundProbe.position, probeRadius, groundMask) != null
                         && Mathf.Abs(_body.linearVelocity.y) < 2.5f;
            if (IsGrounded)
            {
                _timeSinceGrounded = 0f;
                AirJumpsLeft = config.maxAirJumps;
                if (!wasGrounded) Landed?.Invoke();
            }
        }

        private void UpdateFacing()
        {
            if (Mathf.Abs(_moveInput.x) > 0.1f && !IsDashing)
            {
                Facing = _moveInput.x > 0f ? 1 : -1;
                var s = transform.localScale;
                s.x = Mathf.Abs(s.x) * Facing;
                transform.localScale = s;
            }
        }

        private void HandleJump()
        {
            bool buffered = MovementMath.JumpBuffered(_timeSinceJumpPressed, config.jumpBufferTime);
            if (!buffered) return;

            if (MovementMath.CoyoteActive(_timeSinceGrounded, config.coyoteTime))
            {
                DoJump(config.jumpVelocity);
                Audio.VeilAudioManager.Play("jump");
            }
            else if (IsWallSliding || TimeSinceTouchingWall() < config.wallStickTime)
            {
                int away = -Facing;
                _body.linearVelocity = new Vector2(away * config.wallJumpPushVelocity, config.wallJumpUpVelocity);
                Facing = away;
                var s = transform.localScale;
                s.x = Mathf.Abs(s.x) * Facing;
                transform.localScale = s;
                _timeSinceJumpPressed = 999f;
                _jumpCutApplied = false;
                WallJumped?.Invoke(away);
                Audio.VeilAudioManager.Play("jump");
            }
            else if (DoubleJumpUnlocked && AirJumpsLeft > 0)
            {
                AirJumpsLeft--;
                DoJump(config.jumpVelocity * 0.92f);
                AirJumped?.Invoke(AirJumpsLeft);
                Audio.VeilAudioManager.Play("doublejump");
            }
        }

        private float _timeSinceWallTouch = 999f;

        private float TimeSinceTouchingWall()
        {
            return _timeSinceWallTouch;
        }

        private void DoJump(float velocity)
        {
            _timeSinceJumpPressed = 999f;
            _timeSinceGrounded = 999f;
            _jumpCutApplied = false;
            _body.linearVelocity = new Vector2(_body.linearVelocity.x, velocity);
        }

        private void UpdateWallSlide()
        {
            bool touchingWall = wallProbeFront != null
                && Physics2D.OverlapCircle(wallProbeFront.position, probeRadius, wallMask) != null;
            if (touchingWall) _timeSinceWallTouch = 0f; else _timeSinceWallTouch += Time.fixedDeltaTime;
            bool pressingTowardWall = touchingWall && Mathf.Sign(_moveInput.x) == Facing && Mathf.Abs(_moveInput.x) > 0.1f;
            IsWallSliding = !IsGrounded && pressingTowardWall && _body.linearVelocity.y < 0f;
        }

        private void ApplyPlatformCarry()
        {
            var hit = Physics2D.OverlapCircle(groundProbe.position, probeRadius + 0.05f, groundMask);
            if (hit != null && hit.attachedRigidbody != null
                && hit.attachedRigidbody.bodyType == RigidbodyType2D.Kinematic)
            {
                _body.position += hit.attachedRigidbody.linearVelocity * Time.fixedDeltaTime;
            }
        }

        private bool TryDash()
        {
            if (!DashUnlocked || IsDashing || _dashCooldownTimer > 0f) return false;
            var energy = GetComponent<PlayerEnergy>();
            if (energy != null && !energy.TrySpendDash()) return false;
            float dirX = Mathf.Abs(_moveInput.x) > 0.1f ? Mathf.Sign(_moveInput.x) : Facing;
            _dashDirection = new Vector2(dirX, 0f);
            Facing = dirX > 0f ? 1 : -1;
            IsDashing = true;
            _dashTimer = config.dashDuration;
            _dashCooldownTimer = config.dashCooldown;
            _body.gravityScale = 0f;
            _jumpCutApplied = true;
            Dashed?.Invoke();
            return true;
        }

        private void EndDash()
        {
            IsDashing = false;
            _body.gravityScale = 1f;
            var v = _body.linearVelocity;
            _body.linearVelocity = new Vector2(v.x * 0.6f, Mathf.Min(v.y, config.jumpVelocity * 0.25f));
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            _knockbackTimer = config.knockbackRecoveryTime;
            if (IsDashing) EndDash();
            _body.linearVelocity = impulse;
        }

        private void OnDamaged(DamageInfo info, int remaining)
        {
            HealthChanged?.Invoke(remaining, _health.MaxHealth);
            Audio.VeilAudioManager.Play("hurt");
            float dir = transform.position.x < info.SourcePosition.x ? -1f : 1f;
            ApplyKnockback(new Vector2(dir * Mathf.Max(3f, Mathf.Abs(info.Knockback.x)),
                Mathf.Max(2.5f, info.Knockback.y)));
            if (_renderer != null) StartCoroutine(FlickerWhileInvulnerable());
        }

        private System.Collections.IEnumerator FlickerWhileInvulnerable()
        {
            if (_health == null || _renderer == null) yield break;
            while (_health.IsInvulnerable)
            {
                _renderer.enabled = !_renderer.enabled;
                yield return new WaitForSeconds(0.06f);
            }
            _renderer.enabled = true;
        }

        private void OnDied()
        {
            Defeated?.Invoke();
            Audio.VeilAudioManager.Play("death");
            if (Audio.VeilMusicDirector.Instance != null) Audio.VeilMusicDirector.Instance.PlayTrack("gameover");
            Core.GameEvents.RaisePlayerDied();
        }

        public void RespawnAt(Vector2 position)
        {
            transform.position = position;
            _body.linearVelocity = Vector2.zero;
            if (_health != null) _health.RestoreFull();
            Core.GameEvents.RaisePlayerRespawned();
        }

        public void UnlockDoubleJump() { DoubleJumpUnlocked = true; Core.GameEvents.RaiseAbilityUnlocked(1); }
        public void UnlockDash() { DashUnlocked = true; Core.GameEvents.RaiseAbilityUnlocked(2); }
    }
}
