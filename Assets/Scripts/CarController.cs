using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CarController : MonoBehaviour
{
    private NavMeshAgent agent;
    private bool hasArrived = true;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoBraking = true;
    }

    public void MoveToDestination(Vector3 targetPosition)
    {
        agent.enabled = true;
        
        if (TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = false;
        }

        hasArrived = false;
        agent.isStopped = false;
        agent.SetDestination(targetPosition);
    }

    void Update()
    {
        if (hasArrived || !agent.enabled) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            if (!agent.hasPath || agent.velocity.sqrMagnitude == 0f)
            {
                OnArrival();
            }
        }
    }

    private void OnArrival()
    {
        hasArrived = true;

        agent.enabled = false; 

        if (TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }
}