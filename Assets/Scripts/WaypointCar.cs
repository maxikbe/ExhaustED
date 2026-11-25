using System;
using System.Text.RegularExpressions;
using UnityEngine;

public class WaypointCar : MonoBehaviour
{
    [Header("Waypointy")]
    public string waypointTag = "Waypoint";
    public bool autoFindWaypoints = true;
    public Transform[] waypoints;
    public int[] stopWaypoints;

    [Header("Nastavení pohybu")]
    public float speed = 8f;
    public float rotationSpeed = 4f;

    public bool isMoving = false;
    public int currentPoint = 0;

    public void Awake()
    {
        if (autoFindWaypoints && (waypoints == null || waypoints.Length == 0))
        {
            FindWaypointsByTag();
        }

        StartDriving();
    }

    public void FindWaypointsByTag()
    {
        if (string.IsNullOrEmpty(waypointTag)) return;

        GameObject[] found = GameObject.FindGameObjectsWithTag(waypointTag);
        if (found == null || found.Length == 0)
        {
            Debug.LogWarning($"[WaypointCar] No objects found with tag '{waypointTag}'.");
            waypoints = Array.Empty<Transform>();
            return;
        }

        Array.Sort(found, (a, b) => CompareNatural(a.name, b.name));

        waypoints = new Transform[found.Length];
        for (int i = 0; i < found.Length; i++)
        {
            waypoints[i] = found[i].transform;
        }
    }

    public void StartDriving()
    {
        if (waypoints == null || currentPoint >= waypoints.Length) return;
        isMoving = true;
    }

    void Update()
    {
        if (!isMoving || waypoints == null || waypoints.Length == 0 || currentPoint >= waypoints.Length) return;

        Transform target = waypoints[currentPoint];
        if (target == null) return;

        Vector3 direction = (target.position - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
        }

        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.position) < 0.8f)
        {
            int reachedWaypointIndex = currentPoint + 1;

            bool shouldStopHere = stopWaypoints != null && Array.Exists(stopWaypoints, element => element == reachedWaypointIndex);

            currentPoint++;

            if (currentPoint >= waypoints.Length || shouldStopHere)
            {
                isMoving = false;
            }
        }
    }

    private static int CompareNatural(string a, string b)
    {
        string[] partsA = Regex.Split(a, "([0-9]+)");
        string[] partsB = Regex.Split(b, "([0-9]+)");

        int len = Mathf.Min(partsA.Length, partsB.Length);
        for (int i = 0; i < len; i++)
        {
            if (partsA[i] == partsB[i]) continue;

            if (int.TryParse(partsA[i], out int numA) && int.TryParse(partsB[i], out int numB))
            {
                return numA.CompareTo(numB);
            }

            return string.Compare(partsA[i], partsB[i], StringComparison.OrdinalIgnoreCase);
        }

        return partsA.Length.CompareTo(partsB.Length);
    }
}