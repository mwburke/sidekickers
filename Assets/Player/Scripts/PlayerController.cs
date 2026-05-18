using UnityEngine;

/// <summary>
/// 2D platformer controller mirroring the Godot state machine.
/// States: GROUND → AIR ↔ JUMPING
/// Uses Rigidbody2D with manual gravity (gravityScale = 0).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum State { Ground, Air, Jumping }

    [Header("Stats")]
    [SerializeField] private PlayerStats stats;

    // ── State ────────────────────────────────────────────────────────────────
    private State _state = State.Air;
    private Rigidbody2D _rb;
    private Vector2 _velocity;

    // ── Ground detection ─────────────────────────────────────────────────────
    private bool _isGrounded;
    private float _timeLeftGround;        // for coyote time

    // ── Jump ─────────────────────────────────────────────────────────────────
    private float _jumpHoldTimer;
    private bool  _jumpHeld;
    private bool  _jumpConsumed;          // prevents re-triggering hold

    // ── External impulse (boost / spring) ────────────────────────────────────
    // Stored separately so it isn't clamped by the normal movement logic.
    // Decays each frame via friction so the kick feels punchy then fades.
    private Vector2 _extraVelocity;

    // ── Public read ──────────────────────────────────────────────────────────
    public PlayerStats Stats => stats;
    public bool IsGrounded   => _isGrounded;
    public Vector2 Velocity  => _velocity;

    // ── Sprite ───────────────────────────────────────────────────────────────
    [SerializeField] private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;          // We apply gravity manually
        _rb.freezeRotation = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void OnEnable()
    {
        GameEventBus.PlayerBoosted  += OnBoosted;
        GameEventBus.PlayerSpringed += OnSpringed;
    }

    private void OnDisable()
    {
        GameEventBus.PlayerBoosted  -= OnBoosted;
        GameEventBus.PlayerSpringed -= OnSpringed;
    }

    private void FixedUpdate()
    {
        CheckGround();
        GatherInput(Time.fixedDeltaTime);
        RunStateMachine(Time.fixedDeltaTime);

        // Decay extra impulse velocity (boost/spring) with air friction
        float decay = stats.frictionDeceleration * stats.airFrictionMultiplier * Time.fixedDeltaTime;
        _extraVelocity.x = Mathf.MoveTowards(_extraVelocity.x, 0f, decay);
        _extraVelocity.y = Mathf.MoveTowards(_extraVelocity.y, 0f, decay);

        _rb.linearVelocity = _velocity + _extraVelocity;
    }

    // ── Ground check ─────────────────────────────────────────────────────────
    private void CheckGround()
    {
        Vector2 origin = (Vector2)transform.position + stats.groundCheckOffset;
        bool wasGrounded = _isGrounded;
        _isGrounded = Physics2D.OverlapCircle(origin, stats.groundCheckRadius, stats.groundLayer);

        if (wasGrounded && !_isGrounded)
            _timeLeftGround = Time.time; // started falling — begin coyote window
    }

    // ── Input ────────────────────────────────────────────────────────────────
    private float _horizontalInput;
    private bool  _jumpDown;

    private void GatherInput(float delta)
    {
        _horizontalInput = Input.GetAxisRaw("Horizontal");
        _jumpDown        = Input.GetButton("Jump");

        if (spriteRenderer != null && _horizontalInput != 0)
            spriteRenderer.flipX = _horizontalInput < 0;
    }

    // ── State machine ────────────────────────────────────────────────────────
    private void RunStateMachine(float delta)
    {
        switch (_state)
        {
            case State.Ground:  TickGround(delta);  break;
            case State.Air:     TickAir(delta);     break;
            case State.Jumping: TickJumping(delta); break;
        }
    }

    private void TickGround(float delta)
    {
        _velocity.x = CalcHorizontalVelocity(_velocity.x, delta, onGround: true);
        _velocity.y = 0f; // stay snapped while grounded

        if (!_isGrounded)
        {
            SwitchState(State.Air);
            return;
        }

        if (_jumpDown && !_jumpConsumed)
        {
            SwitchState(State.Jumping);
        }
    }

    private void TickAir(float delta)
    {
        _velocity.x = CalcHorizontalVelocity(_velocity.x, delta, onGround: false);
        _velocity.y = CalcFallSpeed(_velocity.y, delta);

        if (_isGrounded && _velocity.y <= 0f)
        {
            SwitchState(State.Ground);
            return;
        }

        // Coyote jump
        bool inCoyoteWindow = Time.time < _timeLeftGround + stats.coyoteTime;
        if (_jumpDown && !_jumpConsumed && inCoyoteWindow)
        {
            SwitchState(State.Jumping);
        }
    }

    private void TickJumping(float delta)
    {
        _velocity.x = CalcHorizontalVelocity(_velocity.x, delta, onGround: false);

        // Hold jump to extend upward time
        if (_jumpDown && _jumpHoldTimer > 0f)
        {
            _velocity.y = stats.jumpSpeed;
            _jumpHoldTimer -= delta;
        }
        else
        {
            SwitchState(State.Air);
        }

        if (_isGrounded && _velocity.y <= 0f)
        {
            SwitchState(State.Ground);
        }
    }

    private void SwitchState(State next)
    {
        if (next == State.Jumping)
        {
            _jumpHoldTimer = stats.maxJumpHoldTime;
            _jumpConsumed  = true;
            _velocity.y    = stats.jumpSpeed;
        }

        if (next == State.Ground || next == State.Air)
        {
            // Reset jump consumed when grounded so next jump works
            if (next == State.Ground) _jumpConsumed = false;
        }

        _state = next;
    }

    // ── Movement helpers ─────────────────────────────────────────────────────
    private const float DeadZone = 0.1f;

    private float CalcHorizontalVelocity(float vx, float delta, bool onGround)
    {
        if (Mathf.Abs(_horizontalInput) < DeadZone)
        {
            // Friction
            float friction = stats.frictionDeceleration * delta;
            if (onGround) friction = stats.frictionDeceleration * delta;
            else          friction = stats.frictionDeceleration * stats.airFrictionMultiplier * delta;

            vx = Mathf.MoveTowards(vx, 0f, friction);
        }
        else
        {
            float accel = stats.horizontalAcceleration * (onGround ? 1f : stats.airFrictionMultiplier);
            vx += _horizontalInput * accel * delta;
            vx  = Mathf.Clamp(vx, -stats.maxHorizontalSpeed, stats.maxHorizontalSpeed);
        }
        return vx;
    }

    private float CalcFallSpeed(float vy, float delta)
    {
        vy -= stats.gravity * delta;
        vy  = Mathf.Max(vy, -stats.maxFallSpeed);
        return vy;
    }

    // ── External impulses (items) ─────────────────────────────────────────────
    private void OnBoosted(Vector2 direction, float speed)
    {
        // Use _extraVelocity so the impulse isn't immediately clamped by
        // CalcHorizontalVelocity's maxHorizontalSpeed clamp.
        _extraVelocity += direction * speed;
        _state = State.Air;
    }

    private void OnSpringed(Vector2 direction, float speed)
    {
        if (Mathf.Abs(direction.x) > 0.5f)
            _extraVelocity.x = direction.x * speed;
        else
        {
            // Vertical spring: override the normal velocity so it isn't
            // cancelled by accumulated fall speed.
            _velocity.y      = 0f;
            _extraVelocity.y = direction.y * speed;
        }
        _state = State.Air;
    }

    // ── Collision ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D col)
    {
        foreach (ContactPoint2D cp in col.contacts)
        {
            // Normal points downward → player hit a ceiling from below
            if (cp.normal.y < -0.5f)
            {
                if (_velocity.y > 0f)       _velocity.y      = 0f;
                if (_extraVelocity.y > 0f)  _extraVelocity.y = 0f;
                if (_state == State.Jumping) SwitchState(State.Air);
                break;
            }
        }
    }

    // ── Kill / finish ─────────────────────────────────────────────────────────
    /// <summary>Called by PlayerHealth or KillPlane.</summary>
    public void Die() => GameEventBus.EmitPlayerDied();

    private void OnDrawGizmosSelected()
    {
        if (stats == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere((Vector2)transform.position + stats.groundCheckOffset, stats.groundCheckRadius);
    }
}
