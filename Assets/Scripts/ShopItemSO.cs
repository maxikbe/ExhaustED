using UnityEngine;

[CreateAssetMenu(fileName = "NewShopItem", menuName = "Shop/Item")]
public class ShopItemSO : ScriptableObject
{
    public string itemId;
    public string itemName;
    public int price;
    public Sprite icon;
    public GameObject prefabToSpawn;
}