using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [System.Serializable]
    public struct CartItem
    {
        public ShopItemSO item;
        public int quantity;
    }

    [Header("Data & Prefabs")]
    [SerializeField] private List<ShopItemSO> availableItems;
    [SerializeField] private GameObject shopItemPrefab;
    [SerializeField] private Transform itemContainer;

    [Header("UI Elements")]
    [SerializeField] private TMP_Text totalPriceText;
    [SerializeField] private TMP_Text playerMoneyText;
    [SerializeField] private Button checkoutButton;

    [Header("Economy & Spawning")]
    [SerializeField] private int playerMoney = 10000;
    [SerializeField] private Transform itemSpawnPoint;

    private List<ShopItemUI> activeUIItems = new List<ShopItemUI>();

    private void Start()
    {
        PopulateShop();
        if (checkoutButton != null) checkoutButton.onClick.AddListener(BuyAllSelectedItems);
        UpdateMoneyUI();
    }

    public void PopulateShop()
    {
        foreach (Transform child in itemContainer)
        {
            Destroy(child.gameObject);
        }
        activeUIItems.Clear();

        foreach (var item in availableItems)
        {
            GameObject newItemObj = Instantiate(shopItemPrefab, itemContainer);
            ShopItemUI itemUI = newItemObj.GetComponent<ShopItemUI>();

            if (itemUI != null)
            {
                itemUI.Setup(item, RecalculateTotal);
                activeUIItems.Add(itemUI);
            }
        }

        RecalculateTotal();
    }

    private void RecalculateTotal()
    {
        int totalCost = GetTotalCost();
        if (totalPriceText != null)
        {
            totalPriceText.text = $"Total: ${totalCost}";
        }
    }

    private int GetTotalCost()
    {
        int total = 0;
        foreach (var uiItem in activeUIItems)
        {
            total += uiItem.ItemData.price * uiItem.Quantity;
        }
        return total;
    }

    public void BuyAllSelectedItems()
    {
        int totalCost = GetTotalCost();

        if (totalCost <= 0)
        {
            Debug.Log("[Shop] No items selected in cart.");
            return;
        }

        if (playerMoney >= totalCost)
        {
            playerMoney -= totalCost;
            UpdateMoneyUI();

            List<CartItem> purchasedOrder = new List<CartItem>();

            foreach (var uiItem in activeUIItems)
            {
                if (uiItem.Quantity > 0)
                {
                    purchasedOrder.Add(new CartItem { item = uiItem.ItemData, quantity = uiItem.Quantity });
                    
                    Debug.Log($"[Shop] Purchased: {uiItem.Quantity}x {uiItem.ItemData.itemName} (${uiItem.ItemData.price * uiItem.Quantity})");
                    
                    uiItem.ResetQuantity();
                }
            }

            RecalculateTotal();
            Debug.Log($"[Shop] Order Complete! Total spent: ${totalCost}");

            SpawnPurchasedItems(purchasedOrder);
        }
        else
        {
            Debug.LogWarning("[Shop] Purchase Failed: Insufficient funds!");
        }
    }

    public void SpawnPurchasedItems(List<CartItem> order)
    {
        if (itemSpawnPoint == null)
        {
            Debug.LogWarning("[Shop] Spawn point is not assigned!");
            return;
        }

        int spawnOffsetIndex = 0;

        foreach (var cartEntry in order)
        {
            if (cartEntry.item.prefabToSpawn == null) continue;

            for (int i = 0; i < cartEntry.quantity; i++)
            {
                Vector3 spawnOffset = new Vector3(spawnOffsetIndex * 1.2f, 0, 0);
                Instantiate(cartEntry.item.prefabToSpawn, itemSpawnPoint.position + spawnOffset, itemSpawnPoint.rotation);
                
                spawnOffsetIndex++;
            }
        }

        Debug.Log("[Delivery] All purchased items spawned successfully into the world.");
    }

    private void UpdateMoneyUI()
    {
        if (playerMoneyText != null)
        {
            playerMoneyText.text = $"Balance: ${playerMoney}";
        }
    }
}