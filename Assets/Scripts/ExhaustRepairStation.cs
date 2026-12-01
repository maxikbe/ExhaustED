using System.Collections.Generic;
using UnityEngine;

public class ExhaustRepairStation : MonoBehaviour
{
    [SerializeField] private string targetTag = "Exhaust";

    private readonly Dictionary<Rigidbody, int> colliderCounts = new Dictionary<Rigidbody, int>();
    private readonly List<Rigidbody> staleBodies = new List<Rigidbody>();
    

    public bool HasObjectOnStation => colliderCounts.Count > 0;

    private void Update()
    {
        if (colliderCounts.Count == 0) return;

        staleBodies.Clear();
        foreach (var kvp in colliderCounts)
        {
            if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy)
            {
                staleBodies.Add(kvp.Key);
            }
        }

        for (int i = 0; i < staleBodies.Count; i++)
        {
            colliderCounts.Remove(staleBodies[i]);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!ExhausthHasRb(other)) return;

        Rigidbody rb = other.attachedRigidbody;
        bool isTarget = IsTarget(other, rb);
        FilterCondition filter = rb.GetComponentInParent<FilterCondition>();

        if (!isTarget && filter == null) return;

        if (colliderCounts.TryGetValue(rb, out int count))
        {
            colliderCounts[rb] = count + 1;
        }
        else
        {
            colliderCounts[rb] = 1;

            if (isTarget)
            {
                Debug.Log(targetTag + " is laying on " + gameObject.name);
            }

            if (filter != null)
            {
                filter.SetOnCleaningPad(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!ExhausthHasRb(other)) return;

        Rigidbody rb = other.attachedRigidbody;
        if (!colliderCounts.TryGetValue(rb, out int count)) return;

        count--;
        if (count <= 0)
        {
            colliderCounts.Remove(rb);

            if (IsTarget(other, rb))
            {
                Debug.Log(targetTag + " removed from " + gameObject.name);
            }

            FilterCondition filter = rb.GetComponentInParent<FilterCondition>();
            if (filter != null)
            {
                filter.SetOnCleaningPad(false);
            }
        }
        else
        {
            colliderCounts[rb] = count;
        }
    }

    private bool IsTarget(Collider other, Rigidbody rb)
    {
        if (string.IsNullOrEmpty(targetTag)) return false;
        return other.CompareTag(targetTag) || (rb != null && rb.CompareTag(targetTag));
    }

    private bool ExhausthHasRb(Collider other)
    {
        return other != null && other.attachedRigidbody != null;
    }
}