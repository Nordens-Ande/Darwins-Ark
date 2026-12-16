using UnityEngine;
using Assets.Scripts.Environment;
using System.Collections.Generic;

public class BossMainMenu : MonoBehaviour
{
    TileManager tileManager;
    Chunk concreteChunk;
    Vector2Int signTile;

    private Tile targetTile;
    private Tile currentTile;

    private float movementSpeed = 2;
    private int moveRange = 5; // range of how many tiles we move in a straight line
    private Vector2Int previousDirection;

    private bool initialized = false;

    void Start()
    {
        
    }

    private void Initialize()
    {
        tileManager = TileManager.Instance;
        if (tileManager == null) Debug.Log("tilemanager null for main menu boss");
        else
        {
            concreteChunk = tileManager.GetChunk(0, 0);

            signTile = new Vector2Int(4, 4);

            currentTile = concreteChunk.GetTile(0, 0); // random spawn later?
            transform.position = currentTile.Position;
            targetTile = DecideTargetTile();
        }
        initialized = true;
    }

    private Tile DecideTargetTile()
    {
        Vector2Int[] directions = { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left };

        List<Vector2Int> possibleDirections = new List<Vector2Int>();
        List<int> possibleRanges = new List<int>();

        foreach (Vector2Int direction in directions)
        {
            if (direction == -previousDirection) // prefer not to turn around
                continue;

            int maxSteps = GetSafeRange(direction);

            if (maxSteps > 0)
            {
                possibleDirections.Add(direction);
                possibleRanges.Add(maxSteps);
            }
        }

        if (possibleDirections.Count == 0) // if no other direction is available turn around is allowed
        {
            foreach (Vector2Int direction in directions)
            {
                int maxSteps = GetSafeRange(direction);

                if (maxSteps > 0)
                {
                    possibleDirections.Add(direction);
                    possibleRanges.Add(maxSteps);
                }
            }
        }

        int index = Random.Range(0, possibleDirections.Count);

        Vector2Int selectedDirection = possibleDirections[index];

        // Choose a random distance within the safe range.
        int distance = Random.Range(1, possibleRanges[index] + 1);

        Vector2Int targetPosition =
            currentTile.GridPosition + selectedDirection * distance;

        previousDirection = selectedDirection;

        return concreteChunk.GetTile(targetPosition);
    }

    private int GetSafeRange(Vector2Int direction)
    {
        Vector2Int currentPosition = currentTile.GridPosition;

        int maxSteps = 0;

        for (int i = 1; i <= moveRange; i++)
        {
            Vector2Int nextPosition = currentPosition + direction * i;

            if (nextPosition == signTile) // avoid the sign
                break;

            Tile nextTile = concreteChunk.GetTile(nextPosition); // dont go out of chunk

            if (nextTile == null)
                break;

            maxSteps++;
        }

        return maxSteps;
    }

    private void BossMove()
    {
        if (targetTile == null)
            return;

        Vector3 direction = targetTile.Position - transform.position;
        Rotate(direction.normalized);

        transform.position = Vector3.MoveTowards(transform.position, targetTile.Position, movementSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetTile.Position) < 0.03f)
        {
            transform.position = targetTile.Position;

            currentTile = targetTile;

            targetTile = DecideTargetTile();
        }
    }

    private void Rotate(Vector3 direction)
    {
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!initialized) Initialize();

        BossMove();
    }
}
