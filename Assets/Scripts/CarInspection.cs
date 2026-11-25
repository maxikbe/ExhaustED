using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarInspection : MonoBehaviour
{
    [Header("Player & Camera References")]
    [SerializeField] private GameObject player;
    [SerializeField] private PlayerMovement playerMovementScript;
    [SerializeField] private SmoothCameraLook smoothCameraLook;
    [SerializeField] private CameraSnapMovement snapMovementScript;
    [SerializeField] private WaypointCar waypointCarScript;
    [SerializeField] private InteractText interactTextScript;
    public Key exitInspectionKey = Key.Space;
    public Key exhaustViewKey = Key.H;
    public Key tiresViewKey = Key.J;
    public Key frontViewKey = Key.K;
    public Key mainSideViewKey = Key.L;
    public Key interactKey = Key.E;

    [Header("Inventory Reference")]
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Camera Nodes")]
    [SerializeField] private CameraNode mainSideNode;
    [SerializeField] private CameraNode exhaustNode;
    [SerializeField] private CameraNode tiresNode;
    [SerializeField] private CameraNode frontNode;

    [Header("UI Panels")]
    [SerializeField] private GameObject inspectionUI;
    [SerializeField] private string inspectionUIName = "InspectionUI";

    [Header("Settings")]
    [SerializeField] private float interactDistance = 4f;
    [SerializeField] private float socketInteractDistance = 2.5f;
    [SerializeField] private float maxSocketViewAngle = 25f;
    [SerializeField] private float returnDuration = 0.8f;

    private Camera mainCam;
    private bool isInspecting = false;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;
    private Transform originalCamParent;
    private Coroutine returnRoutine;

    private CarPartSocket currentHoveredSocket;
    private CameraNode currentActiveNode;
    private bool wasLookingAtCar = false;

    void Awake()
    {
        mainCam = Camera.main;
        ResolveSceneReferences();

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;
    }

    void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        ResolveSceneReferences();

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;
    }

    private void ResolveSceneReferences()
    {
        if (waypointCarScript == null)
        {
            waypointCarScript = GetComponent<WaypointCar>();
        }

        if (player == null)
        {
            try
            {
                player = GameObject.FindGameObjectWithTag("Player");
            }
            catch (UnityException) { }
        }

        if (playerMovementScript == null)
        {
            playerMovementScript = player != null
                ? player.GetComponentInChildren<PlayerMovement>(true)
                : FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);

            if (player == null && playerMovementScript != null)
            {
                player = playerMovementScript.gameObject;
            }
        }

        if (playerInventory == null)
        {
            playerInventory = player != null
                ? player.GetComponentInChildren<PlayerInventory>(true)
                : FindFirstObjectByType<PlayerInventory>(FindObjectsInactive.Include);
        }

        if (smoothCameraLook == null)
        {
            if (mainCam != null) smoothCameraLook = mainCam.GetComponentInParent<SmoothCameraLook>();
            if (smoothCameraLook == null && player != null) smoothCameraLook = player.GetComponentInChildren<SmoothCameraLook>(true);
            if (smoothCameraLook == null) smoothCameraLook = FindFirstObjectByType<SmoothCameraLook>(FindObjectsInactive.Include);
        }

        if (snapMovementScript == null)
        {
            if (mainCam != null) snapMovementScript = mainCam.GetComponentInParent<CameraSnapMovement>();
            if (snapMovementScript == null && player != null) snapMovementScript = player.GetComponentInChildren<CameraSnapMovement>(true);
            if (snapMovementScript == null) snapMovementScript = FindFirstObjectByType<CameraSnapMovement>(FindObjectsInactive.Include);
        }

        if (interactTextScript == null)
        {
            interactTextScript = FindFirstObjectByType<InteractText>(FindObjectsInactive.Include);
        }

        if (inspectionUI == null)
        {
            inspectionUI = FindInspectionUIOnCanvas();
        }
    }

    private GameObject FindInspectionUIOnCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        string targetNormalized = !string.IsNullOrEmpty(inspectionUIName)
            ? inspectionUIName.Replace(" ", "").ToLowerInvariant()
            : string.Empty;

        if (!string.IsNullOrEmpty(targetNormalized))
        {
            for (int c = 0; c < canvases.Length; c++)
            {
                if (!canvases[c].gameObject.scene.IsValid()) continue;

                Transform[] children = canvases[c].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] == canvases[c].transform) continue;

                    string childNormalized = children[i].name.Replace(" ", "").ToLowerInvariant();
                    if (childNormalized == targetNormalized)
                    {
                        return children[i].gameObject;
                    }
                }
            }
        }

        string[] fallbackNames = { "inspectionui", "carinspectionui", "carui", "cameraui", "inspectionpanel", "sidebar" };
        for (int f = 0; f < fallbackNames.Length; f++)
        {
            for (int c = 0; c < canvases.Length; c++)
            {
                if (!canvases[c].gameObject.scene.IsValid()) continue;

                Transform[] children = canvases[c].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] == canvases[c].transform) continue;

                    string childNormalized = children[i].name.Replace(" ", "").ToLowerInvariant();
                    if (childNormalized == fallbackNames[f])
                    {
                        return children[i].gameObject;
                    }
                }
            }
        }

        return null;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null) return;

        if (waypointCarScript != null && waypointCarScript.currentPoint != 3)
        {
            if (isInspecting)
            {
                ExitInspection();
            }
            return;
        }

        if (isInspecting)
        {
            HandleMouseHoverAndInteraction(mouse);

            if (keyboard[exitInspectionKey].wasPressedThisFrame)
            {
                ExitInspection();
                return;
            }

            if (keyboard[exhaustViewKey].wasPressedThisFrame) GoToExhaust();
            if (keyboard[tiresViewKey].wasPressedThisFrame) GoToTires();
            if (keyboard[frontViewKey].wasPressedThisFrame) GoToFront();
            if (keyboard[mainSideViewKey].wasPressedThisFrame) GoToMainSideView();
        }
        else
        {
            bool lookingAtCar = IsLookingAtCar();

            if (lookingAtCar)
            {
                if (interactTextScript != null)
                {
                    interactTextScript.ShowInteractText($"Press [{interactKey}] to inspect the car");
                }
                wasLookingAtCar = true;

                if (keyboard[interactKey].wasPressedThisFrame)
                {
                    interactTextScript?.HideInteractText();
                    wasLookingAtCar = false;
                    EnterInspection();
                }
            }
            else if (wasLookingAtCar)
            {
                if (interactTextScript != null)
                {
                    interactTextScript.HideInteractText();
                }
                wasLookingAtCar = false;
            }
        }
    }

    private void HandleMouseHoverAndInteraction(Mouse mouse)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || mouse == null) return;

        Ray ray = mainCam.ScreenPointToRay(mouse.position.ReadValue());
        CarPartSocket hitSocket = null;

        RaycastHit[] hits = Physics.RaycastAll(ray, socketInteractDistance, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            CarPartSocket socket = hit.transform.GetComponentInParent<CarPartSocket>();

            if (socket != null)
            {
                Vector3 dirToSocket = (socket.transform.position - mainCam.transform.position).normalized;
                float angle = Vector3.Angle(mainCam.transform.forward, dirToSocket);

                if (IsSocketAllowedInCurrentView(socket) && angle <= maxSocketViewAngle)
                {
                    hitSocket = socket;
                }
                break;
            }

            if (!hit.collider.isTrigger)
            {
                break;
            }
        }

        if (hitSocket != currentHoveredSocket)
        {
            if (currentHoveredSocket != null)
            {
                currentHoveredSocket.SetHighlight(false);
            }

            currentHoveredSocket = hitSocket;

            if (currentHoveredSocket != null)
            {
                currentHoveredSocket.SetHighlight(true);
            }
        }

        if (currentHoveredSocket != null)
        {
            if (interactTextScript != null)
            {
                GameObject currentHoldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;
                bool isMatchingPart = currentHoldItem != null && currentHoldItem.TryGetComponent<InstallablePart>(out var part) && part.partType == currentHoveredSocket.socketType;

                if (!currentHoveredSocket.IsEmpty)
                {
                    if (isMatchingPart)
                    {
                        interactTextScript.ShowInteractText($"[Click] Switch for: {currentHoveredSocket.socketType}");
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            interactTextScript.HideInteractText();
                            InstallOrSwapPart(currentHoveredSocket);
                        }
                    }
                    else if (currentHoldItem == null)
                    {
                        interactTextScript.ShowInteractText($"[Click] Take: {currentHoveredSocket.socketType}");
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            interactTextScript.HideInteractText();
                            TakePartToInventory(currentHoveredSocket);
                        }
                    }
                    else
                    {
                        interactTextScript.ShowInteractText($"Hand is full, cannot take {currentHoveredSocket.socketType}.");
                    }
                }
                else
                {
                    if (isMatchingPart)
                    {
                        interactTextScript.ShowInteractText($"[Click] Install: {currentHoveredSocket.socketType}");
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            interactTextScript.HideInteractText();
                            InstallOrSwapPart(currentHoveredSocket);
                        }
                    }
                    else
                    {
                        interactTextScript.ShowInteractText($"{currentHoveredSocket.socketType} required.");
                    }
                }
            }
        }
        else
        {
            if (interactTextScript != null)
            {
                interactTextScript.HideInteractText();
            }
        }
    }

    private bool IsSocketAllowedInCurrentView(CarPartSocket socket)
    {
        if (socket == null || currentActiveNode == null) return false;

        if (currentActiveNode == exhaustNode) return socket.socketType == PartType.Exhaust;
        if (currentActiveNode == tiresNode) return socket.socketType == PartType.Tire;
        if (currentActiveNode == mainSideNode) return false;

        return true;
    }

    private void TakePartToInventory(CarPartSocket socket)
    {
        if (playerInventory == null) return;

        socket.SetHighlight(false);
        if (currentHoveredSocket == socket)
        {
            currentHoveredSocket = null;
        }

        GameObject removedPart = socket.RemovePart();
        if (removedPart != null)
        {
            GiveItemToPlayerPickup(removedPart);
        }
    }

    private void InstallOrSwapPart(CarPartSocket socket)
    {
        if (playerInventory == null) return;

        if (playerInventory.RemoveCurrentItem(out GameObject newPart, out Rigidbody newRb, out Collider[] newColliders))
        {
            socket.SetHighlight(false);
            if (currentHoveredSocket == socket)
            {
                currentHoveredSocket = null;
            }

            if (socket.TryInstallPart(newPart, out GameObject oldPart))
            {
                if (oldPart != null)
                {
                    GiveItemToPlayerPickup(oldPart);
                }
            }
        }
    }

    private void GiveItemToPlayerPickup(GameObject partObj)
    {
        partObj.transform.SetParent(null);
        socketHelper_SetLayerRecursively(partObj, "PickUpLayer");

        Collider[] colliders = partObj.GetComponentsInChildren<Collider>();

        if (player != null)
        {
            Collider[] playerColliders = player.GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
            {
                if (col == null) continue;
                foreach (var pCol in playerColliders)
                {
                    if (pCol != null)
                    {
                        Physics.IgnoreCollision(col, pCol, true);
                    }
                }
            }
        }

        if (partObj.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.linearDamping = 10f;
            rb.angularDamping = 5f;

            playerInventory.StoreInCurrentSlot(partObj, rb, colliders);
        }
    }

    private void socketHelper_SetLayerRecursively(GameObject obj, string layerName)
    {
        int layerIndex = LayerMask.NameToLayer(layerName);
        if (layerIndex == -1) return;
        socketHelper_SetLayerRecursivelyInternal(obj, layerIndex);
    }

    private void socketHelper_SetLayerRecursivelyInternal(GameObject obj, int layerIndex)
    {
        if (obj == null) return;
        obj.layer = layerIndex;
        foreach (Transform child in obj.transform)
        {
            socketHelper_SetLayerRecursivelyInternal(child.gameObject, layerIndex);
        }
    }

    private bool IsLookingAtCar()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return false;

        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                return true;
            }
        }
        return false;
    }

    public void EnterInspection()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }

        if (inspectionUI == null) ResolveSceneReferences();

        interactTextScript?.HideInteractText();
        if (mainSideNode == null || snapMovementScript == null) return;

        isInspecting = true;

        originalCamParent = mainCam.transform.parent;
        originalCamLocalPos = mainCam.transform.localPosition;
        originalCamLocalRot = mainCam.transform.localRotation;

        if (playerMovementScript != null) playerMovementScript.enabled = false;
        if (smoothCameraLook != null) smoothCameraLook.isCameraLocked = true;

        if (player != null && player.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        currentActiveNode = mainSideNode;
        snapMovementScript.enabled = true;
        snapMovementScript.isLocked = false;
        snapMovementScript.SnapToNode(mainSideNode);

        if (inspectionUI != null) inspectionUI.SetActive(true);
    }

    public void ExitInspection()
    {
        isInspecting = false;
        currentActiveNode = null;
        wasLookingAtCar = false;

        interactTextScript?.HideInteractText();

        if (currentHoveredSocket != null)
        {
            currentHoveredSocket.SetHighlight(false);
            currentHoveredSocket = null;
        }

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;

        if (returnRoutine != null) StopCoroutine(returnRoutine);
        returnRoutine = StartCoroutine(ReturnCameraToPlayer());
    }

    private void SwitchToNode(CameraNode node)
    {
        if (node != null && isInspecting && snapMovementScript != null)
        {
            currentActiveNode = node;
            snapMovementScript.SnapToNode(node);
        }
    }

    public void GoToExhaust() => SwitchToNode(exhaustNode);
    public void GoToTires() => SwitchToNode(tiresNode);
    public void GoToFront() => SwitchToNode(frontNode);
    public void GoToMainSideView() => SwitchToNode(mainSideNode);

    private IEnumerator ReturnCameraToPlayer()
    {
        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;

        float elapsed = 0f;
        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / returnDuration);

            if (originalCamParent != null)
            {
                Vector3 targetWorldPos = originalCamParent.TransformPoint(originalCamLocalPos);
                Quaternion targetWorldRot = originalCamParent.rotation * originalCamLocalRot;

                mainCam.transform.position = Vector3.Lerp(startPos, targetWorldPos, t);
                mainCam.transform.rotation = Quaternion.Slerp(startRot, targetWorldRot, t);
            }
            yield return null;
        }

        if (originalCamParent != null)
        {
            mainCam.transform.SetParent(originalCamParent);
            mainCam.transform.localPosition = originalCamLocalPos;
            mainCam.transform.localRotation = originalCamLocalRot;
        }

        if (playerMovementScript != null) playerMovementScript.enabled = true;
        if (smoothCameraLook != null) smoothCameraLook.isCameraLocked = false;

        if (player != null && player.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = false;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        returnRoutine = null;
    }
}