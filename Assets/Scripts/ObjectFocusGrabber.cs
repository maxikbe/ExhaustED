using UnityEngine;
using UnityEngine.InputSystem;

public class ExhaustStand : MonoBehaviour
{
    [Header("Your Existing Scripts")]
    [SerializeField] private playerPickup playerPickupScript;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private InteractText interactTextScript;

    [Header("Stand & Hatch Setup")]
    [SerializeField] private Transform exhaustSnapPoint;
    [SerializeField] private string exhaustTag = "Exhaust";
    [SerializeField] private string filterTag = "Filter";
    [SerializeField] private string hatchTag = "Hatch";
    [SerializeField] private Vector3 hatchOpenPositionOffset;
    [SerializeField] private Vector3 hatchOpenRotationOffset = new Vector3(0f, 0f, -90f);
    [SerializeField] private float hatchSpeed = 8f;

    [Header("Controls")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private Key takeExhaustKey = Key.F;
    [SerializeField] private float interactDistance = 3f;

    private Camera mainCam;
    private GameObject mountedExhaust;
    private GameObject installedFilter;
    private Transform hatchTransform;

    private bool isHatchOpen = false;
    private bool wasLookingAtStand = false;

    private Vector3 closedHatchPos;
    private Quaternion closedHatchRot;

    private Transform filterParent;
    private Vector3 filterLocalPos;
    private Quaternion filterLocalRot;

    private void Start()
    {
        mainCam = Camera.main;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (installedFilter != null && playerInventory != null && playerInventory.IsItemStored(installedFilter))
        {
            installedFilter.transform.SetParent(null);
            installedFilter = null;
        }

        if (hatchTransform != null)
        {
            Vector3 targetPos = isHatchOpen ? closedHatchPos + hatchOpenPositionOffset : closedHatchPos;
            Quaternion targetRot = isHatchOpen ? closedHatchRot * Quaternion.Euler(hatchOpenRotationOffset) : closedHatchRot;

            hatchTransform.localPosition = Vector3.Lerp(hatchTransform.localPosition, targetPos, hatchSpeed * Time.deltaTime);
            hatchTransform.localRotation = Quaternion.Slerp(hatchTransform.localRotation, targetRot, hatchSpeed * Time.deltaTime);
        }

        bool lookingAtStand = IsLookingAtStand(out bool lookingAtFilter);
        GameObject heldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;

        bool letPlayerPickupHandleFilter = mountedExhaust != null
            && isHatchOpen
            && lookingAtFilter
            && installedFilter != null
            && heldItem == null;

        if (playerPickupScript != null)
        {
            playerPickupScript.blockInput = lookingAtStand && !letPlayerPickupHandleFilter;
        }

        if (lookingAtStand && !letPlayerPickupHandleFilter)
        {
            wasLookingAtStand = true;

            if (mountedExhaust == null)
            {
                if (heldItem != null && heldItem.CompareTag(exhaustTag))
                {
                    interactTextScript?.ShowInteractText($"Press [{interactKey}] to place Exhaust");

                    if (keyboard[interactKey].wasPressedThisFrame)
                    {
                        PlaceExhaust();
                    }
                }
                else
                {
                    interactTextScript?.ShowInteractText("Exhaust required");
                }
            }
            else if (!isHatchOpen)
            {
                string prompt = heldItem == null
                    ? $"[{interactKey}] Open Hatch  |  [{takeExhaustKey}] Take Exhaust"
                    : $"Press [{interactKey}] to open Hatch";

                interactTextScript?.ShowInteractText(prompt);

                if (keyboard[interactKey].wasPressedThisFrame)
                {
                    SetHatchOpen(true);
                }
                else if (heldItem == null && keyboard[takeExhaustKey].wasPressedThisFrame)
                {
                    TakeExhaustOffStand();
                }
            }
            else
            {
                if (installedFilter == null && heldItem != null && heldItem.CompareTag(filterTag))
                {
                    interactTextScript?.ShowInteractText($"Press [{interactKey}] to put Filter back");

                    if (keyboard[interactKey].wasPressedThisFrame)
                    {
                        PutFilterBack();
                    }
                }
                else
                {
                    interactTextScript?.ShowInteractText($"Press [{interactKey}] to close Hatch");

                    if (keyboard[interactKey].wasPressedThisFrame)
                    {
                        SetHatchOpen(false);
                    }
                }
            }
        }
        else if (wasLookingAtStand)
        {
            wasLookingAtStand = false;
            if (!letPlayerPickupHandleFilter)
            {
                interactTextScript?.HideInteractText();
            }
        }
    }

    private bool IsLookingAtStand(out bool lookingAtFilter)
    {
        lookingAtFilter = false;
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return false;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, ~(1 << 2)))
        {
            if (installedFilter != null && (hit.transform == installedFilter.transform || hit.transform.IsChildOf(installedFilter.transform)))
            {
                lookingAtFilter = true;
                return true;
            }

            return hit.transform == transform || hit.transform.IsChildOf(transform);
        }

        return false;
    }

    private void PlaceExhaust()
    {
        if (playerInventory == null) return;

        if (playerInventory.RemoveCurrentItem(out GameObject exhaust, out Rigidbody rb, out _))
        {
            mountedExhaust = exhaust;
            isHatchOpen = false;

            Transform snap = exhaustSnapPoint != null ? exhaustSnapPoint : transform;
            mountedExhaust.transform.SetParent(snap);
            mountedExhaust.transform.localPosition = Vector3.zero;
            mountedExhaust.transform.localRotation = Quaternion.identity;

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
            }

            GameObject hatchObj = FindChildByTag(mountedExhaust.transform, hatchTag);
            hatchTransform = hatchObj != null ? hatchObj.transform : null;
            if (hatchTransform != null)
            {
                closedHatchPos = hatchTransform.localPosition;
                closedHatchRot = hatchTransform.localRotation;
            }

            installedFilter = FindChildByTag(mountedExhaust.transform, filterTag);
            if (installedFilter != null)
            {
                filterParent = installedFilter.transform.parent;
                filterLocalPos = installedFilter.transform.localPosition;
                filterLocalRot = installedFilter.transform.localRotation;

                if (!installedFilter.TryGetComponent(out Rigidbody filterRb))
                {
                    filterRb = installedFilter.AddComponent<Rigidbody>();
                }
                filterRb.useGravity = false;
                filterRb.isKinematic = true;
            }
            else
            {
                filterParent = mountedExhaust.transform;
                filterLocalPos = Vector3.zero;
                filterLocalRot = Quaternion.identity;
            }

            SetLayer(mountedExhaust, 2);
            interactTextScript?.HideInteractText();
        }
    }

    private void SetHatchOpen(bool open)
    {
        isHatchOpen = open;

        if (installedFilter != null)
        {
            int pickupLayer = LayerMask.NameToLayer("PickUpLayer");
            int activeLayer = pickupLayer != -1 ? pickupLayer : 0;
            SetLayer(installedFilter, isHatchOpen ? activeLayer : 2);
        }

        interactTextScript?.HideInteractText();
    }

    private void PutFilterBack()
    {
        if (playerInventory == null || mountedExhaust == null || installedFilter != null) return;

        if (playerInventory.RemoveCurrentItem(out GameObject filter, out Rigidbody rb, out Collider[] colliders))
        {
            installedFilter = filter;

            installedFilter.transform.SetParent(filterParent != null ? filterParent : mountedExhaust.transform);
            installedFilter.transform.localPosition = filterLocalPos;
            installedFilter.transform.localRotation = filterLocalRot;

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

            int pickupLayer = LayerMask.NameToLayer("PickUpLayer");
            SetLayer(installedFilter, pickupLayer != -1 ? pickupLayer : 0);

            interactTextScript?.HideInteractText();
        }
    }

    private void TakeExhaustOffStand()
    {
        if (mountedExhaust == null || playerPickupScript == null) return;

        isHatchOpen = false;
        if (hatchTransform != null)
        {
            hatchTransform.localPosition = closedHatchPos;
            hatchTransform.localRotation = closedHatchRot;
        }
        if (installedFilter != null)
        {
            Destroy(installedFilter.GetComponent<Rigidbody>());
            SetLayer(installedFilter, 2);
        }

        if (playerPickupScript.PickUpObject(mountedExhaust))
        {
            mountedExhaust = null;
            installedFilter = null;
            hatchTransform = null;
            interactTextScript?.HideInteractText();
        }
    }

    private GameObject FindChildByTag(Transform parent, string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;

        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child != parent && child.CompareTag(tag))
            {
                return child.gameObject;
            }
        }
        return null;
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