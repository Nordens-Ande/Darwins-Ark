using Assets.Scripts.Environment;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimalManager : SingletonManager<AnimalManager>
{
    [SerializeField] GameObject boatPrefab;

    //fields
    private BossManager bossManager;
    private BoatManager boatManager;
    private BiomeManager biomeManager;

    [SerializeField] GameObject animalPrefab;
    List<AnimalAI> animals = new List<AnimalAI>();

    private int minAnimalsToSpawn = 2;
    private int maxAnimalsToSpawn = 3; // these are the actual amounts, the random has +1 to nullify the maxExclusive

    public event Action<AnimalSpawnedEventData> OnAnimalSpawn;
    public event Action OnAnimalWaveSpawn;

    public List<AnimalAI> Animals => animals;

    void Start()
    {
        animals = new List<AnimalAI>();
        bossManager = BossManager.Instance;
        boatManager = BoatManager.Instance;
        biomeManager = BiomeManager.Instance;

        if(biomeManager != null)
        {
            biomeManager.OnBiomeChange += SpawnAnimalWave;
        }
 
        StartCoroutine(InitialAnimalWave());
    }

    private IEnumerator InitialAnimalWave()
    {
        yield return new WaitForSeconds(1);
        SpawnAnimalWave(BiomeType.Normal);
    }

    private void SpawnAnimalWave(BiomeType biomeType)
    {
        int amount = UnityEngine.Random.Range(minAnimalsToSpawn, maxAnimalsToSpawn + 1);
        for(int i = 0; i < amount; i++)
        {
            //add different animals for each biome???
            SpawnAnimal();
        }
        OnAnimalWaveSpawn?.Invoke();
    }

    void SpawnAnimal()
    {
        if(animalPrefab != null)
        {
            GameObject boat = boatManager.SpawnBoat(boatPrefab);
            if (boat == null) return;
            Boat boatScript = boat.GetComponent<Boat>();

            GameObject spawnedAnimal = Instantiate(animalPrefab, new Vector3(0, 0, 0), boatScript.InitialRotation, boatScript.LoadPos.transform);
            AnimalAI aiScript = spawnedAnimal.GetComponent<AnimalAI>();
            if(aiScript != null)
            { 
                boatScript.LoadObject = aiScript;
                bossManager.OnBossSpawned += aiScript.BossSpawned;
                animals.Add(aiScript);

                OnAnimalSpawn?.Invoke(new AnimalSpawnedEventData(aiScript));
            }
        }
    }

    public void BossSpawned()
    {
        foreach(var animal in animals)
        {
            animal.BossThreat = 1;
        }
    }

    public void BossDied()
    {
        foreach(var animal in animals)
        {
            animal.BossThreat = 0;
        }
    }

    void Update()
    {
        for(int i = animals.Count - 1;  i >= 0; i--)
        {
            if (animals[i] == null) continue;
            if (animals[i].ShouldBeDestroyed)
            {
                animals[i].UnSubscribeOnDeath();
                Destroy(animals[i].gameObject);
                animals.RemoveAt(i);
            }
        }
    }
}
