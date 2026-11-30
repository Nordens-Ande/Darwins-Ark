using Assets.Scripts.Environment;
using Assets.Scripts.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.VFX;

public class HappeningManager : SingletonManager<HappeningManager>
{
    //This class will handle small events to challange the player, they will be more frequent then biomechange
    //The class utilizes a FSM structure for the events and are triggered by a internal clockcycle

    [Header("Clock")]
    [SerializeField, ReadOnly] private float internalClockCycle;
    [SerializeField, ReadOnly] private float currentClockCycle;
    [SerializeField] private float clockSpeed = 1;
    [Header("Set interval between happenings in minutes")]
    [SerializeField] private int setIntervalSpeed = 1; //Will be used instead of random intervals 
    [Header("Randomness in timer interval in minutes")]
    [SerializeField] private bool RandomHappeningInterval; //If random interval is true then there is a ranom minute interval between happenings
    [SerializeField] private int minRandomInterval;
    [SerializeField] private int maxRandomInterval;
    private bool HasCurrentHappening = false;
    [Header("Bird attack")]
    [SerializeField] private GameObject birdPrefab;
    [SerializeField] private int birdAmount;
    [Header("Fog of war")]
    [SerializeField] private float intensity;
    [SerializeField] private float leangth;
    [Header("EarthQuake")]
    [SerializeField] int amountEffectedTiles;
    [Header("Wild fire")]
    [SerializeField] int effectedPlants;
    [Header("Drought")]
    [SerializeField] private int plantsWithDrought;
    [SerializeField] private float droughtEffect;
    private List<Happening> possibleHappinings = new List<Happening>();
    private Happening currentHappening = null;
    [Header("UI info")]
    [SerializeField] private GameObject happeningInfo;
    [SerializeField] private Canvas activeCanvas;

    //Debug values
    [Header("Debug values")]
    [SerializeField] private bool DebugModeActive = false;
    [SerializeField] private bool triggerBirdAttack = false;
    [SerializeField] private bool triggerFogOfWar = false;
    [SerializeField] private bool triggerEartquake = false;
    [SerializeField] private bool triggerWildFire = false;
    [SerializeField] private bool triggerDrought = false;

    //Managers
    TileManager tileManager;

    public event System.Action<Chunk[]> OnEarthQuake;

    void Start()
    {
        tileManager = TileManager.Instance;
        PopulateHappenings(ref possibleHappinings);
        HasCurrentHappening = false;
        internalClockCycle = setIntervalSpeed * 60; // every five minutes

    }

    // Update is called once per frame
    void Update()
    {
        //ClockCycle();
        if (DebugModeActive)
        {
            DebugCheck();
        }
        else 
        { 
            ClockCycle();
        }
    }

    public void OnInvokeEarthQuake() 
    {
        Chunk[] chunks = null;
        OnEarthQuake?.Invoke(chunks);
    }

    void DebugCheck() 
    {
        if (HasCurrentHappening) 
        {
            currentHappening.Update();
            currentHappening.Stop(ref HasCurrentHappening);
        }
        else if (triggerBirdAttack) 
        {
            BirdAttack birdAttack = new BirdAttack(birdPrefab, birdAmount);
            currentHappening = birdAttack;
            HasCurrentHappening = true;
            triggerBirdAttack = false;
        }
        else if (triggerFogOfWar) 
        {
            FogOfWar fogOfWar = new FogOfWar(intensity, leangth);
            currentHappening = fogOfWar;
            HasCurrentHappening = true;
            triggerFogOfWar = false;
        }
        else if (triggerEartquake) 
        {
            EarthQuake earthQuake = new EarthQuake(amountEffectedTiles, tileManager);
            currentHappening = earthQuake;
            triggerEartquake = false;
            HasCurrentHappening = true;
        }
        else if (triggerWildFire) 
        {
            WildFire wildFire = new WildFire(effectedPlants);
            currentHappening = wildFire;
            HasCurrentHappening = true;
            triggerWildFire = false;
        }
        else if (triggerDrought) 
        {
            Drought drought = new Drought(plantsWithDrought, droughtEffect);
            currentHappening = drought;
            HasCurrentHappening = true;
            triggerDrought = false;
        }
    }

    void ClockCycle() 
    {
        if (!HasCurrentHappening)
        {
            currentClockCycle += clockSpeed * Time.deltaTime;
            if (currentClockCycle > internalClockCycle)
            {
                SetNewHappening();
                currentClockCycle = 0;
            }
        }
        else 
        {
            currentHappening.Update();
            currentHappening.Stop(ref HasCurrentHappening);
        }
    }

    void SetNewHappening() 
    {
        if (RandomHappeningInterval)
        {
            HasCurrentHappening = true;
            TriggerHappening();
            currentClockCycle = 0;
            int newClockCycleMax = UnityEngine.Random.Range(minRandomInterval * 60, maxRandomInterval * 60); // between 3min and 5min a happening will accure 
            internalClockCycle = newClockCycleMax;
        }
        else
        {
            HasCurrentHappening = true;
            TriggerHappening();
            currentClockCycle = 0;
        }
    }

    void TriggerHappening() 
    {
        if (possibleHappinings.Count > 0 && HasCurrentHappening)
        {
            int randomHappening = UnityEngine.Random.Range(0, possibleHappinings.Count);
            currentHappening = possibleHappinings[randomHappening];
            ShowHappeningUI(currentHappening);
            //HasCurrentHappening = true;
            StartCoroutine(DelayHappening());
        }
    }

    void PopulateHappenings(ref List<Happening> list) 
    {
        BirdAttack birdAttack = new BirdAttack(birdPrefab, birdAmount);
        FogOfWar fogOfWar = new FogOfWar(intensity, leangth);
        EarthQuake earthQuake = new EarthQuake(amountEffectedTiles, tileManager);
        WildFire wildFire = new WildFire(effectedPlants);
        Drought drought = new Drought(plantsWithDrought, droughtEffect);
        list.Add(birdAttack);
        list.Add(fogOfWar);
        list.Add(earthQuake);
        list.Add(wildFire);
        list.Add(drought);
    }

    void GUIHappeningInfo(string name) 
    {
        GameObject info = Instantiate(happeningInfo);
        info.transform.SetParent(activeCanvas.transform, false);
        TextMeshProUGUI text = happeningInfo.GetComponentInChildren<TextMeshProUGUI>();       
        text.text = name;
        StartCoroutine(DestroyInfo(info));
    }

    IEnumerator DestroyInfo(GameObject info) 
    {
        yield return new WaitForSeconds(4);
        Destroy(info.gameObject);
    }
    IEnumerator DelayHappening() 
    { 
        yield return new WaitForSeconds(5);
        HasCurrentHappening = true;
    }

    void ShowHappeningUI(Happening happening) 
    {
        switch (happening) 
        {
            case EarthQuake:
                GUIHappeningInfo("New event happening: EarthQuake");
                break;
            case WildFire:
                GUIHappeningInfo("New event happening: Wildfire");
                break;
            case BirdAttack:
                GUIHappeningInfo("New event happening: Birdattack");
                break;
            case FogOfWar:
                GUIHappeningInfo("New event happening: Fog of war");
                break;
            case Drought:
                GUIHappeningInfo("New event happening: Drought");
                break;
        }
    }

}

//All possible happenings classes
public abstract class Happening
{
    //Updates the logic of the happening
    public abstract void Update();

    //Sees if the logic is done and then reset so the happening is marked as complete
    public abstract void Stop(ref bool reset);
}

//Fogs the screen for harder vision
public class FogOfWar : Happening
{
    private float intensity;
    private float leangth;
    private bool HasInstatiatedEffect = false;
    private float currentTime = 0;
    private bool Done;
    private ParticleSystem instantiatedObj = null;
    VFXManager vfxManager = VFXManager.Instance;
    ParticleSystem particleEffect;

    public FogOfWar(float intensity, float leangth)
    {
        this.intensity = intensity;
        this.leangth = leangth;
        particleEffect = vfxManager.GetParticleSystem(VFXenum.happening_FogOfWar);
    }

    public override void Update()
    {
        if (!HasInstatiatedEffect) 
        { 
            Camera cam = Camera.main;
            ParticleSystem effect = UnityEngine.Object.Instantiate(particleEffect, cam.transform);
            effect.transform.SetParent(cam.transform, false);
            effect.transform.SetAsFirstSibling();
            HasInstatiatedEffect=true;
            instantiatedObj = effect;

        }
        if (HasInstatiatedEffect) 
        {
            currentTime += Time.deltaTime;
            if (currentTime > leangth) 
            { 
                Done = true;
            }
        }
    }
    public override void Stop(ref bool reset)
    {
        if (Done) 
        {
            UnityEngine.Object.Destroy(instantiatedObj);
            reset = false;
        }
    }
}

//Changes the tiles height
public class EarthQuake : Happening
{
    private int amountEffectedTiles;
    private List<Tile> effectedTiles = new List<Tile>();
    TileManager tilemanager;
    VFXManager vfx = VFXManager.Instance;
    private HappeningManager happeningManager = HappeningManager.Instance;
    public EarthQuake(int amountEffectedTiles, TileManager tileManager) 
    { 
        this.amountEffectedTiles = amountEffectedTiles;
        this.tilemanager = tileManager;
    }
    public override void Update()
    {
        if(tilemanager == null) 
        {
            Debug.LogWarning("Problem");
        }
        float time = 0.5f;
        float intensity = 1f;
        vfx.ShakeCamera(time, intensity); //Shake the camare to give simulation that the ground shakes

        foreach (Chunk chunk in tilemanager.chunks)
        {
            foreach (Tile tile in chunk.Tiles)
            {
                if (tile.Type == TileType.Grass)
                {
                    System.Random random = new System.Random();
                    int frequency = random.Next(0, 10);
                    if (effectedTiles.Count < amountEffectedTiles && frequency >= 7)
                    {
                        effectedTiles.Add(tile);
                        //chunk.Tiles[(int)tile.Position.x, (int)tile.Position.z].Height += UnityEngine.Random.Range(-2, 2);
                        chunk.IncreaseTileHeight((int)tile.Position.x, (int)tile.Position.z, UnityEngine.Random.Range(-2f, 2f));
                    }
                }
            }
        }
        Chunk[] temp = new Chunk[0];
        happeningManager.OnInvokeEarthQuake();
        //StartCoroutine(EarthQuakeModify(tilemanager, effectedTiles)); 
    }

    //Enumarator for earthquake to have a little delay between camera shake and modification of tiles
    IEnumerator EarthQuakeModify(TileManager tilemanager,List<Tile> effectedTiles) 
    {
        //The delay should allow the camera shake to start to give feeling that camera shakes first and then followed by ground shift
        yield return new WaitForSeconds(0.3f);
        foreach (Chunk chunk in tilemanager.chunks)
        {
            foreach (Tile tile in chunk.Tiles)
            {
                if (tile.Type == TileType.Grass)
                {
                    System.Random random = new System.Random();
                    int frequency = random.Next(0, 10);
                    if (effectedTiles.Count < amountEffectedTiles && frequency > 7)
                    {
                        effectedTiles.Add(tile);
                        //chunk.Tiles[(int)tile.Position.x, (int)tile.Position.z].Height += UnityEngine.Random.Range(-2, 2);
                        chunk.IncreaseTileHeight((int)tile.Position.x, (int)tile.Position.z, UnityEngine.Random.Range(-2f, 2f));
                    }
                }
            }
        }
    }

    //Should stop immediatly after finishing so it will just execute then stop
    public override void Stop(ref bool reset)
    {
        reset = false;
    }
}

//Instantiates birds with logic to steal plants and hurt animals
public class BirdAttack : Happening
{
    private GameObject birdPrefab;
    private int birdAmount;
    private bool started = false;
    private Vector3 startPos;
    private List<GameObject> birdList = new List<GameObject>();

    public BirdAttack(GameObject birdPrefab, int birdAmount)
    {
        this.birdPrefab = birdPrefab;
        this.birdAmount = birdAmount;
    }

    public override void Update()
    {
        if (!started) 
        { 
            for(int i = 0; i < birdAmount; i++) 
            { 
                GameObject bird = UnityEngine.Object.Instantiate(birdPrefab, startPos, Quaternion.identity);
                birdList.Add(bird);
            }
            started = true;
        }
    }

    public override void Stop(ref bool reset)
    {
        if(birdList.Count == 0) 
        {
            reset = false;
        }
    }
}

//Effects the plants and damages them over time if there isnet rain on them
public class WildFire : Happening
{
    private int effectedPlants;
    private ParticleSystem fireEffect;
    private bool canStart = false; 
    private List<Plant> effectedPlantsList = new List<Plant>();
    //private List<GameObject> effectsList = new List<GameObject>();
    private Dictionary<Plant, ParticleSystem> EffectsDictonary = new Dictionary<Plant, ParticleSystem>();
    private float currentTime = 0;
    private float deterioationTime = 10;
    private VFXManager vfx = VFXManager.Instance;

    public WildFire(int effectedPlants)
    { 
        this.effectedPlants = effectedPlants;
        fireEffect = vfx.GetParticleSystem(VFXenum.happening_WilfFire);
        
    }

    public override void Update()
    {
        if (!canStart) 
        {
            PlantManager plant = PlantManager.Instance;
            foreach(Plant activePlant in plant.Plants) 
            {
                if (activePlant.CanBeEaten && effectedPlants > effectedPlantsList.Count) 
                { 
                    effectedPlantsList.Add(activePlant);
                }
            }

            foreach(Plant activePlant in effectedPlantsList) 
            {
                if (effectedPlantsList.Count > 0)
                {
                    ParticleSystem effect = UnityEngine.Object.Instantiate(fireEffect, activePlant.transform);
                    effect.Play();
                    EffectsDictonary.TryAdd(activePlant, effect);
                }
            }

            canStart = true;
        }
        if (canStart) 
        {
            currentTime += Time.deltaTime;
            if (currentTime > deterioationTime) 
            { 
                foreach(Plant plant in effectedPlantsList) 
                {
                    if (plant.IsCloseToWater) //Is this how rain was assured?
                    {
                        EffectsDictonary.TryGetValue(plant, out var obj);
                        if (obj != null) 
                        {
                            UnityEngine.Object.Destroy(obj.gameObject);
                            EffectsDictonary.Remove(plant);
                        }
                        effectedPlantsList.Remove(plant);
                    }

                    if(plant == null) 
                    { 
                        effectedPlantsList.Remove(plant);
                    }
                    plant.DamagePlant(10f);
                }
                currentTime = 0;
            }
        }

    }
    public override void Stop(ref bool reset)
    {
        if(effectedPlantsList.Count == 0) 
        {
            foreach(Plant plant in effectedPlantsList) 
            {
                EffectsDictonary.TryGetValue(plant, out var obj);
                UnityEngine.Object.Destroy(obj.gameObject);
            }
            effectedPlantsList.Clear();
            EffectsDictonary.Clear();
            reset = false;
        }
    }
}

//Effects plants so you need more water for each plant
public class Drought : Happening
{
    private int plantsWithDrought;
    private float droughtEffect;
    private bool start = false;
    private float internalTimerMax = 240; //4 minutes
    private float currentTimer = 0; 

    public Drought(int plantWithDrought, float droughtEffect)
    {
        this.droughtEffect = droughtEffect;
        this.plantsWithDrought = plantWithDrought;
    }

    public override void Update()
    {
        if (!start) 
        { 
            PlantManager plantmanager = PlantManager.Instance;
            foreach(Plant plant in plantmanager.Plants) 
            {
                plant.IsCloseToWaterRange = 0.1f;
            }
        }
        currentTimer += Time.deltaTime;
      
    }
    public override void Stop(ref bool reset)
    {
        if (currentTimer > internalTimerMax)
        {
            PlantManager plantman = PlantManager.Instance;
            foreach(Plant p in plantman.Plants) 
            {
                p.IsCloseToWaterRange = p.InitialValues.IsCloseToWaterRange;
            }
            reset = false;
        }
    }
}


