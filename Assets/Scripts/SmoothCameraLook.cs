using UnityEngine;
using UnityEngine.InputSystem;

public class SmoothCameraLook : MonoBehaviour
{
    [Header("Settings")]
    public float sensitivity = 0.1f;
    public float smoothing = 10f;
    public float maxSittingAngle = 45f;
    
    [Header("Player Body (volitelné)")]
    public Transform playerBody;

    public bool isCameraLocked = false;

    private bool isSitting = false;
    private Vector2 targetRotation;
    private Vector2 currentRotation;
    private Quaternion startingRotation;
    
    private float walkPitch = 0f;
    private float walkYaw = 0f;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        walkYaw = transform.eulerAngles.y;
    }

    public void StartSitting()
    {
        isSitting = true;

        transform.localRotation = Quaternion.identity;
        startingRotation = Quaternion.identity;
        
        targetRotation = Vector2.zero;
        currentRotation = Vector2.zero;
    }

    public void StopSitting()
    {
        isSitting = false;
        
        walkPitch = 0f;
        walkYaw = playerBody != null ? playerBody.eulerAngles.y : transform.eulerAngles.y;
        transform.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        if (isCameraLocked || Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        if (isSitting)
        {
            targetRotation.x -= mouseDelta.y * sensitivity;
            targetRotation.y += mouseDelta.x * sensitivity;

            targetRotation.x = Mathf.Clamp(targetRotation.x, -maxSittingAngle, maxSittingAngle);
            targetRotation.y = Mathf.Clamp(targetRotation.y, -maxSittingAngle, maxSittingAngle);

            currentRotation = Vector2.Lerp(currentRotation, targetRotation, smoothing * Time.deltaTime);
            
            transform.localRotation = startingRotation * Quaternion.Euler(currentRotation.x, currentRotation.y, 0f);
        }
        else
        {
            walkPitch -= mouseDelta.y * sensitivity;
            walkPitch = Mathf.Clamp(walkPitch, -85f, 85f);

            walkYaw += mouseDelta.x * sensitivity;

            if (playerBody != null)
            {
                transform.localRotation = Quaternion.Euler(walkPitch, 0f, 0f);
                playerBody.rotation = Quaternion.Euler(0f, walkYaw, 0f);
            }
            else
            {
                transform.localRotation = Quaternion.Euler(walkPitch, walkYaw, 0f);
            }
        }
    }
}