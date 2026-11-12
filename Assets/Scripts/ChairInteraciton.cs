using UnityEngine;
using UnityEngine.InputSystem;

public class ChairInteraction : MonoBehaviour
{
    [Header("Player Setup")]
    public GameObject player;
    public MonoBehaviour playerMovementScript;
    public SmoothCameraLook smoothLookScript;
    public ComputerTerminal computerTerminal;
    
    [Header("Chair Setup")]
    public Transform sitPoint;
    public Transform standPoint;
    public float interactDistance = 3f;

    [Header("UI Reference")]
    public InteractText interactTextScript;

    private bool isSitting = false;
    private bool wasLookingAtChair = false;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isSitting)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (interactTextScript != null) interactTextScript.HideInteractText();
                StandUp();
            }
        }
        else
        {
            bool lookingAtChair = false;

            if (Vector3.Distance(player.transform.position, transform.position) <= interactDistance)
            {
                Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
                if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
                {
                    if (hit.transform == transform || hit.transform.IsChildOf(this.transform))
                    {
                        lookingAtChair = true;
                    }
                }
            }

            if (lookingAtChair)
            {
                if (interactTextScript != null)
                {
                    interactTextScript.ShowInteractText("Press [E] to sit down");
                }
                wasLookingAtChair = true;

                if (keyboard.eKey.wasPressedThisFrame)
                {
                    if (interactTextScript != null) interactTextScript.HideInteractText();
                    wasLookingAtChair = false;
                    SitDown();
                }
            }
            else
            {
                if (wasLookingAtChair)
                {
                    if (interactTextScript != null)
                    {
                        interactTextScript.HideInteractText();
                    }
                    wasLookingAtChair = false;
                }
            }
        }
    }

    void SitDown()
    {
        isSitting = true;
        
        if (computerTerminal != null)
        {
            computerTerminal.isPlayerInRange = true;
        }

        if (player.TryGetComponent(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true; 
        }

        if (playerMovementScript != null) playerMovementScript.enabled = false;

        player.transform.position = sitPoint.position;
        player.transform.rotation = sitPoint.rotation;
        player.transform.SetParent(sitPoint);

        if (smoothLookScript != null)
        {
            smoothLookScript.StartSitting();
        }
    }

    void StandUp()
    {
        isSitting = false;

        if (computerTerminal != null)
        {
            if (computerTerminal.isUIOpen)
            {
                computerTerminal.ToggleUI(false);
            }
            computerTerminal.isPlayerInRange = false;
        }

        player.transform.SetParent(null);

        if (standPoint != null)
        {
            player.transform.position = standPoint.position;
            player.transform.rotation = standPoint.rotation;
        }

        if (player.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false; 
        }

        if (playerMovementScript != null) playerMovementScript.enabled = true;
        
        if (smoothLookScript != null)
        {
            smoothLookScript.StopSitting();
        }
    }
}