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

    private bool isSitting = false;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (isSitting)
        {
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                StandUp();
            }
        }
        else
        {
            if (keyboard.eKey.wasPressedThisFrame)
            {
                if (Vector3.Distance(player.transform.position, transform.position) <= interactDistance)
                {
                    Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
                    if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
                    {
                        if (hit.transform == this.transform || hit.transform.IsChildOf(this.transform))
                        {
                            SitDown();
                        }
                    }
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

        if (player.TryGetComponent<Rigidbody>(out Rigidbody rb))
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

        if (player.TryGetComponent<Rigidbody>(out Rigidbody rb))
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