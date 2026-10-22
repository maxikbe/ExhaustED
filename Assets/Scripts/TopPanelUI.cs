using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;
using System.Diagnostics;

public class TopPanelUI : MonoBehaviour
{
    [Header("Slide Settings")]
    public Vector3 hiddenPosition;
    public Vector3 visiblePosition;
    public float slideDuration = 0.5f;
    public AnimationCurve slideCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Tools UI Panel")]
    public GameObject ToolsUI;
    private TextMeshProUGUI PullOutBook;

    [Header("Keybinding Settings")]
    public Key toggleKey = Key.W;

    [Header("References")]
    public CameraSnapMovement cameraMovement;
    public PlayerMovement playerMovement;
    public GameObject book;

    public bool isOpen = false;
    private bool isAnimating = false;

    private void Start()
    {
        if (ToolsUI != null)
        {
            Transform leftObj = ToolsUI.transform.Find("LeftText");
            if (leftObj != null) PullOutBook = leftObj.GetComponent<TextMeshProUGUI>();
        }
        book.transform.localPosition = hiddenPosition;
        UpdateUIText();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            TriggerToggle();
        }
    }

    private void TriggerToggle()
    {
        if (!isAnimating)
        {
            StartCoroutine(ToggleDiary());
        }
    }

    private IEnumerator ToggleDiary()
    {
        isAnimating = true;
        isOpen = !isOpen;
        
        if (isOpen) 
        {
            book.SetActive(true);
        } 

        if (cameraMovement != null)
        {
            cameraMovement.isLocked = isOpen;
        }

        if (playerMovement != null)
        {
            playerMovement.isLocked = isOpen;
        }

        Vector3 startPos = book.transform.localPosition;
        Vector3 targetPos = isOpen ? visiblePosition : hiddenPosition;
        float elapsedTime = 0f;

        while (elapsedTime < slideDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = slideCurve.Evaluate(elapsedTime / slideDuration);

            book.transform.localPosition = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        book.transform.localPosition = targetPos;
        isAnimating = false;

        if (!isOpen) 
        {
            book.SetActive(false);
        }

        UpdateUIText();
    }

    private void UpdateUIText()
    {
        if (PullOutBook != null)
        {
            PullOutBook.text = !isOpen ? "'" + toggleKey + "' - Pull out Book" : "'" + toggleKey + "' - Hide Book";
        }
    }
}
