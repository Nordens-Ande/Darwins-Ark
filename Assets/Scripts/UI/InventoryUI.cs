using System.Collections.Generic;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private Transform seedGridParent;
    [SerializeField] private GameObject seedDropdownPrefab;

    private Inventory inventory;

    private void Start()
    {
        if (SeedManager.Instance == null)
        {
            Debug.LogError("SeedManager.Instance is null!");
            return;
        }

        if (InventoryManager.Instance == null ||
            InventoryManager.Instance.playerInventory == null)
        {
            Debug.LogError("Player inventory could not be found!");
            return;
        }

        inventory = InventoryManager.Instance.playerInventory;

        CreateSeedGrid();
    }

    private void CreateSeedGrid()
    {
        List<Seed> seeds = SeedManager.Instance.AllSeeds;

        Debug.Log("Creating grid with " + seeds.Count + " seeds.");

        foreach (Seed seed in seeds)
        {
            GameObject dropdownObject =
                Instantiate(
                    seedDropdownPrefab,
                    seedGridParent
                );

            SeedDropdownUI dropdown =
                dropdownObject.GetComponent<SeedDropdownUI>();

            if (dropdown == null)
            {
                Debug.LogError(
                    "SeedDropdownPrefab does not have SeedDropdownUI!"
                );

                continue;
            }

            dropdown.Setup(
                seed,
                inventory
            );

            Debug.Log(
                "Created dropdown for: " +
                seed.SeedName
            );
        }
    }
}
