using System;
using System.Collections.Generic;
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

    private void Start()
    {
        if (autoFindWaypoints)
        {
            FindWaypoints();
            StartDriving();
        }
    }

    public void FindWaypoints()
    {
        List<Transform> results = new List<Transform>();

        if (!string.IsNullOrEmpty(waypointTag))
        {
            try
            {
                GameObject[] tagged = GameObject.FindGameObjectsWithTag(waypointTag);

                if (tagged.Length == 1 && tagged[0].transform.childCount > 0)
                {
                    foreach (Transform child in tagged[0].transform)
                    {
                        results.Add(child);
                    }
                }
                else
                {
                    for (int i = 0; i < tagged.Length; i++)
                    {
                        results.Add(tagged[i].transform);
                    }
                }
            }
            catch (UnityException) { }
        }

        if (results.Count == 0 && !string.IsNullOrEmpty(waypointTag))
        {
            Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == transform || t.IsChildOf(transform)) continue;
                if (!t.gameObject.scene.IsValid()) continue;

                if (t.name.IndexOf(waypointTag, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (t.childCount > 0)
                    {
                        foreach (Transform child in t)
                        {
                            results.Add(child);
                        }
                        break;
                    }

                    results.Add(t);
                }
            }
        }

        if (results.Count == 0)
        {
            waypoints = Array.Empty<Transform>();
            return;
        }

        results.Sort((a, b) => CompareNatural(a.name, b.name));
        waypoints = results.ToArray();
    }

    public void StartDriving()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            FindWaypoints();
        }

        if (waypoints == null || currentPoint >= waypoints.Length) return;
        isMoving = true;
    }

    private void Update()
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