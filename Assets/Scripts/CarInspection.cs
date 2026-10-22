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

    void Start()
    {
        mainCam = Camera.main;

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if(waypointCarScript != null && waypointCarScript.currentPoint != 3)
        {
            if(isInspecting)
            {
                ExitInspection();
            }
            return;
        }

        if(IsLookingAtCar() && !isInspecting)
        {
            interactTextScript.ShowInteractText("Press [E] to inspect the car");
        }else{
            interactTextScript.HideInteractText();
        }

        if (isInspecting)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                ExitInspection();
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame) GoToExhaust();
            if (keyboard.digit2Key.wasPressedThisFrame) GoToTires();
        }
        else
        {
            if (keyboard.eKey.wasPressedThisFrame && IsLookingAtCar())
            {
                EnterInspection();
            }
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

        snapMovementScript.enabled = true;
        snapMovementScript.isLocked = false;
        snapMovementScript.SnapToNode(mainSideNode);

        if (inspectionUI != null) inspectionUI.SetActive(true);
    }

    public void ExitInspection()
    {
        isInspecting = false;

        if (inspectionUI != null) inspectionUI.SetActive(false);
        if (snapMovementScript != null) snapMovementScript.enabled = false;

        if (returnRoutine != null) StopCoroutine(returnRoutine);
        returnRoutine = StartCoroutine(ReturnCameraToPlayer());
    }

    public void GoToExhaust()
    {
        if (exhaustNode != null && isInspecting && snapMovementScript != null)
        {
            snapMovementScript.SnapToNode(exhaustNode);
        }
    }

    public void GoToTires()
    {
        if (tiresNode != null && isInspecting && snapMovementScript != null)
        {
            snapMovementScript.SnapToNode(tiresNode);
        }
    }

    public void GoToFront()
    {
        if (frontNode != null && isInspecting && snapMovementScript != null)
        {
            snapMovementScript.SnapToNode(frontNode);
        }
    }

    public void GoToMainSideView()
    {
        if (mainSideNode != null && isInspecting && snapMovementScript != null)
        {
            snapMovementScript.SnapToNode(mainSideNode);
        }
    }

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