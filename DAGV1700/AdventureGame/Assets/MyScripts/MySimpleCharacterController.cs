using UnityEngine;

/// <summary>
/// Controls basic movement of the 2D platformer character:
/// walking, jumping (with a double jump), gravity, facing direction,
/// and keeping the character on the z = 0 plane.
///
/// Changes made during the polish pass (see the report for details):
///  - Jumping is now reliable. Before, the grounded check reset the jump
///    in the same frame you pressed it, so many jump presses were ignored.
///  - Vertical movement is applied once per frame (it was applied twice).
///  - The character now flips to face the way it moves, for BOTH the arrow
///    keys and A/D. This replaces the two FlipTransformBehaviour components.
///  - Hitting your head on a ceiling stops the upward motion.
///  - Added ResetVelocity() and SetCanMove() so other scripts
///    (FallCheckpoint, PlayerHealth) can respawn or freeze the player.
///  - The player can push loose boxes, and touching a MyFallingBox makes it fall.
///  - SetJumpForce() lets a pickup (the Jump Boost) make jumps higher.
/// </summary>
[Tooltip("Controls basic movement of a 2D platformer character.")]
[RequireComponent(typeof(CharacterController))]
public class MySimpleCharacterController : MonoBehaviour
{
    [Tooltip("The speed at which the character moves horizontally.")]
    public float moveSpeed = 5f;

    [Tooltip("How high the character jumps.")]
    public float jumpForce = 2f;

    [Tooltip("The constant downward force applied by gravity.")]
    public float gravity = -36f;

    [Tooltip("How many jumps you get before touching the ground again (2 = double jump).")]
    public int maxJumps = 2;

    [Tooltip("Turn the character to face the direction it is moving.")]
    public bool faceMoveDirection = true;

    [Tooltip("Let the player push loose boxes by walking into them.")]
    public bool canPushBoxes = true;

    [Tooltip("How fast a pushed box slides.")]
    public float pushSpeed = 2.5f;

    private CharacterController controller;
    private Vector3 velocity;
    private Transform thisTransform;
    private int jumpCount;
    private bool canMove = true;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        thisTransform = transform;
    }

    private void Update()
    {
        var grounded = controller.isGrounded;

        // Standing on the ground: keep a small downward push so isGrounded stays true,
        // and give the jumps back.
        if (grounded && velocity.y < 0f)
        {
            velocity.y = -2f;
            jumpCount = 0;
        }

        var moveInput = canMove ? Input.GetAxis("Horizontal") : 0f;

        // Jump (and double jump)
        if (canMove && Input.GetButtonDown("Jump") && jumpCount < maxJumps)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
            jumpCount++;
        }

        // Gravity
        velocity.y += gravity * Time.deltaTime;

        // Move once per frame with both the horizontal and vertical parts
        var move = new Vector3(moveInput * moveSpeed, velocity.y, 0f);
        var flags = controller.Move(move * Time.deltaTime);

        // Bumped our head: stop going up
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0f)
        {
            velocity.y = 0f;
        }

        FaceDirection(moveInput);
        KeepCharacterOnXAxis();
    }

    /// <summary>
    /// Rotates the character to face left or right based on input.
    /// </summary>
    private void FaceDirection(float moveInput)
    {
        if (!faceMoveDirection) return;
        if (moveInput > 0.01f) thisTransform.rotation = Quaternion.Euler(0f, 0f, 0f);
        else if (moveInput < -0.01f) thisTransform.rotation = Quaternion.Euler(0f, 180f, 0f);
    }

    /// <summary>
    /// Ensures the character remains on the z = 0 plane.
    /// </summary>
    private void KeepCharacterOnXAxis()
    {
        var currentPosition = thisTransform.position;
        currentPosition.z = 0f;
        thisTransform.position = currentPosition;
    }

    /// <summary>
    /// Unity calls this when the CharacterController bumps into a collider while moving.
    /// Used to (1) tell falling boxes the player touched them and
    /// (2) push loose boxes sideways. A CharacterController can't push Rigidbodies on its own.
    /// </summary>
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var fallingBox = hit.collider.GetComponent<MyFallingBox>();
        if (fallingBox != null) fallingBox.PlayerTouched();

        if (!canPushBoxes) return;
        var body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic) return;   // static or held-up boxes can't be pushed
        if (hit.moveDirection.y < -0.3f) return;          // standing on top: don't push it down
        if (Mathf.Abs(hit.moveDirection.x) < 0.1f) return;

        var velocity = body.linearVelocity;
        velocity.x = hit.moveDirection.x * pushSpeed;
        body.linearVelocity = velocity;
    }

    /// <summary>Changes how high the player jumps (used by the Jump Boost pickup).</summary>
    public void SetJumpForce(float value)
    {
        jumpForce = value;
    }

    /// <summary>Stops all falling/jumping motion (used when respawning).</summary>
    public void ResetVelocity()
    {
        velocity = Vector3.zero;
        jumpCount = 0;
    }

    /// <summary>Turns player input on or off (used on Game Over).</summary>
    public void SetCanMove(bool value)
    {
        canMove = value;
    }
}
