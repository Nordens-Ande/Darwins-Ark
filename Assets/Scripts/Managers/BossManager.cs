using Assets.Scripts.Environment;
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Assets.Scripts.Managers;

public class BossManager : SingletonManager<BossManager>
{
    private enum BossTypes
    {
        PlantAttacker,
        ConcreteMaker,
        AnimalAttacker
    }

    private PlantManager plantManager;
    private AnimalManager animalManager;
    private TileManager tileManager;
    private UIStateManager uiStateManager;
    private GameManager gameManager;

    [SerializeField] GameObject boatPrefab;

    [SerializeField] GameObject bossPlantPrefab;
    [SerializeField] GameObject bossAnimalPrefab;
    [SerializeField] GameObject bossTerraformPrefab;

    [Header("UIMessageManager")]
    [SerializeField] private UIMessageManager uiMessageManager;

    private List<Boss> bossList;

    private float reevaluateNextWaveTimer;
    private int reevaluateNextWaveTimerThreshold = 10; // 10 seconds
    private List<BossTypes> nextWave;
    private int minBossesPerWave = 1;
    private int maxBossesPerWave = 6;

    public event Action<BossSpawnedEventData> OnBossSpawned;

    public List<Boss> BossList => bossList;

    void Start()
    {
        plantManager = PlantManager.Instance;
        animalManager = AnimalManager.Instance;

        if(animalManager != null )
        {
            animalManager.OnAnimalSpawn += AnimalSpawned;
            animalManager.OnAnimalWaveSpawn += AnimalWaveSpawned;
        }

        tileManager = TileManager.Instance;
        uiStateManager = UIStateManager.Instance;
        gameManager = GameManager.Instance;
        uiMessageManager = UIMessageManager.Instance;
        bossList = new List<Boss>();
        StartCoroutine(InitialBossWave());
    }

    private IEnumerator InitialBossWave()
    {
        yield return new WaitForSeconds(2);
        nextWave = DecideNextBossWave();
    }

    private void AnimalWaveSpawned()
    {
        DecideNextBossWave();
    }

    private void AnimalSpawned(AnimalSpawnedEventData data)
    {
        data.Animal.OnAnimalLeaveIsland += AnimalLeft;
    }

    private void AnimalLeft(AnimalLeaveEventData data)
    {
        data.Animal.OnAnimalLeaveIsland -= AnimalLeft;
    }

    public void SpawnBossWave()
    {
        //debug stuff
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //return;
        //

        if (gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Boss)
        {
            uiMessageManager.ShowMessage("Cannot Spawn Bosses. There are already active bosses");

            return;
        }

        if (nextWave == null) return;
        if (nextWave.Count <= 0) return;

        foreach(BossTypes bossType in nextWave)
        {
            switch(bossType)
            {
                case BossTypes.PlantAttacker:
                    SpawnBoss(bossPlantPrefab);
                    break;
                case BossTypes.AnimalAttacker:
                    SpawnBoss(bossAnimalPrefab);
                    break;
                case BossTypes.ConcreteMaker: 
                    SpawnBoss(bossTerraformPrefab);
                    break;
            }
        }
        nextWave = DecideNextBossWave();
        reevaluateNextWaveTimer = 0;
        gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Boss);
    }

    private void SpawnBoss(GameObject prefab)
    {
        GameObject boat = BoatManager.Instance.SpawnBoat(boatPrefab);

        if(boat == null ) return; 
        
        Boat boatScript = boat.GetComponent<Boat>();
        GameObject boss = Instantiate(prefab, new Vector3(0, 0, 0), boatScript.InitialRotation, boatScript.LoadPos.transform);
        
        if (boss == null) return;

        BossHealth bossHealth = boss.GetComponent<BossHealth>();
        Boss bossScript = boss.GetComponent<Boss>(); 

        if (bossScript != null)
        {
            bossList.Add(bossScript);
        }

        if (bossHealth != null)
        {
            bossHealth.OnBossDeath += BossDied;
            bossHealth.DeityPoints = 10; // randomize later?
        }

        OnBossSpawned?.Invoke(new BossSpawnedEventData(bossScript));
        boatScript.LoadObject = bossHealth.gameObject.GetComponent<Boss>();
    }
    
    void BossDied(BossDeathEventData data)
    {
        data.Boss.OnBossDeath -= BossDied;
        bossList.Remove(data.Boss.gameObject.GetComponent<Boss>());
        Destroy(data.Boss.gameObject);
    }

    private List<BossTypes> DecideNextBossWave()
    {
        const int highAnimalCount = 12; //what is considered a large amount of animals.
        int animalCount = animalManager.Animals.Count;
        int plantCount = plantManager.Plants.Count;

        int playableTiles = 0;
        int concreteTiles = 0;
        int riverTiles = 0;

        foreach (Chunk chunk in tileManager.islandChunks)
        {
            playableTiles += chunk.GetTiles(TileType.Grass).Count;
            concreteTiles += chunk.GetTiles(TileType.Concrete).Count;
            playableTiles += concreteTiles;
            riverTiles += chunk.GetTiles(TileType.River).Count;
            playableTiles += riverTiles;
            playableTiles += chunk.GetTiles(TileType.Lake).Count;
        }
        
        float animalsPercentage = (float)animalCount / highAnimalCount;
        float plantsPerTile = (float)plantCount / playableTiles;
        float concreteTilesPercentage = (float)concreteTiles / playableTiles;

        float playerProgressEval = Mathf.Clamp01(animalsPercentage);
        //Debug.Log("Player Progress Evaluation: " + playerProgressEval + "(BossManager:136)");
        int amountOfBosses = Mathf.RoundToInt(Mathf.Lerp(minBossesPerWave, maxBossesPerWave, playerProgressEval));

        //balancing
        float animalsWeight = 1f;
        float plantsWeight = 10f; 
        float concreteWeight = 4f; //higher = less chance on this one

        Dictionary<BossTypes, float> bossProbability = new Dictionary<BossTypes, float>();
        //maybe add additional weights here for balancing later
        bossProbability[BossTypes.PlantAttacker] = Math.Max(plantsPerTile * plantsWeight, 0); 
        bossProbability[BossTypes.ConcreteMaker] = Math.Max(1 - concreteTilesPercentage * concreteWeight, 0);
        bossProbability[BossTypes.AnimalAttacker] = Math.Max(animalsPercentage * animalsWeight, 0);

        float totalWeight = 0;
        foreach(float prob in bossProbability.Values)
        {
            totalWeight += prob;
        }

        List<BossTypes> bossTypesToSpawn = new List<BossTypes>();
        for(int i = 0; i < amountOfBosses; i++)
        {
            float randomValue = UnityEngine.Random.Range(0, totalWeight);
            BossTypes bossType = BossTypes.PlantAttacker;
            foreach(var boss in bossProbability)
            {
                randomValue -= boss.Value;
                if(randomValue <= 0)
                {
                    bossType = boss.Key;
                    break;
                }
            }
            bossTypesToSpawn.Add(bossType);
        }

        return bossTypesToSpawn;
    }

    void Update()
    {
        if(reevaluateNextWaveTimer >= reevaluateNextWaveTimerThreshold) // remove
        {
            nextWave = DecideNextBossWave();
            reevaluateNextWaveTimer = 0;
        }
        else
        {
            reevaluateNextWaveTimer += Time.deltaTime;
        }

        if(bossList.Count > 0)
        {
            bool stayState = false;
            foreach (Boss boss in bossList)
            {
                if (boss == null) continue;
                if (!boss.IsLeaving) 
                {
                    stayState = true;
                    break;
                }
                if (boss.IsLeaving || !boss.IsLoaded)
                {
                    stayState = true;
                    break;
                }
            }
            if(!stayState)
            {
                DecideNextBossWave();
                if (gameManager.CurrentMode != Assets.Enums.GameTransitions.GameMode.Boss)
                {
                    gameManager.PreviousMode = Assets.Enums.GameTransitions.GameMode.Game;
                }
                else
                {
                    gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Game);
                }
            }
        }
        else if(gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Boss)
        {
            DecideNextBossWave();
            gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Game);
        }
        else if((gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Lightning || gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Wind || gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Rain) && gameManager.PreviousMode == Assets.Enums.GameTransitions.GameMode.Boss)
        {
            DecideNextBossWave();
            gameManager.PreviousMode = Assets.Enums.GameTransitions.GameMode.Game;
        }
    }
}
