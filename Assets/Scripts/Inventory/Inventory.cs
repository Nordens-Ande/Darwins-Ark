using JetBrains.Annotations;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// this script is what the inventory actually is, it' populated with inventory slots
/// </summary>


public class Inventory : MonoBehaviour
{
    [SerializeField, ReadOnly] int maxSlots = 16;
    [SerializeField, ReadOnly] List<InventorySlot> slots = new List<InventorySlot>();

    public event System.Action OnInventoryChanged;
    public event System.Action<InventorySlot[]> OnInventoryAdded;
    public event System.Action<InventorySlot[]> OnInventoryRemoved;

    // getters and setters
    public List<InventorySlot> Slots => slots;
    public int MaxSlots => maxSlots;


    private void Awake()
    {
        // we init the inventory
        if (slots.Count != maxSlots)
        {
            slots.Clear();
            for (int i = 0; i < maxSlots; i++)
            {
                slots.Add(new InventorySlot(null, 0));
            }
        }
    }

    // true if the full amount we wanted to add could be added, else false
    public bool AddSeed(Seed seedToAdd, int amount = 1, SO_PlantMutations mutation = null)
    {
        //// we try to add the seed to an existing slot that has the same seed
        //foreach (var slot in slots)
        //{
        //    if (!slot.IsEmpty && slot.seed == seedToAdd && slot.mutation == mutation)
        //    {
        //        int spaceLeftInStack = seedToAdd.MaxStackSize - slot.count;
        //        if (spaceLeftInStack > 0)
        //        {
        //            int amountToAdd = Mathf.Min(spaceLeftInStack, amount);
        //            slot.count += amountToAdd;
        //            amount -= amountToAdd;

        //            //if (seedToAdd.IsMutated) 
        //            //{
        //            //    slot.mutation = seedToAdd.Mutations[0];
        //            //}

        //            if (amount <= 0)
        //            {
        //                Debug.Log($"Successfully added seed to inventory");

        //                OnInventoryChanged?.Invoke();

        //                return true;
        //            }
        //        }
        //    }
        //}

        // if there is seeds left or there was no matching seed already there
        foreach (InventorySlot slot in slots)
        {
            if (!slot.IsEmpty && slot.seed == seedToAdd && slot.mutation == mutation)
            {
                int spaceLeftInStack = seedToAdd.MaxStackSize - slot.count;

                if (spaceLeftInStack <= 0)
                {
                    continue;
                }

                int amountToAdd = Mathf.Min(spaceLeftInStack, amount);

                slot.count += amountToAdd;
                amount -= amountToAdd;

                if (amount <= 0)
                {
                    Debug.Log($"Successfully added seed to inventory");

                    OnInventoryChanged?.Invoke();

                    return true;              
                }
            }
        }

        // No matching stack, or exsiting stack was full
        foreach(InventorySlot slot in slots)
        {
            if (!slot.IsEmpty)
            {
                continue;
            }

            int amountToAdd = Mathf.Min(seedToAdd.MaxStackSize, amount);

            slot.seed = seedToAdd;
            slot.mutation = mutation;
            slot.count = amountToAdd;

            amount -= amountToAdd;
        }

        if(amount <= 0)
        {
            OnInventoryChanged?.Invoke();

            return true;
        }

        // if the inventory is full
        Debug.LogWarning($"Could not added seed to inventory");
        OnInventoryChanged?.Invoke();

        return false;

    }


    // returns true if we were able to remove the seed, otherwise false
    public bool RemoveSeedFromSlot(int slotIndex, int amount = 1)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count)
        {
            Debug.Log("You tried to remove a seed from a slotindex that doesn't exsit");
            return false;
        }

        InventorySlot slot = slots[slotIndex];
        if (slot.IsEmpty || slot.count < amount)
        {
            Debug.Log("You tried to remove a seed from an empty slot, or more seeds than that slot had");
            return false;
        }

        slot.count -= amount;
        if (slot.count <= 0)
        {
            slot.Clear();
        }

        OnInventoryChanged?.Invoke();

        return true;
    }







}
