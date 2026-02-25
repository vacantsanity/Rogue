using UnityEngine;
using RogueDice.Core;

namespace RogueDice.Player
{
    /// <summary>
    /// Handles 2D top-down player movement in dungeon exploration.
    /// Supports both touch (mobile) and keyboard input.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float touchDeadzone = 0.1f;

        [Header("References")]
        [SerializeField] private Animator animator;

        private Rigidbody2D rb;
        private Vector2 moveInput;
        private bool facingRight = true;

        // Animation parameter hashes
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimHorizontal = Animator.StringToHash("Horizontal");
        private static readonly int AnimVertical = Animator.StringToHash("Vertical");

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (animator == null)
                animator = GetComponent<Animator>();

            rb.gravityScale = 0;
            rb.freezeRotation = true;
        }

        void Update()
        {
            // Only allow movement while exploring
            if (GameManager.Instance == null
                || GameManager.Instance.CurrentPhase != GameManager.Phase.Exploring)
            {
                moveInput = Vector2.zero;
                return;
            }

            GatherInput();
            UpdateAnimator();
        }

        void FixedUpdate()
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }

        void GatherInput()
        {
            // ── Keyboard (editor / testing) ──
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            // ── Virtual joystick (mobile) ──
            var joystick = UI.VirtualJoystick.Instance;
            if (joystick != null && joystick.Direction.magnitude > touchDeadzone)
            {
                h = joystick.Direction.x;
                v = joystick.Direction.y;
            }

            moveInput = new Vector2(h, v).normalized;

            // Flip sprite
            if (moveInput.x > 0.01f && !facingRight) Flip();
            else if (moveInput.x < -0.01f && facingRight) Flip();
        }

        void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetFloat(AnimSpeed, moveInput.magnitude);
            animator.SetFloat(AnimHorizontal, moveInput.x);
            animator.SetFloat(AnimVertical, moveInput.y);
        }

        void Flip()
        {
            facingRight = !facingRight;
            Vector3 s = transform.localScale;
            s.x *= -1;
            transform.localScale = s;
        }
    }
}
