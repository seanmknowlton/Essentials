using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A trigger that only reacts to the PLAYER.
///
/// The class SimpleTriggerEventBehaviour fires when anything at all enters it
/// (a falling box landing on the pig, for example, would hurt the player),
/// and pickups like the orange could be collected again and again by walking
/// in and out. This version:
///  - only fires when the player's CharacterController enters, and
///  - can optionally work only once and hide itself (for pickups).
///
/// Put what should happen in "Trigger Event" in the Inspector, just like before.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MyPlayerTrigger : MonoBehaviour
{
    [Tooltip("Runs when the player touches this.")]
    public UnityEvent triggerEvent;

    [Tooltip("Only work the first time (good for pickups like fruit).")]
    public bool onlyOnce;

    [Tooltip("Hide the sprite and turn off the collider after it is used (only with Only Once).")]
    public bool hideAfterUse;

    private bool used;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (!(other is CharacterController)) return;                       // must be the player's body
        if (other.GetComponent<PlayerHealth>() == null) return;          // ...and actually the player

        triggerEvent.Invoke();

        if (!onlyOnce) return;
        used = true;
        if (!hideAfterUse) return;
        foreach (var r in GetComponentsInChildren<SpriteRenderer>()) r.enabled = false;
        GetComponent<Collider>().enabled = false;
    }
}
