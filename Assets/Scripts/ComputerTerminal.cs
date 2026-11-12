using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ComputerTerminal : MonoBehaviour
{
    [Header("UI Settings")]
    [SerializeField] private GameObject computerUI;

    [Header("Camera Transition Settings")]
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private float transitionDuration = 0.5f;
    [SerializeField] private SmoothCameraLook smoothCameraLook;

    [Header("Interaction Settings")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private InteractText interactTextScript;

    public bool isPlayerInRange = false;
    public bool isUIOpen = false;

    private Camera mainCam;
    private Transform originalCamParent;
    private Vector3 originalLocalPos;
    private Quaternion originalLocalRot;
    private Coroutine cameraRoutine;
    private bool wasLookingAtComputer = false;
    private bool hasOriginalPos = false; 

    private readonly Quaternion targetRotation = Quaternion.Euler(0f, 65f, 0f);

    void Start()
    {
        mainCam = Camera.main;

        if (computerUI != null)
        {
            computerUI.SetActive(false);
        }
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isUIOpen)
        {
            if (interactTextScript != null)
            {
                interactTextScript.ShowInteractText("Press [E] to close computer");
            }
        }
        else
        {
            bool lookingAtComputer = isPlayerInRange && IsLookingAtComputer();

            if (lookingAtComputer)
            {
                if (interactTextScript != null)
                {
                    interactTextScript.ShowInteractText("Press [E] to use computer");
                }
                wasLookingAtComputer = true;
            }
            else if (wasLookingAtComputer)
            {
                if (interactTextScript != null)
                {
                    interactTextScript.HideInteractText();
                }
                wasLookingAtComputer = false;
            }
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (isUIOpen)
            {
                if (interactTextScript != null) interactTextScript.HideInteractText();
                wasLookingAtComputer = false;
                ToggleUI();
            }
            else if (isPlayerInRange && IsLookingAtComputer())
            {
                if (interactTextScript != null) interactTextScript.HideInteractText();
                wasLookingAtComputer = false;
                ToggleUI();
            }
        }
    }

    private bool IsLookingAtComputer()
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

    public void ToggleUI(bool animate = true)
    {
        isUIOpen = !isUIOpen;

        if (smoothCameraLook != null)
        {
            smoothCameraLook.isCameraLocked = isUIOpen;
        }

        if (cameraRoutine != null)
        {
            StopCoroutine(cameraRoutine);
            cameraRoutine = null;
        }

        if (isUIOpen)
        {
            if (!hasOriginalPos && mainCam != null)
            {
                originalCamParent = mainCam.transform.parent;
                originalLocalPos = mainCam.transform.localPosition;
                originalLocalRot = mainCam.transform.localRotation;
                hasOriginalPos = true;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (cameraTarget != null && mainCam != null)
            {
                cameraRoutine = StartCoroutine(MoveCameraToTarget());
            }
            else if (computerUI != null)
            {
                computerUI.SetActive(true);
            }
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (computerUI != null)
            {
                computerUI.SetActive(false);
            }

            if (animate && mainCam != null)
            {
                cameraRoutine = StartCoroutine(ResetCameraToOriginal());
            }
            else
            {
                if (mainCam != null)
                {
                    if (originalCamParent != null) mainCam.transform.SetParent(originalCamParent);
                    mainCam.transform.localPosition = originalLocalPos;
                    mainCam.transform.localRotation = originalLocalRot;
                }
                hasOriginalPos = false;
            }
        }
    }

    private IEnumerator MoveCameraToTarget()
    {
        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            mainCam.transform.position = Vector3.Lerp(startPos, cameraTarget.position, t);
            mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRotation, t);
            yield return null;
        }

        mainCam.transform.position = cameraTarget.position;
        mainCam.transform.rotation = targetRotation;

        if (computerUI != null)
        {
            computerUI.SetActive(true);
        }
        cameraRoutine = null;
    }

    private IEnumerator ResetCameraToOriginal()
    {
        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            Vector3 targetWorldPos = originalCamParent != null ? originalCamParent.TransformPoint(originalLocalPos) : originalLocalPos;
            Quaternion targetWorldRot = originalCamParent != null ? originalCamParent.rotation * originalLocalRot : originalLocalRot;

            mainCam.transform.position = Vector3.Lerp(startPos, targetWorldPos, t);
            mainCam.transform.rotation = Quaternion.Slerp(startRot, targetWorldRot, t);
            yield return null;
        }

        if (originalCamParent != null)
        {
            mainCam.transform.SetParent(originalCamParent);
        }
        mainCam.transform.localPosition = originalLocalPos;
        mainCam.transform.localRotation = originalLocalRot;
        
        hasOriginalPos = false;
        cameraRoutine = null;
    }
}