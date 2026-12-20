using System;
using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts.Environment;
using Unity.VisualScripting;
using System.Linq;
using UnityEngine.Assemblies;
using static System.TimeZoneInfo;
using UnityEditor.Search;
using System.IO;

public class PathFinding
{
    abstract class TileNode
    {
        public Vector2Int prevTile;
    }

    class TileNodeAStar : TileNode
    {
        public float f, g, h;
        public TileNodeAStar()
        {
            prevTile = new Vector2Int();
            f = float.MaxValue; //total cost, g+h
            g = float.MaxValue; //cost to reach the tile from start
            h = float.MaxValue; //cost to reach the target tile from this tile
        }
    }

    class TileNodeDijkstra : TileNode
    {
        public float totalCost;
        public TileNodeDijkstra()
        {
            prevTile = new Vector2Int();
            totalCost = float.MaxValue;
        }
    }

    private TileManager tileManager;
    private IslandNoise islandNoise;

    private Vector2Int[] directions =
    {
        new Vector2Int(1, 1),
        new Vector2Int(1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, 0),
        new Vector2Int(-1, -1),
        new Vector2Int(0, -1),
        new Vector2Int(1, -1),
    };

    private float distanceThreshold; // the distance from the target where the boat would transition from chunk to tile based node creation
    private int chunkSize; // size of a chunk

    public PathFinding()
    {
        tileManager = TileManager.Instance;

        chunkSize = tileManager.ChunkSize;
        distanceThreshold = chunkSize * 2; // hmm, test and configure
    }

    Vector2Int TileToVector2Int(Tile tile)
    {
        return new Vector2Int((int)tile.Position.x, (int)tile.Position.z);
    }

    List<Tile> BuildPath(Tile targetTile, Tile startTile, Dictionary<Vector2Int, TileNodeAStar> tileNodes)
    {
        List<Tile> path = new List<Tile>();

        Vector2Int current = TileToVector2Int(targetTile);
        Vector2Int start = TileToVector2Int(startTile);
        
        while(current != start)
        {
            path.Add(tileManager.GetTile(current));
            current = tileNodes[current].prevTile;
        }

        path.Add(startTile);
        path.Reverse();
        //Debug.Log("pathfinding: path length: " + path.Count);
        return path;
    }

    List<Tile> BuildPath(Tile targetTile, Tile startTile, Dictionary<Vector2Int, TileNodeDijkstra> tileNodes)
    {
        List<Tile> path = new List<Tile>();

        Vector2Int current = TileToVector2Int(targetTile);
        Vector2Int start = TileToVector2Int(startTile);

        while (current != start)
        {
            path.Add(tileManager.GetTile(current));
            current = tileNodes[current].prevTile;
        }

        path.Add(startTile);
        path.Reverse();
        //Debug.Log("pathfinding: path length: " + path.Count);
        return path;
    }

    List<Vector2Int> GetNeighbours(Vector2Int currentTile)
    {
        List<Vector2Int> neighbours = new List<Vector2Int>();
        foreach(Vector2Int direction in directions)
        {
            Vector2Int neighbourPos = currentTile + direction;
            Tile neighbourTile = tileManager.GetTile(neighbourPos);
            if (neighbourTile == null) continue;
           
            neighbours.Add(currentTile + direction);
        }
        return neighbours;
    }

    float DistanceToTargetTile(Vector2Int currentTile, Vector2Int targetTile)
    {
        float dx = Mathf.Abs(currentTile.x - targetTile.x);
        float dy = Mathf.Abs(currentTile.y - targetTile.y);

        float diagonal = Mathf.Min(dx, dy);
        float straight = Mathf.Max(dx, dy) - diagonal;

        return diagonal * Mathf.Sqrt(2f) + straight;
    }

    private TileNodeAStar GetOrCreateNode(Vector2Int position, Dictionary<Vector2Int, TileNodeAStar> tileNodes)
    {
        if (!tileNodes.TryGetValue(position, out TileNodeAStar node))
        {
            node = new TileNodeAStar();
            tileNodes.Add(position, node);
        }

        return node;
    }

    /// <summary>
    /// Gives a path of tiles to a specified target tile.
    /// </summary>
    /// <param name="startTile">The current tile the object is on</param>
    /// <param name="targetTile">The target tile we want to find a path to</param>
    /// <param name="traversable">A method that returns a boolean describing if a tile is traversable, needs Tile as a parameter. Check Boss script IsBossTraversable() method for example</param>
    /// <param name="maxHeightDifference">The maximum height difference between two tiles to disallow traversing if difference is to big</param>
    /// <param name="maxIterations">Max iterations the A star algorithm will do, if this is reached "the path is to long" use 0 if you dont want this to be taken into consideration</param>
    /// <returns>A List<Tile> describing the path</returns>
    public List<Tile> GetPathAStar(Tile startTile, Tile targetTile, Func<Tile, bool> traversable, float maxHeightDifference, int maxIterations)
    {
        if(tileManager == null) tileManager = TileManager.Instance;

        //Debug.Log("astar initiated");
        Dictionary<Vector2Int, TileNodeAStar> tileNodes = new Dictionary<Vector2Int, TileNodeAStar>();
        SortedSet<Vector2Int> openSet = new SortedSet<Vector2Int>(
            Comparer<Vector2Int>.Create((a, b) =>
            {
                int comparison = tileNodes[a].f.CompareTo(tileNodes[b].f);
                if (comparison == 0)
                {
                    comparison = a.x.CompareTo(b.x);

                    if (comparison == 0)
                        comparison = a.y.CompareTo(b.y);
                }
                return comparison;
            })
        );

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        //foreach (Chunk chunk in tileManager.islandChunks) // expensive, now i create when needed
        //{
        //    foreach(Tile tile in chunk.Tiles)
        //    {
        //        tileNodes[TileToVector2Int(tile)] = new TileNodeAStar();
        //    }
        //}

        Vector2Int startTilePos = TileToVector2Int(startTile);
        Vector2Int targetTilePos = TileToVector2Int(targetTile);

        TileNodeAStar startNode = GetOrCreateNode(startTilePos, tileNodes);
        startNode.g = 0;
        startNode.h = DistanceToTargetTile(startTilePos, targetTilePos);
        startNode.f = startNode.g + startNode.h;

        openSet.Add(startTilePos);

        bool foundTarget = false;
        int iterations = 0;
        while(openSet.Count > 0)
        {
            if(maxIterations != 0)
            {
                if(iterations >= maxIterations)
                {
                    return null;
                }
            }
            Vector2Int currentTilePos = openSet.Min;
            Tile currentTile = tileManager.GetTile(currentTilePos);
            openSet.Remove(currentTilePos);
            visited.Add(currentTilePos);

            if (currentTilePos == targetTilePos)
            {
                foundTarget = true;
                break;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighbourPos = currentTilePos + direction;
                Tile tile = tileManager.GetTile(neighbourPos);
                if (tile == null) continue;

                if (visited.Contains(neighbourPos))
                {
                    continue;
                }
                if(!traversable(tile))
                {
                    continue;
                }
                if(Mathf.Abs(currentTile.Position.y - tile.Position.y) > maxHeightDifference)
                {
                    continue;
                }

                float movementCost;

                //check if diagonal movement
                if(direction.x != 0 && direction.y != 0)
                {
                    //make sure both of the orthogonal tiles are traversable aswell regarding height, prevents clipping the corner hopefully
                    Tile tileXDir = tileManager.GetTile(currentTilePos.x + direction.x, currentTilePos.y);
                    Tile tileZDir = tileManager.GetTile(currentTilePos.x, currentTilePos.y + direction.y);

                    if (Mathf.Abs(currentTile.Position.y - tileXDir.Position.y) > maxHeightDifference) continue;
                    if (Mathf.Abs(currentTile.Position.y - tileZDir.Position.y) > maxHeightDifference) continue;

                    movementCost = Mathf.Sqrt(2f);
                }
                else
                {
                    movementCost = 1f;
                }

                //add additional cost to height difference movement
                float heightDifference = Mathf.Abs(currentTile.Position.y - tile.Position.y);
                if(heightDifference != 0f)
                {
                    movementCost += heightDifference / maxHeightDifference;
                }

                TileNodeAStar node = GetOrCreateNode(neighbourPos, tileNodes);
                float g = GetOrCreateNode(currentTilePos, tileNodes).g + movementCost;
                float h = DistanceToTargetTile(neighbourPos, targetTilePos);
                float f = g + h;
                if(g < node.g)
                {
                    openSet.Remove(neighbourPos);
                    node.g = g;
                    node.h = h;
                    node.f = f;
                    node.prevTile = currentTilePos;
                    openSet.Add(neighbourPos);
                }
            }
            iterations++;
        }
        if (!foundTarget) return null;

        return BuildPath(targetTile, startTile, tileNodes);
    }






    public List<Tile> GetPathAStarForBoat(Tile startTile, Tile targetTile, Func<Tile, bool> traversable)
    {
        //Debug.Log("targettile: " + targetTile.Position);
        //Debug.Log("starttile: " + startTile.Position);
        var coarseResult = BoatPathChunk(startTile, targetTile, traversable);
        Dictionary<Vector2Int, TileNodeAStar> coarseNodes = coarseResult.Item1;
        Tile transitionTile = coarseResult.Item2;

        //if (coarseNodes != null) Debug.Log("coarse path success, path count = " + coarseNodes.Count);

        if (transitionTile == null)
        {
            Debug.Log("transition tile null");
            return null;
        }
        //Debug.Log("starting fine pathfinding");
        Dictionary<Vector2Int, TileNodeAStar> fineNodes = BoatPathTile(transitionTile, targetTile, traversable);

        //if (fineNodes == null) Debug.Log("fine path failed");
        //if (fineNodes != null) Debug.Log("fine path success");
        if (fineNodes == null) return null;

        Vector2Int coarseStartPos = tileManager.GetChunk(startTile.Position).GetMiddleTile();
       
        List<Tile> coarsePath = BuildPath(transitionTile, tileManager.GetTile(coarseStartPos), coarseNodes);

        for (int i = coarsePath.Count - 1; i >= 0; i--)
        {
            if (i == 0)
            {
                coarsePath.RemoveAt(i);
                continue;
            }

            if (i % 2 != 0)
            {
                coarsePath.RemoveAt(i);
            }
        }

        //Debug.Log("coarsePath count : " + coarsePath.Count);

        List<Tile> finePath = BuildPath(targetTile, transitionTile, fineNodes);
        //Debug.Log("finePath count before smoothing: " + finePath.Count);
        //simplify the path like previously done in boat (only for the finePath)
        for (int i = finePath.Count - 1; i >= 0; i--)
        {
            if (i == 0)
            {
                finePath.RemoveAt(i);
                continue;
            }

            if (i % 8 != 0)
            {
                finePath.RemoveAt(i);
            }
        }
        //Debug.Log("finePath count after smoothing: " + finePath.Count);

        //for(int i = 0; i < coarsePath.Count; i++)
        //{
        //    Debug.Log("coarse path: " + i + " " + coarsePath[i].Position);
        //}
        coarsePath.AddRange(finePath);

        return coarsePath;
    }

    private (Dictionary<Vector2Int, TileNodeAStar>, Tile) BoatPathChunk(Tile startTile, Tile targetTile, Func<Tile, bool> traversable) // the coarser resolution / chunk based tilenodes
    {
        if (tileManager == null) tileManager = TileManager.Instance;

        Dictionary<Vector2Int, TileNodeAStar> tileNodes = new Dictionary<Vector2Int, TileNodeAStar>();
        SortedSet<Vector2Int> openSet = new SortedSet<Vector2Int>(
            Comparer<Vector2Int>.Create((a, b) =>
            {
                int comparison = tileNodes[a].f.CompareTo(tileNodes[b].f);
                if (comparison == 0)
                {
                    comparison = a.x.CompareTo(b.x);

                    if (comparison == 0)
                        comparison = a.y.CompareTo(b.y);
                }
                return comparison;
            })
        );

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        Vector2Int startTilePos = tileManager.GetChunk(startTile.Position).GetMiddleTile();
        Vector2Int targetTilePos = TileToVector2Int(targetTile);

        TileNodeAStar startNode = GetOrCreateNode(startTilePos, tileNodes);
        startNode.g = 0;
        startNode.h = DistanceToTargetTile(startTilePos, targetTilePos) / (chunkSize);
        startNode.f = startNode.g + startNode.h;

        openSet.Add(startTilePos);

        Tile transitionTile = null;
        while (openSet.Count > 0)
        {
            Vector2Int currentTilePos = openSet.Min;
            Tile currentTile = tileManager.GetTile(currentTilePos);
            //Debug.Log("current tile pos: " + currentTile.Position);
            openSet.Remove(currentTilePos);
            visited.Add(currentTilePos);

            if (DistanceToTargetTile(currentTilePos, targetTilePos) < distanceThreshold)
            {
                //Debug.Log("coarse reached within the distance threashold");
                transitionTile = currentTile;
                break;
            }

            Chunk currentChunk = tileManager.GetChunk(currentTile.Position);
            Vector2Int middleTilePos = currentChunk.GetMiddleTile();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighbourChunkPos = middleTilePos + (direction * (chunkSize));
                Chunk chunk = tileManager.GetChunk(neighbourChunkPos);
                if (chunk == null) continue;

                Vector2Int neighbourPos = chunk.GetMiddleTile();
                Tile tile = tileManager.GetTile(neighbourPos);

                if (visited.Contains(neighbourPos))
                {
                    continue;
                }

                if(!traversable(tile))
                {
                    continue;
                }

                float movementCost = 1; //allow diagonal at no additional cost when at the chunk resolution

                TileNodeAStar node = GetOrCreateNode(neighbourPos, tileNodes);
                float g = GetOrCreateNode(currentTilePos, tileNodes).g + movementCost;
                float h = DistanceToTargetTile(neighbourPos, targetTilePos) / (chunkSize);
                float f = g + h;
                if (g < node.g)
                {
                    openSet.Remove(neighbourPos);
                    node.g = g;
                    node.h = h;
                    node.f = f;
                    node.prevTile = currentTilePos;
                    openSet.Add(neighbourPos);
                }
            }
        }
        return (tileNodes, transitionTile);
    }

    private Dictionary<Vector2Int, TileNodeAStar> BoatPathTile(Tile transitionTile, Tile targetTile, Func<Tile, bool> traversable) // the finer resolution / tile based tilenodes
    {
        if (tileManager == null) tileManager = TileManager.Instance;

        Dictionary<Vector2Int, TileNodeAStar> tileNodes = new Dictionary<Vector2Int, TileNodeAStar>();
        SortedSet<Vector2Int> openSet = new SortedSet<Vector2Int>(
            Comparer<Vector2Int>.Create((a, b) =>
            {
                int comparison = tileNodes[a].f.CompareTo(tileNodes[b].f);
                if (comparison == 0)
                {
                    comparison = a.x.CompareTo(b.x);

                    if (comparison == 0)
                        comparison = a.y.CompareTo(b.y);
                }
                return comparison;
            })
        );

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        Vector2Int startTilePos = TileToVector2Int(transitionTile);
        Vector2Int targetTilePos = TileToVector2Int(targetTile);

        TileNodeAStar startNode = GetOrCreateNode(startTilePos, tileNodes);
        startNode.g = 0;
        startNode.h = DistanceToTargetTile(startTilePos, targetTilePos);
        startNode.f = startNode.g + startNode.h;

        openSet.Add(startTilePos);

        bool foundTarget = false;
        while (openSet.Count > 0)
        {
            Vector2Int currentTilePos = openSet.Min;
            Tile currentTile = tileManager.GetTile(currentTilePos);
            openSet.Remove(currentTilePos);
            visited.Add(currentTilePos);

            if (currentTilePos == targetTilePos)
            {
                foundTarget = true;
                break;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighbourPos = currentTilePos + direction;
                Tile tile = tileManager.GetTile(neighbourPos);
                if (tile == null) continue;

                if (visited.Contains(neighbourPos))
                {
                    continue;
                }
                if (!traversable(tile))
                {
                    //Debug.Log("fine path: untraversable");
                    continue;
                }

                float movementCost;

                //check if diagonal movement
                if (direction.x != 0 && direction.y != 0)
                {
                    movementCost = Mathf.Sqrt(2f);
                }
                else
                {
                    movementCost = 1f;
                }

                TileNodeAStar node = GetOrCreateNode(neighbourPos, tileNodes);
                float g = GetOrCreateNode(currentTilePos, tileNodes).g + movementCost;
                float h = DistanceToTargetTile(neighbourPos, targetTilePos);
                float f = g + h;
                if (g < node.g)
                {
                    openSet.Remove(neighbourPos);
                    node.g = g;
                    node.h = h;
                    node.f = f;
                    node.prevTile = currentTilePos;
                    openSet.Add(neighbourPos);
                }
            }

        }
        if (!foundTarget) return null;

        return tileNodes;
    }





    public List<Tile> GetPathDijkstra(Tile startTile, Tile targetTile, Func<Tile, bool> traversable, float maxHeightDifference)
    {
        if (tileManager == null) tileManager = TileManager.Instance;

        Dictionary<Vector2Int, TileNodeDijkstra> tileNodes = new Dictionary<Vector2Int, TileNodeDijkstra>();
        SortedSet<Vector2Int> openSet = new SortedSet<Vector2Int>(
            Comparer<Vector2Int>.Create((a, b) =>
            {
                int comparison = tileNodes[a].totalCost.CompareTo(tileNodes[b].totalCost);
                if (comparison == 0)
                {
                    comparison = a.x.CompareTo(b.x);

                    if (comparison == 0)
                        comparison = a.y.CompareTo(b.y);
                }
                return comparison;
            })
        );

        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        foreach (Chunk chunk in tileManager.chunks)
        {
            foreach (Tile tile in chunk.Tiles)
            {
                tileNodes[TileToVector2Int(tile)] = new TileNodeDijkstra();
            }
        }

        TileNodeDijkstra startNode = tileNodes[TileToVector2Int(startTile)];
        startNode.totalCost = 0;

        openSet.Add(TileToVector2Int(startTile));

        bool foundTarget = false;
        while (openSet.Count > 0)
        {
            Vector2Int currentTile = openSet.Min;
            openSet.Remove(currentTile);
            visited.Add(currentTile);

            if (currentTile == TileToVector2Int(targetTile))
            {
                foundTarget = true;
                break;
            }

            List<Vector2Int> neighbourTiles = GetNeighbours(currentTile);
            foreach (Vector2Int tile in neighbourTiles)
            {
                if (visited.Contains(tile))
                {
                    continue;
                }
                if (!traversable(tileManager.GetTile(tile)))
                {
                    continue;
                }
                if (Mathf.Abs(tileManager.GetTile(currentTile).Position.y - tileManager.GetTile(tile).Position.y) > maxHeightDifference)
                {
                    continue;
                }

                Vector2 direction = tile - currentTile;
                float movementCost;

                //check if diagonal movement
                if (direction.x != 0 && direction.y != 0)
                {
                    //make sure both of the orthogonal tiles are traversable aswell regarding height, prevents clipping the corner hopefully
                    Tile tileXDir = tileManager.GetTile(currentTile.x + direction.x, currentTile.y);
                    Tile tileZDir = tileManager.GetTile(currentTile.x, currentTile.y + direction.y);

                    if (Mathf.Abs(tileManager.GetTile(currentTile).Position.y - tileXDir.Position.y) > maxHeightDifference) continue;
                    if (Mathf.Abs(tileManager.GetTile(currentTile).Position.y - tileZDir.Position.y) > maxHeightDifference) continue;

                    movementCost = Mathf.Sqrt(2f);
                }
                else
                {
                    movementCost = 1f;
                }

                //update node if lower cost than previous paths
                TileNodeDijkstra node = tileNodes[tile];
                float totalCost = tileNodes[currentTile].totalCost + movementCost;

                if (totalCost < node.totalCost)
                {
                    openSet.Remove(tile);
                    node.totalCost = totalCost;
                    node.prevTile = currentTile;
                    openSet.Add(tile);
                }
            }
        }
        if (!foundTarget) return null;

        return BuildPath(targetTile, startTile, tileNodes);
    }

    public List<Tile> GetPathFromBeachToGrass(Tile startTile, System.Func<Tile, bool> traversable, float maxHeightDifference)
    {
        List<Tile> availableTiles = new List<Tile>();
        foreach(Chunk chunk in tileManager.chunks)
        {
            foreach(Tile tile in chunk.Tiles)
            {
                if(tile.Type == TileType.Grass || tile.Type == TileType.Concrete || tile.Type == TileType.Lake || tile.Type == TileType.River)
                {
                    availableTiles.Add(tile);
                }
            }
        }
        availableTiles = availableTiles.OrderBy(tile => Vector3.Distance(startTile.Position, tile.Position)).ToList();

        for(int i = 0; i < availableTiles.Count; i++)
        {
            List<Tile> path = GetPathAStar(startTile, availableTiles[i], traversable, maxHeightDifference, 0);
            if (path != null)
            {
                return path;
            }
        }
        return null;
    }
}
