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
    public TextMeshPro leftPageCurrentText;
    public TextMeshPro rightPageCurrentText;

    [Header("PageSlide Text")]
    public TextMeshPro leftPageCurrentTextSlide;
    public TextMeshPro rightPageCurrentTextSlide;
    public TextMeshPro leftPageNextTextSlide;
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

        SetText(leftPageCurrentText, currentEntryIndex);
        SetText(rightPageCurrentText, currentEntryIndex + 1);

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

        SetText(rightPageCurrentTextSlide, currentEntryIndex + 1);
        SetText(rightPageNextTextSlide, currentEntryIndex + 2);

        if (bookAnimatorRight != null)
        {
            bookAnimatorRight.Play("RightPageSlide", 0, 0f);
        }

        yield return new WaitForSeconds(revealUnderneathDelay);

        currentEntryIndex += 2;
        SetText(rightPageCurrentText, currentEntryIndex + 1);

        float remainingTime = animationDuration - revealUnderneathDelay;
        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(remainingTime);
        }

        SetText(leftPageCurrentText, currentEntryIndex);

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

        SetText(leftPageCurrentTextSlide, currentEntryIndex);
        SetText(leftPageNextTextSlide, currentEntryIndex - 1);

        if (bookAnimatorLeft != null)
        {
            bookAnimatorLeft.Play("LeftPageSlide", 0, 0f);
        }

        yield return new WaitForSeconds(revealUnderneathDelay);

        currentEntryIndex -= 2;
        SetText(leftPageCurrentText, currentEntryIndex);

        float remainingTime = animationDuration - revealUnderneathDelay;
        if (remainingTime > 0f)
        {
            yield return new WaitForSeconds(remainingTime);
        }

        SetText(rightPageCurrentText, currentEntryIndex + 1);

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