using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ComponentShow : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform slidingPanel;
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Slide Positions (Anchored Positions)")]
    [SerializeField] private Vector2 hiddenPosition = new Vector2(400f, 0f);
    [SerializeField] private Vector2 visiblePosition = new Vector2(0f, 0f);
    [SerializeField] private float slideDuration = 0.4f;

    [Header("Prompt Messages")]
    [SerializeField] private string showPrompt = "[F]\nShow Details";
    [SerializeField] private string hidePrompt = "[F]\nHide Details";

    private bool isOpen = false;
    private Coroutine slideRoutine;

    private void Start()
    {
        if (slidingPanel != null)
        {
            slidingPanel.anchoredPosition = hiddenPosition;
        }

        UpdatePromptText();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.fKey.wasPressedThisFrame)
        {
            TogglePanel();
        }
    }

    public void TogglePanel()
    {
        isOpen = !isOpen;

        if (slideRoutine != null)
        {
            StopCoroutine(slideRoutine);
        }

        Vector2 targetPos = isOpen ? visiblePosition : hiddenPosition;
        slideRoutine = StartCoroutine(SlideRoutine(targetPos));

        UpdatePromptText();
    }

    private IEnumerator SlideRoutine(Vector2 targetPos)
    {
        if (slidingPanel == null) yield break;

        Vector2 startPos = slidingPanel.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / slideDuration);

            slidingPanel.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            yield return null;
        }

        slidingPanel.anchoredPosition = targetPos;
        slideRoutine = null;
    }

    private void UpdatePromptText()
    {
        if (promptText != null)
        {
            promptText.text = isOpen ? hidePrompt : showPrompt;
        }
    }
}