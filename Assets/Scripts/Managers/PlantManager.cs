using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts.Environment;
using System.Linq;
using System.Collections;


public class PlantManager : SingletonManager<PlantManager>
{
    //public static PlantManager Instance = null; // we dont need this anymore since we inherit from SingletonManager
    TileManager tileManager;

    [Header("Varibles")]
    [SerializeField] float secondsForPlantToGrow = 10.0f;
    [Header("close to water tiles")]
    [SerializeField] ParticleSystem closeToWaterParticles; 
    [SerializeField, ReadOnly] float WaterModifier = 1.0f;
    [SerializeField] float closeToWaterModiferFastGrowth = 1.25f; 
    [SerializeField] float normalGrowingSpeed = 1.0f;
    [Header("Far from water tiles")]
    [SerializeField] ParticleSystem farFromWaterParticles;
    [SerializeField] float farFromwaterModiferGrowth = 0.4f;
    [Header("rain diety tiles")]
    [SerializeField,ReadOnly] float rainTileModifier = 1.0f;
    [SerializeField] float rainModifierFastGrowth = 1.25f;
    [SerializeField] float rainModifierSlowGrowth = 1.0f;
    [Space]

    [Header("Plant Spawning")]
    [SerializeField] private List<Plant> plantPrefabToSpawn = new List<Plant>(); //this is the plant that will be spawned
    [Space]
    [SerializeField] bool spawnPlantAllTiles = false; //this is used as a button to spawn plants on all tiles
    [SerializeField] float spawnPlantAllTilesChance = 20; //chance of a plant spawning on a tile when spawning on all tiles
    [Space]
    [SerializeField] bool useRandomGrowthSpeed = true;
    [SerializeField] float minGrowthSpeed = 0.5f;
    [SerializeField] float maxGrowthSpeed = 2.0f;
    [Space]
    [SerializeField] bool useRandomPlants = true;
    [Space]
    [SerializeField] bool useRandomPlantRotation = true;
    [SerializeField] float minPlantRotation = 0f;
    [SerializeField] float maxPlantRotation = 360f;
    [Space]
    [SerializeField] bool useRandomPlantScale = true;
    [SerializeField] float minPlantScale = 0.75f;
    [SerializeField] float maxPlantScale = 1.35f;
    [Space]
    [SerializeField] bool useRandomOffsetsFromTile = true;
    [SerializeField] float maxTileOffset = 0.25f;
    [Space]
    [SerializeField] bool massPlantPlantsAsGrown = true;
    private bool massSpawning = false; // this is a varible to know if we're mass spawning plants or not

    [Header("List of all Plants")]
    [SerializeField] private List<Plant> plants = new List<Plant>();

    public List<Plant> Plants => plants;

    BiomeManager biomeManager;


    void Start()
    {
        tileManager = TileManager.Instance;
        biomeManager = BiomeManager.Instance;
        biomeManager.OnBiomeChange += DestroySmallPlants;

        StartCoroutine(SpawnPlantsAfter1Frame());
    }

    IEnumerator SpawnPlantsAfter1Frame()
    {
        yield return new WaitForEndOfFrame(); // we wait one frame
        MassPlantPlants();
    }


    void FixedUpdate()
    {
        //loop all plants
        for (int i = plants.Count - 1; i >= 0; i--)
        {
            // if the plant is null, remove it from the list
            if (plants[i] == null)
            {
                plants.RemoveAt(i);
                continue;
            }

            // check if the tile is wet from diety
            if (plants[i].CurrentTile.IsWetFromRain)
            {
                rainTileModifier = rainModifierFastGrowth;
            }
            else
            {
                rainTileModifier = rainModifierSlowGrowth;
            }

            CloseToWaterCheck(plants[i]);
            FarFromWaterCheck(plants[i]);

            // check if the plant is ready to grow, depnding on
            // growth speed of the indivudual plant
            // time since last growth
            // modifier is it's close to water or not
            // modifier is it's on a tile that is wet from rain or not
            if (plants[i].TimeSinceLastGrowth / (plants[i].GrowthSpeed * WaterModifier * rainTileModifier) >= secondsForPlantToGrow)
            {
                plants[i].GrowPlant();
            }
        }



        // try to spawn plants on all tiles
        if (spawnPlantAllTiles)
        {
            MassPlantPlants();
            spawnPlantAllTiles = false;
        }

    }


    private void CloseToWaterCheck(Plant plant)
    {
        // check if the plant is close to water
        if (IsPlantCloseToWater(plant))
        {
            // if the plant is close to water, we make it grow faster
            WaterModifier = closeToWaterModiferFastGrowth;

            // this is the partile effects for plants if they are close to water
            if (plant.activeParticles)
            {
                ParticleSystem particles = Instantiate(closeToWaterParticles, plant.transform);

                particles.transform.localPosition = Vector3.zero;
                particles.transform.localRotation = Quaternion.identity;

                particles.Play();

                plant.waterParticles = particles;
                plant.activeParticles = true;
            }

        }
        else
        {
            WaterModifier = normalGrowingSpeed;

            // this removes the plant effects if the plants are no longer close to water
            if (plant.activeParticles)
            {
                StopPlantParticles(plant);
            }
        }
    }

    private void FarFromWaterCheck(Plant plant)
    {
        // check if the plant is far away from the water
        if (isPlantFarFromWater(plant))
        {
            // if the plant is far away form the water, we make it grow slower
            WaterModifier = farFromwaterModiferGrowth;

            // this is the partile effects for plants if they are close to water
            if (plant.activeParticles)
            {
                ParticleSystem particles = Instantiate(farFromWaterParticles, plant.transform);

                particles.transform.localPosition = Vector3.zero;
                particles.transform.localRotation = Quaternion.identity;

                particles.Play();

                plant.waterParticles = particles;
                plant.activeParticles = true;
            }

        }
        else
        {
            WaterModifier = normalGrowingSpeed;

            // this removes the plant effects if the plants are no longer far from water
            if (plant.activeParticles)
            {
                StopPlantParticles(plant);
            }
        }
    }



    private void StopPlantParticles(Plant plant)
    {
        if (plant.waterParticles == null)
        {
            plant.activeParticles = false;
            return;
        }

        plant.waterParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmitting
        );

        StartCoroutine(DestroyParticleSystem(plant.waterParticles));
        
        plant.waterParticles = null;
        plant.activeParticles = false;
    }

    private IEnumerator DestroyParticleSystem(ParticleSystem particle)
    {
        if (particle == null)
        {
            yield break;
        }

        particle.Stop(
            true,
            ParticleSystemStopBehavior.StopEmitting
        );

        while (particle.IsAlive(true))
        {
            yield return null;
        }

        Destroy(particle.gameObject);
    }

    public void MassPlantPlants()
    {
        if (tileManager != null && tileManager.chunks != null)
        {

            foreach (Chunk chunk in tileManager.chunks) // we loop through all chunks
            {

                HashSet<Vector2Int> grassTiles = chunk[TileType.Grass];
                if (grassTiles == null || grassTiles.Count() == 0)
                {
                    continue;
                }

                foreach (Vector2Int tilePos in grassTiles) // loop through all tiles in the chunk
                {
                  
                  
                    float randomValue = Random.Range(0f, 100f);
                    if (randomValue <= spawnPlantAllTilesChance)
                    {
                        Plant plant = plantPrefabToSpawn.First();

                        if (useRandomPlants)
                        {
                            plant = plantPrefabToSpawn[Random.Range(0, plantPrefabToSpawn.Count)];
                        }
                       
                        massSpawning = true;
                        float randomGrowthSpeed = 1.0f;
                        if (useRandomGrowthSpeed)
                        {
                            randomGrowthSpeed = Random.Range(minGrowthSpeed, maxGrowthSpeed);
                        }

                        SpawnPlantOnThisTile(plant, chunk.GetTile(tilePos.x, tilePos.y), randomGrowthSpeed);

                        massSpawning = false;
                    }

                }

            }


        }
        else
        {
            Debug.Log("didnt find tilemanager or chunks when trying to spawn plants");
        }
    }



    public Plant SpawnPlantOnThisTile(Plant prefab, Tile tile, float CustomGrowSpeed = 1.0f)
    {
        if (prefab == null || tile == null) return null;

        // if the tile alredy has a plant
        if (tile.HasPlant)
        {
            Debug.LogWarning("You tried to plant a plant on a tile which already has a plant");
            return null;
        }


        // the initial pos of the plant on the tile
        Vector3 spawnPos = tile.Position;


        // if we want to use a random offset for the lant on the tile
        if(useRandomOffsetsFromTile)
        {
            float offsetX = Random.Range(-maxTileOffset, maxTileOffset);
            float offsetZ = Random.Range(-maxTileOffset, maxTileOffset);

            spawnPos.x = spawnPos.x + offsetX;
            spawnPos.z = spawnPos.z + offsetZ;
        }

        // create a new plant on the tile
        Plant newPlant = Instantiate(prefab, spawnPos, Quaternion.identity, transform);

        // if we want to randomize y rotation so the plants dont all look the same
        if (useRandomPlantRotation)
        {
            float randomYAngle = Random.Range(minPlantRotation, maxPlantRotation);
            newPlant.transform.localRotation = Quaternion.Euler(0f, randomYAngle, 0f);
        }
        
        // if we want to random scale all the plants so they aren't all the same0
        if (useRandomPlantScale)
        {
            float randomScale = Random.Range(minPlantScale, maxPlantScale);
            newPlant.transform.localScale = new Vector3(randomScale, randomScale, randomScale);
        }

        if (massPlantPlantsAsGrown && massSpawning)
        {
            newPlant.SetGrowthStage(Plant.GrowthStage.grown);
        }

        //if we want to use a random growth speed for the plant
        if (useRandomGrowthSpeed)
        {
            CustomGrowSpeed = Random.Range(minGrowthSpeed, maxGrowthSpeed);
        }

        // set the growth speed of the plant
        newPlant.GrowthSpeed = CustomGrowSpeed;

        // couple the plant to the tile
        newPlant.OccupyTile(tile);

        // Register in the manager
        RegisterPlant(newPlant);

        return newPlant;
    }


    // this is to plant a new plant while playing
    public void RegisterPlant(Plant newPlant)
    {
        if (!plants.Contains(newPlant))
        {
            plants.Add(newPlant);
        }
    }


    private bool IsPlantCloseToWater(Plant plant)
    {
        if (plant == null || plant.CurrentTile == null || tileManager == null)
            return false;


        // this isn't the best way to do this, but it works for now.
        // if we need to optimize we can look at this later.

        foreach (Chunk chunk in tileManager.chunks)
        {
            // we get all rivertiles to check if the plant is close to water
            HashSet<Vector2Int> riverTiles = chunk[TileType.River];
            // we get all source tiles to check if the plant is close to water
            HashSet<Vector2Int> lakeTiles = chunk[TileType.Lake];

            // we combine the two sets of tiles into one list
            List<Vector2Int> waterTiles = new List<Vector2Int>();
            if (riverTiles != null)
                waterTiles.AddRange(riverTiles);
            if (lakeTiles != null)
                waterTiles.AddRange(lakeTiles);

            if (waterTiles == null || waterTiles.Count == 0)
            {
                continue;
            }

            // we check if the plant is close to any of the water tiles
            foreach (Vector2Int pos in waterTiles)
            {
                Tile thisTile = chunk.GetTile(pos.x, pos.y);

                if (thisTile == null)
                    continue;

                float distanceToWater = Vector3.Distance(plant.CurrentTile.Position, thisTile.Position);
                if (distanceToWater <= plant.IsCloseToWaterRange)
                {
                    return true;
                }
            }

        }

        return false;
    }



    private bool isPlantFarFromWater(Plant plant)
    {
        if (plant == null || plant.CurrentTile == null || tileManager == null)
            return false;

        foreach (Chunk chunk in tileManager.chunks)
        {
            // we get all rivertiles to check if the plant is close to water
            HashSet<Vector2Int> riverTiles = chunk[TileType.River];
            // we get all source tiles to check if the plant is close to water
            HashSet<Vector2Int> lakeTiles = chunk[TileType.Lake];

            // we combine the two sets of tiles into one list
            List<Vector2Int> waterTiles = new List<Vector2Int>();
            if (riverTiles != null)
                waterTiles.AddRange(riverTiles);
            if (lakeTiles != null)
                waterTiles.AddRange(lakeTiles);

            if (waterTiles == null || waterTiles.Count == 0)
            {
                continue;
            }

            // we check if the plant is far away from the water tiles
            foreach (Vector2Int pos in waterTiles)
            {
                Tile thisTile = chunk.GetTile(pos.x, pos.y);

                if (thisTile == null)
                    continue;

                float distanceToWater = Vector3.Distance(plant.CurrentTile.Position, thisTile.Position);
                if (distanceToWater >= plant.IsFarFromWaterRange)
                {
                    return true;
                }
            }

        }

        return false;
    }


    // Needed for wind Deity
    public IEnumerable<Plant> GetPlants()
    {
        return plants;
    }

    //Destroys smaller plants in biomechange
    public void DestroySmallPlants(BiomeType type) 
    { 
        foreach(Plant plant in plants) 
        {
            if (!plant.CanBeEaten) 
            { 
                Destroy(plant.gameObject);
            }
        }
    }
}