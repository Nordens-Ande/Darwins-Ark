using Assets.Scripts.Environment;
using System.Collections;
using UnityEngine;

public class Poop : MonoBehaviour
{
    Seed seed;
    private bool shouldMutate;
    MutationManager mutationManager = MutationManager.Instance;
    private Seed eatenSeed;

    public bool ShouldMutate 
    { 
        get => shouldMutate; 
        set => shouldMutate = value;
    }

    public Seed EatenSeed
    {
        get => eatenSeed;
        set => eatenSeed = value;
    }

    private void Start()
    {
        PickUpPoop();
    }

    //Adds the seed of the eaten plant to the inventory, or a random seed if the plant had none
    public void PickUpPoop() 
    {
        // If the animal ate a plant, use that seed, otherwise get a random seed
        seed = eatenSeed != null ? eatenSeed : SeedManager.Instance.GetRandomSeed(); 
        if (seed != null) 
        {
            if (shouldMutate) 
            {
                mutationManager.MutatePlant_Random(seed);
            }
            else 
            {
                seed.AddToInventory(Random.Range(2, 6));
            }
        }

        StartCoroutine(PoopDesolve());
    }

    void PlantPoop() 
    {
        if (!CanPlantPoop()) 
        {
            return;
        }

        //Logic for planting the seed here

    }

    bool CanPlantPoop() 
    { 
        if(PlantManager.Instance != null && TileManager.Instance != null) 
        {
            if (TileManager.Instance.GetTile(transform.position).HasPlant) 
            {
                return false;
            }
            else 
            {
                return true;
            }
        }
        else 
        {
            return false;
        }
    }

    IEnumerator PoopDesolve() 
    { 
        yield return new WaitForSeconds(10);
        Destroy(gameObject);
    }
}
