using Assets.Scripts.Environment;
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Assets.Scripts.Managers;
using System.Linq;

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

    private bool initialValuesSet = false;

    private List<BossTypes> nextWave;
    private int minBossesPerWave = 1;
    private int maxBossesPerWave = 6;

    private int animalCount = 0;
    private int concreteCount = 0;
    private int plantCount = 0;

    private int playableTiles = 0;
    private float highAnimalCount = 12; //what is considered a large amount of animals.

    public event Action<BossSpawnedEventData> OnBossSpawned;

    public List<Boss> BossList => bossList;

    void Start()
    {
        plantManager = PlantManager.Instance;
        animalManager = AnimalManager.Instance;
        tileManager = TileManager.Instance;
        uiStateManager = UIStateManager.Instance;
        gameManager = GameManager.Instance;
        uiMessageManager = UIMessageManager.Instance;

        bossList = new List<Boss>();

        StartCoroutine(SubscribeToEvents());
        StartCoroutine(InitialWaveContributors());
        StartCoroutine(InitialBossWave());
    }

    private IEnumerator SubscribeToEvents()
    {
        yield return new WaitForEndOfFrame();

        if (plantManager != null)
        {
            plantManager.OnPlantSpawned += PlantSpawned;
            plantManager.OnPlantDied += PlantDied;
        }

        if (animalManager != null)
        {
            animalManager.OnAnimalSpawn += AnimalSpawned;
            animalManager.OnAnimalWaveSpawn += AnimalWaveSpawned;
        }

        if (tileManager != null)
        {
            foreach (Chunk chunk in tileManager.islandChunks)
            {
                foreach (Tile tile in chunk.Tiles)
                {
                    tile.OnConcreteTurnedGrass += ConcreteTurnedGrass;
                }
            }
        }
    }

    private IEnumerator InitialWaveContributors()
    {
        yield return new WaitForSeconds(1.5f); // make sure this is after plantManager spawns their plants, and animalManager spawns the animals. otherwise we have incorrect number forever hehe
        //get plant count
        plantCount = plantManager.Plants.Count;

        //get animal count
        animalCount = animalManager.Animals.Count;

        //concrete hmm starts 0, then update separately after boss fight is over, this is when concrete tiles are added

        foreach (Chunk chunk in tileManager.islandChunks)
        {
            playableTiles += chunk.GetTiles(TileType.Grass).Count;
            playableTiles += chunk.GetTiles(TileType.Concrete).Count;
            playableTiles += chunk.GetTiles(TileType.River).Count;
            playableTiles += chunk.GetTiles(TileType.Lake).Count;
        }
        initialValuesSet = true;
    }

    private IEnumerator InitialBossWave()
    {
        yield return new WaitForSeconds(2);
        nextWave = DecideNextBossWave();
    }

    private void PlantSpawned()
    {
        plantCount++;
        nextWave = DecideNextBossWave();
    }

    private void PlantDied()
    {
        plantCount--;
        nextWave = DecideNextBossWave();
    }

    private void ConcreteTurnedGrass()
    {
        if(concreteCount > 0)
            concreteCount--;
        nextWave = DecideNextBossWave();
    }

    private void AnimalWaveSpawned()
    {
        nextWave = DecideNextBossWave();
    }

    private void AnimalSpawned(AnimalSpawnedEventData data)
    {
        animalCount++;
        data.Animal.OnAnimalLeaveIsland += AnimalLeft;
    }

    private void AnimalLeft(AnimalLeaveEventData data)
    {
        //Debug.Log("animal left registered : bossmanager");
        animalCount--;
        data.Animal.OnAnimalLeaveIsland -= AnimalLeft;
    }

    public void SpawnBossWave()
    {
        //debug stuff
        //SpawnBoss(bossAnimalPrefab);
        //SpawnBoss(bossAnimalPrefab);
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
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //SpawnBoss(bossTerraformPrefab);
        //gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Boss);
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
            bossScript.OnBossLoadedOnBoat += CheckIfBossWaveOver;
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
        Boss boss = data.Boss.gameObject.GetComponent<Boss>();
        bossList.Remove(boss);
        boss.OnBossLoadedOnBoat -= CheckIfBossWaveOver;
        Destroy(data.Boss.gameObject);
        CheckIfBossWaveOver();
    }

    private List<BossTypes> DecideNextBossWave()
    {
        if (!initialValuesSet) return null;

        //Debug.Log("deciednextboss wave animal count: " + animalCount);
        float animalsPercentage = (float)animalCount / highAnimalCount;
        float plantsPerTile = (float)plantCount / playableTiles;
        float concreteTilesPercentage = (float)concreteCount / playableTiles;

        float playerProgressEval = Mathf.Clamp01(animalsPercentage);
        //Debug.Log("Player Progress Evaluation: " + playerProgressEval + "(BossManager:136)");
        int amountOfBosses = Mathf.RoundToInt(Mathf.Lerp(minBossesPerWave, maxBossesPerWave, playerProgressEval));

        //balancing
        float animalsWeight = 1f;
        float plantsWeight = 8f; 
        float concreteWeight = 4f; //higher = less chance on this one

        Dictionary<BossTypes, float> bossScores = new Dictionary<BossTypes, float>()
        {
            { BossTypes.AnimalAttacker, Mathf.Max(animalsPercentage * animalsWeight, 0) },
            { BossTypes.PlantAttacker, Mathf.Max(plantsPerTile * plantsWeight, 0) },
            { BossTypes.ConcreteMaker, Mathf.Max(0.7f - concreteTilesPercentage * concreteWeight, 0) },
        };

        float totalScore = bossScores.Values.Sum();
        float highestScore = bossScores.Values.Max();

        float scoreExponent = 1.5f; //used to increase the difference in score, higher value = less randomness based on game state(animal count, plant count and concrete tile count)

        Dictionary<BossTypes, float> bossWeights = new Dictionary<BossTypes, float>();
        foreach (var boss in bossScores)
        {
            if (boss.Value <= 0f)
            {
                bossWeights[boss.Key] = 0f;
                continue;
            }
            bossWeights[boss.Key] = Mathf.Pow(boss.Value, scoreExponent);
        }

        //Debug.Log("concrete maker weight " + bossWeights[BossTypes.ConcreteMaker] + "  BossManager.DecideNextBossWave()");
        //Debug.Log("plant attacker weight " + bossWeights[BossTypes.PlantAttacker] + "  BossManager.DecideNextBossWave()");
        //Debug.Log("animal attacker weight " + bossWeights[BossTypes.AnimalAttacker] + "  BossManager.DecideNextBossWave()");

        float totalWeight = bossWeights.Values.Sum();

        List<BossTypes> bossTypesToSpawn = new List<BossTypes>();
        for (int i = 0; i < amountOfBosses; i++)
        {
            float randomValue = UnityEngine.Random.Range(0f, totalWeight);

            BossTypes bossType = BossTypes.PlantAttacker;

            foreach (var boss in bossWeights)
            {
                randomValue -= boss.Value;

                if (randomValue <= 0f)
                {
                    bossType = boss.Key;
                    break;
                }
            }

            bossTypesToSpawn.Add(bossType);
        }

        return bossTypesToSpawn;
    }

    private void UpdateConcreteCount()
    {
        int count = 0;
        foreach(Chunk chunk in tileManager.islandChunks)
        {
            foreach(Tile tile in chunk.Tiles)
            {
                if (tile.Type == TileType.Concrete)
                    count++;
            }
        }
        concreteCount = count;
    }

    private void CheckIfBossWaveOver()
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
            if (boss.IsLeaving && !boss.IsLoaded)
            {
                stayState = true;
                break;
            }
        }
        if (!stayState)
        {
            UpdateConcreteCount();
            nextWave = DecideNextBossWave();
            if (gameManager.CurrentMode != Assets.Enums.GameTransitions.GameMode.Boss)
            {
                gameManager.PreviousMode = Assets.Enums.GameTransitions.GameMode.Game; //when exiting deity modes, the PreviousMode will be entered. so if boss fight is over durring deity mode, set previous to game instaed of boss
            }
            else
            {
                gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Game);
            }
        }
    }

    void Update()
    {
        //Debug.Log(bossList.Count);
        //if(bossList.Count > 0)
        //{
        //    bool stayState = false;
        //    foreach (Boss boss in bossList)
        //    {
        //        if (boss == null) continue;
        //        if (!boss.IsLeaving) 
        //        {
        //            stayState = true;
        //            break;
        //        }
        //        if (boss.IsLeaving && !boss.IsLoaded)
        //        {
        //            stayState = true;
        //            break;
        //        }
        //    }
        //    if(!stayState)
        //    {
        //        UpdateConcreteCount();
        //        nextWave = DecideNextBossWave();
        //        if (gameManager.CurrentMode != Assets.Enums.GameTransitions.GameMode.Boss)
        //        {
        //            gameManager.PreviousMode = Assets.Enums.GameTransitions.GameMode.Game;
        //        }
        //        else
        //        {
        //            gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Game);
        //        }
        //    }
        //}
        //else if(gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Boss)
        //{
        //    UpdateConcreteCount();
        //    nextWave = DecideNextBossWave();
        //    gameManager.ChangeMode(gameObject, Assets.Enums.GameTransitions.GameMode.Game);
        //}
        //else if((gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Lightning || gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Wind || gameManager.CurrentMode == Assets.Enums.GameTransitions.GameMode.Rain) && gameManager.PreviousMode == Assets.Enums.GameTransitions.GameMode.Boss)
        //{
        //    UpdateConcreteCount();
        //    nextWave = DecideNextBossWave();
        //    gameManager.PreviousMode = Assets.Enums.GameTransitions.GameMode.Game;
        //}
    }
}
