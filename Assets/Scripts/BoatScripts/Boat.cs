using Assets.Scripts.Environment;
using NUnit.Framework.Constraints;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using UnityEngine;
using static Plant;

public interface IBoatSpawning
{
    public Transform Transform
    {  get; }

    public bool Unload(Tile beachTile);
}

public class Boat : MonoBehaviour
{
    public enum BoatType
    {
        PickUp,
        DropOff
    }
    
    PathFinding pathFinding;

    enum BoatSequence // what step of the journey we are at
    {
        MoveTowardsRotationTile,
        Rotate,
        MoveTowardsTargetTile,
        AtTargetTile,
        LeavingTowardsRotationTile,
        RotateToLeave,
        Leave
    }

    private BoatType type;

    private BoatSequence step = BoatSequence.MoveTowardsRotationTile;
    private bool boatFinished = false;
    private bool atBeachTile = false;

    private Tile beachTile; // beach tile where object will be dropped off
    private Tile targetTile; // tile where the boat will stop, 1 or 2 tiles away from beach
    private Tile rotationTile; //tile where the boat will stop and rotate towards the beach

    private Tile startTile; // start and end tile of boat 

    private Tile currentTile;
    private Tile nextTile;

    private List<Tile> path;
    private int pathStage = 0;

    private float maxMovementSpeed = 5;
    private float minMovementSpeed = 1f;

    private float distanceFromCoast = 3f; // make not hardcoded if weird later
    private const float boatPosY = 0.5f;

    private Quaternion initialRotation;
    [SerializeField] private GameObject loadPos;
    private IBoatSpawning loadObject; //object on boat, animal or boss

    public bool AtBeachTile => atBeachTile;
    public bool BoatFinished => boatFinished;
    public BoatType Type => type;
    public GameObject LoadPos => loadPos;
    public Quaternion InitialRotation => initialRotation;
    public IBoatSpawning LoadObject
    {
        get => loadObject;
        set => loadObject = value;
    }

    public void Initialize(Tile beachTile, Tile startTile, BoatType type) // constructor called from BoatManager after a boat is instantiated
    {
        pathFinding = new PathFinding();
        path = new List<Tile>();
        pathStage = 0;

        this.beachTile = beachTile;
        this.startTile = startTile;
        this.type = type;
        currentTile = startTile;
        targetTile = SetTargetTile();
        rotationTile = SetRotationTile();

        CreatePath();
        SetNextTile(path[pathStage]);

        initialRotation = Quaternion.LookRotation(nextTile.Position - currentTile.Position);
        transform.rotation = initialRotation;

        //ApplyBoatModel();
    }

    //public void SetBoatModel(BoatModel model)
    //{
    //    currentBoatModel = model;
    //    ApplyBoatModel();
    //}

    //void ApplyBoatModel()
    //{
    //    animalBoatModel.SetActive(currentBoatModel == BoatModel.Animal);
    //    bossBoatModel.SetActive(currentBoatModel == BoatModel.Boss);
    //}





    void SetNextTile(Tile nextTile)
    {
        this.nextTile = nextTile;
    }

    bool IsBoatTraversable(Tile tile)
    {
        if (tile.Type != TileType.Ocean)
        {
            return false;
        }

        float minimumDistanceFromCenter = IslandNoise.Instance.MaxIslandRadius + distanceFromCoast;
        float distanceFromCenter = Vector3.Distance(tile.Position, Vector3.zero);
        if (distanceFromCenter < minimumDistanceFromCenter)
        {
            return false;
        }

        return true;
    }

    Tile SetTargetTile()
    {
        Vector3 bPos = beachTile.Position;
        float x = Mathf.Abs(bPos.x);
        float z = Mathf.Abs(bPos.z);

        if (x > z)
        {
            if(bPos.x < 0)
            {
                return TileManager.Instance.GetTile(bPos.x - 2, bPos.z);
            }
            else
            {
                return TileManager.Instance.GetTile(bPos.x + 2, bPos.z);
            }
            
        }
        else
        {
            if (bPos.z < 0)
            {
                return TileManager.Instance.GetTile(bPos.x, bPos.z - 2);
            }
            else
            {
                return TileManager.Instance.GetTile(bPos.x, bPos.z + 2);
            }
        }
    }

    Tile SetRotationTile()
    {
        Vector3 tPos = targetTile.Position;
        float x = Mathf.Abs(tPos.x);
        float z = Mathf.Abs(tPos.z);

        Vector3 direction;
        if(x > z)
        {
            //rotationTile = TileManager.Instance.GetTile(tPos.x + (((Mathf.Abs(tPos.x) / tPos.x) * distanceFromCoast) + 2), tPos.z);
            direction = new Vector3((Mathf.Abs(tPos.x) / tPos.x), 0, 0);
        }
        else
        {
            //rotationTile = TileManager.Instance.GetTile(tPos.x, tPos.z + (((Mathf.Abs(tPos.z) / tPos.z) * distanceFromCoast) + 2));
            direction = new Vector3(0, 0, (Mathf.Abs(tPos.z) / tPos.z));
        }

        Tile tile = null;
        int iterations = (int)(IslandNoise.Instance.MaxIslandRadius + distanceFromCoast) * 2 + 1; //+1 for safe measure (:
        for (int i = 1; i < iterations; i++)
        {
            tile = TileManager.Instance.GetTile(tPos + direction * i);
            if(tile == null)
            {
                continue;
            }
            if(!IsBoatTraversable(tile))
            {
                continue;
            }

            return tile;
        }
        return tile;
    }

    List<Tile> CalculatePath()
    {
        List<Tile> path = new List<Tile>();
        
        path = pathFinding.GetPathAStarForBoat(startTile, rotationTile, IsBoatTraversable);
        //Debug.Log("path count" + path.Count);

        //for (int i = path.Count - 1; i >= 0; i--) // remove all tiles except every 10th to make path more fluent
        //{
        //    if (i <= pathFinding.ChunkNodeCount) continue;

        //    if(i == 0)
        //        path.RemoveAt(i);

        //    if (i != 0)
        //    {
        //        if (i % 8 != 0)
        //        {
        //            path.RemoveAt(i);
        //        }
        //    }
        //}

        if(path[path.Count - 1] == rotationTile)
            path.RemoveAt(path.Count - 1);

        return path;
    }

    void CreatePath()
    {
        List<Tile> calculatedPath = CalculatePath(); // return a path from spawn to the rotationTile, consisting of a few Vector3 points

        path.Clear();
        path.AddRange(calculatedPath);
        path.Add(rotationTile);
        path.Add(targetTile);
        path.Add(rotationTile);
        calculatedPath.Reverse();
        path.AddRange(calculatedPath);
        path.Add(startTile);
    }

    public void LeaveBeachTile()
    {
        UpdateStepFromUnload();
    }

    void DecideAction()
    {
        if (step == BoatSequence.MoveTowardsRotationTile || step == BoatSequence.MoveTowardsTargetTile || step == BoatSequence.LeavingTowardsRotationTile || step == BoatSequence.Leave)
        {
            BoatMove();
        }
        else if (step == BoatSequence.Rotate || step == BoatSequence.RotateToLeave)
        {
            BoatRotate();
        }
        else if (step == BoatSequence.AtTargetTile)
        {
            if(type == BoatType.DropOff)
            {
                BoatUnload();
            }
        }
    }

    void UpdateStepFromMove()
    {
        if(currentTile == rotationTile && step == BoatSequence.MoveTowardsRotationTile)
        {
            step = BoatSequence.Rotate;
        }
        else if (currentTile == targetTile && step == BoatSequence.MoveTowardsTargetTile)
        {
            if(loadObject != null)
            {
                loadObject.Transform.SetParent(null);
            }
            atBeachTile = true;
            step = BoatSequence.AtTargetTile;
        }
        else if (currentTile == rotationTile && step == BoatSequence.LeavingTowardsRotationTile)
        {
            step = BoatSequence.RotateToLeave;
        }
        else if(currentTile == startTile && step == BoatSequence.Leave)
        {
            boatFinished = true;
        }
    }

    void UpdateStepFromRotate()
    {
        if(currentTile == rotationTile && step == BoatSequence.Rotate)
        {
            step = BoatSequence.MoveTowardsTargetTile;
        }
        else if(currentTile == rotationTile && step == BoatSequence.RotateToLeave)
        {
            step = BoatSequence.Leave;
        }
    }

    void UpdateStepFromUnload()
    {
        step = BoatSequence.LeavingTowardsRotationTile;
    }

    bool CheckIfReachedNextTile(bool goingBackwards)
    {
        Vector3 toTarget = nextTile.Position - transform.position;
        
        if (goingBackwards)
        {
            return Vector3.Dot(transform.forward, toTarget) >= 0f;
        }
        return Vector3.Dot(transform.forward, toTarget) <= 0f;
    }

    float DecideSpeed()
    {
        float movementSpeed = maxMovementSpeed;
        if(currentTile == null || nextTile == null)
        {
            Debug.Log("current or next tile == null: Boat.cs: DecideSpeed()");
            return movementSpeed;
        }
        float maxDistance = Vector3.Distance(currentTile.Position, nextTile.Position);
        float distance = Vector3.Distance(transform.position, nextTile.Position);
        float d = distance / maxDistance;
        if (nextTile == rotationTile && step == BoatSequence.MoveTowardsRotationTile) //slow down as we are arriving to rotation tile
        {
            return Mathf.Lerp(minMovementSpeed, maxMovementSpeed, d);
        }
        else if(step == BoatSequence.LeavingTowardsRotationTile || step == BoatSequence.MoveTowardsTargetTile) //speed up until halfway then slowdown
        {
            if (d >= 0.5f)
            {
                return Mathf.Lerp(minMovementSpeed, maxMovementSpeed, (1f - d) * 2f);
            }
            else
            {
                return Mathf.Lerp(minMovementSpeed, maxMovementSpeed, d * 2f);
            }
        }
        else if(currentTile == rotationTile && step == BoatSequence.Leave) // accelerate for 3 tiles
        {
            maxDistance = 3f;
            distance = Vector3.Distance(transform.position, currentTile.Position);
            d = Mathf.Clamp01(distance / maxDistance);
            return Mathf.Lerp(minMovementSpeed, maxMovementSpeed, d);
        }

        return movementSpeed;
    }

    void BoatMove()
    {
        bool goingBackwards = false;

        //decide speed
        float movementSpeed = DecideSpeed();

        //move and rotate
        Vector3 nextPos = nextTile.Position;
        nextPos.y = boatPosY;

        Vector3 direction = nextPos - transform.position;
        direction.Normalize();

        Vector3 moveDirection = transform.forward;

        if (step == BoatSequence.LeavingTowardsRotationTile)
        {
            goingBackwards = true;
            direction = -direction;
            moveDirection = -moveDirection;
        }
        if(!(direction.sqrMagnitude < 0.0001f))
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 35f * Time.deltaTime);
        }

        transform.position = Vector3.MoveTowards(transform.position, transform.position + moveDirection, movementSpeed * Time.deltaTime);

        //check if reached tile
        if(CheckIfReachedNextTile(goingBackwards))
        {
            currentTile = nextTile;
            pathStage++;

            if (pathStage < path.Count)
            {
                SetNextTile(path[pathStage]);
            }
                
            UpdateStepFromMove();
        }
    }

    bool CheckIfReachedRotation(Quaternion rotation)
    {
        return Quaternion.Angle(transform.rotation, rotation) < 1f;
    }

    void BoatRotate()
    {
        Vector3 nextPos = nextTile.Position;
        nextPos.y = boatPosY;
        Vector3 direction = nextPos - transform.position;

        direction.Normalize();
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 30f * Time.deltaTime);

        if(CheckIfReachedRotation(targetRotation))
        {
            transform.rotation = targetRotation;
            UpdateStepFromRotate();
        }
    }

    void BoatUnload()
    {
        if (loadObject == null) UpdateStepFromUnload();
        if(loadObject.Unload(beachTile))
        {
            UpdateStepFromUnload();
        }
    }

    void Update()
    {
        DecideAction();
    }
}
