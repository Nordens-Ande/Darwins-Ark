using UnityEngine;


/// <summary>
/// this script is what each slot in the inventory has
/// </summary>


[System.Serializable]
public class InventorySlot
{
    [Header("Seed Data")]
    public Seed seed;

    public SO_PlantMutations mutation;

    [Header("Amount")]
    public int count;

    public InventorySlot(
        Seed seed,
        int count,
        SO_PlantMutations mutation = null)
    {
        this.seed = seed;
        this.count = count;
        this.mutation = mutation;
    }

    public bool IsEmpty
    {
        get
        {
            return seed == null || count <= 0;
        }
    }

    public bool IsMutated
    {
        get
        {
            return mutation != null;
        }
    }
    public string DisplayName
    {
        get
        {
            if (seed == null)
            {
                return "Empty";
            }

            if (mutation == null)
            {
                return "Normal " + seed.SeedName;
            }

            return mutation.MutationName + " " + seed.SeedName;
        }
    }

    public void Clear()
    {
        seed = null;
        mutation = null;
        count = 0;
    }
}