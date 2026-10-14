using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;
using System.Collections.Generic;

public class BookController : MonoBehaviour
{
    [Header("Pages Content")]
    public List<DiaryEntry> diaryEntries = new List<DiaryEntry>();

    [Header("PageContent Text")]
    public TextMeshPro leftPageCurrentText; // Static background text
    public TextMeshPro rightPageCurrentText;

    [Header("PageSlide Text")]
    public TextMeshPro leftPageCurrentTextSlide; // Moving top overlay text
    public TextMeshPro rightPageCurrentTextSlide;
    public TextMeshPro leftPageNextTextSlide;   // Moving bottom overlay text
    public TextMeshPro rightPageNextTextSlide;

    [Header("Input Settings")]
    public Key prevPageKey = Key.A;
    public Key nextPageKey = Key.D;

    [Header("UI Prompts")]
    public TextMeshProUGUI prevPageText;
    public TextMeshProUGUI nextPageText;

    [Header("Animations")]
    public Animator bookAnimatorLeft;
    public Animator bookAnimatorRight;
    public float animationDuration = 1.0f;
    public float revealUnderneathDelay = 0.1f;

    public TopPanelUI panelUI;

    private int currentEntryIndex = 0;
    private bool isFlipping = false;

    private void Start()
    {
        UpdateAllPageText();
        UpdateUIText();
    }

    private void Update()
    {
        UpdateUIText();
        if (panelUI != null && !panelUI.isOpen) return;
        if (Keyboard.current == null || isFlipping) return;

        if (Keyboard.current[nextPageKey].wasPressedThisFrame)
        {
            NextPage();
        }
        else if (Keyboard.current[prevPageKey].wasPressedThisFrame)
        {
            PreviousPage();
        }
    }

    public void UpdateAllPageText()
    {
        if (diaryEntries == null || diaryEntries.Count == 0) return;

        // Set static resting pages
        SetText(leftPageCurrentText, currentEntryIndex);
        SetText(rightPageCurrentText, currentEntryIndex + 1);

        // Clear sliding meshes when idle to avoid overlapping duplicate text
        ClearSlidingText();
    }

    private void ClearSlidingText()
    {
        SetText(leftPageCurrentTextSlide, -1);
        SetText(rightPageCurrentTextSlide, -1);
        SetText(leftPageNextTextSlide, -1);
        SetText(rightPageNextTextSlide, -1);
    }

    private void SetText(TextMeshPro textComponent, int index)
    {
        if (textComponent == null) return;

        if (index >= 0 && index < diaryEntries.Count && diaryEntries[index] != null)
        {
            textComponent.text = diaryEntries[index].GetFormattedText();
        }
        else
        {
            textComponent.text = "";
        }
    }

    public void NextPage()
    {
        if (currentEntryIndex + 2 < diaryEntries.Count && !isFlipping)
        {
            StartCoroutine(FlipNextPageRoutine());
        }
    }

    public void PreviousPage()
    {
        if (currentEntryIndex - 2 >= 0 && !isFlipping)
        {
            StartCoroutine(FlipPreviousPageRoutine());
        }
    }

    private IEnumerator FlipNextPageRoutine()
    {
        isFlipping = true;

        // Populate sliding text meshes ONLY for this forward flip
        SetText(rightPageCurrentTextSlide, currentEntryIndex + 1); // Swinging front side
        SetText(rightPageNextTextSlide, currentEntryIndex + 2);    // Swinging back side

        if (bookAnimatorRight != null)
        {
            bookAnimatorRight.Play("RightPageSlide", 0, 0f);
        }

        // 1. Right page lifts up at 0.1s -> Load Page 4 on the RIGHT side under the lift
        yield return new WaitForSeconds(revealUnderneathDelay);

        currentEntryIndex += 2;
        SetText(rightPageCurrentText, currentEntryIndex + 1); // Page 4 loaded on the Right

        // 2. Wait until page finishes landing on the left (1.0s total)
        float remainingTime = animationDuration - revealUnderneathDelay;
        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(remainingTime);
        }

        // 3. Page lands -> Load Page 3 on the LEFT side
        SetText(leftPageCurrentText, currentEntryIndex); // Page 3 loaded on the Left

        // Reset Animator and clear sliding overlay text
        if (bookAnimatorRight != null)
        {
            bookAnimatorRight.Rebind();
            bookAnimatorRight.Update(0f);
        }

        UpdateAllPageText();
        UpdateUIText();

        isFlipping = false;
    }

    private IEnumerator FlipPreviousPageRoutine()
    {
        isFlipping = true;

        // Populate sliding text meshes ONLY for this backward flip
        SetText(leftPageCurrentTextSlide, currentEntryIndex);     // Swinging front side
        SetText(leftPageNextTextSlide, currentEntryIndex - 1);    // Swinging back side

        if (bookAnimatorLeft != null)
        {
            bookAnimatorLeft.Play("LeftPageSlide", 0, 0f);
        }

        // 1. Left page lifts up at 0.1s -> Load Page 1 on the LEFT side under the lift
        yield return new WaitForSeconds(revealUnderneathDelay);

        currentEntryIndex -= 2;
        SetText(leftPageCurrentText, currentEntryIndex); // Page 1 loaded on the Left

        // 2. Wait until page finishes landing on the right (1.0s total)
        float remainingTime = animationDuration - revealUnderneathDelay;
        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(remainingTime);
        }

        // 3. Page lands -> Load Page 2 on the RIGHT side
        SetText(rightPageCurrentText, currentEntryIndex + 1); // Page 2 loaded on the Right

        // Reset Animator and clear sliding overlay text
        if (bookAnimatorLeft != null)
        {
            bookAnimatorLeft.Rebind();
            bookAnimatorLeft.Update(0f);
        }

        UpdateAllPageText();
        UpdateUIText();

        isFlipping = false;
    }

    private void UpdateUIText()
    {
        if (prevPageText != null)
        {
            prevPageText.text = (currentEntryIndex - 2 >= 0 && panelUI.isOpen) ? "' " + prevPageKey + " ' - Prev Page" : "";
        }

        if (nextPageText != null)
        {
            nextPageText.text = (currentEntryIndex + 2 < diaryEntries.Count && panelUI.isOpen) ? "' " + nextPageKey + " ' - Next Page" : "";
        }
    }
}