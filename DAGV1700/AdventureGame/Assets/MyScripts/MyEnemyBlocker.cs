using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Makes a NavMesh enemy (the pig) stop when a box is in its way.
///
/// Why: NavMeshAgents walk along the NavMesh and ignore physics colliders,
/// so the pig used to walk straight through boxes. Every frame this script
/// looks a short distance ahead, in the direction the agent is about to move.
/// If something solid is there (and it isn't the player), the agent stops
/// until the way is clear. Push a box between you and the pig to keep it away!
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class MyEnemyBlocker : MonoBehaviour
{
    [Tooltip("Only stop for boxes (objects with a Rigidbody). Untick to stop for any solid object.")]
    public bool onlyBoxes = true;

    [Tooltip("How wide the 'look ahead' check is.")]
    public float checkRadius = 0.25f;

    [Tooltip("How far ahead of the enemy's center to check.")]
    public float checkDistance = 0.5f;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void LateUpdate()
    {
        if (!agent.isOnNavMesh) return;

        var direction = agent.steeringTarget - transform.position;
        direction.z = 0f;   // the game is 2D: only look left/right/up/down
        if (direction.sqrMagnitude < 0.0001f)
        {
            agent.isStopped = false;
            return;
        }
        direction.Normalize();

        var blocked = false;
        var hits = Physics.SphereCastAll(transform.position, checkRadius, direction, checkDistance, ~0,
            QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
        {
            if (hit.collider is CharacterController) continue;              // never blocked by the player
            if (hit.collider.transform.IsChildOf(transform)) continue;       // ignore itself
            if (onlyBoxes && hit.rigidbody == null) continue;                // only boxes count
            blocked = true;
            break;
        }

        agent.isStopped = blocked;
        if (blocked) agent.velocity = Vector3.zero;
    }
}
