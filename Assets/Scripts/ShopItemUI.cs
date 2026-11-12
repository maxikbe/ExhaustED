using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ShopItemUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minusButton;

    private ShopItemSO itemData;
    private int currentQuantity = 0;
    private Action onQuantityChanged;

    public ShopItemSO ItemData => itemData;
    public int Quantity => currentQuantity;

    public void Setup(ShopItemSO data, Action quantityChangedCallback)
    {
        itemData = data;
        onQuantityChanged = quantityChangedCallback;
        currentQuantity = 0;

        if (nameText != null) nameText.text = data.itemName;
        if (priceText != null) priceText.text = $"${data.price}";
        if (iconImage != null && data.icon != null) iconImage.sprite = data.icon;
        
        UpdateUI();

        plusButton.onClick.RemoveAllListeners();
        plusButton.onClick.AddListener(IncreaseQuantity);

        minusButton.onClick.RemoveAllListeners();
        minusButton.onClick.AddListener(DecreaseQuantity);
    }

    private void IncreaseQuantity()
    {
        currentQuantity++;
        UpdateUI();
        onQuantityChanged?.Invoke();
    }

    private void DecreaseQuantity()
    {
        if (currentQuantity > 0)
        {
            currentQuantity--;
            UpdateUI();
            onQuantityChanged?.Invoke();
        }
    }

    private void UpdateUI()
    {
        if (quantityText != null) quantityText.text = currentQuantity.ToString();
    }

    public void ResetQuantity()
    {
        currentQuantity = 0;
        UpdateUI();
    }
}