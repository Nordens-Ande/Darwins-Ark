using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private Transform seedGridParent;
    [SerializeField] private GameObject seedDropdownPrefab;
    [SerializeField] private UICloudSpawner inventoryCloudSpawner;

    private Inventory inventory;
    private GeneralVisualSelection visualSelection;

    // what was open and selected before the inventory was rebuilt, so we can restore it after
    private string openSeedName;
    private string selectedHeaderSeedName;
    private InventorySlot selectedSlot;

    private bool needsRefresh = false;

    private void Start()
    {
        if (InventoryManager.Instance == null ||
            InventoryManager.Instance.playerInventory == null)
                return;
        
        inventory = InventoryManager.Instance.playerInventory;
        visualSelection = FindAnyObjectByType<GeneralVisualSelection>();

        inventory.OnInventoryChanged += QueueRefresh;

        RefreshInventory();
    }

    private void OnEnable()
    {
        // OnEbale can run before start, so only refresh if inventory has already been assigned.
        if (inventory != null)
        {
            RefreshInventory();
            needsRefresh = false;
        }

    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= QueueRefresh;
        }
    }

    private void Update()
    {
        if (!needsRefresh)
        {
            return;
        }

        needsRefresh = false;

        RefreshInventory();
    }

    private void QueueRefresh()
    {
        needsRefresh = true;
    }

    private void RefreshInventory()
    {
        if (inventory == null)
            return;

        // the rebuild destroys all seeds in the UI, so remember what the player had open and selected
        RememberOpenAndSelected();

        ClearGrid();

        List<Seed> uniqueSeeds = GetUniqueSeedsFromInventory();


        foreach (Seed seed in uniqueSeeds)
        {
            CreateSeedDropDown(seed);
        }

        RestoreOpenAndSelected();

        Canvas.ForceUpdateCanvases();

        if (seedGridParent is RectTransform rect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        }

        Canvas.ForceUpdateCanvases();

        //if (cloudSpawner != null)
        //{
        //    cloudSpawner.RequestRegenerate();
        //}
        if (inventoryCloudSpawner != null)
        {
            inventoryCloudSpawner.RequestRegenerate();
        }
    }

    private void RememberOpenAndSelected()
    {
        openSeedName = null;
        selectedHeaderSeedName = null;
        selectedSlot = null;

        // which dropdown is open
        foreach (Transform child in seedGridParent)
        {
            SeedDropdownUI dropdown = child.GetComponent<SeedDropdownUI>();

            // dropdowns that are not active are old ones waiting to be destroyed
            if (dropdown != null && child.gameObject.activeSelf && dropdown.IsOpen)
            {
                openSeedName = dropdown.SeedName;
            }
        }

        if (visualSelection == null || visualSelection.SelectedObject == null)
        {
            return;
        }

        // is a seed selected?
        GameObject selected = visualSelection.SelectedObject;
        SeedEntryUI selectedEntry = selected.GetComponentInParent<SeedEntryUI>(true);
        if (selectedEntry != null)
        {
            selectedSlot = selectedEntry.Slot;
            return;
        }

        // or is the button that opens a dropdown selected?
        SeedDropdownUI selectedDropdown = selected.GetComponentInParent<SeedDropdownUI>(true);
        if (selectedDropdown != null)
        {
            selectedHeaderSeedName = selectedDropdown.SeedName;
        }
    }

    private void RestoreOpenAndSelected()
    {
        foreach (Transform child in seedGridParent)
        {
            SeedDropdownUI dropdown = child.GetComponent<SeedDropdownUI>();

            // skip the old dropdowns, they are destroyed at the end of the frame
            if (dropdown == null || !child.gameObject.activeSelf)
            {
                continue;
            }

            // open the same dropdown again
            if (dropdown.SeedName == openSeedName)
            {
                dropdown.ToggleDropdown();
            }

            // select the same dropdown button again
            if (dropdown.SeedName == selectedHeaderSeedName)
            {
                visualSelection.ReplaceSelectedObject(dropdown.HeaderObject);
            }

            // select the same seed again, if there are any left of it
            if (selectedSlot != null && !selectedSlot.IsEmpty)
            {
                SeedEntryUI entry = dropdown.FindEntryForSlot(selectedSlot);
                if (entry != null)
                {
                    visualSelection.ReplaceSelectedObject(entry.gameObject);
                }
            }
        }
    }

    private List<Seed> GetUniqueSeedsFromInventory()
    {
        List<Seed> uniqueSeeds = new List<Seed>();
        HashSet<string> seedNames = new HashSet<string>();

        foreach (InventorySlot slot in inventory.Slots)
        {
            if (slot == null || slot.IsEmpty || slot.seed == null)
                continue;

            string seedName = slot.seed.SeedName;

            if (seedNames.Add(seedName))
            {
                uniqueSeeds.Add(slot.seed);
            }
        }

        return uniqueSeeds;
    }

    private void CreateSeedDropDown(Seed seed)
    {
        GameObject dropdownObject = Instantiate(seedDropdownPrefab, seedGridParent);

        SeedDropdownUI dropdown =
            dropdownObject.GetComponent<SeedDropdownUI>();

        if (dropdown == null)
        {
            Destroy(dropdownObject);
            return;
        }

        dropdown.Setup(seed, inventory);
    }

    private void ClearGrid()
    {
        foreach (Transform child in seedGridParent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

}
