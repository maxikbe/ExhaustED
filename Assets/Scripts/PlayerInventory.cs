using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class PlayerInventory : MonoBehaviour
{
    [Header("Hold Transform")]
    public Transform holdParent;

    [Header("Inventory UI")]
    [SerializeField] private Image[] slotUIBoxes = new Image[3];
    [SerializeField] private TextMeshProUGUI[] slotItemTexts = new TextMeshProUGUI[3];
    [SerializeField] private Sprite activeSlotSprite;
    [SerializeField] private Sprite defaultSlotSprite;

    private int currentSlot = 0;
    private readonly GameObject[] slots = new GameObject[3];
    private readonly Rigidbody[] slotRbs = new Rigidbody[3];
    private readonly Collider[][] slotColliders = new Collider[3][];

    public int CurrentSlot => currentSlot;

    private void Start()
    {
        UpdateUI();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.digit1Key.wasPressedThisFrame) SelectSlot(0);
        if (keyboard.digit2Key.wasPressedThisFrame) SelectSlot(1);
        if (keyboard.digit3Key.wasPressedThisFrame) SelectSlot(2);
    }
    public bool HasKey(string KEY_TAG)
    {
        if (slots[currentSlot] != null && slots[currentSlot].CompareTag(KEY_TAG))
        {
            return true;
        }
        return false;
    }

    public void UseKey()
    {
        Destroy(slots[currentSlot]);
        slots[currentSlot] = null;
        slotRbs[currentSlot] = null;
        slotColliders[currentSlot] = null;
        UpdateUI();
    }

    public bool HasItemInCurrentSlot()
    {
        return slots[currentSlot] != null;
    }

    public GameObject GetCurrentItem()
    {
        return slots[currentSlot];
    }

    public Rigidbody GetCurrentRigidbody()
    {
        return slotRbs[currentSlot];
    }

    public bool IsItemStored(GameObject obj)
    {
        for (int i = 0; i < 3; i++)
        {
            if (slots[i] == obj) return true;
        }
        return false;
    }

    public bool StoreInCurrentSlot(GameObject obj, Rigidbody rb, Collider[] colliders)
    {
        if (slots[currentSlot] != null) return false;

        slots[currentSlot] = obj;
        slotRbs[currentSlot] = rb;
        slotColliders[currentSlot] = colliders;

        UpdateUI();
        return true;
    }

    public bool RemoveCurrentItem(out GameObject obj, out Rigidbody rb, out Collider[] colliders)
    {
        obj = slots[currentSlot];
        rb = slotRbs[currentSlot];
        colliders = slotColliders[currentSlot];

        if (obj == null) return false;

        slots[currentSlot] = null;
        slotRbs[currentSlot] = null;
        slotColliders[currentSlot] = null;

        UpdateUI();
        return true;
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= 3) return;

        if (slots[currentSlot] != null)
        {
            slots[currentSlot].SetActive(false);
        }

        currentSlot = index;

        if (slots[currentSlot] != null)
        {
            slots[currentSlot].transform.position = holdParent.position;
            slots[currentSlot].SetActive(true);
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        for (int i = 0; i < 3; i++)
        {
            if (slotUIBoxes != null && i < slotUIBoxes.Length && slotUIBoxes[i] != null)
            {
                slotUIBoxes[i].sprite = (i == currentSlot) ? activeSlotSprite : defaultSlotSprite;
            }

            if (slotItemTexts != null && i < slotItemTexts.Length && slotItemTexts[i] != null)
            {
                slotItemTexts[i].text = (slots[i] != null) ? slots[i].name : "[Empty]";
            }
        }
    }
}