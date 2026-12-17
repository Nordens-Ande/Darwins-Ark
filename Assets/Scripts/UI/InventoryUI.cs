using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private Transform seedGridParent;
    [SerializeField] private GameObject seedDropdownPrefab;
    [SerializeField] private UICloudSpawner inventoryCloudSpawner;

    private Inventory inventory;


    private bool needsRefresh = false;

    private void Start()
    {
        if (InventoryManager.Instance == null ||
            InventoryManager.Instance.playerInventory == null)
                return;
        
        inventory = InventoryManager.Instance.playerInventory;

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

        ClearGrid();

        List<Seed> uniqueSeeds = GetUniqueSeedsFromInventory();


        foreach (Seed seed in uniqueSeeds)
        {
            CreateSeedDropDown(seed);
        }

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
