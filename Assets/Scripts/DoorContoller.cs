using UnityEngine;
using UnityEngine.InputSystem;

public class DoorController : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string openParameter = "IsOpen";

    [Header("Raycast Interaction")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask interactLayer = ~0;
    [SerializeField] private InteractText interactTextScript;

    private bool isOpen;
    private Camera playerCamera;
    private bool wasLookingAtDoor = false;

    void Start()
    {
        if (doorAnimator == null)
        {
            doorAnimator = GetComponent<Animator>();
        }

        playerCamera = Camera.main;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool lookingAtDoor = IsPlayerLookingAtDoor();

        if (lookingAtDoor)
        {
            if (interactTextScript != null)
            {
                if (!isOpen)
                {
                    interactTextScript.ShowInteractText("Press [E] to open the door");
                }
                else
                {
                    interactTextScript.ShowInteractText("Press [E] to close the door");
                }
            }
            wasLookingAtDoor = true;

            if (keyboard.eKey.wasPressedThisFrame)
            {
                if (doorAnimator != null && doorAnimator.IsInTransition(0)) return;

                if (interactTextScript != null) interactTextScript.HideInteractText();
                wasLookingAtDoor = false;
                ToggleDoor();
            }
        }
        else if (wasLookingAtDoor)
        {
            if (interactTextScript != null)
            {
                interactTextScript.HideInteractText();
            }
            wasLookingAtDoor = false;
        }
    }

    private bool IsPlayerLookingAtDoor()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return false;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayer, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<DoorController>() == this;
        }

        return false;
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;
        if (doorAnimator != null)
        {
            doorAnimator.SetBool(openParameter, isOpen);
        }
    }
}