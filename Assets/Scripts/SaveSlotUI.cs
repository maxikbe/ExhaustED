using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlotUI : MonoBehaviour
{
    public static event Action<int, bool> OnAnySlotSelected;
    public static event Action<int> OnAnySlotDeleted;

    [Range(1, 3)]
    public int slotIndex = 1;

    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI slotTitleText;
    [SerializeField] private TextMeshProUGUI slotInfoText;
    [SerializeField] private Button actionButton;
    [SerializeField] private TextMeshProUGUI actionButtonText;
    [SerializeField] private Button deleteButton;

    private Action<int, bool> onSlotSelected;
    private Action<int> onSlotDeleted;
    private bool hasSaveData;
    private bool isWired;

    private void Awake()
    {
        AutoResolveUI();
        WireButtons();
    }

    private void OnEnable()
    {
        AutoResolveUI();
        WireButtons();
        Refresh();
    }

    private void AutoResolveUI()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        if (actionButton == null && buttons.Length > 0)
        {
            actionButton = buttons[0];
        }
        if (deleteButton == null && buttons.Length > 1)
        {
            deleteButton = buttons[1];
        }

        if (actionButton != null && actionButtonText == null)
        {
            actionButtonText = actionButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        TextMeshProUGUI[] allTexts = GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < allTexts.Length; i++)
        {
            TextMeshProUGUI t = allTexts[i];
            if (t == actionButtonText) continue;
            if (deleteButton != null && t.transform.IsChildOf(deleteButton.transform)) continue;

            if (slotTitleText == null)
            {
                slotTitleText = t;
            }
            else if (slotInfoText == null && t != slotTitleText)
            {
                slotInfoText = t;
            }
        }
    }

    private void WireButtons()
    {
        if (isWired) return;
        isWired = true;

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(HandleActionClicked);
        }

        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(HandleDeleteClicked);
        }
    }

    public void Initialize(Action<int, bool> selectCallback, Action<int> deleteCallback)
    {
        onSlotSelected = selectCallback;
        onSlotDeleted = deleteCallback;
        AutoResolveUI();
        WireButtons();
        Refresh();
    }

    private void HandleActionClicked()
    {
        Refresh();
        if (onSlotSelected != null)
            onSlotSelected.Invoke(slotIndex, hasSaveData);
        else
            OnAnySlotSelected?.Invoke(slotIndex, hasSaveData);
    }

    private void HandleDeleteClicked()
    {
        if (onSlotDeleted != null)
            onSlotDeleted.Invoke(slotIndex);
        else
            OnAnySlotDeleted?.Invoke(slotIndex);
    }

    public void Refresh()
    {
        SaveData data = SaveSystem.LoadSlotData(slotIndex);
        hasSaveData = data != null;

        if (slotTitleText != null)
        {
            slotTitleText.text = $"SLOT {slotIndex}";
        }

        if (hasSaveData)
        {
            string jobStatus = data.hasActiveJob && data.activeJob != null
                ? data.activeJob.jobName
                : "No Active Order";

            if (slotInfoText != null)
                slotInfoText.text = $"{jobStatus} | Completed: {data.completedOrders}\nSaved: {data.saveTimestamp}";

            if (actionButtonText != null)
                actionButtonText.text = "LOAD";

            if (deleteButton != null)
                deleteButton.gameObject.SetActive(true);
        }
        else
        {
            if (slotInfoText != null)
                slotInfoText.text = "Empty Slot";

            if (actionButtonText != null)
                actionButtonText.text = "NEW GAME";

            if (deleteButton != null)
                deleteButton.gameObject.SetActive(false);
        }
    }
}