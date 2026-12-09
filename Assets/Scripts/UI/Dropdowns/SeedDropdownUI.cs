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

    private Seed currentSeed;
    private Inventory inventory;

    private bool isOpen;

    public void Setup(
        Seed seed,
        Inventory inventoryReference)
    {
        currentSeed = seed;
        inventory = inventoryReference;

        Debug.Log(
        $"Header seed: {seed.SeedName} | Icon: " +
        (seed.Icon != null ? seed.Icon.name : "NULL")
        );

        seedIcon.sprite = seed.Icon;

        dropdownContent.SetActive(false);

        headerButton.onClick.RemoveAllListeners();
        headerButton.onClick.AddListener(ToggleDropdown);
    }

    public void ToggleDropdown()
    {
        isOpen = !isOpen;

        if (isOpen)
        {
            RebuildDropdown();
        }
        if (dropdownContent != null)
        {
            dropdownContent.SetActive(isOpen);
        }
        
    }

    private void RebuildDropdown()
    {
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

    private void ClearDropDown()
    {
        foreach (Transform child in dropdownParent)
        {
            Destroy(child.gameObject);
        }
    }
}
