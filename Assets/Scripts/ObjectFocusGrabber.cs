using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-10)]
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
    private Collider[] hatchColliders;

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

    private void OnDisable()
    {
        if (playerPickupScript != null)
        {
            playerPickupScript.blockInput = false;
        }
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

        bool lookingAtStand = IsLookingAtStand(out bool lookingAtHatch);
        GameObject heldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;

        if (playerPickupScript != null)
        {
            playerPickupScript.blockInput = lookingAtStand;
        }

        if (lookingAtStand)
        {
            wasLookingAtStand = true;

            if (mountedExhaust == null)
            {
                if (heldItem != null && heldItem.CompareTag(exhaustTag))
                {
                    interactTextScript?.ShowInteractText($"Press [{takeExhaustKey}] to place Exhaust");

                    if (keyboard[takeExhaustKey].wasPressedThisFrame)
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
                if (lookingAtHatch)
                {
                    interactTextScript?.ShowInteractText($"Press [{interactKey}] to close Hatch");

                    if (keyboard[interactKey].wasPressedThisFrame)
                    {
                        SetHatchOpen(false);
                    }
                }
                else if (installedFilter != null)
                {
                    if (heldItem == null)
                    {
                        interactTextScript?.ShowInteractText($"Press [{interactKey}] to take Filter");

                        if (keyboard[interactKey].wasPressedThisFrame && playerPickupScript != null)
                        {
                            TakeFilterFromExhaust();
                        }
                    }
                    else
                    {
                        interactTextScript?.ShowInteractText("Hand is full");
                    }
                }
                else if (heldItem != null && heldItem.CompareTag(filterTag))
                {
                    interactTextScript?.ShowInteractText($"Press [{interactKey}] to put Filter back");

                    if (keyboard[interactKey].wasPressedThisFrame)
                    {
                        PutFilterBack();
                    }
                }
                else
                {
                    interactTextScript?.HideInteractText();
                }
            }
        }
        else if (wasLookingAtStand)
        {
            wasLookingAtStand = false;
            interactTextScript?.HideInteractText();
        }
    }

    public void ClearStand()
    {
        if (mountedExhaust != null)
        {
            mountedExhaust.transform.SetParent(null);
            Destroy(mountedExhaust);
            mountedExhaust = null;
        }
        if (installedFilter != null)
        {
            installedFilter.transform.SetParent(null);
            Destroy(installedFilter);
            installedFilter = null;
        }
        hatchTransform = null;
        hatchColliders = null;
        isHatchOpen = false;
    }

    public SavedStandData CaptureStandState(string path)
    {
        SavedStandData data = new SavedStandData
        {
            hierarchyPath = path,
            isHatchOpen = isHatchOpen,
            hasMountedExhaust = mountedExhaust != null
        };

        if (mountedExhaust != null)
        {
            data.exhaustLevel = SaveSystem.ReadPartLevel(mountedExhaust, 1);

            GameObject filterObj = installedFilter != null
                ? installedFilter
                : FindChildByTag(mountedExhaust.transform, filterTag);

            if (filterObj != null)
            {
                data.hasFilter = true;
                data.filterLevel = SaveSystem.ReadPartLevel(filterObj, 1);
                FilterCondition fc = filterObj.GetComponentInChildren<FilterCondition>(true);
                data.filterCondition = fc != null ? fc.condition : 100f;
            }
        }

        return data;
    }

    public void RestoreStandState(SavedStandData data, PCJobManager jobManager)
    {
        ClearStand();
        if (data == null || !data.hasMountedExhaust || jobManager == null) return;

        GameObject exhaust = jobManager.SpawnPartByLevel(true, false, false, data.exhaustLevel, transform.position, transform.rotation);
        if (exhaust == null) return;

        FilterCondition existingFilterCond = exhaust.GetComponentInChildren<FilterCondition>(true);
        GameObject existingFilterObj = existingFilterCond != null
            ? existingFilterCond.gameObject
            : FindChildByTag(exhaust.transform, filterTag);

        Transform parent = exhaust.transform;
        Vector3 localPos = new Vector3(0f, 0.1f, -0.035f);
        Quaternion localRot = Quaternion.identity;

        if (existingFilterObj != null)
        {
            parent = existingFilterObj.transform.parent;
            localPos = existingFilterObj.transform.localPosition;
            localRot = existingFilterObj.transform.localRotation;
            existingFilterObj.transform.SetParent(null);
            Destroy(existingFilterObj);
        }

        if (data.hasFilter)
        {
            GameObject spawnedFilter = jobManager.SpawnPartByLevel(false, true, false, data.filterLevel, Vector3.zero, Quaternion.identity);
            if (spawnedFilter != null)
            {
                spawnedFilter.transform.SetParent(parent);
                spawnedFilter.transform.localPosition = localPos;
                spawnedFilter.transform.localRotation = localRot;

                if (spawnedFilter.TryGetComponent(out FilterCondition fc))
                {
                    fc.SetCondition(data.filterCondition);
                }
            }
        }

        MountExhaustDirectly(exhaust, data.isHatchOpen);
    }

    private void MountExhaustDirectly(GameObject exhaust, bool openHatch)
    {
        mountedExhaust = exhaust;
        isHatchOpen = openHatch;

        Transform snap = exhaustSnapPoint != null ? exhaustSnapPoint : transform;
        mountedExhaust.transform.SetParent(snap);
        mountedExhaust.transform.localPosition = Vector3.zero;
        mountedExhaust.transform.localRotation = Quaternion.identity;

        if (mountedExhaust.TryGetComponent(out Rigidbody rb))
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
            hatchColliders = hatchObj.GetComponentsInChildren<Collider>(true);

            if (isHatchOpen)
            {
                hatchTransform.localPosition = closedHatchPos + hatchOpenPositionOffset;
                hatchTransform.localRotation = closedHatchRot * Quaternion.Euler(hatchOpenRotationOffset);
            }
        }
        else
        {
            hatchColliders = null;
        }

        installedFilter = FindChildByTag(mountedExhaust.transform, filterTag);
        if (installedFilter != null)
        {
            if (hatchTransform != null && installedFilter.transform.IsChildOf(hatchTransform))
            {
                installedFilter.transform.SetParent(mountedExhaust.transform, true);
            }

            filterParent = installedFilter.transform.parent;
            filterLocalPos = new Vector3 (0.002f, 0.015f, -0.035f);
            filterLocalRot = installedFilter.transform.localRotation;

            foreach (var col in installedFilter.GetComponentsInChildren<Collider>(true))
            {
                if (col is MeshCollider meshCol) meshCol.convex = true;
            }

            if (!installedFilter.TryGetComponent(out Rigidbody filterRb))
            {
                filterRb = installedFilter.AddComponent<Rigidbody>();
            }
            filterRb.linearVelocity = Vector3.zero;
            filterRb.angularVelocity = Vector3.zero;
            filterRb.useGravity = false;
            filterRb.isKinematic = true;

            SetCollidersEnabled(installedFilter, isHatchOpen);
            SetLayer(installedFilter, 2);
        }
        else
        {
            filterParent = mountedExhaust.transform;
            filterLocalPos = new Vector3 (0.002f, 0.015f, -0.035f);
            filterLocalRot = Quaternion.identity;
        }

        SetLayer(mountedExhaust, 2);
    }

    private bool IsLookingAtStand(out bool lookingAtHatch)
    {
        lookingAtHatch = false;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return false;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        GameObject heldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;

        RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        bool hitStand = false;

        foreach (var hit in hits)
        {
            Collider hitCol = hit.collider;
            if (hitCol == null) continue;

            Transform hitT = hitCol.transform;

            if (heldItem != null && (hitT == heldItem.transform || hitT.IsChildOf(heldItem.transform)))
                continue;

            if (isHatchOpen && IsHatchCollider(hitCol))
            {
                lookingAtHatch = true;
                return true;
            }

            if (hitT == transform || hitT.IsChildOf(transform) ||
                (mountedExhaust != null && (hitT == mountedExhaust.transform || hitT.IsChildOf(mountedExhaust.transform))))
            {
                hitStand = true;
            }
        }

        return hitStand;
    }

    private bool IsHatchCollider(Collider col)
    {
        if (col == null || hatchColliders == null) return false;

        for (int i = 0; i < hatchColliders.Length; i++)
        {
            if (hatchColliders[i] == col) return true;
        }

        return false;
    }

    private void PlaceExhaust()
    {
        if (playerInventory == null) return;

        if (playerInventory.RemoveCurrentItem(out GameObject exhaust, out _, out _))
        {
            MountExhaustDirectly(exhaust, false);
            interactTextScript?.HideInteractText();
        }
    }

    private void SetHatchOpen(bool open)
    {
        isHatchOpen = open;

        if (hatchColliders != null)
        {
            for (int i = 0; i < hatchColliders.Length; i++)
            {
                if (hatchColliders[i] != null)
                {
                    hatchColliders[i].enabled = true;
                }
            }
        }

        if (installedFilter != null)
        {
            SetCollidersEnabled(installedFilter, isHatchOpen);
            SetLayer(installedFilter, 2);
        }

        interactTextScript?.HideInteractText();
    }

    private void TakeFilterFromExhaust()
    {
        if (installedFilter == null || playerPickupScript == null || playerInventory == null) return;

        GameObject filterToTake = installedFilter;
        SetCollidersEnabled(filterToTake, true);
        SetIgnoreExhaustCollision(filterToTake, true);
        SetLayer(filterToTake, SaveSystem.GetPickUpLayer());

        filterToTake.transform.SetParent(null);
        if (playerInventory.holdParent != null)
        {
            filterToTake.transform.position = playerInventory.holdParent.position;
        }
        else if (mainCam != null)
        {
            filterToTake.transform.position = mainCam.transform.position + mainCam.transform.forward * 1f;
        }

        if (playerPickupScript.PickUpObject(filterToTake))
        {
            installedFilter = null;
            interactTextScript?.HideInteractText();
        }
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

            SetIgnoreExhaustCollision(installedFilter, false);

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

            SetCollidersEnabled(installedFilter, isHatchOpen);
            SetLayer(installedFilter, 2);

            interactTextScript?.HideInteractText();
        }
    }

    private void TakeExhaustOffStand()
    {
        if (mountedExhaust == null || playerPickupScript == null) return;

        int pickupLayer = SaveSystem.GetPickUpLayer();
        isHatchOpen = false;
        if (hatchTransform != null)
        {
            hatchTransform.localPosition = closedHatchPos;
            hatchTransform.localRotation = closedHatchRot;
        }
        if (installedFilter != null)
        {
            SetCollidersEnabled(installedFilter, false);
            Destroy(installedFilter.GetComponent<Rigidbody>());
            SetLayer(installedFilter, pickupLayer);
        }

        SetLayer(mountedExhaust, pickupLayer);

        if (playerPickupScript.PickUpObject(mountedExhaust))
        {
            mountedExhaust = null;
            installedFilter = null;
            hatchTransform = null;
            hatchColliders = null;
            interactTextScript?.HideInteractText();
        }
    }

    private void SetCollidersEnabled(GameObject obj, bool state)
    {
        if (obj == null) return;
        foreach (var col in obj.GetComponentsInChildren<Collider>(true))
        {
            if (col != null) col.enabled = state;
        }
    }

    private void SetIgnoreExhaustCollision(GameObject filter, bool ignore)
    {
        if (filter == null || mountedExhaust == null) return;

        Collider[] filterCols = filter.GetComponentsInChildren<Collider>(true);
        Collider[] exhaustCols = mountedExhaust.GetComponentsInChildren<Collider>(true);

        foreach (var fCol in filterCols)
        {
            if (fCol == null) continue;
            foreach (var eCol in exhaustCols)
            {
                if (eCol != null && eCol != fCol)
                {
                    Physics.IgnoreCollision(fCol, eCol, ignore);
                }
            }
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