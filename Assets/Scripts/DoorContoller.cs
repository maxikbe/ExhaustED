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
    public PlayerInventory playerInventory;
    public bool isLocked = false;
    public string KeyTag = "Key";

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
                    interactTextScript.ShowInteractText($"Press [{interactKey}] to open the door");
                }
                else
                {
                    interactTextScript.ShowInteractText($"Press [{interactKey}] to close the door");
                }
            }
            wasLookingAtDoor = true;

            if (keyboard[interactKey].wasPressedThisFrame)
            {
                if (isLocked)
                {
                    if (playerInventory != null)
                    {
                        if (playerInventory.HasKey(KeyTag))
                        {
                            isLocked = false;
                            playerInventory.UseKey();
                            if (interactTextScript != null)
                            {
                                interactTextScript.PopUpText("You unlocked the door", 2f);
                            }
                        }
                        else
                        {
                            if (interactTextScript != null)
                            {
                                interactTextScript.PopUpText("The door is locked. You need a key.", 2f);
                            }
                        }
                    }
                    return;
                }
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