using Assets.Enums.GameTransitions;
using Assets.Scripts.Environment;
using Assets.Scripts.Managers;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using TMPro;
using Unity.VisualScripting;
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
    [SerializeField] private bool RandomHappeningInterval = false; //If random interval is true then there is a ranom minute interval between happenings
    [SerializeField] private int minRandomInterval;
    [SerializeField] private int maxRandomInterval;
    private bool HasCurrentHappening = false;
    private bool ActivateCurrentHappening = false;
    [Header("Bird attack")]
    [SerializeField] private GameObject birdPrefab;
    [SerializeField] private int birdAmount;
    private List<GameObject> birdlist = new List<GameObject>();
    [Header("Fog of war")]
    [SerializeField] private float intensity;
    [SerializeField] private float leangth;
    [Header("EarthQuake")]
    [SerializeField] int amountEffectedTiles;
    [Header("Wild fire")]
    //[SerializeField] int effectedPlants;
    [Header("Drought")]
    [SerializeField] private int plantsWithDrought;
    [SerializeField] private float droughtEffect;
    private List<Happening> possibleHappinings = new List<Happening>();
    private Happening currentHappening;
    [Header("UI info")]
    [SerializeField] private GameObject happeningInfo;
    [SerializeField] private float happeningInfoSeconds = 4f; // how long the info is shown if the player doesn't close it
    [SerializeField] string targetCanvasName = "Canvas"; // name of the canvas gameobject in the scene
    [SerializeField] private Canvas activeCanvas;

    //Debug values
    [Header("Debug values")]
    [SerializeField] private bool ActivateHappening = true;
    [SerializeField] private bool DebugModeActive = false;
    [SerializeField] private bool triggerBirdAttack = false;
    [SerializeField] private bool triggerFogOfWar = false;
    [SerializeField] private bool triggerEartquake = false;
    [SerializeField] private bool triggerWildFire = false;
    [SerializeField] private bool triggerDrought = false;

    private ParticleSystem fireEffect;
    private ParticleSystem fogOfWarEffect;
    VFXManager vfx;

    private bool isFogOfWarActive = false;


    private bool hasPopulatedList = false;
    //Managers
    TileManager tileManager;
    GameManager gameManager;

    public event System.Action<Chunk[]> OnEarthQuake;

    public List<GameObject> BirdAiList 
    {
        get => birdlist;
        set => birdlist = value;
    }
    public bool IsFoWActive 
    { 
        get=> isFogOfWarActive;
        set => isFogOfWarActive = value;
    }

    void Start()
    {
        vfx = VFXManager.Instance;
        gameManager = GameManager.Instance;
        //fireEffect = vfx.GetParticleSystem(VFXenum.happening_WilfFire);
        //fogOfWarEffect = vfx.GetParticleSystem(VFXenum.happening_FogOfWar);
        possibleHappinings = new List<Happening>();
        tileManager = TileManager.Instance;
        currentClockCycle = 0;
        //PopulateHappenings();
        HasCurrentHappening = false;
        ActivateCurrentHappening = false;
        internalClockCycle = setIntervalSpeed * 60;

        activeCanvas = GameObject.Find("Canvas").GetComponent<Canvas>();
    }

    // Update is called once per frame
    void Update()
    {
        if (ActivateHappening)
        {
            if (gameManager.CurrentState == GameState.Playing && gameManager.CurrentMode != GameMode.Terraform)
            {
                if (!hasPopulatedList)
                {
                    //fireEffect = vfx.GetParticleSystem(VFXenum.happening_WilfFire);
                    //fogOfWarEffect = vfx.GetParticleSystem(VFXenum.happening_FogOfWar);
                    PopulateHappenings();
                    hasPopulatedList = true;
                }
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
        }

        //this is a fix for the canvas always disapairing for this script
        FindTargetCanvas();
        if (activeCanvas == null)
        {
            Debug.LogWarning($"GenernalVisualSelection: could not find an active canvas named '{activeCanvas}' in the scene.");
        }

    }


    void FindTargetCanvas()
    {
        GameObject found = GameObject.Find(targetCanvasName); // has to be active
        if (found != null)
        {
            activeCanvas = found.GetComponent<Canvas>();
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
            BirdAttack birdAttack = new BirdAttack(birdPrefab, birdAmount,birdlist);
            currentHappening = birdAttack;
            HasCurrentHappening = true;
            triggerBirdAttack = false;
        }
        else if (triggerFogOfWar) 
        {
            FogOfWar fogOfWar = new FogOfWar(intensity, leangth, fogOfWarEffect);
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
            WildFire wildFire = new WildFire();// (effectedPlants, fireEffect);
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
                currentClockCycle = 0;
                SetNewHappening();
            }
        }
        else if(ActivateCurrentHappening)
        {
            currentHappening.Update();
            currentHappening.Stop(ref HasCurrentHappening);
        }
    }

    void SetNewHappening() 
    {
        if (RandomHappeningInterval)
        {
            currentClockCycle = 0;
            int newClockCycleMax = UnityEngine.Random.Range(minRandomInterval * 60, maxRandomInterval * 60); // between 3min and 5min a happening will accure 
            internalClockCycle = newClockCycleMax;
            HasCurrentHappening = true;
            TriggerHappening();
        }
        else
        {
            HasCurrentHappening = true;
            currentClockCycle = 0;
            TriggerHappening();
        }

    }

    void TriggerHappening() 
    {
        if (possibleHappinings.Count > 0)
        {
            int randomHappening = UnityEngine.Random.Range(0, possibleHappinings.Count);
            currentHappening = possibleHappinings[randomHappening];
            GUIHappeningInfo(currentHappening.Name);
            Debug.LogWarning(currentHappening.ToString());
            return;
        }
    }

    void PopulateHappenings() 
    {
        BirdAttack birdAttack = new BirdAttack(birdPrefab, birdAmount, birdlist);
        FogOfWar fogOfWar = new FogOfWar(intensity, leangth, fogOfWarEffect);
        EarthQuake earthQuake = new EarthQuake(amountEffectedTiles, tileManager);
        WildFire wildFire = new WildFire();//(effectedPlants,fireEffect);
        Drought drought = new Drought(plantsWithDrought, droughtEffect);
        currentHappening = fogOfWar;
        
        possibleHappinings.Add(fogOfWar);
        possibleHappinings.Add(wildFire);
        possibleHappinings.Add(birdAttack);
        possibleHappinings.Add(earthQuake);
        possibleHappinings.Add(drought);
    }

    void GUIHappeningInfo(string name) 
    {
        GameObject info = Instantiate(happeningInfo, activeCanvas.transform, false);
        info.transform.SetParent(activeCanvas.transform, false);
        info.transform.SetAsFirstSibling();
        TextMeshProUGUI text = info.GetComponentInChildren<TextMeshProUGUI>();       
        text.text = name;
        ActivateCurrentHappening = false;
        StartCoroutine(DestroyInfo(info));
    }

    IEnumerator DestroyInfo(GameObject info) 
    {
        HappeningInfoPopup popup = info.GetComponent<HappeningInfoPopup>();
        float timeShown = 0f;

        // wait until the time is up, or until the player presses the close button
        while (timeShown < happeningInfoSeconds)
        {
            if (popup != null && popup.IsClosed)
            {
                break;
            }

            timeShown += Time.deltaTime;
            yield return null;
        }

        // the happening starts when the info is gone
        ActivateCurrentHappening = true;
        Destroy(info.gameObject);
    }
    //IEnumerator DelayHappening() 
    //{ 
    //    yield return new WaitForSeconds(5);
    //    ActivateCurrentHappening = true;
    //}

    //void ShowHappeningUI(Happening happening) 
    //{
    //    switch (happening) 
    //    {
    //        case EarthQuake earthQuake:
    //            GUIHappeningInfo("New event happening: EarthQuake");
    //            break;
    //        case WildFire wildFire:
    //            GUIHappeningInfo("New event happening: Wildfire");
    //            break;
    //        case BirdAttack birdAttack:
    //            GUIHappeningInfo("New event happening: Birdattack");
    //            break;
    //        case FogOfWar fogOfWar:
    //            GUIHappeningInfo("New event happening: Fog of war");
    //            break;
    //        case Drought drought:
    //            GUIHappeningInfo("New event happening: Drought");
    //            break;
    //    }
    //}

}

//All possible happenings classes
public abstract class Happening
{
    public abstract string Name{ get; set; }
    //Updates the logic of the happening
    public abstract void Update();

    //Sees if the logic is done and then reset so the happening is marked as complete
    public abstract void Stop(ref bool reset);
}

//Fogs the screen for harder vision
public class FogOfWar : Happening
{
    public override string Name { get => name; set => name = value; }

    private string name = "New happening: Fog of war";
    private float intensity;
    private float leangth;
    private bool HasInstatiatedEffect = false;
    private float currentTime = 0;
    private bool Done;
    List<ParticleSystem> instantiatedOBJ = new List<ParticleSystem>();
    //private ParticleSystem instantiatedObj = null;
    VFXManager vfxManager = VFXManager.Instance;
    ParticleSystem particleEffect;
    HappeningManager h = HappeningManager.Instance;

    public FogOfWar(float intensity, float leangth, ParticleSystem effect)
    {
        this.intensity = intensity;
        this.leangth = leangth;
        this.particleEffect = effect;
    }

    public override void Update()
    {

        if (!HasInstatiatedEffect) 
        {
            //particleEffect = vfxManager.GetParticleSystem(VFXenum.happening_FogOfWar);
            ////Camera cam = Camera.main;
            //ParticleSystem effect = UnityEngine.Object.Instantiate(particleEffect, cam.transform);
            //effect.transform.SetParent(cam.transform, false);
            //effect.transform.SetAsFirstSibling();
            //HasInstatiatedEffect=true;
            //ParticleSystem sys = effect;
            //instantiatedOBJ.Add(sys);
            ////instantiatedObj = effect;
            ///

            particleEffect = vfxManager.GetParticleSystem(VFXenum.happening_FogOfWar);
            //ParticleSystem effect = UnityEngine.Object.Instantiate(particleEffect, new Vector3(-25,20,-25), Quaternion.Euler(new Vector3(-90,0,0)));
            ParticleSystem effect = UnityEngine.Object.Instantiate(particleEffect, new Vector3(0,15,0), Quaternion.Euler(new Vector3(-90,0,0)));
            HasInstatiatedEffect = true;
            ParticleSystem sys = effect;
            instantiatedOBJ.Add(sys);


        }
        if (HasInstatiatedEffect) 
        {
            h.IsFoWActive = true;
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
            if (instantiatedOBJ.Count > 0)
            {
                UnityEngine.Object.Destroy(instantiatedOBJ[0]);
            }
            instantiatedOBJ.Clear();
            HasInstatiatedEffect = false;
            currentTime = 0;
            Done = false;
            h.IsFoWActive = false;
            reset = false;
        }
    }
}

//Changes the tiles height
public class EarthQuake : Happening
{
    public override string Name { get => name; set => name = value; }
    private string name = "New happening: EarthQuake";
    private int amountEffectedTiles;
    private List<Tile> effectedTiles;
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
        effectedTiles = new List<Tile>();
        if(tilemanager == null) 
        {
            Debug.LogWarning("Problem");
        }
        float time = 0.5f;
        float intensity = 1f;
        vfx.ShakeCamera(time, intensity); //Shake the camare to give simulation that the ground shakes

        if(tilemanager.chunks.Count < 1) 
        {
            return;
        }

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
                        if (tilemanager.GetTile(tile.Position.x, tile.Position.z).GetHeight() > -2)
                        {
                            chunk.IncreaseTileHeight((int)tile.Position.x, (int)tile.Position.z, UnityEngine.Random.Range(-0.2f, 2f));
                        }
                        else 
                        {
                            chunk.IncreaseTileHeight((int)tile.Position.x, (int)tile.Position.z, UnityEngine.Random.Range(0, 2f));
                        }
                    }
                }
            }
        }
        //Chunk[] temp = new Chunk[0];
        if (effectedTiles.Count > 0)
        {
            happeningManager.OnInvokeEarthQuake();
        }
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
    public override string Name { get => name; set => name = value; }
    private string name = "New happening: BirdAttack";
    private GameObject birdPrefab;
    private int birdAmount;
    private bool started = false;
    private Vector3 startPos = new Vector3(40, 15, 0);
    private List<GameObject> birdList = new List<GameObject>();

    public BirdAttack(GameObject birdPrefab, int birdAmount, List<GameObject> birdList)
    {
        this.birdPrefab = birdPrefab;
        this.birdAmount = birdAmount;
        this.birdList = birdList;
    }

    public override void Update()
    {
        if (!started) 
        { 
            for(int i = 0; i < birdAmount; i++) 
            {
                Vector3 randomPos = new Vector3(startPos.x + UnityEngine.Random.Range(-5, 5), startPos.y, startPos.z + UnityEngine.Random.Range(-5, 5));
                GameObject bird = UnityEngine.Object.Instantiate(birdPrefab, randomPos, birdPrefab.transform.rotation);
                birdList.Add(bird);
            }
            started = true;
        }
    }

    public override void Stop(ref bool reset)
    {
        if(birdList.Count == 0) 
        {
            started = false;
            reset = false;
        }
    }
}

//Effects the plants and damages them over time if there isnet rain on them
public class WildFire : Happening
{
    public override string Name { get => name; set => name = value; }
    private string name = "New happening: WildFire";
    private int minAffectedPlantsRange = 2;
    private int maxAffectedPlantsRange = 4;
    //private ParticleSystem fireEffect;
    private bool canStart = false; 
    //private List<Plant> effectedPlantsList = new List<Plant>();
    //private List<GameObject> effectsList = new List<GameObject>();
    //private Dictionary<Plant, ParticleSystem> EffectsDictonary = new Dictionary<Plant, ParticleSystem>();
    //private float currentTime = 0;
    //private float deterioationTime = 10;
    //private VFXManager vfx = VFXManager.Instance;
    private TileManager tileManager;
    private PlantManager plantManager;

    //public WildFire(int effectedPlants, ParticleSystem fireEffect)
    //{ 
    //    this.effectedPlants = effectedPlants;
    //    this.fireEffect = fireEffect;
        
    //}

    public WildFire()
    {
        tileManager = TileManager.Instance;
        plantManager = PlantManager.Instance;
    }

    public override void Update()
    {
        if (!canStart) 
        {
            if (plantManager == null) plantManager = PlantManager.Instance;
            if(plantManager == null)
            {
                Debug.LogWarning("plantManager null in wildfire");
                return;
            }

            List<Plant> plantsShuffled = plantManager.Plants;
            for (int i = plantsShuffled.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (plantsShuffled[i], plantsShuffled[j]) = (plantsShuffled[j], plantsShuffled[i]);
            }

            int plantsToBeSetOnFire = UnityEngine.Random.Range(minAffectedPlantsRange, maxAffectedPlantsRange);
            int fireCount = 0;
            foreach(Plant plant in plantsShuffled)
            {
                if (fireCount >= plantsToBeSetOnFire) break;
                if(plant.FireScript.StartFire()) // returns true if plant was successfully set on fire
                {
                    fireCount++;
                }
            }



            //fireEffect = vfx.GetParticleSystem(VFXenum.happening_WilfFire);
            //PlantManager plant = PlantManager.Instance;
            //foreach(Plant activePlant in plant.Plants) 
            //{
            //    if (activePlant.CanBeEaten && !activePlant.CurrentTile.IsWetFromRain && effectedPlants > effectedPlantsList.Count) 
            //    { 
            //        effectedPlantsList.Add(activePlant);
            //    }
            //}
            //if(effectedPlantsList.Count < 1) 
            //{
            //    return;
            //}

            //foreach(Plant activePlant in effectedPlantsList) 
            //{
            //    if (effectedPlantsList.Count > 0)
            //    {
            //        ParticleSystem effect = UnityEngine.Object.Instantiate(fireEffect, activePlant.transform.position, Quaternion.Euler(-90,0,0));
            //        effect.Play();
            //        EffectsDictonary.TryAdd(activePlant, effect);
            //    }
            //}

            //canStart = true;
        }
        //if (canStart) 
        //{
        //    currentTime += Time.deltaTime;
        //    if (currentTime > deterioationTime) 
        //    { 
        //        for(int i = effectedPlantsList.Count - 1; i >= 0; i--)
        //        {
        //            Plant plant = effectedPlantsList[i];
        //            if (tileManager.GetTile(plant.transform.position).IsWetFromRain && plant != null) //Is this how rain was assured?
        //            {
        //                effectedPlantsList.Remove(plant);
        //                EffectsDictonary.TryGetValue(plant, out var obj);
        //                if (obj != null) 
        //                {
        //                    //EffectsDictonary.Remove(plant);
        //                    //UnityEngine.Object.Destroy(obj);
        //                    UnityEngine.Object.Destroy(obj.gameObject);
        //                    EffectsDictonary.Remove(plant);
        //                }
        //            }
        //            if (plant != null)
        //            {
        //                EffectsDictonary.TryGetValue(plant, out ParticleSystem obj);
        //                if (obj != null)
        //                    UnityEngine.Object.Destroy(obj.gameObject);
        //                EffectsDictonary.Remove(plant);
        //                plant.DamagePlant(100f);
        //                effectedPlantsList.Remove(plant);
        //            }
        //            if (plant == null) 
        //            { 
        //                effectedPlantsList.Remove(plant);
        //            }
        //        }
        //        currentTime = 0;
        //    }
        //}
    }
    public override void Stop(ref bool reset)
    {
        canStart = false;
        reset = false;
        //if(effectedPlantsList.Count < 1) 
        //{
        //    foreach(Plant plant in effectedPlantsList) 
        //    {
        //        EffectsDictonary.TryGetValue(plant, out var obj);
        //        UnityEngine.Object.Destroy(obj.gameObject);
        //    }
        //    effectedPlantsList.Clear();
        //    EffectsDictonary.Clear();
        //    canStart = false;
        //    reset = false;
        //}
    }
}

//Effects plants so you need more water for each plant
public class Drought : Happening
{
    public override string Name { get => name; set => name = value; }
    private string name = "New happening: Drought";
    private int plantsWithDrought;
    private float droughtEffect;
    private bool start = false;
    private float internalTimerMax = 10; //10 seconds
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
            start = false;
            reset = false;
        }
    }
}


