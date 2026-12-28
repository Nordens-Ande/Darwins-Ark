using Assets.Scripts.Environment;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MutationManager : SingletonManager<MutationManager>
{
    //public static MutationManager Instance = null;
    [Header("Animal mutations")]
    private Dictionary<BiomeType, List<SO_AnimalMutation>> mutationAnimalDictonary = new Dictionary<BiomeType, List<SO_AnimalMutation>>();
    [SerializeField] private List<SO_AnimalMutation> normalAnimalMutation = new List<SO_AnimalMutation>();
    [SerializeField] private List<SO_AnimalMutation> infectedAnimalMutation = new List<SO_AnimalMutation>();
    [SerializeField] private List<SO_AnimalMutation> fireAnimalMutation = new List<SO_AnimalMutation>();
    [SerializeField] private List<SO_AnimalMutation> iceAnimalMutation = new List<SO_AnimalMutation>();
    [SerializeField] private List<SO_AnimalMutation> autumnAnimalMutation = new List<SO_AnimalMutation>();
    private List<SO_AnimalMutation> currentMutationList = new List<SO_AnimalMutation>();
    

    [Header("Plant mutations")]
    private Dictionary<BiomeType, List<SO_PlantMutations>> mutationPlantDictonary = new Dictionary<BiomeType, List<SO_PlantMutations>>();
    [SerializeField] private List<SO_PlantMutations> plantMutationsList = new List<SO_PlantMutations>();
    [SerializeField] private List<SO_PlantMutations> normalPlantMutation = new List<SO_PlantMutations>();
    [SerializeField] private List<SO_PlantMutations> infectedPlantMutation = new List<SO_PlantMutations>();
    [SerializeField] private List<SO_PlantMutations> firePlantMutation = new List<SO_PlantMutations>();
    [SerializeField] private List<SO_PlantMutations> icePlantMutation = new List<SO_PlantMutations>();
    [SerializeField] private List<SO_PlantMutations> autumnPlantMutation = new List<SO_PlantMutations>();
    [SerializeField] private ParticleSystem mutationParticleSystem;
    SeedManager seedManager = SeedManager.Instance;
    BiomeManager bioManger;
    private WaveFunctionCollapse wfc;

    private Vector3 dumpPostion = new Vector3(0,50,0);

    private BiomeType currentBiome = BiomeType.Normal;

    private void Start()
    {
        wfc = new WaveFunctionCollapse();
        bioManger = BiomeManager.Instance;
        mutationAnimalDictonary.Add(BiomeType.Normal, normalAnimalMutation);
        mutationAnimalDictonary.Add(BiomeType.Infected, infectedAnimalMutation);
        mutationAnimalDictonary.Add(BiomeType.fire, fireAnimalMutation);
        mutationAnimalDictonary.Add(BiomeType.Ice, iceAnimalMutation);
        mutationAnimalDictonary.Add(BiomeType.Autumn, autumnAnimalMutation);

        mutationPlantDictonary.Add(BiomeType.Normal, normalPlantMutation);
        mutationPlantDictonary.Add(BiomeType.Infected, infectedPlantMutation);
        mutationPlantDictonary.Add(BiomeType.fire, firePlantMutation);
        mutationPlantDictonary.Add(BiomeType.Ice, icePlantMutation);
        mutationPlantDictonary.Add(BiomeType.Autumn, autumnPlantMutation);
        bioManger.OnBiomeChange += ChangeCurrentBiome;
    }

    //public List<SO_AnimalMutation> MutationList 
    //{
    //    get => mutationsList;
    //    set => mutationsList = value;
    //}

    List<SO_AnimalMutation> GetBiomeMutationList(BiomeType biomType) 
    {
        if (mutationAnimalDictonary.ContainsKey(biomType)) 
        {
            return mutationAnimalDictonary[biomType];
        }
        else 
        {
            Debug.LogWarning("MutationManger: GetBiomeMutationList: Dosent contain biomemutation list for current biome");
            return normalAnimalMutation;
        }
    }

    SO_AnimalMutation RandomMutation() 
    {
        List<SO_AnimalMutation> mutationsList = GetBiomeMutationList(currentBiome);
        SO_AnimalMutation mutation = mutationsList[Random.Range(0, mutationsList.Count)];
        currentMutationList = mutationsList;
        return mutation;
    }
    public void MutateAnimal_SetMutation(AnimalAI thisAnimal, SO_AnimalMutation thisMutation)
    {
        if (thisAnimal.IsMutated) { return; }
        if (currentMutationList.Count != 0)
        {
            SO_AnimalMutation mutation = thisMutation;
            Renderer animalRenderer = thisAnimal.AnimalObj.GetComponent<Renderer>();
            if (animalRenderer != null)
            {
                //animalRenderer.material.color = mutation.MaterialColor;

                thisAnimal.Skin = wfc.DebugWFC(animalRenderer.material.color, mutation.MaterialColor, thisAnimal.AnimalObj); //Applies wfc
            }
            thisAnimal.DMG += mutation.Damage;
            thisAnimal.Health += mutation.Health;
            thisAnimal.WalkSpeed += mutation.WalkSpeed;
            thisAnimal.RunSpeed += mutation.RunSpeed;
            thisAnimal.transform.localScale = new Vector3
            (
                 thisAnimal.transform.localScale.x + mutation.Localsize,
                 thisAnimal.transform.localScale.y + mutation.Localsize,
                 thisAnimal.transform.localScale.z + mutation.Localsize
            );

            thisAnimal.ElementType = currentBiome;
            thisAnimal.NewInitialValue(thisAnimal.WalkSpeed, thisAnimal.RunSpeed, thisAnimal.DMG, thisAnimal.Health, thisAnimal.HungerDeteration, 
                thisAnimal.MutationRatefloat, thisAnimal.Hunger, thisAnimal.BossThreat, thisAnimal.GetHappiness(), thisAnimal.MatingSeason, thisAnimal.Tired);

            //thisAnimal.HasMutated = true;
        }

        //Visual indicator that mutation happend
        if (mutationParticleSystem != null) 
        {
            Vector3 spawnPoint = new Vector3(thisAnimal.transform.position.x, thisAnimal.transform.position.y + thisAnimal.transform.localPosition.y, thisAnimal.transform.position.z);
            ParticleSystem obj = Instantiate(mutationParticleSystem, thisAnimal.transform.position, Quaternion.identity);
            obj.Play();
            StartCoroutine(DestroyParticleSystem(obj));

        }
    }

    //Mutates the seed and adds it to inventory
    public void MutatePlant_Random(Seed seed) 
    {
        if (seed == null)
            return;

        // Clone the original seed so name/icon/etc are preserved
        Seed mutatedSeed = Instantiate(seed);

        Plant mutatedPlant = AssignNewPlantMutation(mutatedSeed, seed.plantPrefab);

        if (mutatedPlant == null)
            return;

        mutatedSeed.IsMutated = true;

        int amount = Random.Range(1, 3);

        mutatedSeed.AddToInventory(amount);

        //Seed mutatedSeed = Instantiate(seed);
        //Seed mutatedSeed = ScriptableObject.CreateInstance<Seed>();

        //Plant mutatedPlant = AssignNewPlantMutation(mutatedSeed, seed.plantPrefab);

        //if (mutatedSeed == null) 
        //{
        //    Debug.Log("Problem with mutatePlant_Random");
        //    seed.AddToInventory(Random.Range(0, 3));
        //}
        //else 
        //{
        //    mutatedSeed.IsMutated = true;
        //    mutatedSeed.AddToInventory(Random.Range(0, 3));
        //}
    }

    //Mutates the scriptableobject so the inventory will show relevant data
    Seed AssignNewSeedMutation(Seed seed, Plant plant) 
    {
        //Seed newSeed = new Seed();
        seed.plantPrefab = plant;
        return seed;

        //Need values to be get and set for me to be able to change them here, rework the seed scriptable object
    }

    //Mutates the plant prefab so the visual effects and logic will be visualised
    Plant AssignNewPlantMutation(Seed s, Plant plant) 
    {
        Plant newplant = Instantiate(plant, dumpPostion, Quaternion.identity);
        //Renderer renderer = newplant.GetComponent<Renderer>();

        GameObject seed = Instantiate(plant.SeedPrefab, dumpPostion, Quaternion.identity);
        GameObject sprout = Instantiate(plant.SproutPrefab, dumpPostion, Quaternion.identity);
        GameObject growthling = Instantiate(plant.GrowthlingPrefab, dumpPostion, Quaternion.identity);
        GameObject grown = Instantiate(plant.GrownPrefab, dumpPostion, Quaternion.identity);

        SO_PlantMutations choosenMutation = RandomPlantMutation();
       

        newplant.SeedPrefab = seed;
        newplant.SproutPrefab = sprout;
        newplant.GrowthlingPrefab = growthling;
        newplant.GrownPrefab = grown;

        Renderer rendSeed = newplant.SeedPrefab.GetComponent<Renderer>();
        Renderer rendSproout = newplant.SeedPrefab.GetComponent<Renderer>();
        Renderer rendGrowthling = newplant.GrowthlingPrefab.GetComponent<Renderer>();
        Renderer rendGrowth = newplant.GrownPrefab.GetComponent<Renderer>();

        if (newplant == null)
        {
            Debug.Log("plant not there");
            return plant;
        }

        if(rendSeed == null || rendSproout == null|| rendGrowthling == null|| rendGrowth == null) 
        {
            Debug.Log("Renderers are null");
            return plant;
        }
        //TODO i also need the different prefab stages to be able to change its color and visuals. They need to be gettable

        newplant.GrowthSpeed += choosenMutation.GrowthSpeed;
        newplant.PlantSmellRadiusValue += choosenMutation.PlantSmellRadiusValue;
        rendSproout.material.color = choosenMutation.Color;
        rendGrowthling.material.color = choosenMutation.Color;
        //rendGrowth.material.color = choosenMutation.Color;
        wfc.DebugWFC(rendGrowth.material.color, choosenMutation.Color, newplant.GrownPrefab);

        newplant.Health += choosenMutation.Health;
        newplant.IsCloseToWaterRange = choosenMutation.IsCloseToWaterRange;
        newplant.IsFarFromWaterRange = choosenMutation.IsFarFromWaterRange;
        newplant.EffectType = currentBiome;
        newplant.NewInitialValues(newplant.Health, newplant.IsCloseToWaterRange, newplant.IsFarFromWaterRange, newplant.GrowthSpeed, newplant.PlantSmellRadiusValue);

        Debug.Log("Sucsesfull seed mutation");

        AssignNewSeedMutation(s, newplant);
        //List<SO_PlantMutations> pMutate = new List<SO_PlantMutations> { choosenMutation };
        
        s.Mutations.Add(choosenMutation);

        return newplant;
    }

    SO_PlantMutations RandomPlantMutation() 
    {
        List<SO_PlantMutations> mutationsList = new List<SO_PlantMutations>();  
        if (mutationPlantDictonary.ContainsKey(currentBiome)) 
        { 
            mutationsList = mutationPlantDictonary[currentBiome];
            if(mutationsList.Count > 0) 
            {
                SO_PlantMutations plant = mutationsList[Random.Range(0, mutationsList.Count)];
                return plant;
            }
            else 
            {
                Debug.LogWarning("MutationManager: RandomPlantMutation: The currentbiomelist dosent have mutations");
                return plantMutationsList[0];
            }
        }
        else 
        {
            Debug.LogWarning("MutationManager: RandomPlantMutation: The current biome dosent have a mutationlist");
            return plantMutationsList[0];
        }

    }

    IEnumerator DestroyParticleSystem(ParticleSystem particle) 
    { 
        while(particle.isPlaying || particle.IsAlive()) 
        { 
            yield return new WaitForSeconds(particle.totalTime);
        }
        Destroy(particle.gameObject);
    }

    public void MutateAnimal_RandomMutation(AnimalAI thisAnimal) 
    {
        SO_AnimalMutation mutation = RandomMutation();
        MutateAnimal_SetMutation(thisAnimal, mutation);
    }

    public void ChangeCurrentBiome(BiomeType biomeType) 
    {
        Debug.LogWarning("Biome has changed to: " + biomeType.ToString());
        currentBiome = biomeType;
    }

    public void OffspringMutation(Texture2D father, Texture2D mother, GameObject obj) 
    {
        wfc.DebugWFCCustomTextures(father, mother, obj);
    }
    public Texture2D OffspingCreateSingleTexture(Color color) 
    {
        return wfc.CreateSingleTexture(color);
    }
}

