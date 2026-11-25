using UnityEngine;
using UnityEngine.InputSystem;

public class playerPickup : MonoBehaviour
{
    [SerializeField] private InteractText interactTextScript;
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Pickup Settings")]
    public float pickupRange = 2f;
    public LayerMask pickupLayer = ~0;
    public float speedMultiplier = 15f;
    public float maxSpeed = 20f;
    public float rotationSpeed = 10f;
    public Key pickupKey = Key.E;

    [HideInInspector] public bool blockInput = false;

    private Collider[] playerColliders;
    private bool wasLookingAtPickup = false;

    private void Start()
    {
        playerColliders = GetComponentsInChildren<Collider>();

        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }

        if (pickupLayer.value == 0)
        {
            pickupLayer = ~0;
        }
    }

    void Update()
    {
        if (blockInput)
        {
            wasLookingAtPickup = false;
            return;
        }

        bool canPickup = playerInventory != null && !playerInventory.HasItemInCurrentSlot();
        bool lookingAtItem = canPickup && isLookingAt(out RaycastHit hit);

        if (lookingAtItem)
        {
            interactTextScript?.ShowInteractText($"[{pickupKey}] to pick up the item");
        }
        else if (wasLookingAtPickup)
        {
            interactTextScript?.HideInteractText();
        }

        wasLookingAtPickup = lookingAtItem;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[pickupKey].wasPressedThisFrame && playerInventory != null)
        {
            if (!playerInventory.HasItemInCurrentSlot())
            {
                if (lookingAtItem)
                {
                    interactTextScript?.HideInteractText();
                    wasLookingAtPickup = false;
                    TryPickUpItem();
                }
            }
            else
            {
                interactTextScript?.HideInteractText();
                wasLookingAtPickup = false;
                DropItem();
            }
        }

        if (playerInventory != null && playerInventory.HasItemInCurrentSlot())
        {
            GameObject heldObj = playerInventory.GetCurrentItem();
            Vector3 origin = Camera.main != null ? Camera.main.transform.position : transform.position;
            if (heldObj != null && Vector3.Distance(origin, heldObj.transform.position) > pickupRange + 1.5f)
            {
                DropItem();
            }
        }
    }

    void FixedUpdate()
    {
        if (playerInventory != null && playerInventory.HasItemInCurrentSlot())
        {
            GameObject heldObj = playerInventory.GetCurrentItem();
            Rigidbody heldRb = playerInventory.GetCurrentRigidbody();

            if (heldObj != null && heldRb != null && heldObj.activeSelf)
            {
                MoveObjectPhysics(heldObj, heldRb);
            }
        }
    }

    void TryPickUpItem()
    {
        if (isLookingAt(out RaycastHit hit))
        {
            GameObject pickedObj = hit.rigidbody != null ? hit.rigidbody.gameObject : hit.transform.gameObject;
            PickUpObject(pickedObj);
        }
    }

    public bool PickUpObject(GameObject pickedObj)
    {
        if (pickedObj == null || playerInventory == null) return false;
        if (playerInventory.HasItemInCurrentSlot() || playerInventory.IsItemStored(pickedObj)) return false;

        pickedObj.transform.SetParent(null);

        if (!pickedObj.TryGetComponent(out Rigidbody rb))
        {
            rb = pickedObj.AddComponent<Rigidbody>();
        }

        Collider[] colliders = pickedObj.GetComponentsInChildren<Collider>();

        foreach (var col in colliders)
        {
            if (col == null) continue;
            col.isTrigger = false;

            foreach (var pCol in playerColliders)
            {
                if (pCol != null)
                {
                    Physics.IgnoreCollision(col, pCol, true);
                }
            }
        }

        rb.isKinematic = false;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.linearDamping = 10f;
        rb.angularDamping = 5f;

        if (playerInventory.StoreInCurrentSlot(pickedObj, rb, colliders))
        {
            SetLayer(pickedObj, 2);
            return true;
        }

        return false;
    }

    private bool isLookingAt(out RaycastHit hit)
    {
        Camera cam = Camera.main;
        Vector3 rayOrigin = cam != null ? cam.transform.position : transform.position;
        Vector3 rayDirection = cam != null ? cam.transform.forward : transform.forward;

        int mask = pickupLayer & ~(1 << 2);
        return Physics.Raycast(rayOrigin, rayDirection, out hit, pickupRange, mask);
    }

    void MoveObjectPhysics(GameObject heldObj, Rigidbody heldRb)
    {
        Transform holdParent = playerInventory.holdParent;
        if (holdParent == null) return;

        Vector3 moveDirection = holdParent.position - heldObj.transform.position;
        Vector3 targetVelocity = moveDirection * speedMultiplier;

        heldRb.linearVelocity = Vector3.ClampMagnitude(targetVelocity, maxSpeed);
        heldObj.transform.rotation = Quaternion.Slerp(heldObj.transform.rotation, holdParent.rotation, rotationSpeed * Time.fixedDeltaTime);
    }

    public void DropItem()
    {
        if (playerInventory.RemoveCurrentItem(out GameObject objToDrop, out Rigidbody rbToDrop, out Collider[] collidersToDrop))
        {
            if (objToDrop != null && rbToDrop != null)
            {
                objToDrop.SetActive(true);

                int dropLayer = LayerMask.NameToLayer("PickUpLayer");
                SetLayer(objToDrop, dropLayer != -1 ? dropLayer : 0);

                if (collidersToDrop != null)
                {
                    foreach (var col in collidersToDrop)
                    {
                        if (col == null) continue;
                        foreach (var pCol in playerColliders)
                        {
                            if (pCol != null)
                            {
                                Physics.IgnoreCollision(col, pCol, false);
                            }
                        }
                    }
                }

                rbToDrop.useGravity = true;
                rbToDrop.collisionDetectionMode = CollisionDetectionMode.Discrete;
                rbToDrop.linearDamping = 0f;
                rbToDrop.angularDamping = 0.05f;
            }
        }
    }

    private void SetLayer(GameObject obj, int layer)
    {
        if (obj == null) return;
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayer(child.gameObject, layer);
        }
    }
}