using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(NavMeshAgent))]
public class Rat : MonoBehaviour
{
    [Header("Drops & Physics")]
    public GameObject batteryPrefab;
    [Range(0f, 1f)]
    [Tooltip("Chance this rat drops a battery when killed. 0.25 = 25%.")]
    public float batteryDropChance = 0.25f;
    public float kickForce = 15f;
    public float upwardKickForce = 5f;

    [Header("AI Settings")]
    public float chewTime = 3f; // How long it takes to break a wire

    private bool isDead = false;
    private bool isChewing = false;
    private Rigidbody rb;
    private NavMeshAgent agent;
    private WireNode targetNode;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        agent = GetComponent<NavMeshAgent>();

        // Ensure physics doesn't fight the AI navigation
        rb.isKinematic = true;

        FindNewTarget();
    }

    void Update()
    {
        if (isDead) return;

        // If we don't have a target, or the one we were targeting is already broken, find a new one
        if (targetNode == null || targetNode.isBroken)
        {
            FindNewTarget();
            isChewing = false;
            return;
        }

        // If we are close enough to the wire, start chewing!
        if (!isChewing && Vector3.Distance(transform.position, targetNode.transform.position) <= agent.stoppingDistance + 0.2f)
        {
            StartCoroutine(ChewWire());
        }
    }

    void FindNewTarget()
    {
        // Find all wires and target the closest one that isn't broken
        WireNode[] allNodes = FindObjectsOfType<WireNode>();
        float closestDistance = Mathf.Infinity;
        WireNode closestNode = null;

        foreach (WireNode node in allNodes)
        {
            if (!node.isBroken)
            {
                float dist = Vector3.Distance(transform.position, node.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestNode = node;
                }
            }
        }

        targetNode = closestNode;
        if (targetNode != null && agent.isActiveAndEnabled)
        {
            agent.SetDestination(targetNode.transform.position);
        }
    }

    IEnumerator ChewWire()
    {
        isChewing = true;
        agent.isStopped = true;

        // Simulate time spent chewing
        yield return new WaitForSeconds(chewTime);

        // If the rat wasn't kicked while chewing, break the wire!
        if (!isDead && targetNode != null && !targetNode.isBroken)
        {
            targetNode.BreakNode();
        }

        // Reset and find the next wire
        isChewing = false;
        agent.isStopped = false;
        FindNewTarget();
    }

    public void GetKicked(Vector3 kickDirection)
    {
        if (isDead) return;
        isDead = true;

        // Stop the AI and chewing process
        StopAllCoroutines();
        agent.enabled = false;

        // Re-enable physics so it can fly
        rb.isKinematic = false;

        // Only some rats pay out, so the battery economy stays tight
        if (batteryPrefab != null && Random.value < batteryDropChance)
        {
            Instantiate(batteryPrefab, transform.position, Quaternion.identity);
        }

        rb.AddForce(kickDirection * kickForce + Vector3.up * upwardKickForce, ForceMode.Impulse);

        Destroy(gameObject, 2f);
    }
}