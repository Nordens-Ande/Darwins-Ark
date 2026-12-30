using Assets.Enums.GameTransitions;
using Assets.Scripts.Environment;
using Assets.Scripts.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering;
//using UnityEngine.Tilemaps;

public class AnimalAI : MonoBehaviour, IBoatSpawning
{
    [Header("Animaltype")]
    [SerializeField] private GameObject animalObj;

    [Header("Utility points")]
    [Space]
    //Utility points
    [SerializeField] private float hunger = 0; //0-100
    [SerializeField] private float bossThreat = 0; //0-100
    [SerializeField] private float Happiness = 75; //0-100
    [SerializeField] private float matingSeason = 0; // 0-100
    [SerializeField] private float tired = 0; // 0-100

    [Header("Animal Stats")]
    [Space]
    //Animal stats
    [SerializeField] private float walkSpeed = 0.75f;
    [SerializeField] private float runSpeed = 1.3f;
    [SerializeField] private float waterSpeed = 0.5f;
    [SerializeField] private float damage = 20;
    [SerializeField] private float health = 100; //0-100
    [Header("hungerdeteration: How fast the animal should get hungry, adds every 10s")]
    [SerializeField] private float hungerDeteration = 1;
    [Header("MutationRate: How fast animal should mutate, , adds every 10s")]
    [SerializeField] private float MutationRate = 1;
    [SerializeField, ReadOnly] private float currentMutationValue = 0;
    [Header("MutationMax: The time mutation rate must add to before mutation happens")]
    [SerializeField] private float MutationMax = 60;

    private AnimalIcon icon;
    private int currentMood = 6;
    private int previousMood = 10;

    private bool hasSetActiveBiome = false;


    [Header("Timers")]
    [Space]
    //InternalTimer
    [SerializeField] private float maxIdleTime = 5f;
    [SerializeField, ReadOnly] private float currentIdleTime = 0;
    [SerializeField] private float maxAttackTime = 2;
    [SerializeField, ReadOnly] private float currentAttackTime = 0;
    [SerializeField] private float clockCycleTime = 10; //How long before points deteriate
    [SerializeField, ReadOnly] private float clockCycleTimeCurrent;
    [SerializeField] private float sleepTimeMax = 10;
    [SerializeField, ReadOnly] private float currentSleepTime = 0;
    private float standStillTimerMax = 0;
    private float standstillTimerCurrent = 0;

    [Header("Boss")]
    [Space]
    //bossFight
    [SerializeField] private float attackDistance = 0.1f;
    //private float seeBossRange = 10;
    private float seeBossRange = 15;

    //Seeds that animal can spawn
    [Header("Seeds that can spawn")]
    [SerializeField] private List<GameObject> poop;

    [Header("Seeds that can spawn")]
    [SerializeField] private GameObject poopPrefab;

    [Header("DebugMode")]
    [SerializeField] private bool TestMutation = false;

    //Manager instances 
    private TileManager tileManager;
    private TerraformManager terraformManager;
    private MutationManager mutationManager;
    private AnimalManager animalManager;
    private SoundManager soundManager;
    private VFXManager vfxManager;
    private BossManager bossManager;
    private GameManager gameManager;
    private LightningDeityManager lightningDeityManager;
    private BiomeManager biomeManger;
    private HappeningManager happeningsManager;
    private AnimalSelection selectionManager;
    private PlantManager plantManager;

    //Boat Spawning
    private bool unloaded = false;

    //Boss fighting
    private List<Boss> activeBosses;
    public bool ActiveBosses => activeBosses.Count > 0;
    private Vector3 currentBossPosition;
    private bool hasSetBossPath = false;

    //Traversing
    private Vector3 walkPoint;
    private bool hasSetPath = false;
    private float oceanHeight = 0.3f;

    //Find plant
    private int tileCheckSize = 3; //How many tiles animal should see plant
    private Tile currentTile;
    private Plant choosenPlant = null;

    //Idle
    private bool isIdle = false;

    //Mutations
    private bool hasMutated = false;
    private bool isMutated = false;
    private BiomeType elementType = BiomeType.Normal;
    private AnimalGUIInfo initialValues;
    private AnimalGUIInfo currentValues;
    private Texture2D skin = null;

    //MatingSeason
    private bool hasMate = false;
    private bool hasProcreated = false;
    private bool awaitMate = false;
    private bool hasSearchedForMate = false;
    private AnimalAI assignedMate = null;
    private bool grewUpOnIsland = false;
    private Vector3 grewUpPostion = Vector3.zero;
    private Vector3 localGrewUpPosition = Vector3.zero;

    //Utility AI
    private UtilityBrain<AnimalAI> utilityBrain;
    private List<UtilityAction<AnimalAI>> utilityChoosesList;

    //Actions for utility AI
    System.Action bossFightAction;
    System.Action procreateAction;
    System.Action leaveIslandAction;
    System.Action searchForFoodAction;
    System.Action walkAroundAction;
    System.Action sleepAction;

    //Leave 
    private bool isLeaving = false;
    private bool castLeaveEvent = false;
    private bool hasSetExit;
    private Vector3 leaveVec;
    private bool shouldBeDestroyed = false;

    //PathFinding
    private PathFinding pathFinder;
    private List<Tile> activePath;
    private Vector3 activePathTarget;
    private int pathStage = 0;

    //PopupBubble 
    [Header("Popup bubble")]
    [SerializeField] private GameObject popUpBubble;
    private bool HasPopupBubble = false;
    private GameObject currentPopUpBubble = null;
    private Canvas canvas;
    private List<GameObject> popupBubbles = new List<GameObject>();

    //Deity
    private int lightningHitCount = 0;

    public event Action<AnimalLeaveEventData> OnAnimalLeaveIsland;

    //Properties
    public Transform Transform => transform;

    public float BossThreat
    {
        get => bossThreat;
        set => bossThreat = value;
    }

    public bool HasMutated 
    { 
        get => hasMutated;
        set=> hasMutated = value;
    }

    public float WalkSpeed 
    {
        get => walkSpeed;
        set => walkSpeed = value;
    }

    public float RunSpeed 
    {
        get => runSpeed;
        set => runSpeed = value;   
    }

    public float DMG
    {
        get => damage;
        set => damage = value;
    }

    public float Health
    {
        get => health;
        set => health = value;
    }
    public float HungerDeteration
    {
        get => hungerDeteration;
        set => hungerDeteration = value;    
    }

    public float MatingSeason
    {
        get => matingSeason;
        set => matingSeason = value;
    }

    public float Tired 
    {
        get => tired;
        set => tired = value;
    }

    public float Hunger 
    {
        get => hunger;
        set => hunger = value;
    }

    public AnimalAI AssingedMate 
    {
        get => assignedMate;
        set => assignedMate = value;
    }

    public bool HasMate 
    { 
        get => hasMate;
        set => hasMate = value;
    }
    public bool AwaitMate 
    {
        get => awaitMate;
        set => awaitMate = value;
    }

    public bool HasProcreated 
    { 
        get=> hasProcreated;
        set => hasProcreated = value;
    }

    public float MutationRatefloat 
    { 
        get => MutationRate; 
        set => MutationRate = value;
    }

    public bool IsMutated 
    { 
        get => isMutated;
        set => isMutated = value;
    }

    public bool IsLeaving
    {
        get => isLeaving;
    }

    public bool ShouldBeDestroyed
    {
        get => shouldBeDestroyed;
    }

    public GameObject AnimalObj 
    {
        get => animalObj;
        set => animalObj = value;
    }

    public BiomeType ElementType 
    {
        get => elementType; 
        set => elementType = value;
    }

    public  AnimalGUIInfo InitialValues 
    { 
        get => initialValues;
        set => initialValues = value;
    }
    public AnimalGUIInfo CurrentValues 
    { 
        get => currentValues;
        set => currentValues = value;
    }

    public bool GrewUpOnIsland 
    {
        get => grewUpOnIsland;
        set => grewUpOnIsland = value;
    }

    public Vector3 GrewUpPosition 
    {
        get => grewUpPostion;
        set => grewUpPostion = value;
    }

    public Vector3 LocalGrewUpPosition 
    {
        get => localGrewUpPosition;
        set => localGrewUpPosition = value;
    }

    public AnimalIcon StateIcon 
    {
        get => icon;
        set => icon = value;
    }

    public Texture2D Skin 
    {
        get => skin;
        set => skin = value;
    }

    void Start()
    {
        canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
        MutationRate = 10;
        walkSpeed = 0.75f;
        runSpeed = 1.3f;
        waterSpeed = 0.30f;
        hungerDeteration = 10;
        lightningHitCount = 0;
        tired = 0;
        Happiness = 75;
        elementType = BiomeType.Normal;

        transform.localPosition = Vector3.zero;
        //initialValues = new AnimalGUIInfo(walkSpeed, runSpeed, damage, health, hungerDeteration, MutationRate, hunger, bossThreat, Happiness, matingSeason, tired);
        //currentValues = initialValues;
        tileManager = TileManager.Instance;
        terraformManager = TerraformManager.Instance;
        mutationManager = MutationManager.Instance;
        animalManager = AnimalManager.Instance;
        soundManager = SoundManager.Instance;
        vfxManager = VFXManager.Instance;
        bossManager = BossManager.Instance;
        gameManager = GameManager.Instance;
        lightningDeityManager = LightningDeityManager.Instance;
        happeningsManager = HappeningManager.Instance;
        biomeManger = BiomeManager.Instance;
        selectionManager = AnimalSelection.instance;
        plantManager = PlantManager.Instance;
        activeBosses = new List<Boss>();
        //maxAttackTime = 2;
        tileCheckSize = 1;
        BossThreat = 0;
        matingSeason = 0;
        MutationMax = 60;

        icon = gameObject.GetComponentInChildren<AnimalIcon>();

        activePath = new List<Tile>();
        pathFinder = new PathFinding();

        tileManager.ChunksCleaned += IslandIsTerraformed;
        terraformManager.ChunksModified += IslandIsTerraformed;
        
        lightningDeityManager.OnLightningTriggered += HitByLightning; //Added as subscriber to lightning
        //biomeManger.OnBiomeChange += ResetValuesOnBiomeChange;
        if(happeningsManager != null)
            happeningsManager.OnEarthQuake += IslandIsTerraformed;
        selectionManager.OnSelectionClick += DestroyAllInactive;

        InstantiateUtilityBrain();

        foreach(Boss boss in bossManager.BossList) // if there are active bosses when the animal spawns
        {
            if(!activeBosses.Contains(boss))
            {
                activeBosses.Add(boss);
                boss.HealthScript.OnBossDeath += BossDied;
            }
        }

        if (grewUpOnIsland) 
        {
            transform.position = grewUpPostion;
            transform.localPosition = localGrewUpPosition;
            unloaded = true;
        }
        else 
        {
            hungerDeteration = UnityEngine.Random.Range(8, 15);
        }

    }

    private void OnDestroy()
    {
        tileManager.ChunksCleaned -= IslandIsTerraformed;
        terraformManager.ChunksModified -= IslandIsTerraformed;
        lightningDeityManager.OnLightningTriggered -= HitByLightning; 
        biomeManger.OnBiomeChange -= ResetValuesOnBiomeChange;
        if (happeningsManager != null)
            happeningsManager.OnEarthQuake -= IslandIsTerraformed;
    }

    public bool Unload(Tile beachTile)
    {
        transform.position = beachTile.Position;
        unloaded = true;

        return true;
    }

    public void BossSpawned(BossSpawnedEventData data)
    {
        BossHealth bossHealth = data.Boss.gameObject.GetComponent<BossHealth>();
        bossHealth.OnBossDeath += BossDied;
        activeBosses.Add(data.Boss);
        //Debug.Log("boss spawned: count: " + activeBosses.Count);
    }

    public void BossDied(BossDeathEventData data)
    {
        data.Boss.OnBossDeath -= BossDied;
        Boss boss = data.Boss.gameObject.GetComponent<Boss>();
        activeBosses.Remove(boss);
        //Debug.Log("boss died: count: " + activeBosses.Count);
    }

    void Update()
    {
        if (!unloaded) return;

        if (!hasSetActiveBiome) 
        {
            if (biomeManger != null)
            {
                initialValues = new AnimalGUIInfo(walkSpeed, runSpeed, damage, health, hungerDeteration, MutationRate, hunger, bossThreat, Happiness, matingSeason, tired);
                currentValues = new AnimalGUIInfo(walkSpeed, runSpeed, damage, health, hungerDeteration, MutationRate, hunger, bossThreat, Happiness, matingSeason, tired);
                InitialBiomeValue();
                biomeManger.OnBiomeChange += ResetValuesOnBiomeChange;
            }
            hasSetActiveBiome = true;
        }

        if(icon == null) 
        {
            icon = gameObject.GetComponentInChildren<AnimalIcon>();
        }

        if (icon != null)
        {
            icon.CanStart = true;
        }

        if (gameManager.CurrentState == GameState.Playing && gameManager.CurrentMode != GameMode.Terraform) 
        {
            if (utilityBrain == null)
            {
                Debug.LogError("UtilityBrain == null : AnimalAI(line 349)");
                return;
            }
            utilityBrain.DecisionProcess();
            ClockCycleDeteriation();
        }

        if(Happiness <= 0) 
        {
            isLeaving = true;
        }

        if (icon != null)
        {
            SetCurrentIcon();
        }
    }

    //Creates and feeds all the possible action in relation to its value to the utility brain
    void InstantiateUtilityBrain() 
    {
        //Utility action defined
        bossFightAction = () => { BossFigth(); };
        procreateAction = () => { Procreate(); };
        leaveIslandAction = () => { LeaveIsland(); };
        searchForFoodAction = () => { SearchForFood(); };
        walkAroundAction = () => { PathfindingWalk(); };
        sleepAction = () => {Sleep(); };

        //UtilityActions with its containers 
        UtilityAction<AnimalAI> bossAction = new UtilityAction<AnimalAI>(new BossValueContainer(), bossFightAction);
        UtilityAction<AnimalAI> walkAction = new UtilityAction<AnimalAI>(new WalkAroundContainer(), walkAroundAction);
        UtilityAction<AnimalAI> leaveAction = new UtilityAction<AnimalAI>(new LeaveContainer(), leaveIslandAction);
        UtilityAction<AnimalAI> hungerAction = new UtilityAction<AnimalAI>(new HungryContainer(), searchForFoodAction);
        UtilityAction<AnimalAI> tiredAction = new UtilityAction<AnimalAI>(new TiredContainer(), sleepAction);
        UtilityAction<AnimalAI> procreationAction = new UtilityAction<AnimalAI>(new ProcreationContrainer(), procreateAction);
        utilityChoosesList = new List<UtilityAction<AnimalAI>> { bossAction, walkAction, leaveAction, hungerAction, tiredAction, procreationAction };

        utilityBrain = new UtilityBrain<AnimalAI>(utilityChoosesList, this);
    }

    //Simple deteriation of the utility points during game time      
    void ClockCycleDeteriation() 
    {
        clockCycleTimeCurrent += Time.deltaTime;
        if (clockCycleTimeCurrent > clockCycleTime) 
        {
            if(hunger < 100) 
            {
                hunger += hungerDeteration;
                float max = Mathf.Min(100, hunger);
                hunger = max;
            }

            if(tired < 100) 
            {
                tired += 2;
                float max = Mathf.Min(100, tired);
                tired = max;
            }

            if(matingSeason < 100) 
            {
                matingSeason += 1;
                float max = Mathf.Min(100, matingSeason);
                matingSeason = max;
            }

            if(hunger > 70 && Happiness > 0) 
            {
                Happiness -= 10;
                float max = Mathf.Max(0, Happiness);
                Happiness = max;
            }

            clockCycleTimeCurrent = 0;

            if(hunger < 60 && Happiness < 100) 
            {
                Happiness++;
            }

            //Testing if the mutations work
            if (TestMutation)
            {
                mutationManager.MutateAnimal_RandomMutation(this);
            }
        }

        if (hasMutated && !isMutated) 
        { 
            CheckMutationRate();
        }
    }

    //Now animals mutation dosent happen instantly, this method checks if the timer is done and then mutates after the MutationRate hits the MutationMax
    void CheckMutationRate() 
    {
        currentMutationValue += MutationRate * Time.deltaTime;
        if(currentMutationValue > MutationMax) 
        { 
            mutationManager.MutateAnimal_RandomMutation(this);
            vfxManager.GetSetAndDestroyVFX(VFXenum.anima_Mutation, this.gameObject.transform.position);
            soundManager.PlaySoundEffectAtVec3(transform.position, soundManager.GetAudioClipFromIndex(AudioType.mutation), 1, 100, 0.1f);
            isMutated = true;
        }
    }
    
    //Action methods
    void Idle() 
    {
        currentIdleTime += Time.deltaTime;
        if (currentIdleTime > maxIdleTime) 
        {
            currentIdleTime = 0;
            isIdle = false;
            pathStage = 0;
            PathfindingWalk();
        }
    }

    List<Vector2Int> GetAllTileOfType(TileType type) 
    {
        if (tileManager.islandChunks.Count == 0) return null;
        List<Vector2Int> tileList = new List<Vector2Int>();

        foreach (Chunk chunk in tileManager.islandChunks)
        {
            List<Vector2Int> temp = chunk.GetTiles(type).ToList();
            if (temp.Count != 0)
            {
                tileList.AddRange(temp);
            }
        }
        return tileList;
    }

    //Updated movement to chunk logic / will need modification if we want something other then square chunks so animals dont hoover between chunks 
    Vector3 FindWalkPoint()
    {
        if (tileManager.islandChunks.Count > 0)
        {
            List<Vector2Int> tileList = new List<Vector2Int>();
            tileList = GetAllTileOfType(TileType.Grass);
            int randomPos = UnityEngine.Random.Range(0, tileList.Count);
            Vector2Int choosenPosition = tileList[randomPos];
            Tile choosenTile = tileManager.GetTile(choosenPosition);
            Vector3 point = new Vector3(choosenTile.Position.x, choosenTile.Position.y /*+ transform.localScale.y / 2*/, choosenTile.Position.z);
            return point;
        }
        else
        {
            return new Vector3(0, 0, 0);
        }
    }

    Vector3 FindEdgeWalkPoint() 
    {
        if (tileManager.islandChunks.Count > 0)
        {
            List<Vector2Int> tileList = new List<Vector2Int>();
            tileList = GetAllTileOfType(TileType.Ocean);
            Vector2Int choosenPosition = tileList[0];
            if (tileList.Count > 0)
            {
                Vector3 animalPosition = new Vector3(transform.position.x, 0, transform.position.z);
                Vector2Int temp = tileList[0];
                float bestDistance = Vector3.Distance(new Vector3(temp[0], 0, temp[1]), animalPosition);
                foreach(Vector2Int i in tileList) 
                { 
                    if(Vector3.Distance(new Vector3(i[0], 0, i[1]), animalPosition) < bestDistance) 
                    {
                        temp = i;
                        bestDistance = Vector3.Distance(new Vector3(i[0], 0, i[1]), animalPosition);
                    }
                }
                choosenPosition = temp;
            }
            //int randomPos = UnityEngine.Random.Range(0, tileList.Count);
            //Vector2Int choosenPosition = tileList[randomPos];
            Tile choosenTile = tileManager.GetTile(choosenPosition);
            Vector3 point = new Vector3(choosenTile.Position.x, choosenTile.Position.y/* + transform.localScale.y / 2*/, choosenTile.Position.z);
            return point;
        }
        else
        {
            return new Vector3(0, 0, 0);
        }

    }

    //Method to decide which tile is traversable, used in pathfinding
    public bool TravesableTile(Tile tile) 
    {
        if (tile.Type == TileType.Ocean) return false;
        return true;
    }

    //Method to get a path from pathfining script. 
    List<Tile> PathfindingMovement(Vector3 target) 
    {
        Tile currentPos = tileManager.GetTile(transform.position);
        Tile targetPos = tileManager.GetTile(target);
        float maxHeightDifference = 0.5f;
        int iterations = 0;
        List<Tile> path = new List<Tile>();
        path = pathFinder.GetPathAStar(currentPos, targetPos, TravesableTile, maxHeightDifference, iterations);
        return path;
    }

    void IslandIsTerraformed(Chunk[] chunks) 
    {
        if(tileManager == null) return;
        //if (chunks == null) return;
        if (!unloaded) return;

        if (chunks.Contains(tileManager.GetChunk(transform.position)))
        {
            Vector3 newPosition = transform.position;
            newPosition.y = tileManager.GetTile(transform.position).Position.y;
            
            transform.position = newPosition;
        }

        if (gameManager.CurrentMode == GameMode.Terraform)
            return;

        if(walkPoint != null) 
        {
            activePath = PathfindingMovement(walkPoint);
            if(activePath != null) 
            {
                pathStage = 0;
                activePathTarget = activePath[pathStage].Position;
                PathfindingWalk();
            }
            else 
            {
                hasSetPath = false;
                isIdle = true;
                pathStage = 0;
                Idle();
                return;
            }
        }
    }

    //Upgraded walk method, with pathfinding 
    void PathfindingWalk()
    {

        //If animal is idle then idle and return
        if (isIdle)
        {
            Idle();
        }
        else
        {
            //Sets a new path if none is found
            if (!hasSetPath)
            {
                Vector3 temp = FindWalkPoint();
                if(temp == Vector3.zero || temp == null) 
                {
                    hasSetPath = false;
                    isIdle = true;
                    pathStage = 0;
                    Idle();
                    return;

                }
                walkPoint = temp;
                activePath = PathfindingMovement(temp);
                if (activePath != null)
                {
                    pathStage = 0;
                    activePathTarget = activePath[pathStage].Position;
                    hasSetPath = true;
                }
                else 
                {
                    hasSetPath = false;
                    isIdle = true;
                    pathStage = 0;
                    Idle();
                    return;
                }
            }
            //Checks distance between position and target in the list
            float distance = Vector3.Distance(tileManager.GetTile(transform.position).Position, activePath[pathStage].Position);

            if (distance < 1)
            {
                //If next in the list is the last then idle
                if (pathStage + 1 == activePath.Count)
                {
                    hasSetPath = false;
                    isIdle = true;
                    pathStage = 0;
                    Idle();
                    return;
                }
                //Otherwise go to next position
                else
                {
                    pathStage++;
                    Vector3 updatepath = new Vector3(activePath[pathStage].Position.x, activePath[pathStage].GetHeight()/* + transform.localScale.y / 2.5f*/, activePath[pathStage].Position.z);
                    activePathTarget = updatepath;
                }
            }
            //lastly just move towards the tileposition in the list
            else
            {
                if (activePath[pathStage] != null && hasSetPath && !WillCollideWithNeighbour())
                {
                    AnimalWalkMoveTowards(activePathTarget, walkSpeed);
                }
            }
        }
    }

    //Pathfinding but with set walkpoint
    void PathfindingWalkSetWalkpoint(Vector3 walkPoint, string parameter)
    {
        if(walkPoint != null)
        {
            if (!hasSetPath)
            {
                activePath = PathfindingMovement(walkPoint);
                if (activePath != null)
                {
                    pathStage = 0;
                    activePathTarget = activePath[pathStage].Position;
                    hasSetPath = true;
                }
                else
                {
                    if(parameter == "food") 
                    {
                        choosenPlant = null;
                    }
                    if(parameter == "mate") 
                    {
                        hasMate = false;
                        hasProcreated = false;
                        awaitMate = false;
                        hasSearchedForMate = true;

                        assignedMate.hasMate = false;
                        assignedMate.awaitMate = false;
                        assignedMate.hasSearchedForMate = true;
                        assignedMate.assignedMate = null;

                        assignedMate = null;

                    }
                    hasSetPath = false;
                    pathStage = 0;
                    PathfindingWalk();
                    return;
                }
            }
            float distance = Vector3.Distance(tileManager.GetTile(transform.position).Position, activePath[pathStage].Position);
            if (distance < 1)
            {
                if (pathStage + 1 == activePath.Count)
                {
                    hasSetPath = false;
                    isIdle = true;
                    pathStage = 0;
                    Idle();
                    return;
                }
                else
                {
                    pathStage++;
                    Vector3 updatepath = new Vector3(activePath[pathStage].Position.x, activePath[pathStage].GetHeight()/* + transform.localScale.y / 2.5f*/, activePath[pathStage].Position.z);
                    activePathTarget = updatepath;
                }
            }
            else
            {
                if (activePath[pathStage] != null && hasSetPath && !WillCollideWithNeighbour())
                {
                    AnimalWalkMoveTowards(activePathTarget, walkSpeed);
                }
            }
        }
        else 
        {
            PathfindingWalk();
        }
    }

    //Checks so the animals dosent collide
    bool WillCollideWithNeighbour() 
    { 
        if(Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 1.0f)) 
        {
            AnimalAI animal =hit.transform.GetComponent<AnimalAI>();
            if (animal == null)
            {
                return false;
            }
            else 
            {
                ////New seperation
                float seperationPower = 0.01f;
                Vector3 seperationDir = (transform.position - hit.transform.position).normalized;
                transform.position = new Vector3(transform.position.x + seperationDir.x * seperationPower, transform.position.y, transform.position.z + seperationDir.z * seperationPower);
                hit.transform.position = new Vector3(hit.transform.position.x - seperationDir.x * seperationPower, hit.transform.position.y, hit.transform.position.z - seperationDir.z * seperationPower);
                return true;
            }
        }
        else return false;
    }

    void WalkAround() 
    {
        if (isIdle) Idle();
        else 
        {
            if (!hasSetPath)
            {
                hasSetPath = true;
                walkPoint = FindWalkPoint();
            }

            if (Vector3.Distance(transform.position, walkPoint) < 1f)
            {
                hasSetPath = false;
                isIdle = true;
                Idle();
            }

            if (!WillCollideWithNeighbour())
            {
                AnimalWalkMoveTowards(walkPoint, WalkSpeed);
            }
        }
    }

    /// <summary>
    /// ////////////////////////////////////////////////////////////////////////////////////////////////////////////// SEARCHING FOOD METHODS
    /// </summary>
    /// <returns></returns>

    //Checks if animal has changed tile
    bool HasAnimalMovedTile() 
    { 
        if(currentTile == tileManager.GetTile(transform.position)) 
        {
            return false;
        }
        else 
        {
            currentTile = tileManager.GetTile(transform.position);
            return true;
        }
    }

    //Getting the surronding tiles around the animal
    //List<Tile> GetSurroundingTiles() 
    //{
    //    List<Tile> tileList = new List<Tile>();
    //    for(int i = -tileCheckSize; i < tileCheckSize; i++) 
    //    {
    //        for (int y = -tileCheckSize; y < tileCheckSize; y++) 
    //        {
    //            Vector2 position = new Vector2(transform.position.x + i, transform.position.z + y);
    //            Tile tile = tileManager.GetTile(position);
    //            if(tile != null) 
    //            {
    //                tileList.Add(tile);
    //            }
    //        }
    //    }
    //    return tileList;
    //}

    //Checks if surrounding tiles have plants and then sends them to be evaluated
    //void SurroundingPlants() 
    //{
    //    if (GetSurroundingTiles().Count == 0) return;

    //    List<Plant> currentPlantChoices = new List<Plant>();

    //    foreach(Tile tile in GetSurroundingTiles()) 
    //    {
    //        if (!tile.HasPlant) continue;

    //        if(!tile.CurrentPlant.CanBeEaten) continue;

    //        Plant plant = tile.CurrentPlant;

    //        float distance = Vector3.Distance(transform.position, plant.transform.position);

    //        if (plant.GetSmellStrengthAtTile(tileManager.GetTile(plant.transform.position)) > distance)
    //        {
    //            currentPlantChoices.Add(plant);
    //        }
    //    }
    //    if(currentPlantChoices.Count != 0) 
    //    {
    //        NearestPlantInList(currentPlantChoices);
    //    }
    //}

    ////Gets the plant that is closest to the animal
    //void NearestPlantInList(List<Plant> currentPlantChoices) 
    //{
    //    Plant optimalPlant = currentPlantChoices[0];
    //    float optimalDistance = Vector3.Distance(transform.position, optimalPlant.transform.position);

    //    foreach (Plant plant in currentPlantChoices)
    //    {
    //        float plantDistance = Vector3.Distance(transform.position, plant.transform.position);
    //        if (optimalDistance > plantDistance)
    //        {
    //            optimalPlant = plant;
    //            optimalDistance = plantDistance;
    //        }
    //    }

    //    SetPlantWalkPoint(optimalPlant);
    //}

    //Sets the animal walkpoint to the plant and sets the current plant to be consumed
    void SetPlantWalkPoint(Plant plant) 
    {
        choosenPlant = plant;
        walkPoint = plant.transform.position;
    }

    private Plant FindBestPlant()
    {
        Dictionary<Plant, float> plantSmellStrength = new Dictionary<Plant, float>();
        foreach(Plant plant in plantManager.Plants) // find all plants that have a strength larger than 0, save their strengths in the dictionary
        {
            if (!plant.CanBeEaten) continue;

            float plantSmell = plant.GetSmellStrengthAtTile(currentTile);

            if(plantSmell <= 0) continue; // too far away, or wind is in other direction which makes the smell smaller and could be less or equal to 0

            plantSmellStrength[plant] = plantSmell;
        }

        Plant bestPlant = null;
        float bestStrength = 0f;

        foreach (KeyValuePair<Plant, float> pair in plantSmellStrength)
        {
            if (pair.Value > bestStrength)
            {
                bestStrength = pair.Value;
                bestPlant = pair.Key;
            }
        }

        return bestPlant;
    }

    //Check surroundings for food, makes sure the animals still moves if it dosent find any
    void SearchForFood() 
    {
        Plant plant = null;
        if(choosenPlant == null)
        {
            plant = FindBestPlant();
        }
        if(HasAnimalMovedTile() && choosenPlant != null)
        {
            plant = FindBestPlant();
        }
        choosenPlant = plant;
        if(choosenPlant != null)
        {
            SetPlantWalkPoint(choosenPlant);
            PathfindingWalkSetWalkpoint(choosenPlant.transform.position, "food");
            float distance = Vector3.Distance(transform.position, choosenPlant.transform.position);
            if (distance < 2)
            {
                EatFood(choosenPlant);
                hasSetPath = false;
            }
        }
        else
        {
            PathfindingWalk();
        }

        ////checks if animal have moved and sets this tile to the current
        //if (choosenPlant == null && HasAnimalMovedTile())
        //{
        //    SurroundingPlants();
        //    currentTile = tileManager.GetTile(transform.position);
        //}
        //else
        //{
        //    //If plant is already set then just walk towards it and check if its in eating range
        //    //WalkAround();
        //    if (choosenPlant != null)
        //    {
        //        PathfindingWalkSetWalkpoint(choosenPlant.transform.position, "food");
        //        float distance = Vector3.Distance(transform.position, choosenPlant.transform.position);
        //        if (distance < 3)
        //        {
        //            EatFood(choosenPlant);
        //            hasSetPath = false;
        //        }
        //    }
        //    else if (choosenPlant == null)
        //    {
        //        //SurroundingPlants();
        //        //currentTile = tileManager.GetTile(transform.position);
        //        PathfindingWalk();
        //    }
        //}
    }

    //eatplant 
    void EatFood(Plant plant) 
    {
        Poop(plant);
        plant.EatPlant();
        soundManager.PlaySoundEffectAtVec3(transform.position, soundManager.GetAudioClipFromIndex(AudioType.cowEat), 1, 100, 0.1f);
        vfxManager.GetSetAndDestroyVFX(VFXenum.animal_eat, transform.position, new Vector3(-90, 0, 0));

        //animal will never have negative hunger, how much hunger they get back is based on the plants effectiveness modifier
        hunger = Mathf.Max(0, hunger - 50f * plant.hungerEffectivenessModifier); 
        choosenPlant = null;
    }

    //Will spawn plantseeds
    void Poop(Plant plant)
    {
        GameObject poopObj = Instantiate(poopPrefab, new Vector3
        (
            transform.position.x, 
            tileManager.GetTile(transform.position).Position.y + poopPrefab.transform.localScale.y / 3f, 
            transform.position.z), 
            Quaternion.Euler(new Vector3(0,0,-90))
        );

        //Decides the poop size 
        float poopSizeModifier = 0.5f;
        poopObj.transform.localScale *= poopSizeModifier;

        Poop poop = poopObj.GetComponent<Poop>();
        if(poop != null) 
        {
            poop.EatenSeed = plant.SourceSeed; // we take the seed now, the plant is destroyed right after this
            poop.ShouldMutate = isMutated;
        }
        return;
    }


    //Will walk to corner and die if unhappy
    //New with pathfinding
    void LeaveIsland()
    {
        if (!castLeaveEvent) 
        {
            OnAnimalLeaveIsland?.Invoke(new AnimalLeaveEventData(this));
        }
        castLeaveEvent = true;

        if (!hasSetPath && !hasSetExit)
        {
            vfxManager.UnSubscribe_StopContiniousPlay(this.gameObject);
            Vector3 temp = FindEdgeWalkPoint();
            if (temp == Vector3.zero)
            {
                hasSetPath = false;
                isIdle = true;
                pathStage = 0;
                PathfindingWalk();
                return;

            }
            walkPoint = temp;
            activePath = PathfindingMovement(temp);
            if (activePath != null)
            {
                pathStage = 0;
                activePathTarget = activePath[pathStage].Position;
                hasSetPath = true;
            }
            else
            {
                hasSetPath = false;
                isIdle = true;
                pathStage = 0;
                PathfindingWalk();
                return;
            }
        }
        if(tileManager.GetTile(transform.position).Position == null && !hasSetExit || pathStage == activePath.Count && !hasSetExit || tileManager.GetTile(transform.position).Type == TileType.Ocean)  
        { 
            hasSetExit = true;
            UnSubscribeOnDeath();
        }
        float distance = Vector3.Distance(tileManager.GetTile(transform.position).Position, activePath[pathStage].Position);

        if (distance < 1 && !hasSetExit)
        {
            if (pathStage + 1 == activePath.Count)
            {
                hasSetExit = true;
                tileManager.ChunksCleaned -= IslandIsTerraformed;
                terraformManager.ChunksModified -= IslandIsTerraformed;
            }
            else
            {
                pathStage++;
                Vector3 updatepath = new Vector3(activePath[pathStage].Position.x, activePath[pathStage].GetHeight()/* + transform.localScale.y / 2.5f*/, activePath[pathStage].Position.z);
                activePathTarget = updatepath;
            }
        }
        else if (hasSetExit) 
        {
            AnimalWalkInDirection(transform.forward, transform);

            if (tileManager.GetTile(transform.position) == null)
            {
                shouldBeDestroyed = true;
            }

        }
        else
        {
            if (activePath[pathStage] != null && hasSetPath && !WillCollideWithNeighbour())
            {
                AnimalWalkMoveTowards(activePathTarget, walkSpeed);
            }
        }
    }



    //Prototype can only handle one enemy in the sceen, can be changed later
    Boss GetNearestEnemy(List<Boss> bossList) 
    {
        //Method for getting the nearest enemy
        if (bossList.Count == 0 || bossList == null) 
        {
            return null;
        }
        Boss closestBoss = bossList[0];
        if (closestBoss == null) return null;
        float bestDistance = Vector3.Distance(transform.position, closestBoss.transform.position);
        foreach(Boss boss in bossList) 
        {
            if (boss == null) continue;
            if(closestBoss == boss) continue;

            float distance = Vector3.Distance(transform.position, boss.transform.position);
            if(distance < bestDistance) 
            { 
                closestBoss = boss;
                bestDistance = distance;
            }
        }

        BossMovement bossMovement = closestBoss.GetComponent<BossMovement>();

        if (closestBoss.IsLoaded) 
        {
            return null;
        }
        //If distance is to high then the animal shouldent "see" the boss
        if (Vector3.Distance(transform.position, closestBoss.transform.position) > seeBossRange)
        {
            //closestBoss.MovementScript.IsBossTraversable(bossTile);
            closestBoss = null;
            return closestBoss;
        }
        //More expensive calulation but if the boss isnet on a traversable tile (water) then the animal will ignore it
        else if (!bossMovement.IsBossTraversable(tileManager.GetTile(closestBoss.transform.position)))
        {
            closestBoss = null;
            return closestBoss;
        }
        return closestBoss;
    }

    void BossFigth() 
    {
        if (isLeaving) 
        { 
            LeaveIsland();
            return;
        }
        if (health > 25)
        {
            currentAttackTime += Time.deltaTime;
            Boss nearestBoss = GetNearestEnemy(activeBosses); //Gets the nearest enemy and chooses to attack it
            if(nearestBoss == null) 
            {
                PathfindingWalk(); //If nothing the animal should walk around
                return;
            }

            Vector3 bossposition = nearestBoss.transform.position;
            float distanceToBoss = Vector3.Distance(transform.position, bossposition);

            if (distanceToBoss > seeBossRange) 
            {
                PathfindingWalk();
                return;
            }
            if(nearestBoss.IsLeaving)
            {
                PathfindingWalk();
                return;
            }
            if(tileManager.GetTile(nearestBoss.transform.position).Type == TileType.Ocean) 
            {
                PathfindingWalk();
                return;
            }
            if(bossposition == Vector3.zero) 
            {
                PathfindingWalk();
                return;
            }

            PathFindingBossFight(bossposition, nearestBoss, distanceToBoss); 
        }
    }

    //New boss fight movement with pathfinding
    void PathFindingBossFight(Vector3 bossPosition, Boss nearestBoss, float distanceToBoss) 
    {

        if (!activeBosses.Contains(nearestBoss) || nearestBoss == null) 
        {
            nearestBoss = null;
            hasSetPath = false;
            hasSetBossPath = false;
            pathStage = 0;
            activePath.Clear();
            PathfindingWalk();
            return;
        }


        Vector3 failsafe = walkPoint;

        if (currentBossPosition != bossPosition || nearestBoss == null)
        {
            hasSetBossPath = false;
            currentBossPosition = bossPosition;
            walkPoint = bossPosition;
        }

        if (!hasSetBossPath)
        {
            //activePath.Clear();
            vfxManager.UnSubscribe_StopContiniousPlay(this.gameObject);
            Vector3 temp = bossPosition;
            walkPoint = temp;

            activePath = PathfindingMovement(temp);
            if (activePath != null)
            {
                pathStage = 0;
                activePathTarget = activePath[pathStage].Position;
                hasSetBossPath = true;
                currentBossPosition = temp;
            }
            else
            {
                walkPoint = failsafe;
                hasSetBossPath = false;
                //hasSetPath = false;
                //isIdle = true;
                //pathStage = 0;
                PathfindingWalk();
                return;
            }
        }

        if (nearestBoss.GetComponent<BossHealth>() == null || nearestBoss.GetComponent<BossHealth>().Health <= 0 || !activeBosses.Contains(nearestBoss))
        {
            nearestBoss = null;
            hasSetPath = false;
            hasSetBossPath = false;
            pathStage = 0;
            PathfindingWalk();
            return;
        }

        float distance = Vector3.Distance(tileManager.GetTile(transform.position).Position, activePath[pathStage].Position);

        if (distance < 0.1f)
        {
            if (distanceToBoss < attackDistance)
            {
                transform.LookAt(new Vector3(nearestBoss.transform.position.x, transform.position.y, nearestBoss.transform.position.z));
                if (currentAttackTime >= maxAttackTime)
                {
                    BossHealth bossHealth = nearestBoss.GetComponent<BossHealth>();
                    if (bossHealth != null)
                    {
                        bossHealth.TakeDamage(damage, true);
                        currentAttackTime = 0;
                        Vector3 rotation = Quaternion.LookRotation(-transform.position).eulerAngles;
                        vfxManager.GetSetAndDestroyVFX(VFXenum.animal_Attack, nearestBoss.transform.position, rotation);
                    } 
                }
                if(nearestBoss == null) 
                {
                    hasSetBossPath = false;
                }
                return;
            }
            else if (pathStage != activePath.Count)
            {
                pathStage++;
                Vector3 updatepath = new Vector3(activePath[pathStage].Position.x, activePath[pathStage].GetHeight()/* + transform.localScale.y / 2.5f*/, activePath[pathStage].Position.z);
                activePathTarget = updatepath;
            }
        }
        if (nearestBoss.gameObject == null || !activeBosses.Contains(nearestBoss))
        {
            hasSetPath = false;
            hasSetBossPath = false;
            pathStage = 0;
            activePath.Clear();
            PathfindingWalk();
            return;
        }
        if (pathStage == activePath.Count) return;

        if (activePath[pathStage] != null && hasSetBossPath && !WillCollideWithNeighbour() && pathStage + 1 != activePath.Count)
        {
            hasSetPath = false;
            AnimalWalkMoveTowards(activePathTarget, runSpeed);
        }
    }

    //DeityLogic
    void HitByLightning(LightningEventData data) 
    {
        if (!unloaded) return;
        if (isLeaving) return;
          
        Tile animalTile = tileManager.GetTile(transform.position);
        if (animalTile == data.Tile && lightningHitCount >= 1)
        {
            Debug.LogWarning("Happiness should be zero");
            vfxManager.UnSubscribe_StopContiniousPlay(this.gameObject);
            Happiness = 0;
        }
        else if (animalTile == data.Tile && lightningHitCount < 1) 
        {
            lightningHitCount++;
            Debug.LogWarning(lightningHitCount);
            tired = 100;
            lightningHitCount++;
        }

        //Needs work
        else //All animals scared of lightning
        {
            if (!data.MainLightning) return;

            Vector3 lightningPosNoY = new Vector3(data.Tile.Position.x, 0, data.Tile.Position.z); // skip the y coordinate
            Vector3 animalPosNoY = new Vector3(transform.position.x, 0, transform.position.z);

            float distanceToLightning = Vector3.Distance(lightningPosNoY, animalPosNoY);
            if (distanceToLightning > 15) return;

            //Debug.Log("close enough to the lightning");

            currentIdleTime = maxIdleTime;
            Vector3 walkAwayFromLightning = (animalPosNoY - lightningPosNoY).normalized;
            Vector3 walkpoint = new Vector3(walkAwayFromLightning.x, 0, walkAwayFromLightning.z) * 6;

            List<Tile> path = PathfindingMovement(animalPosNoY + walkpoint);

            if (path != null)
            {
                //Debug.Log(" found path away from lightning");
                activePath = path;
                pathStage = 0;
                activePathTarget = activePath[pathStage].Position;
                hasSetPath = true;
            }
            else
            {
                //hasSetPath = false;
                //isIdle = true;
                //pathStage = 0;
                //Idle();
                return;
            }

        }
    }


    //Method for making the animal stand in place
    void StandStill()
    {
        //Await the mate
        //Sleep
    }

    //Overload incase of wanting to play VFX on the animal when they stand still
    void StandStill(ParticleSystem VFX) 
    { 

    }

    void standstill(float waitTime) 
    { 
        standStillTimerMax = waitTime;
        standstillTimerCurrent += 1 * Time.deltaTime;

        if (standstillTimerCurrent > standStillTimerMax) 
        {
            standstillTimerCurrent = 0;
            //Anther utility value called shocked or something that can be called from deity powers
        }
    
    }

    void Sleep() 
    {
        StandStill();

        Vector3 spawn = transform.position + (transform.forward * 0.5f) + (transform.up); //spawns at the animals head
        vfxManager.Subscribe_ContinousPlay(this.gameObject, spawn, vfxManager.GetParticleSystem(VFXenum.animal_sleep));
        currentSleepTime += Time.deltaTime;
        if (currentSleepTime > sleepTimeMax)
        {
            tired = 0;
            currentSleepTime = 0;
            lightningHitCount = 0;
            vfxManager.UnSubscribe_StopContiniousPlay(this.gameObject);
        }
    }


    /// <summary>
    /// ///////////////////////////////////Procreation
    /// </summary>
    /// <returns></returns>

    //Future method for offspring and procreation
    public bool CanMate() 
    { 
        if(hasProcreated || awaitMate || hasMate) 
        { 
            return false;
        }
        else return true;
    }

    public void GetMate() 
    {
            
        List<AnimalAI> potentialMates = new List<AnimalAI>();
        //Debug.LogWarning(animalManager.Animals.Count);
        foreach(AnimalAI animal in animalManager.Animals) 
        {
            if (animal.CanMate() && animal.MatingSeason > 70 && animal != this) 
            {
                AnimalAI animalAI = animal;
                potentialMates.Add(animalAI);
            }
        }
        if (potentialMates.Count > 0) 
        { 
            int randomMate = UnityEngine.Random.Range(0, potentialMates.Count);
            AnimalAI assignedMate = potentialMates[randomMate];
            AssignMate(assignedMate);
        }
        else 
        {
            hasSearchedForMate = true;
        }
    }   

    //Can be called to assign mates in the animalManager, choices over animal procreation maybe chall be called in animalManager
    public void AssignMate(AnimalAI animal) 
    {
        hasMate = true;
        awaitMate = true;
        assignedMate = animal;
        animal.HasMate = true;
        animal.AssingedMate = this;
        animal.AwaitMate = false;
    } 

    //First draft over the procreate method
    void Procreate() 
    {
        if (!hasSearchedForMate) //No mate found need to wait for mate
        {
            hasSetPath = false;
            GetMate();
        }
        else if (hasMate && !awaitMate)
        {
            if (assignedMate == null) 
            {
                hasMate = false;
                awaitMate = false;
            }
            walkPoint = assignedMate.gameObject.transform.position;
            float distance = Vector3.Distance(transform.position, assignedMate.transform.position);

            if (distance < 2f)
            {
                vfxManager.GetSetAndDestroyVFX(VFXenum.animal_mate, transform.position);
                soundManager.PlaySoundEffectAtVec3(transform.position, soundManager.GetAudioClipFromIndex(AudioType.cowMoo), 1, 100, 0.1f);

                //Instantiate new animal
                Vector3 spawnPosition = new Vector3(transform.position.x, transform.position.y, transform.position.z);
                spawnPosition = spawnPosition - (transform.forward * 2);
                GameObject child = Instantiate(this.gameObject, spawnPosition, Quaternion.identity);
                AnimalAI childAi = child.GetComponent<AnimalAI>();
                AnimalChild chiildLogic = child.AddComponent<AnimalChild>();
                chiildLogic.Parent = this.gameObject;
                chiildLogic.ChildWalkSpeed = walkSpeed;
                childAi.enabled = false;
                child.transform.localScale *= 0.3f;
                chiildLogic.Parent1 = this;
                chiildLogic.Parent2 = assignedMate;
                //child.transform.SetParent(transform); //Will be fixed in childscript

                //Reset mating values
                matingSeason = 0;
                hasProcreated = true;
                assignedMate.MatingSeason = 0;
                assignedMate.HasProcreated = true;
                assignedMate.assignedMate = null;
                assignedMate = null;
                hasSetPath = false;
                return;
            }
            if (assignedMate != null)
            {
                PathfindingWalkSetWalkpoint(assignedMate.gameObject.transform.position, "mate");
            }
        }
        else if (hasProcreated) matingSeason = 0;
        else if (awaitMate) StandStill();
        else PathfindingWalk();

    }

    //Can be called to invoke bossfight
    public void SetThreatLevelMax() 
    {
        bossThreat = 1;
    }

    //Can be called to make animals have a set point
    public void AnimalWalkMoveTowards(Vector3 point, float speed) 
    {
        transform.LookAt(new Vector3(point.x, transform.position.y /*point.y*/, point.z));

        //Makes sure the animal stays at the tileheight its on
        Vector2 currentPostion = new Vector2(transform.position.x, transform.position.z);
        Tile currentTile = tileManager.GetTile(currentPostion);
        Vector3 newPoint = new Vector3(point.x, currentTile.GetHeight()/* + transform.localScale.y / 2.5f*/, point.z);

        //Test speed
        float activeSpeed = speed;
        transform.position = Vector3.MoveTowards(transform.position, newPoint, activeSpeed * Time.deltaTime);

        //Makes sure the animal moves fast enough to the top of the tile, otherwise it will move through the tile

        if (transform.position.y < currentTile.GetHeight()/* + transform.localScale.y / 2.5f*/)
        {
            transform.position += new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
        else if (transform.position.y > currentTile.GetHeight()/* + transform.localScale.y / 2.5f*/)
        {
            transform.position -= new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
    }

    public void AnimalWalkInDirection(Vector3 direction, Transform animalTransform) 
    {
        //transform.rotation = Quaternion.LookRotation(direction);
        animalTransform.LookAt(animalTransform.position + direction);
        Vector2 currentPostion = new Vector2((int)transform.position.x, (int)transform.position.z);
        Tile currentTile = tileManager.GetTile(currentPostion);
        transform.position += direction * Time.deltaTime;
        Vector3 heightCorrection = new Vector3(transform.position.x, currentTile.GetHeight() /*+ transform.localScale.y / 2*/, transform.position.z);
        Vector3.MoveTowards(transform.position, heightCorrection, walkSpeed * Time.deltaTime);


        if (currentTile.Type == TileType.Ocean && isLeaving)
        {
            if (transform.position.y < oceanHeight)
            {
                transform.position += new Vector3(0, 0.5f, 0) * Time.deltaTime;
            }
            else if (transform.position.y > oceanHeight)
            {
                transform.position -= new Vector3(0, 0.5f, 0) * Time.deltaTime;
            }
            return;
        }

        if (transform.position.y < currentTile.GetHeight() /*+ transform.localScale.y / 2*/)
        {
            transform.position += new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }
        else if (transform.position.y > currentTile.GetHeight() /*+ transform.localScale.y / 2*/)
        {
            transform.position -= new Vector3(0, 0.5f, 0) * Time.deltaTime;
        }

    }

    //Information given to a GUI, can be called to populate the UI with information of the animal
    public AnimalGUIInfo GetAnimalGUIInformation() 
    {
        AnimalGUIInfo info = new AnimalGUIInfo(walkSpeed, runSpeed, damage, health, hungerDeteration, MutationRate, hunger, bossThreat, Happiness, matingSeason, tired);
        return info;
    }

    //Improved popuplogic where popup is on canvas
    public void InstantiatePopUp()
    {
        AnimalGUIInfo displayInfo = GetAnimalGUIInformation();
        if (popUpBubble != null && !HasPopupBubble)
        {
            PopupScript popScript = popUpBubble.GetComponent<PopupScript>();
            if (popScript != null)
            {
                GameObject bubble = Instantiate(popUpBubble, canvas.transform);
                bubble.transform.SetAsFirstSibling();
                PopupScript bubblePopup = bubble.GetComponent<PopupScript>();
                if (bubblePopup != null)
                {
                    bubblePopup.Target = this.gameObject.transform;
                    bubblePopup.AddAnimalToButton(this.gameObject);
                    string state = GetCurrentState();
                    bubblePopup.SetPopupValues(displayInfo, state);
                }
                HasPopupBubble = true;
                currentPopUpBubble = bubble;
                popupBubbles.Add(bubble);
                StartCoroutine(PopRemove(bubble));
            }
        }
    }

    void SetCurrentIcon()
    {
        if (icon == null)
        {
            Debug.Log("Cant find icon holder");
        }
        if (Happiness < 20)
        {
            icon.SetAnimalIcon(AnimalIconType.leaving);
            currentMood = 1;
        }
        else if (tired > 60)
        {
            icon.SetAnimalIcon(AnimalIconType.sleeping);
            currentMood = 2;
        }
        else if (hasSetBossPath)
        {
            icon.SetAnimalIcon(AnimalIconType.angry);
            currentMood = 3;
        }
        else if (hunger > 50)
        {
            icon.SetAnimalIcon(AnimalIconType.hungry);
            currentMood = 4;
        }
        else if (matingSeason > 69)
        {
            icon.SetAnimalIcon(AnimalIconType.mating);
            currentMood = 5;
        }
        else if (Happiness > 70)
        {
            icon.SetAnimalIcon(AnimalIconType.happy);
            currentMood = 6;
        }
        else
        {
            icon.SetAnimalIcon(AnimalIconType.happy);
            currentMood = 6;
        }

        if(currentMood != previousMood && unloaded) 
        { 
            previousMood = currentMood;
            icon.SetIconAsActive();
        } 
    }

    string GetCurrentState() 
    { 
        if(Happiness < 20) 
        {
            return "Unhappy";
        }
        else if(hasSetBossPath) 
        {
            return "Attacking";
        }
        else if(hunger > 50) 
        {
            return "Searching for Food";
        }
        else if(matingSeason > 69) 
        {
            return "Mating call";
        }
        else if(tired > 60) 
        {
            return "Is sleepy";
        }
        else if(Happiness > 70)
        {
            return "Happy";
        }
        else 
        {
            return "Looking around";
        }

    }

    public void DestroyAllInactive(PopupScript popup) 
    {
        if (!HasPopupBubble) return;
        if (HasPopupBubble)
        {
            foreach (var bubble in popupBubbles)
            {
                if(popup == null) 
                {
                    Destroy(bubble);
                }
                else if (bubble != popup.gameObject)
                {
                    Destroy(bubble);
                }
                else if (bubble == popup.gameObject) 
                {
                    return;
                }
            }
            HasPopupBubble = false;
        }
    }

    public void IntentionalyDestroyBubble() 
    {
        if (!HasPopupBubble) return;
        if (HasPopupBubble)
        {
            foreach (var bubble in popupBubbles)
            {
                Destroy(bubble);
            }
            HasPopupBubble = false;
        }
    }


    IEnumerator PopRemove(GameObject bubble) 
    {
        yield return new WaitForSeconds(10);
        if (HasPopupBubble && bubble != null)
        {
            currentPopUpBubble = null;
            HasPopupBubble = false;
            DestroyPopUp(bubble);
        }
        
    }

    void DestroyPopUp(GameObject bubble) 
    {
        Destroy(bubble);
    }

    //If we decide to have animals lose health
    public void TakeDMG(float amount) 
    { 
        health -= amount;
        if(health < 0) 
        {
            Happiness = 0;
            isLeaving = true;
            OnAnimalLeaveIsland?.Invoke(new AnimalLeaveEventData(this));
        }
    }

    public void UnSubscribeOnDeath()
    {
        tileManager.ChunksCleaned -= IslandIsTerraformed;
        terraformManager.ChunksModified -= IslandIsTerraformed;
        lightningDeityManager.OnLightningTriggered -= HitByLightning;
        biomeManger.OnBiomeChange -= ResetValuesOnBiomeChange;
        if (happeningsManager != null)
            happeningsManager.OnEarthQuake -= IslandIsTerraformed;
        bossManager.OnBossSpawned -= BossSpawned;
        foreach(Boss boss in activeBosses)
        {
            boss.HealthScript.OnBossDeath -= BossDied;
        }
    }

    // Makes happiness public for AnimalMoodIndicator.cs
    public float GetHappiness()
    {
        return Happiness;
    }

    //For later standstill when deity to call it
    public void InvokeStandStill(float time) 
    {
        StandStill();
    }

    public void InvokeMutation() 
    { 
        if(CurrencyManager.Instance.DnaPoints >= 100) 
        {
            hasMutated = true;
            CurrencyManager.Instance.SpendDnaPoints(100);
            UIMessageManager.Instance.ShowMessage("Animal is mutating", 3);
        }
        else 
        {
            UIMessageManager.Instance.ShowMessage("Not enough DNA points", 3);
        }
    }

    public void NewInitialValue(float walkSpeed, float runSpeed, float damage, float health, float 
        hungerDeteration, float MutationRate, float hunger, float bossThreat, float Happiness, float matingSeason, float tired) 
    {
        initialValues = new AnimalGUIInfo(walkSpeed, runSpeed, damage, health, hungerDeteration, MutationRate, hunger, bossThreat, Happiness, matingSeason, tired);
    }

    void ResetValuesOnBiomeChange(BiomeType type) 
    {
        ApplyInitialValues();
        float changeValue = biomeManger.BiomeEffect.GetValueChange(type, elementType);
        biomeManger.BiomeEffect.ResetAnimalValue(changeValue, this);
    }

    void InitialBiomeValue() 
    {
        ApplyInitialValues();
        float changeValue = biomeManger.BiomeEffect.GetBiomeValue(elementType);
        biomeManger.BiomeEffect.ResetAnimalValue(changeValue, this);
    }

    void ApplyInitialValues() 
    {
        walkSpeed = initialValues.WalkSpeed;
        runSpeed = initialValues.RunSpeed;
        damage = initialValues.Damage;
        hungerDeteration = initialValues.HungerDeteration;
        MutationRate = initialValues.MutationRate;
    }

    public void AssignCurrentInitialValues() 
    { 
        currentValues.WalkSpeed = initialValues.WalkSpeed;
        currentValues.RunSpeed = initialValues.RunSpeed;
        currentValues.Damage = initialValues.Damage;
        currentValues.HungerDeteration = initialValues.HungerDeteration;
        currentValues.MutationRate = initialValues.MutationRate;
    }
}
