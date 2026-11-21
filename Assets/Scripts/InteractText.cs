using TMPro;
using UnityEngine;

public class InteractText : MonoBehaviour
{

    [SerializeField] private GameObject centerInfo;
    [SerializeField] private GameObject pop;
    private TextMeshProUGUI centerInfoUI;
    private TextMeshProUGUI popUI;

    private void Start()
    {
        if (centerInfo != null)
        {
            centerInfoUI = centerInfo.GetComponentInChildren<TextMeshProUGUI>();
            popUI = pop.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    public void ShowInteractText(string text)
    {
        if (centerInfoUI != null)
        {
            centerInfo.SetActive(true);
            centerInfoUI.text = text;
        }
    }

    public void HideInteractText()
    {
        if (centerInfoUI != null)
        {
            centerInfo.SetActive(false);
        }
    }

    public void PopUpText(string text, float duration)
    {
        if (popUI != null)
        {
            pop.SetActive(true);
            popUI.text = text;
            Invoke(nameof(HidePopUpText), duration);
        }
    }

    public void HidePopUpText()
    {
        if (popUI != null)
        {
            pop.SetActive(false);
        }
    }
}