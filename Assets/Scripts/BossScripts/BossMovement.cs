using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using Assets.Scripts.Environment;

public class BossMovement : MonoBehaviour
{
    private TileManager tileManager = TileManager.Instance;
    private WindDeityManager windDeityManager = WindDeityManager.Instance;

    private PathFinding pathFinder;
    private List<Tile> currentPath;

    [SerializeField] private float movementSpeed;
    private float waterSpeedMultiplier = 0.66f; // 2/3 of normal movement speed in water
    private float windSpeedMultiplier = 0.5f; // half of normal movement speed in full head on wind
    [SerializeField] private float maxHeightDifference;

    private int pathStage;

    public PathFinding PathFinder
    {
        get { return pathFinder; }
        set { pathFinder = value; }
    }

    public List<Tile> CurrentPath
    {
        get { return currentPath; }
        set { currentPath = value;  pathStage = 0; } //Debug.Log("currentPath boss: " + currentPath.Count);
    }
    
    public float MaxHeightDifference => maxHeightDifference;

    void Start()
    {
        currentPath = new List<Tile>();
        movementSpeed = 2;
        maxHeightDifference = 0.5f;
        pathStage = 0;
    }

    public bool IsBossTraversableBeach(Tile tile) //allows traversing beach tiles
    {
        if (tile.Type == TileType.Ocean) return false;
        return true;
    }

    public bool IsBossTraversable(Tile tile)
    {
        if (tile.Type == TileType.Lake) return false;
        if (tile.Type == TileType.Ocean) return false;
        return true;
    }

    public bool SetPath(Tile targetTile, System.Func<Tile, bool> traversable)
    {
        currentPath = pathFinder.GetPathAStar(tileManager.GetTile(transform.position), targetTile, traversable, maxHeightDifference, 0);
        if(currentPath == null) return false;
        //Debug.Log("currentPath boss: " + currentPath.Count);
        pathStage = 0;
        return true;
    }

    public bool SetPathFromBeachToGrass()
    {
        currentPath = pathFinder.GetPathFromBeachToGrass(tileManager.GetTile(transform.position), IsBossTraversableBeach, maxHeightDifference);
        if (currentPath == null) return false;
        pathStage = 0;
        return true;
    }

    bool CheckIfReachedNextTile(Tile nextTile)
    {
        return Vector3.Distance(transform.position, nextTile.Position) < 0.03f;
    }

    bool CheckIfNextTileIsTargetTile(Tile nextTile)
    {
        return nextTile == currentPath[currentPath.Count - 1];
    }

    private float DecideMovementSpeed(Tile nextTile)
    {
        float speed = movementSpeed;
        Tile currentTile = currentPath[pathStage];
        //water related
        if((nextTile.Type == TileType.Lake || nextTile.Type == TileType.River) || (currentTile.Type == TileType.Lake || currentTile.Type == TileType.River)) // if any tile (current or next) is water move slower
        {
            speed = movementSpeed * waterSpeedMultiplier;
        }

        //wind related
        if(currentTile.WindStrength > 0 || nextTile.WindStrength > 0)
        {
            Vector3 movementDir = nextTile.Position - currentTile.Position;
            movementDir.y = 0;
            movementDir = movementDir.normalized;
            Vector3 averageWind = ((currentTile.WindDirection.normalized * currentTile.WindStrength) + (nextTile.WindDirection.normalized * nextTile.WindStrength)) * 0.5f;
            float windEffect = Vector3.Dot(averageWind, movementDir) / windDeityManager.MaxWindStrength;
            speed *= 1f + windEffect * windSpeedMultiplier;
        }
        return speed;
    }

    public (bool, bool) BossMove()
    {
        if(currentPath == null) return (false, false);
        if(currentPath.Count == 0) return (false, false);

        Tile target = null;
        if(currentPath.Count <= 1)
        {
            return (true, true);
        }
        else
        {
            target = currentPath[pathStage + 1];
        }
        
        transform.position = Vector3.MoveTowards(transform.position, target.Position, DecideMovementSpeed(target) * Time.deltaTime);

        Rotate((target.Position - currentPath[pathStage].Position).normalized);

        if(CheckIfReachedNextTile(target))
        {
            transform.position = target.Position;
            if(CheckIfNextTileIsTargetTile(target))
            {
                //Debug.Log("Reached target tile");
                return (true, true);
            }
            pathStage++;
            return (false, true);
        }
        return (false, false);
    }

    void Rotate(Vector3 direction)
    {
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    void Update()
    {

    }
}
