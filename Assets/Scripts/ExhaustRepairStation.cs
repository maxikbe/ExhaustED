using UnityEngine;

public class ExhaustRepairStation : MonoBehaviour
{
    [SerializeField] private string targetTag = "Exhaust";
    private int contactCount = 0;

    private void OnTriggerEnter(Collider other)
    {
        if (IsExhaust(other))
        {
            contactCount++;
            if (contactCount == 1)
            {
                Debug.Log("Exhaust is laying on " + gameObject.name);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsExhaust(other))
        {
            contactCount = Mathf.Max(0, contactCount - 1);
            if (contactCount == 0)
            {
                Debug.Log("Exhaust removed from " + gameObject.name);
            }
        }
    }

    private bool IsExhaust(Collider other)
    {
        return other.CompareTag(targetTag)
            || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(targetTag));
    }
}