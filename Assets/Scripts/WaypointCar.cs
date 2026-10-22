using UnityEngine;

public class WaypointCar : MonoBehaviour
{
    [Header("Waypointy")]
    public Transform[] waypoints;
    public int[] stopWaypoints;

    [Header("Nastavení pohybu")]
    public float speed = 8f;
    public float rotationSpeed = 4f;

    public bool isMoving = false;
    public int currentPoint = 0;

    public void StartDriving()
    {
        if (currentPoint >= waypoints.Length) return;
        isMoving = true;
    }

    void Update()
    {
        if (!isMoving || waypoints.Length == 0 || currentPoint >= waypoints.Length) return;

        Transform target = waypoints[currentPoint];

        Vector3 direction = (target.position - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
        }

        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);

        // Dosažení waypointu
        if (Vector3.Distance(transform.position, target.position) < 0.8f)
        {
            int reachedWaypointIndex = currentPoint + 1;

            bool shouldStopHere = System.Array.Exists(stopWaypoints, element => element == reachedWaypointIndex);

            currentPoint++;

            if (currentPoint >= waypoints.Length || shouldStopHere)
            {
                isMoving = false;
            }
        }
    }
}