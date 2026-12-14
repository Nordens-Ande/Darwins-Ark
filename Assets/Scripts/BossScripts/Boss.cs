using UnityEngine;
using System;
using Assets.Scripts.Environment;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Unity.VisualScripting;

public class Boss : MonoBehaviour, IBoatSpawning
{
    private enum BossType
    {
        Plant,
        Animal,
        Terraform
    }

    [SerializeField] private BossType bossType;
    [SerializeField] private GameObject boatPrefab;

    private BossTypeManager bossTypeManager;

    private TileManager tileManager = TileManager.Instance;
    private AnimalManager animalManager = AnimalManager.Instance;
    private BoatManager boatManager = BoatManager.Instance;

    public Transform Transform => transform;

    private BossHealth healthScript;

    private PathFinding pathFinder;
    private BossMovement movementScript;

    private BossLeaveState leaveState;
    private bool unloaded;
    private bool isLeaving;
    private bool isLoaded = false;
    private Boat leaveBoatObject = null;

    //ai
    private List<BossAIState> AIStates;
    [SerializeField, ReadOnly] private BossAIState currentState;

    [SerializeField] private float sightDistanceToAnimals;
    [SerializeField] private float sightDistanceToTiles;
    [SerializeField] private float attackTime;

    private List<Tile> closestAttackTilePath; //used to cache the path to the closest plant, river or animal, decreases A star pathfinding calls #optimization

    public BossTypeManager BossTypeManager => bossTypeManager;
    public PathFinding PathFinder => pathFinder;
    public BossHealth HealthScript => healthScript;
    public BossMovement MovementScript => movementScript;
    public float SightDistanceToAnimals => sightDistanceToAnimals;
    public float SightDistanceToTiles => sightDistanceToTiles;
    public float AttackTime => attackTime;
    public List<Tile> ClosestAttackTilePath
    {
        get { return closestAttackTilePath; }
        set { closestAttackTilePath = value; }
    }
    public bool IsLeaving
    {
        get { return isLeaving; }
        set { isLeaving = value; }
    }
    public bool IsLoaded => isLoaded;

    public bool DebugScores => false;


    private static readonly Unity.Profiling.ProfilerMarker BossUpdateMarker =
    new Unity.Profiling.ProfilerMarker("Boss.Update");


    void Awake()
    {
        healthScript = gameObject.GetComponent<BossHealth>();
        movementScript = gameObject.GetComponent<BossMovement>();
    }

    void Start()
    {
        leaveState = new BossLeaveState();
        transform.localPosition = Vector3.zero;
        pathFinder = new PathFinding();
        movementScript.PathFinder = pathFinder;
        unloaded = false;
        sightDistanceToAnimals = 10;
        sightDistanceToTiles = 20;
        attackTime = 3;

        switch(bossType)
        {
            case BossType.Plant:
                bossTypeManager = gameObject.GetComponent<BossPlantManager>();
                break;

            case BossType.Animal:
                bossTypeManager = gameObject.GetComponent<BossAnimalManager>();
                break;

            case BossType.Terraform:
                bossTypeManager = gameObject.GetComponent<BossTerraManager>();
                break;
        }

        bossTypeManager.Initialize(this);

        AIStates = gameObject.GetComponents<BossAIState>().ToList();
        if(AIStates == null)
            AIStates = new List<BossAIState>();

        foreach (BossAIState state in AIStates)
            state?.Initialize(this);

        currentState = null;
    }

    public bool Unload(Tile beachTile)
    {
        transform.position = beachTile.Position;
        unloaded = true;

        return true;
    }

    public bool LoadOntoBoat()
    {
        transform.SetParent(leaveBoatObject.LoadPos.transform);
        transform.localPosition = Vector3.zero;
        transform.rotation = leaveBoatObject.LoadPos.transform.rotation;
        isLoaded = true;
        return true;
    }

    public bool IsLeaveBoat(Boat boat)
    {
        if (leaveBoatObject == null) return false;
        if(boat == leaveBoatObject) return true;
        return false;
    }

    private Tile GetSpawnTileForBoat()
    {
        float spawnDistanceFromCenter = (tileManager.ChunkGridSize.x * tileManager.ChunkSize / 2) - 6;
        float angle = UnityEngine.Random.Range(0, Mathf.PI * 2);
        Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        Vector3 spawnPos = direction.normalized * spawnDistanceFromCenter;
        spawnPos = new Vector3((int)spawnPos.x, 0, (int)spawnPos.z);
        //Debug.Log("boat spawn: " + spawnPos);
        Tile spawnTile = tileManager.GetTile(spawnPos);
        return spawnTile;
    }

    private Tile GetBeachTileForBoat()
    {
        List<Tile> possibleTiles = new List<Tile>();

        foreach (Chunk chunk in tileManager.islandChunks)
        {
            foreach (Vector2Int tilePos in chunk.GetTiles(TileType.Beach))
            {
                float x = Mathf.Abs(tilePos.x);
                float z = Mathf.Abs(tilePos.y);
                Vector2Int oceanTilePos;
                if (x > z)
                {
                    if (tilePos.x < 0)
                    {
                        oceanTilePos = new Vector2Int(tilePos.x - 1, tilePos.y);
                    }
                    else
                    {
                        oceanTilePos = new Vector2Int(tilePos.x + 1, tilePos.y);
                    }

                }
                else
                {
                    if (tilePos.y < 0)
                    {
                        oceanTilePos = new Vector2Int(tilePos.x, tilePos.y - 1);
                    }
                    else
                    {
                        oceanTilePos = new Vector2Int(tilePos.x, tilePos.y + 1);
                    }
                }

                Tile oceanTile = tileManager.GetTile(oceanTilePos);
                if (oceanTile == null) continue;

                if (oceanTile.Type == TileType.Ocean)
                {
                    possibleTiles.Add(tileManager.GetTile(tilePos.x, tilePos.y));
                }
            }
        }

        if (possibleTiles.Count <= 0)
        {
            return null;
        }

        Tile bossTile = tileManager.GetTile(transform.position);
        if(bossTile == null)
        {
            return null;
        }

        List<Tile> orderedList = possibleTiles.OrderByDescending(tile => Vector2.Distance(bossTile.GridPosition, tile.GridPosition)).ToList();
        List<Tile> path;
        for (int i = 0; i < orderedList.Count; i++)
        {
            path = movementScript.PathFinder.GetPathAStar(bossTile, orderedList[i], movementScript.IsBossTraversableBeach, movementScript.MaxHeightDifference, 0);
            if (path != null)
            {
                movementScript.CurrentPath = path;
                return orderedList[i];
            }
        }

        return null;
    }

    private Boat SpawnBoatToLeave()
    {
        Tile startTile = GetSpawnTileForBoat();
        Tile beachTile = GetBeachTileForBoat(); // this also sets the bosses path to that tile
        if (startTile == null)
        {
            healthScript.TakeDamage(healthScript.MaxHealth, false);
            return null;
        }
        if (beachTile == null)
        {
            healthScript.TakeDamage(healthScript.MaxHealth, false);
            return null;
        }
        Vector3 spawnPosition = startTile.Position;
        spawnPosition.y = 0.5f;

        GameObject boat = Instantiate(boatPrefab, spawnPosition, Quaternion.identity);
        Boat boatScript = null;
        if (boat != null)
        {
            boatScript = boat.GetComponent<Boat>();
            if (boatScript != null)
            {
                boatScript.Initialize(beachTile, startTile, Boat.BoatType.PickUp);
                boatManager.AddToList(boatScript);
            }
        }
        return boatScript;

    }

    public void Leave()
    {
        isLeaving = true;
        leaveBoatObject = SpawnBoatToLeave();
        if(leaveBoatObject == null)
        {
            healthScript.TakeDamage(healthScript.MaxHealth, false);
            return;
        }
        leaveState.Initialize(this, leaveBoatObject);
    }

    List<BossAIState> EvaluateStates()
    {
        List<BossAIState> states = AIStates;
        states = states.OrderByDescending(state => state.Evaluate()).ToList();
        return states;
    }

    void Update()
    {
        using(BossUpdateMarker.Auto())
        {
            if (!unloaded || isLoaded) return;

            if (!isLeaving && bossTypeManager.CheckToLeave())
            {
                Leave();
            }

            if (isLeaving && !isLoaded)
            {
                leaveState.Tick();
                return;
            }

            if (currentState == null) // as the boss arrives on beach, hopefully not after that (:
            {
                bossTypeManager.OnTick();
                List<BossAIState> statesOrdered = EvaluateStates();

                for (int i = 0; i < statesOrdered.Count; i++)
                {
                    if (statesOrdered[i].OnEnterState())
                    {
                        currentState = statesOrdered[i];

                        return;
                    }
                }
            }

            if (currentState == null)
            {
                Debug.Log("bossAI state null");
                return;
            }
            //Debug.Log("current state can be interupted: " + currentState.CanBeInterupted);
            if (!currentState.CanBeInterupted)
            {
                currentState.Tick();
                return;
            }

            bossTypeManager.OnTick();
            List<BossAIState> statesOrderedByScore = EvaluateStates();

            for (int i = 0; i < statesOrderedByScore.Count; i++)
            {
                if (currentState == statesOrderedByScore[i]) //if first iteration is same state as current no need to continue;
                {
                    if (currentState.TaskCompleted)
                    {
                        currentState.OnExitState();
                        if (currentState.OnEnterState())
                        {
                            //Debug.Log("reentered same state " + currentState.ToString());   
                            break;
                        }
                    }
                    else
                    {
                        currentState.Tick();
                        break;
                    }
                }
                else if (statesOrderedByScore[i].OnEnterState())
                {
                    //Debug.Log("new boss state " + statesOrderedByScore[i].ToString());
                    currentState.OnExitState();
                    currentState = statesOrderedByScore[i];
                    //Debug.Log("currentState changed to: " + currentState.ToString());
                    break;
                }
                else
                {
                    //Debug.Log("cant enter state " + statesOrderedByScore[i].ToString());
                }
            }
        }
        
    }

    public void OnDestroy()
    {
        if (leaveBoatObject != null)
        {
            Destroy(leaveBoatObject.gameObject);
        }
    }
}
