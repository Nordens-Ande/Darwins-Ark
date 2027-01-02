using Assets.Scripts.Environment;
using Assets.Scripts.Events.Data;
using Assets.Scripts.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum WaterProximity { Unknown, Normal, Close, Far } // this is to solve the issue of plants always refreshing even though they dont have to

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
    [SerializeField] float farFromWaterHungerEffectiveness = 0.5f;
    [Header("Root blending")]
    [Tooltip("How far up the plant the ground color reaches, as a fraction of the plant's height")]
    [SerializeField, Range(0f, 1f)] float rootBlendHeight = 0.35f;
    [Tooltip("How much of the ground color the very bottom of the plant gets")]
    [SerializeField, Range(0f, 1f)] float rootBlendStrength = 1f;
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

    [Header("Biome change spawning")]
    [Tooltip("Chance in percent for each empty grass tile in the new biome to get a plant")]
    [SerializeField, Range(0f, 100f)] float biomeChangeSpawnChance = 2f;
    [Tooltip("Spread out over several frames so the game doesn't freeze when a biome changes")]
    [SerializeField, Min(1)] int biomePlantsPerFrame = 2;

    private bool massSpawning = false; // this is a varible to know if we're mass spawning plants or not
    private bool waterProximityDirty = true;

    [Header("List of all Plants")]
    [SerializeField] private List<Plant> plants = new List<Plant>();

    public List<Plant> Plants => plants;

    BiomeManager biomeManager;

    public event Action OnPlantSpawned;
    public event Action OnPlantDied;

    void Start()
    {
        tileManager = TileManager.Instance;
        StartCoroutine(SpawnPlantsAfter1Frame());

        biomeManager = BiomeManager.Instance;
        if (biomeManager != null)
        {
            biomeManager.OnBiomeChange += DestroySmallPlants;
            biomeManager.OnBiomeChange += OnBiomeChanged;
            biomeManager.OnBiomeChange += SpawnBiomePlants; // after DestroySmallPlants, so the new plants aren't destroyed
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameModeChanged += OnGameModeChanged;
        }   
        else
        {
            Debug.LogWarning("PlantManager: no GameManager in scene");
        }
    }


    // Anything that might have changed where the water is just sets this flag
    private void OnBiomeChanged(BiomeType type) => MarkWaterDirty();
    private void OnGameModeChanged(GameModeChangedData data) => MarkWaterDirty();
    public void MarkWaterDirty() => waterProximityDirty = true;

    IEnumerator SpawnPlantsAfter1Frame()
    {
        yield return new WaitForEndOfFrame(); // we wait one frame
        MassPlantPlants();
    }


    void Update()
    {
        // set every frame, so the sliders can be tweaked while the game is running
        Shader.SetGlobalFloat("_RootBlendHeight", rootBlendHeight);
        Shader.SetGlobalFloat("_RootBlendStrength", rootBlendStrength);
    }


    void FixedUpdate()
    {
        if (waterProximityDirty)
        {
            waterProximityDirty = false;
            foreach (Plant plant in plants)
                if (plant != null) UpdateWaterProximity(plant);
        }

        for (int i = plants.Count - 1; i >= 0; i--)
        {
            Plant plant = plants[i];
            if (plant == null)
            {
                plants.RemoveAt(i);
                OnPlantDied?.Invoke();
                continue;
            }

            // rain changes at runtime and is a cheap check, so it stays per-tick
            float rainModifier = plant.CurrentTile.IsWetFromRain ? rainModifierFastGrowth : rainModifierSlowGrowth;
            float waterModifier = GetWaterModifier(plant.waterProximity);

            // plants far from water wilt, unless the rain has made their tile wet
            bool isFarFromWater = plant.waterProximity == WaterProximity.Far;
            bool isWetFromRain = plant.CurrentTile.IsWetFromRain;
            bool shouldWilt = isFarFromWater && !isWetFromRain;
            plant.SetWilted(shouldWilt);

            // multiply: a higher speed/modifier now means faster growth
            if (plant.TimeSinceLastGrowth * plant.GrowthSpeed * waterModifier * rainModifier >= secondsForPlantToGrow)
            {
                plant.GrowPlant();
            }
        }

        if (spawnPlantAllTiles)
        {
            MassPlantPlants();
            spawnPlantAllTiles = false;
        }
    }

    // returns the modifier for the plant growth speed based on how close or far the plant is from water
    private float GetWaterModifier(WaterProximity proximity)
    {
        switch (proximity)
        {
            case WaterProximity.Close: return closeToWaterModiferFastGrowth;
            case WaterProximity.Far: return farFromwaterModiferGrowth;
            default: return normalGrowingSpeed;
        }
    }

    public void RefreshWaterProximity(Plant plant) => UpdateWaterProximity(plant);

    private void UpdateWaterProximity(Plant plant)
    {
        WaterProximity newState = CalculateWaterProximity(plant);
        if (newState == plant.waterProximity) return; // nothing changed, leave particles alone

        plant.waterProximity = newState;
        // if the plant is far away from water, animals doesnt gain as much from eating them
        if (newState == WaterProximity.Far)
        {
            plant.hungerEffectivenessModifier = farFromWaterHungerEffectiveness;
        }
        else
        {
            plant.hungerEffectivenessModifier = 1f;
        }

        StopPlantParticles(plant); // clear the old effect (handles null safely)

        ParticleSystem prefab = null;
        if (newState == WaterProximity.Close) prefab = closeToWaterParticles;
        else if (newState == WaterProximity.Far) prefab = farFromWaterParticles;

        if (prefab != null)
        {
            ParticleSystem particles = Instantiate(prefab, plant.transform);
            particles.transform.localPosition = Vector3.zero;
            particles.transform.localRotation = Quaternion.identity;
            particles.Play();

            plant.waterParticles = particles;
            plant.activeParticles = true;
        }
    }

    private WaterProximity CalculateWaterProximity(Plant plant)
    {
        if (plant == null || plant.CurrentTile == null || tileManager == null)
            return WaterProximity.Normal;

        float nearest = GetDistanceToNearestWater(plant.CurrentTile.Position);

        if (nearest <= plant.IsCloseToWaterRange) return WaterProximity.Close;
        if (nearest >= plant.IsFarFromWaterRange) return WaterProximity.Far;
        return WaterProximity.Normal;
    }

    private float GetDistanceToNearestWater(Vector3 position)
    {
        float nearestSqr = float.MaxValue;

        foreach (Chunk chunk in tileManager.chunks)
        {
            nearestSqr = Mathf.Min(nearestSqr, NearestSqrInSet(chunk, chunk[TileType.River], position));
            nearestSqr = Mathf.Min(nearestSqr, NearestSqrInSet(chunk, chunk[TileType.Lake], position));
        }

        return nearestSqr == float.MaxValue ? float.MaxValue : Mathf.Sqrt(nearestSqr);
    }

    private float NearestSqrInSet(Chunk chunk, HashSet<Vector2Int> tiles, Vector3 position)
    {
        float best = float.MaxValue;
        if (tiles == null) return best;

        foreach (Vector2Int pos in tiles)
        {
            Tile tile = chunk.GetTile(pos.x, pos.y);
            if (tile == null) continue;

            float sqr = (tile.Position - position).sqrMagnitude; // skips the sqrt per tile
            if (sqr < best) best = sqr;
        }
        return best;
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

        particle.Stop(true,ParticleSystemStopBehavior.StopEmitting);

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
                  
                  
                    float randomValue = UnityEngine.Random.Range(0f, 100f);
                    if (randomValue <= spawnPlantAllTilesChance)
                    {
                        Tile tile = chunk.GetTile(tilePos.x, tilePos.y);

                        // find out which biome the tile is in, so we can pick a plant that belongs there
                        BiomeType biome = BiomeType.Normal;
                        if (biomeManager != null)
                        {
                            biome = biomeManager.GetBiome(tilePos);
                        }

                        Plant plant = PickPlantForBiome(biome);

                        massSpawning = true;
                        float randomGrowthSpeed = 1.0f;
                        if (useRandomGrowthSpeed)
                        {
                            randomGrowthSpeed = UnityEngine.Random.Range(minGrowthSpeed, maxGrowthSpeed);
                        }

                        SpawnPlantOnThisTile(plant, tile, randomGrowthSpeed);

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



    // picks one of the plants that belong to the biome
    private Plant PickPlantForBiome(BiomeType biome)
    {
        List<Plant> possiblePlants = new List<Plant>();

        // get the plants that belong to this biome
        if (SeedManager.Instance != null)
        {
            possiblePlants = SeedManager.Instance.GetPlantsForBiome(biome);
        }

        // no plants are set up for this biome, so use the normal list instead
        if (possiblePlants.Count == 0)
        {
            possiblePlants = plantPrefabToSpawn;
        }

        // there are no plants at all
        if (possiblePlants.Count == 0)
        {
            return null;
        }

        // pick a random plant, or just the first one if random plants is turned off
        int plantIndex = 0;
        if (useRandomPlants)
        {
            plantIndex = UnityEngine.Random.Range(0, possiblePlants.Count);
        }

        return possiblePlants[plantIndex];
    }


    // called when a biome has finished spreading, plants some of the new biome's plants on its empty grass tiles
    private void SpawnBiomePlants(BiomeType newBiome)
    {
        StartCoroutine(SpawnBiomePlantsRoutine(newBiome));
    }

    private IEnumerator SpawnBiomePlantsRoutine(BiomeType newBiome)
    {
        if (tileManager == null || tileManager.chunks == null)
        {
            yield break;
        }

        // step 1: choose which tiles should get a plant
        List<Tile> tilesToPlant = new List<Tile>();
        foreach (Chunk chunk in tileManager.chunks)
        {
            HashSet<Vector2Int> grassTiles = chunk[TileType.Grass];
            if (grassTiles == null)
            {
                continue;
            }

            foreach (Vector2Int tilePos in grassTiles)
            {
                // only tiles in the new biome
                if (biomeManager.GetBiome(tilePos) != newBiome)
                {
                    continue;
                }

                // only some of the tiles get a plant
                float randomValue = UnityEngine.Random.Range(0f, 100f);
                if (randomValue >= biomeChangeSpawnChance)
                {
                    continue;
                }

                // only empty tiles
                Tile tile = chunk.GetTile(tilePos.x, tilePos.y);
                if (tile != null && !tile.HasPlant)
                {
                    tilesToPlant.Add(tile);
                }
            }
        }

        // step 2: plant on the chosen tiles, a few every frame
        int plantedThisFrame = 0;
        foreach (Tile tile in tilesToPlant)
        {
            // the tile might have changed while we waited for the next frame
            if (tile.HasPlant || tile.Type != TileType.Grass)
            {
                continue;
            }

            Plant plant = PickPlantForBiome(newBiome);

            // the new plants start as seeds and grow up over time
            Plant newPlant = SpawnPlantOnThisTile(plant, tile);
            if (newPlant != null)
            {
                newPlant.SetGrowthStage(Plant.GrowthStage.seed);
            }

            // when we have planted enough this frame, wait for the next one
            plantedThisFrame++;
            if (plantedThisFrame >= biomePlantsPerFrame)
            {
                plantedThisFrame = 0;
                yield return null;
            }
        }
    }


    public Plant SpawnPlantOnThisTile(Plant prefab, Tile tile, float CustomGrowSpeed = 1.0f, Seed seed = null)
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
            float offsetX = UnityEngine.Random.Range(-maxTileOffset, maxTileOffset);
            float offsetZ = UnityEngine.Random.Range(-maxTileOffset, maxTileOffset);

            spawnPos.x = spawnPos.x + offsetX;
            spawnPos.z = spawnPos.z + offsetZ;
        }

        // create a new plant on the tile
        Plant newPlant = Instantiate(prefab, spawnPos, Quaternion.identity, transform);

        // remember which seed this plant came from, if none was given we look it up from the prefab
        if (seed == null && SeedManager.Instance != null) seed = SeedManager.Instance.GetSeedForPlant(prefab);
        newPlant.SourceSeed = seed;

        // if we want to randomize y rotation so the plants dont all look the same
        if (useRandomPlantRotation)
        {
            float randomYAngle = UnityEngine.Random.Range(minPlantRotation, maxPlantRotation);
            newPlant.transform.localRotation = Quaternion.Euler(0f, randomYAngle, 0f);
        }
        
        // if we want to random scale all the plants so they aren't all the same0
        if (useRandomPlantScale)
        {
            float randomScale = UnityEngine.Random.Range(minPlantScale, maxPlantScale);
            newPlant.transform.localScale = new Vector3(randomScale, randomScale, randomScale);
        }

        if (massPlantPlantsAsGrown && massSpawning)
        {
            newPlant.SetGrowthStage(Plant.GrowthStage.grown);
        }

        //if we want to use a random growth speed for the plant
        if (useRandomGrowthSpeed)
        {
            CustomGrowSpeed = UnityEngine.Random.Range(minGrowthSpeed, maxGrowthSpeed);
        }

        // set the growth speed of the plant
        newPlant.GrowthSpeed = CustomGrowSpeed;

        // couple the plant to the tile
        newPlant.OccupyTile(tile);

        //update the water proximity of the plant
        UpdateWaterProximity(newPlant);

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
            OnPlantSpawned?.Invoke();
        }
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