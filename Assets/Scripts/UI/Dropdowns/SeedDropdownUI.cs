using UnityEngine;
using UnityEngine.UI;

public class SeedDropdownUI : MonoBehaviour
{
    [Header("Main Seed Icon")]
    [SerializeField] private Image seedIcon;

    private InventoryManager inventoryManager;

    [Header("Dropdown")]
    [SerializeField] private GameObject dropdownContent;
    [SerializeField] private Transform dropdownParent;
    [SerializeField] private GameObject seedEntryPrefab;

    private Seed currentSeed;
    private Inventory inventory;

    private bool isOpen;

    public void Setup(
        Seed seed,
        Inventory inventoryReference)
    {
        currentSeed = seed;
        inventory = inventoryReference;

        seedIcon.sprite = seed.Icon;

        isOpen = false;
        dropdownContent.SetActive(false);
    }

    private void ToggleDropdown()
    {
        isOpen = !isOpen;

        if (isOpen)
        {
            RebuildDropdown();
        }

        dropdownContent.SetActive(isOpen);
    }

    private void RebuildDropdown()
    {
        ClearDropDown();

        foreach (InventorySlot slot in inventory.Slots)
        {
            if (slot.IsEmpty)
                continue;

            if (slot.seed != currentSeed)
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
