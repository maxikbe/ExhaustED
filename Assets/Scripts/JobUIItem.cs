using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class JobUIItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI jobNameText;
    [SerializeField] private Button acceptButton;

    private RepairJob assignedJob;
    private Action<RepairJob, JobUIItem> onAcceptedCallback;

    public void Setup(RepairJob job, Action<RepairJob, JobUIItem> onAccepted)
    {
        assignedJob = job;
        onAcceptedCallback = onAccepted;

        if (jobNameText != null)
        {
            jobNameText.text = job.jobName;
        }

        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(HandleAcceptClicked);
        }
    }

    private void HandleAcceptClicked()
    {
        onAcceptedCallback?.Invoke(assignedJob, this);
    }
}