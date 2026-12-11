using System.Collections;
using UnityEngine;

/// <summary>
/// A wooden box that waits in the air until the player touches it,
/// shakes for a moment, then falls. Once it has fallen the player can push it around
/// (see OnControllerColliderHit in MySimpleCharacterController).
///
/// Why: the class FallingBox prefab tried to keep the box still with Rigidbody.Sleep()
/// when the level loaded, but Unity's physics wakes it right back up, so the boxes
/// (including the stepping stones over the gap) fell as soon as the game started.
/// Here the Rigidbody is set to Kinematic (held in place) until it is time to fall.
///
/// If a box falls off the level it comes back to where it started after a short wait,
/// so the stepping stones over the gap can be used again.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class MyFallingBox : MonoBehaviour
{
    [Tooltip("Hold the box still until the player touches it. Untick for a loose crate that can be pushed right away.")]
    public bool startHeld = true;

    [Tooltip("Fall when the player touches the box. Untick to make it stay up forever.")]
    public bool dropWhenTouched = true;

    [Tooltip("Seconds the box shakes before it falls.")]
    public float dropDelay = 0.5f;

    [Tooltip("Wiggle the box while it is about to fall.")]
    public bool shakeBeforeDrop = true;

    [Tooltip("If the box falls below this height it goes back to its starting spot.")]
    public float resetBelowY = -8f;

    [Tooltip("Seconds before a box that fell off the level comes back.")]
    public float resetDelay = 2f;

    private Rigidbody rb;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private bool dropping;
    private bool resetting;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        startRotation = transform.rotation;

        // Keep the box flat in the 2D plane: no sliding toward/away from the camera, no tumbling.
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        rb.isKinematic = startHeld;   // hold it in the air until the player touches it
    }

    private void Update()
    {
        if (!resetting && !rb.isKinematic && transform.position.y < resetBelowY)
        {
            StartCoroutine(ResetBox());
        }
    }

    /// <summary>Called by the player's controller when it bumps into or stands on this box.</summary>
    public void PlayerTouched()
    {
        if (!dropWhenTouched || dropping || resetting || !rb.isKinematic) return;
        StartCoroutine(Drop());
    }

    private IEnumerator Drop()
    {
        dropping = true;
        var basePosition = transform.position;
        var timer = 0f;
        while (timer < dropDelay)
        {
            if (shakeBeforeDrop)
                transform.position = basePosition + (Vector3)(Random.insideUnitCircle * 0.03f);
            timer += Time.deltaTime;
            yield return null;
        }
        transform.position = basePosition;
        rb.isKinematic = false;   // let gravity take it
        rb.WakeUp();
        dropping = false;
    }

    private IEnumerator ResetBox()
    {
        resetting = true;
        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;
        yield return new WaitForSeconds(resetDelay);
        transform.SetPositionAndRotation(startPosition, startRotation);
        rb.isKinematic = startHeld;
        resetting = false;
    }
}
