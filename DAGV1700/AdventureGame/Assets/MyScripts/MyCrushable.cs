using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Lets an enemy be squashed by a falling box.
/// When a falling (non-kinematic) Rigidbody enters this enemy's trigger from above,
/// moving downward, the enemy is flattened, stops moving and hurting the player,
/// and "On Crushed" runs (set in the Inspector: score, particles, sound, message).
/// Pushing a box into the enemy sideways does NOT count; it has to fall on it.
/// </summary>
public class MyCrushable : MonoBehaviour
{
    [Tooltip("How fast (downward) the box must be falling to squash this.")]
    public float minFallSpeed = 2f;

    [Tooltip("Seconds the flattened enemy stays visible before it disappears.")]
    public float removeDelay = 1.5f;

    [Tooltip("Runs once when squashed.")]
    public UnityEvent onCrushed;

    private bool crushed;

    private void OnTriggerEnter(Collider other)
    {
        if (crushed) return;
        var body = other.attachedRigidbody;
        if (body == null || body.isKinematic) return;                    // only loose boxes
        if (body.linearVelocity.y > -minFallSpeed) return;               // must be falling
        if (other.bounds.center.y < transform.position.y) return;        // must come from above
        Crush();
    }

    /// <summary>Squashes the enemy (can also be called from an event).</summary>
    public void Crush()
    {
        if (crushed) return;
        crushed = true;

        // Stop moving and stop hurting the player
        foreach (var behaviour in GetComponents<Behaviour>())
        {
            if (behaviour == this || behaviour is AudioSource) continue;
            behaviour.enabled = false;
        }
        foreach (var col in GetComponents<Collider>()) col.enabled = false;

        onCrushed.Invoke();
        StartCoroutine(Squash());
    }

    private IEnumerator Squash()
    {
        // Flatten it, keeping its feet on the ground
        var scale = transform.localScale;
        var sprite = GetComponent<SpriteRenderer>();
        var height = sprite != null ? sprite.bounds.size.y : 1f;
        transform.localScale = new Vector3(scale.x, scale.y * 0.35f, scale.z);
        transform.position -= Vector3.up * height * 0.325f;

        yield return new WaitForSeconds(removeDelay);
        gameObject.SetActive(false);
    }
}
