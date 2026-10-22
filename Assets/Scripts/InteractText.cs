using TMPro;
using UnityEngine;

public class InteractText : MonoBehaviour
{

    [SerializeField] private GameObject centerInfo;
    private TextMeshProUGUI centerInfoUI;

    private void Start()
    {
        if (centerInfo != null)
        {
            centerInfoUI = centerInfo.GetComponentInChildren<TextMeshProUGUI>();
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
}