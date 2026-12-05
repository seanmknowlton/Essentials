using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Remembers the last solid ground the player stood on, and puts the player
/// back there if they fall below the level.
///
/// Changes made during the polish pass:
///  - The old version only saved a position on platforms tagged "Respawn",
///    and nothing in Level_1 had that tag, so it never saved anything.
///    Now it saves any time the player is standing on solid, non-moving ground
///    (objects with a Rigidbody, like the falling boxes, are skipped so you
///    don't respawn in mid-air where a box used to be).
///  - Moving a CharacterController by setting transform.position gets undone
///    by the controller, so it is now switched off for the teleport.
///  - Added an "On Respawn" event (set in the Inspector). In Level_1 it is
///    wired to PlayerHealth.TakeDamage so falling costs some health.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FallCheckpoint : MonoBehaviour
{
    [Tooltip("If the player goes below this height they are sent back to the last safe spot.")]
    public float fallLimitY = -8f;

    [Tooltip("How far above the saved ground point the player reappears.")]
    public float respawnHeight = 0.5f;

    [Tooltip("Called every time the player is respawned after a fall.")]
    public UnityEvent onRespawn;

    private Vector3 lastSafePosition;
    private CharacterController controller;
    private MySimpleCharacterController mover;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        mover = GetComponent<MySimpleCharacterController>();
        lastSafePosition = transform.position;
    }

    private void LateUpdate()
    {
        // Save a safe spot while standing on solid, still ground
        if (controller.isGrounded &&
            Physics.Raycast(transform.position, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore) &&
            hit.rigidbody == null)
        {
            lastSafePosition = transform.position;
        }

        // Fell off the level
        if (transform.position.y < fallLimitY)
        {
            Respawn();
        }
    }

    private void Respawn()
    {
        controller.enabled = false;
        transform.position = lastSafePosition + Vector3.up * respawnHeight;
        controller.enabled = true;
        if (mover != null) mover.ResetVelocity();
        onRespawn.Invoke();
    }
}
