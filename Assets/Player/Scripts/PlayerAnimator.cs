using UnityEngine;

/// <summary>
/// Drives the Animator "State" int parameter from PlayerController's state.
/// 0=Idle, 1=Run, 2=Jump, 3=Stop
/// Attach to the same GameObject as PlayerController.
/// </summary>
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int StateParam = Animator.StringToHash("State");

    private PlayerController _controller;
    private Animator         _animator;
    private float            _prevVelX;

    private void Awake()
    {
        _controller = GetComponent<PlayerController>();
        _animator   = GetComponent<Animator>();
    }

    private void Update()
    {
        float vx       = _controller.Velocity.x;
        bool grounded  = _controller.IsGrounded;

        int state;
        if (!grounded)
        {
            state = 2; // Jump
        }
        else if (Mathf.Abs(vx) < 0.1f)
        {
            state = 0; // Idle
        }
        else if (Mathf.Sign(vx) != Mathf.Sign(_prevVelX) && Mathf.Abs(_prevVelX) > 0.5f)
        {
            state = 3; // Stop (direction change)
        }
        else
        {
            state = 1; // Run
        }

        _animator.SetInteger(StateParam, state);

        // Note: sprite flipping is handled by PlayerController via SpriteRenderer.flipX
        _prevVelX = vx;
    }
}
