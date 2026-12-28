using UnityEngine;
using UnityEngine.UI;

public class SeedDropdownUI : MonoBehaviour
{
    [Header("Main Seed Icon")]
    [SerializeField] private Image seedIcon;

    [Header("Dropdown")]
    [SerializeField] private GameObject dropdownContent;
    [SerializeField] private Transform dropdownParent;
    [SerializeField] private GameObject seedEntryPrefab;

    [SerializeField] private Button headerButton;
    [SerializeField] private UICloudSpawner cloudSpawner;

    private static SeedDropdownUI currentlyOpen;

    private Seed currentSeed;
    private Inventory inventory;

    private bool isOpen;

    public bool IsOpen
    {
        get { return isOpen; }
    }

    public string SeedName
    {
        get { return currentSeed.SeedName; }
    }

    public GameObject HeaderObject
    {
        get { return headerButton.gameObject; }
    }

    public void Setup(
        Seed seed,
        Inventory inventoryReference)
    {
        currentSeed = seed;
        inventory = inventoryReference;

        // the cloud spawner is on the inventory panel, so the prefab can't have a reference to it
        if (cloudSpawner == null)
        {
            cloudSpawner = GetComponentInParent<UICloudSpawner>(true);
        }

        seedIcon.sprite = seed.Icon;

        isOpen = false;

        if(dropdownContent != null )
        {
            dropdownContent.SetActive(false);
        }

        headerButton.onClick.RemoveAllListeners();
        headerButton.onClick.AddListener(ToggleDropdown);
    }

    public void ToggleDropdown()
    {
        // Om denna redan är öppen -> stäng den
        if (isOpen)
        {
            CloseDropdown();
            return;
        }

        // Stäng tidigare öppen dropdown
        if (currentlyOpen != null && currentlyOpen != this)
        {
            currentlyOpen.CloseDropdown();
        }

        // Öppna denna
        isOpen = true;
        currentlyOpen = this;

        RebuildDropdown();

        if(dropdownContent != null)
        {
            dropdownContent.SetActive(true);
        }

        Canvas.ForceUpdateCanvases();

        if (dropdownParent is RectTransform rect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }

        Canvas.ForceUpdateCanvases();

        if (cloudSpawner != null)
        {
            cloudSpawner.RequestRegenerate();
        }
    }

    private void CloseDropdown()
    {
        isOpen = false;

        if (dropdownContent != null)
        {
            dropdownContent.SetActive(false);
        }

        if (currentlyOpen == this)
        {
            currentlyOpen = null;
        }
    }

    private void RebuildDropdown()
    {
        Debug.Log("RebuildDropdown running");
        if (inventory == null)
        {
            Debug.LogError($"{name}: Inventory is NULL");
            return;
        }

        if (currentSeed == null)
        {
            Debug.LogError($"{name}: CurrentSeed is NULL");
            return;
        }

        if (dropdownParent == null)
        {
            Debug.LogError($"{name}: DropdownParent is NULL");
            return;
        }

        if (seedEntryPrefab == null)
        {
            Debug.LogError($"{name}: SeedEntryPrefav is NULL");
            return;
        }

        ClearDropDown();

        foreach (InventorySlot slot in inventory.Slots)
        {
            if (slot.IsEmpty)
                continue;

            //Debug.Log(slot.seed.SeedName + " " + currentSeed.SeedName);

            // Only entries belonging to this header seed
            if (slot.seed.SeedName != currentSeed.SeedName)
                continue;

            CreateDropdownEntry(slot);
        }
    }

    private void CreateDropdownEntry(InventorySlot slot)
    {
        GameObject entryObject =
            Instantiate(
                seedEntryPrefab,
                dropdownParent
            );

        SeedEntryUI entry =
          entryObject.GetComponent<SeedEntryUI>();

        if (entry == null)
        {
            Debug.LogError("SeedEntry prefab is missing SeedEntryUI");
            return;
        }

        entry.Setup(slot);
    }

    // returns the entry that shows this inventory slot, or null if there is none
    public SeedEntryUI FindEntryForSlot(InventorySlot slot)
    {
        foreach (Transform child in dropdownParent)
        {
            SeedEntryUI entry = child.GetComponent<SeedEntryUI>();
            if (entry != null && entry.Slot == slot)
            {
                return entry;
            }
        }

        return null;
    }

    private void ClearDropDown()
    {
        foreach (Transform child in dropdownParent)
        {
            // hide it right away, because Destroy waits until the end of the frame
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

}
