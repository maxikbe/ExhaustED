using System.Collections.Generic;
using UnityEngine;

public class CarPartSocket : MonoBehaviour
{
    [Header("Socket Configuration")]
    public PartType socketType = PartType.Exhaust;
    public Transform mountPoint;

    [Header("Scale Configuration")]
    [SerializeField] private Vector3 installedScale = new Vector3(1f, 1f, 1f);

    [Header("Layer Configuration")]
    [SerializeField] private string installedLayerName = "Default";
    [SerializeField] private string droppedLayerName = "PickUpLayer";

    [Header("Highlight Settings")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.2f, 0.7f);
    [SerializeField] private Material highlightMaterial;
    [SerializeField] private Material invisibleMaterial;

    [Header("Starting Part (Optional)")]
    public GameObject startingPart;

    [Header("Runtime State")]
    public GameObject currentInstalledPart;

    public bool IsEmpty => currentInstalledPart == null;

    private Dictionary<Renderer, Material[]> originalMaterialsMap = new Dictionary<Renderer, Material[]>();
    private bool isHighlighted = false;
    [SerializeField] private GameObject emptyGhostObject;
    private Renderer GhostRenderer;

    private void Start()
    {
        InitializeGhostVisual();
        InitializeStartingPart();
    }

    private void InitializeGhostVisual()
    {
        if (emptyGhostObject == null) return;

        GhostRenderer = emptyGhostObject.GetComponent<Renderer>();
        if (GhostRenderer != null)
        {
            if (invisibleMaterial != null)
            {
                GhostRenderer.material = invisibleMaterial;
            }
            else
            {
                GhostRenderer.material = highlightMaterial;
            }
        }
    }

    private void InitializeStartingPart()
    {
        GameObject partToSetup = startingPart != null ? startingPart : currentInstalledPart;

        if (partToSetup == null) return;

        if (partToSetup.scene.rootCount == 0)
        {
            currentInstalledPart = Instantiate(partToSetup);
        }
        else
        {
            currentInstalledPart = partToSetup;
        }

        AttachPartToMountPoint(currentInstalledPart);
    }

    public bool TryInstallPart(GameObject newPartObj, out GameObject oldPartObj)
    {
        oldPartObj = null;

        if (newPartObj == null) return false;

        if (!newPartObj.TryGetComponent<InstallablePart>(out var partData) || partData.partType != socketType)
        {
            return false;
        }

        if (currentInstalledPart != null)
        {
            SetHighlight(false);
            oldPartObj = currentInstalledPart;
            currentInstalledPart = null;
        }

        currentInstalledPart = newPartObj;
        AttachPartToMountPoint(currentInstalledPart);

        return true;
    }

    private void AttachPartToMountPoint(GameObject partObj)
    {
        Transform targetMount = mountPoint != null ? mountPoint : transform;

        partObj.transform.SetParent(targetMount);
        partObj.transform.localPosition = Vector3.zero;
        partObj.transform.localRotation = new Quaternion(0f, 0f, 0f, 1f);
        partObj.transform.localScale = installedScale;

        if (partObj.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        foreach (var col in partObj.GetComponentsInChildren<Collider>())
        {
            col.enabled = true;
        }

        if (emptyGhostObject != null)
        {
            emptyGhostObject.SetActive(false);
        }

        SetLayerRecursively(partObj, installedLayerName);

        partObj.SetActive(true);
    }

    public GameObject RemovePart()
    {
        if (currentInstalledPart == null) return null;

        SetHighlight(false);
        GameObject removed = currentInstalledPart;
        currentInstalledPart = null;

        if (emptyGhostObject != null)
        {
            emptyGhostObject.SetActive(true);
        }

        return removed;
    }

    public void SetHighlight(bool enable)
    {
        Debug.Log("HighLight Basic");
        if (isHighlighted == enable) return;

        GameObject targetObj = currentInstalledPart != null ? currentInstalledPart : gameObject;
        Renderer[] renderers = targetObj.GetComponentsInChildren<Renderer>();

        if (renderers == null || renderers.Length == 0) return;

        if (enable)
        {
            originalMaterialsMap.Clear();
            foreach (var r in renderers)
            {
                if (r == null) continue;

                Material[] origMats = r.sharedMaterials;
                originalMaterialsMap[r] = origMats;

                if (highlightMaterial != null)
                {
                    Material[] highlightedMats = new Material[origMats.Length];
                    for (int i = 0; i < highlightedMats.Length; i++)
                    {
                        highlightedMats[i] = highlightMaterial;
                    }
                    r.materials = highlightedMats;
                }
                else
                {
                    Material[] highlightedMats = new Material[origMats.Length];
                    for (int i = 0; i < origMats.Length; i++)
                    {
                        if (origMats[i] != null)
                        {
                            highlightedMats[i] = new Material(origMats[i]);
                            if (highlightedMats[i].HasProperty("_BaseColor"))
                            {
                                highlightedMats[i].SetColor("_BaseColor", highlightColor);
                            }
                            else if (highlightedMats[i].HasProperty("_Color"))
                            {
                                highlightedMats[i].SetColor("_Color", highlightColor);
                            }
                        }
                    }
                    r.materials = highlightedMats;
                }
            }
            isHighlighted = true;
        }
        else
        {
            foreach (var r in renderers)
            {
                if (r != null && originalMaterialsMap.TryGetValue(r, out Material[] origMats))
                {
                    r.materials = origMats;
                }
            }
            originalMaterialsMap.Clear();
            isHighlighted = false;
        }
    }

    public void SetLayerRecursively(GameObject obj, string layerName)
    {
        int layerIndex = LayerMask.NameToLayer(layerName);
        if (layerIndex == -1) return;
        SetLayerRecursivelyInternal(obj, layerIndex);
    }

    private void SetLayerRecursivelyInternal(GameObject obj, int layerIndex)
    {
        if (obj == null) return;
        obj.layer = layerIndex;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursivelyInternal(child.gameObject, layerIndex);
        }
    }
}