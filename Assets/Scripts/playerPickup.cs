using UnityEngine;
using UnityEngine.InputSystem;

public class playerPickup : MonoBehaviour
{
    [SerializeField] private InteractText interactTextScript;
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Pickup Settings")]
    public float pickupRange = 2f;
    public LayerMask pickupLayer;
    public float speedMultiplier = 15f;
    public float maxSpeed = 20f;
    public float rotationSpeed = 10f;

    private Collider[] playerColliders;

    private void Start()
    {
        playerColliders = GetComponentsInChildren<Collider>();

        if (playerInventory == null)
        {
            playerInventory = GetComponent<PlayerInventory>();
        }
    }

    void Update()
    {
        if (playerInventory != null && !playerInventory.HasItemInCurrentSlot() && isLookingAt(out RaycastHit hit))
        {
            if (interactTextScript != null)
            {
                interactTextScript.ShowInteractText("Press [E] to pick up the item");
            }
        }
        else
        {
            if (interactTextScript != null)
            {
                interactTextScript.HideInteractText();
            }
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (playerInventory != null)
            {
                if (!playerInventory.HasItemInCurrentSlot())
                {
                    TryPickUpItem();
                }
                else
                {
                    DropItem();
                }
            }
        }

        if (playerInventory != null && playerInventory.HasItemInCurrentSlot())
        {
            GameObject heldObj = playerInventory.GetCurrentItem();
            if (heldObj != null && Vector3.Distance(transform.position, heldObj.transform.position) > pickupRange + 1f)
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
        RaycastHit hit;
        if (isLookingAt(out hit))
        {
            GameObject pickedObj = hit.transform.gameObject;

            if (playerInventory.IsItemStored(pickedObj)) return;

            if (pickedObj.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                Collider[] colliders = pickedObj.GetComponentsInChildren<Collider>();

                foreach (var col in colliders)
                {
                    col.isTrigger = false;

                    foreach (var pCol in playerColliders)
                    {
                        if (pCol != null && col != null)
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

                playerInventory.StoreInCurrentSlot(pickedObj, rb, colliders);
            }
        }
    }

    private bool isLookingAt(out RaycastHit hit)
    {
        Camera cam = Camera.main;
        Vector3 rayOrigin = cam != null ? cam.transform.position : transform.position;
        Vector3 rayDirection = cam != null ? cam.transform.forward : transform.forward;

        return Physics.Raycast(rayOrigin, rayDirection, out hit, pickupRange, pickupLayer);
    }

    private bool isLookingAt()
    {
        Camera cam = Camera.main;
        Vector3 rayOrigin = cam != null ? cam.transform.position : transform.position;
        Vector3 rayDirection = cam != null ? cam.transform.forward : transform.forward;

        return Physics.Raycast(rayOrigin, rayDirection, pickupRange, pickupLayer);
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

    void DropItem()
    {
        if (playerInventory.RemoveCurrentItem(out GameObject objToDrop, out Rigidbody rbToDrop, out Collider[] collidersToDrop))
        {
            if (objToDrop != null && rbToDrop != null)
            {
                objToDrop.SetActive(true);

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
}