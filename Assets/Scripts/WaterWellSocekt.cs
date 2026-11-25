using UnityEngine;
using UnityEngine.InputSystem;

public class WaterWellSocket : MonoBehaviour
{
    [SerializeField] private playerPickup playerPickupScript;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private InteractText interactTextScript;

    [Header("Well Socket Setup")]
    [SerializeField] private Transform bucketSnapPoint;
    [SerializeField] private string bucketTag = "Bucket";

    [SerializeField] private Transform waterStream;
    [SerializeField] private float streamSpeed = 5f;
    [SerializeField] private float fillDuration = 4f;

    [Header("Controls")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private Key takeBucketKey = Key.F;
    [SerializeField] private float interactDistance = 3f;

    private Camera mainCam;
    private GameObject mountedBucket;
    private WaterBucketos mountedBucketScript;
    private bool wasLookingAtSocket;

    private bool isWaterFlowing;
    private float streamProgress;
    private Vector3 fullStreamScale = Vector3.one;

    public bool HasBucket => mountedBucket != null;
    public bool IsBucketFull => mountedBucketScript != null && mountedBucketScript.IsFull;
    public bool IsWaterFlowing => isWaterFlowing;
    public WaterBucketos MountedBucket => mountedBucketScript;

    private void Start()
    {
        mainCam = Camera.main;

        if (waterStream != null)
        {
            fullStreamScale = waterStream.localScale;
            waterStream.localScale = Vector3.zero;
            waterStream.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        UpdateWater();

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool lookingAtSocket = IsLookingAtSocket();

        if (playerPickupScript != null)
            playerPickupScript.blockInput = lookingAtSocket;

        if (!lookingAtSocket)
        {
            if (wasLookingAtSocket)
            {
                wasLookingAtSocket = false;
                interactTextScript?.HideInteractText();
            }
            return;
        }

        wasLookingAtSocket = true;
        GameObject heldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;

        if (mountedBucket == null)
        {
            if (heldItem != null && heldItem.CompareTag(bucketTag))
            {
                interactTextScript?.ShowInteractText($"Press [{interactKey}] to place Bucket");
                if (keyboard[interactKey].wasPressedThisFrame) PlaceBucket();
            }
            else
            {
                interactTextScript?.ShowInteractText("Bucket required");
            }
            return;
        }

        if (isWaterFlowing)
        {
            interactTextScript?.ShowInteractText($"Press [{interactKey}] to stop water");
            if (keyboard[interactKey].wasPressedThisFrame) isWaterFlowing = false;
        }
        else if (IsBucketFull)
        {
            interactTextScript?.ShowInteractText(heldItem == null
                ? $"Bucket is full  |  [{takeBucketKey}] Take Bucket"
                : "Bucket is full (empty hand to take)");

            if (heldItem == null && keyboard[takeBucketKey].wasPressedThisFrame) TakeBucket();
        }
        else
        {
            interactTextScript?.ShowInteractText(heldItem == null
                ? $"[{interactKey}] Start Water  |  [{takeBucketKey}] Take Bucket"
                : $"Press [{interactKey}] to start water");

            if (keyboard[interactKey].wasPressedThisFrame) isWaterFlowing = true;
            else if (heldItem == null && keyboard[takeBucketKey].wasPressedThisFrame) TakeBucket();
        }
    }

    private void UpdateWater()
    {
        float target = isWaterFlowing ? 1f : 0f;
        streamProgress = Mathf.MoveTowards(streamProgress, target, streamSpeed * Time.deltaTime);

        if (waterStream != null)
        {
            bool active = streamProgress > 0.001f;
            if (waterStream.gameObject.activeSelf != active)
                waterStream.gameObject.SetActive(active);

            if (active)
            {
                waterStream.localScale = new Vector3(
                    fullStreamScale.x * streamProgress,
                    fullStreamScale.y * Mathf.Clamp01(streamProgress * 1.5f),
                    fullStreamScale.z * streamProgress
                );
            }
        }

        if (isWaterFlowing && streamProgress >= 0.9f && mountedBucketScript != null && !mountedBucketScript.IsFull)
        {
            mountedBucketScript.AddWater(Time.deltaTime / Mathf.Max(0.1f, fillDuration));

            if (mountedBucketScript.IsFull)
                isWaterFlowing = false;
        }
    }

    private bool IsLookingAtSocket()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return false;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        return Physics.Raycast(ray, out RaycastHit hit, interactDistance, ~(1 << 2))
               && (hit.transform == transform || hit.transform.IsChildOf(transform));
    }

    private void PlaceBucket()
    {
        if (playerInventory == null) return;
        if (!playerInventory.RemoveCurrentItem(out GameObject bucket, out Rigidbody rb, out Collider[] colliders)) return;

        mountedBucket = bucket;
        if (!mountedBucket.TryGetComponent(out mountedBucketScript))
            mountedBucketScript = mountedBucket.AddComponent<WaterBucketos>();

        Transform snap = bucketSnapPoint != null ? bucketSnapPoint : transform;
        mountedBucket.transform.SetParent(snap);
        mountedBucket.transform.localPosition = Vector3.zero;
        mountedBucket.transform.localRotation = Quaternion.identity;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (colliders != null && playerPickupScript != null)
        {
            Collider[] playerCols = playerPickupScript.GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
            {
                if (col == null) continue;
                foreach (var pCol in playerCols)
                {
                    if (pCol != null) Physics.IgnoreCollision(col, pCol, false);
                }
            }
        }

        SetLayer(mountedBucket, 2);
        interactTextScript?.HideInteractText();
    }

    private void TakeBucket()
    {
        if (mountedBucket == null || playerPickupScript == null) return;

        isWaterFlowing = false;

        if (playerPickupScript.PickUpObject(mountedBucket))
        {
            mountedBucket = null;
            mountedBucketScript = null;
            interactTextScript?.HideInteractText();
        }
    }

    private void SetLayer(GameObject obj, int layer)
    {
        if (obj == null) return;
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayer(child.gameObject, layer);
    }
}