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

    [Header("Inventory Reference")]
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Camera Nodes")]
    [SerializeField] private CameraNode mainSideNode;
    [SerializeField] private CameraNode exhaustNode;
    [SerializeField] private CameraNode tiresNode;
    [SerializeField] private CameraNode frontNode;

    [Header("UI Panels")]
    [SerializeField] private GameObject inspectionUI;

    [Header("Settings")]
    [SerializeField] private float interactDistance = 4f;
    [SerializeField] private float returnDuration = 0.8f;

    private Camera mainCam;
    private bool isInspecting = false;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;
    private Transform originalCamParent;
    private Coroutine returnRoutine;

    private CarPartSocket currentHoveredSocket;
    private CameraNode currentActiveNode;

    void Start()
    {
        mainCam = Camera.main;

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;

        if (playerInventory == null && player != null)
        {
            playerInventory = player.GetComponent<PlayerInventory>();
        }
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

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                ExitInspection();
                return;
            }

            if (keyboard.hKey.wasPressedThisFrame) GoToExhaust();
            if (keyboard.jKey.wasPressedThisFrame) GoToTires();
            if (keyboard.kKey.wasPressedThisFrame) GoToFront();
            if (keyboard.lKey.wasPressedThisFrame) GoToMainSideView();
        }
        else
        {
            if (IsLookingAtCar())
            {
                if (interactTextScript != null)
                    interactTextScript.ShowInteractText("Press [E] to inspect the car");

                if (keyboard.eKey.wasPressedThisFrame)
                {
                    EnterInspection();
                }
            }
            else
            {
                if (interactTextScript != null)
                    interactTextScript.HideInteractText();
            }
        }
    }

    private void HandleMouseHoverAndInteraction(Mouse mouse)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || mouse == null) return;

        Ray ray = mainCam.ScreenPointToRay(mouse.position.ReadValue());
        CarPartSocket hitSocket = null;

        RaycastHit[] hits = Physics.RaycastAll(ray, 50f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            CarPartSocket socket = hit.transform.GetComponentInParent<CarPartSocket>();

            if (socket != null && IsSocketAllowedInCurrentView(socket))
            {
                hitSocket = socket;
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
            GameObject currentHoldItem = playerInventory != null ? playerInventory.GetCurrentItem() : null;
            bool hasHeldItem = currentHoldItem != null;
            bool isMatchingPart = hasHeldItem && currentHoldItem.TryGetComponent<InstallablePart>(out var part) && part.partType == currentHoveredSocket.socketType;

            if (hasHeldItem && isMatchingPart)
            {
                if (interactTextScript != null)
                {
                    string actionText = currentHoveredSocket.IsEmpty ? "Namontovat" : "Vyměnit";
                    interactTextScript.ShowInteractText($"[LMB] {actionText} {currentHoldItem.name}");
                }

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    InstallOrSwapPart(currentHoveredSocket);
                }
            }
            else if (hasHeldItem && !isMatchingPart)
            {
                if (interactTextScript != null)
                    interactTextScript.ShowInteractText("Ruka je plná! Nejdřív uvolni slot.");
            }
            else if (!hasHeldItem && !currentHoveredSocket.IsEmpty)
            {
                if (interactTextScript != null)
                    interactTextScript.ShowInteractText("[LMB] Sebrat do ruky");

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    TakePartToInventory(currentHoveredSocket);
                }
            }
            else
            {
                if (interactTextScript != null)
                    interactTextScript.ShowInteractText($"Vyžaduje: {currentHoveredSocket.socketType}");
            }
        }
        else
        {
            if (interactTextScript != null) interactTextScript.HideInteractText();
        }
    }

    private bool IsSocketAllowedInCurrentView(CarPartSocket socket)
    {
        if (socket == null || currentActiveNode == null) return false;

        if (currentActiveNode == exhaustNode) return socket.socketType == PartType.Exhaust;
        if (currentActiveNode == tiresNode) return socket.socketType == PartType.Tire;
        if (currentActiveNode == frontNode) return socket.socketType == PartType.FrontPart || socket.socketType == PartType.Engine;
        if (currentActiveNode == mainSideNode) return false;

        return true;
    }

    private void TakePartToInventory(CarPartSocket socket)
    {
        if (playerInventory == null) return;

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

        // Ignorujeme kolize s hráčem (přesně shodné s playerPickup.cs)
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

        // Nastavení fyzikálních parametrů shodně s playerPickup.cs
        if (partObj.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.linearDamping = 10f;
            rb.angularDamping = 5f;

            // Uložení do slotu -> playerPickup.cs přebere kontrolu v FixedUpdate()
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

    // PŮVODNÍ FUNKCE POHYBU KAMERY
    public void EnterInspection()
    {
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

    // PŮVODNÍ COROUTINE NAVRÁTU KAMERY K HRÁČI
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
    }
}