using Assets.Scripts.Environment;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// this class will be instantiated for each concrete type boss, it is used to save data that all states will utilize
/// </summary>
public class BossTerraManager : BossTypeManager
{
    private TileManager tileManager;

    private float concreteHeight;

    private const float heightDelta = 0.2f; //how much each "attack" changes the height

    private const float areaRadius = 4;
    //private const float areaRadiusVariety = 1; if time
    private List<Tile> attackArea;

    private Tile currentAttackTile;

    public float ConcreteHeight => concreteHeight;
    public float HeightDelta => heightDelta;  
    public bool AttackTileIsLevel => currentAttackTile.Height == concreteHeight;


    Vector2Int[] directions = { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left };


    private static readonly Unity.Profiling.ProfilerMarker FindAttackTileMarker =
    new Unity.Profiling.ProfilerMarker("FindAttackTile");

    public override void Initialize(Boss boss)
    {
        this.boss = boss;
        tileManager = TileManager.Instance;
        concreteHeight = FindConcreteHeight();
        attackArea = FindAttackArea();
    }

    private float FindConcreteHeight()
    {
        if(tileManager == null)
        {
            Debug.LogWarning("tileManager null in BossTerraManager.FindConcreteHeight()");
            return 1;
        }

        //HashSet<Vector2Int> concreteTiles = new HashSet<Vector2Int>();
        //HashSet<Vector2Int> beachTiles = new HashSet<Vector2Int>();
        //foreach (Chunk chunk in tileManager.chunks)
        //{
        //    concreteTiles = chunk.GetTiles(TileType.Concrete);
        //    if (concreteTiles.Count > 0)
        //    {
        //        return tileManager.GetTile(concreteTiles.First()).GetHeight();
        //    }

        //    beachTiles.AddRange(chunk.GetTiles(TileType.Beach));
        //}

        //float highest = -1;
        //foreach (Vector2Int beachTile in beachTiles)
        //{
        //    Tile tile = tileManager.GetTile(beachTile);
        //    float height = tile.GetHeight();
        //    if(height > highest) highest = height;
        //}
        //return highest + 0.1f; // 0.1 higher than the highest beach tile

        if(IslandNoise.Instance != null)
        {
            return IslandNoise.Instance.BaseHeight;
        }
        return 1f; // changed now that all grass tiles start at a height of 1.
    }

    private List<Tile> FindAttackArea() // need to be remade so that each boss finds an own area. but some percentage of concrete in area to connect it?
    {
        HashSet<Vector2Int> concreteTiles = new HashSet<Vector2Int>();
        foreach (Chunk chunk in tileManager.islandChunks)
        {
            concreteTiles.AddRange(chunk.GetTiles(TileType.Concrete));
        }

        List<Tile> tiles = new List<Tile>();
        if (concreteTiles.Count > 0)
        {
            List<Vector2Int> concreteTilesList = new List<Vector2Int>(concreteTiles);
            Tile concreteTile = tileManager.GetTile(concreteTilesList[Random.Range(0, concreteTilesList.Count)]);

            bool foundTile = false;
            Tile middleTile = null;
            int iterations = 0;
            while (!foundTile)
            {
                iterations++;
                if (iterations > 20)
                {
                    break;
                }

                Vector2 dir = Random.insideUnitCircle;
                middleTile = tileManager.GetTile(concreteTile.GridPosition + (dir * ((float)areaRadius - 1)));
                if (middleTile == null) continue;
                if (middleTile.Type == TileType.Concrete || middleTile.Type == TileType.Beach || middleTile.Type == TileType.Ocean) continue;

                foundTile = true;
            }

            if (foundTile)
            {
                int radInt = Mathf.CeilToInt(areaRadius);
                float radSquared = areaRadius * areaRadius;
                for (int x = -radInt; x <= radInt; x++)
                {
                    for (int z = -radInt; z <= radInt; z++)
                    {
                        if (x * x + z * z > radSquared) continue;
                        Tile otherTile = tileManager.GetTile(middleTile.Position.x + x, middleTile.Position.z + z);
                        if (otherTile == null) continue;
                        if (otherTile.Type == TileType.Concrete || otherTile.Type == TileType.Beach || otherTile.Type == TileType.Ocean) continue; //lake???
                        tiles.Add(otherTile);
                    }
                }
                return tiles;
            }
        }

        HashSet<Vector2Int> beachTiles = new HashSet<Vector2Int>();
        foreach (Chunk chunk in tileManager.islandChunks)
        {
            beachTiles.AddRange(chunk.GetTiles(TileType.Beach));
        }
        List<Vector2Int> shuffledBeachTiles = beachTiles.OrderBy(x => Random.value).ToList();
        foreach (Vector2Int vec2 in shuffledBeachTiles)
        {
            foreach (Vector2Int dir in directions)
            {
                Tile tile = tileManager.GetTile(vec2 + dir);
                if (tile == null) continue;
                if (tile.Type != TileType.Grass && tile.Type != TileType.River) continue;

                int radInt = Mathf.CeilToInt(areaRadius);
                float radSquared = areaRadius * areaRadius;
                for (int x = -radInt; x <= radInt; x++)
                {
                    for (int z = -radInt; z <= radInt; z++)
                    {
                        if (x * x + z * z > radSquared) continue;
                        Tile otherTile = tileManager.GetTile(tile.Position.x + x, tile.Position.z + z);
                        if (otherTile == null) continue;
                        if (otherTile.Type == TileType.Concrete || otherTile.Type == TileType.Beach || otherTile.Type == TileType.Ocean) continue; //lake???
                        tiles.Add(otherTile);
                    }
                }
                return tiles;
            }
        }
        return tiles;
    }

    public void SetAttackArea(Tile tile)
    {
        List<Tile> area = new List<Tile>();

        int radInt = Mathf.CeilToInt(areaRadius);
        float radSquared = areaRadius * areaRadius;
        for (int x = -radInt; x <= radInt; x++)
        {
            for (int z = -radInt; z <= radInt; z++)
            {
                if (x * x + z * z > radSquared) continue;
                Tile otherTile = tileManager.GetTile(tile.Position.x + x, tile.Position.z + z);
                if (otherTile == null) continue;
                if (otherTile.Type == TileType.Concrete || otherTile.Type == TileType.Beach || otherTile.Type == TileType.Ocean) continue; //lake???
                area.Add(otherTile);
            }
        }
        attackArea = area;
    }

    public override void OnTick()
    {
        using(FindAttackTileMarker.Auto())
        {
            currentAttackTile = FindAttackTile(tileManager.GetTile(transform.position));
        }
    }

    private Vector2Int[] GetDirectionArrayRandomized()
    {
        Vector2Int[] directions4 = { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left };
        for (int i = directions4.Length - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);

            (directions4[i], directions4[randomIndex]) =
                (directions4[randomIndex], directions4[i]);
        }
        return directions4;
    }

    public Tile FindAttackTile(Tile bossTile)
    {
        if (attackArea.Contains(bossTile)) // in attackArea
        {
            foreach (Vector2Int dir in GetDirectionArrayRandomized())
            {
                Tile tile = tileManager.GetTile(bossTile.GridPosition + dir);

                if (tile == null) continue;
                if (tile.Type == TileType.Concrete) continue; //lake?
                if (!attackArea.Contains(tile)) continue;

                List<Tile> path = new List<Tile>();
                path.Add(bossTile);
                path.Add(tile);

                boss.ClosestAttackTilePath = path;

                if (boss.DebugScores) Debug.Log("Terraform boss tile type " + tile.Type.ToString());
                return tile;
            }
        }

        List<Tile> orderedList = attackArea.OrderBy(tile => Vector3.Distance(transform.position, tile.Position)).ToList();

        for(int i = 0; i < orderedList.Count; i++)
        {
            Tile tile = orderedList[i];
            if(tile.Type == TileType.Concrete) continue; //lake?
            boss.ClosestAttackTilePath = boss.MovementScript.PathFinder.GetPathAStar(bossTile, tile, boss.MovementScript.IsBossTraversableBeach, boss.MovementScript.MaxHeightDifference, 0);
            if (boss.ClosestAttackTilePath != null)
            {
                if (boss.DebugScores) Debug.Log("Terraform boss tile type " + tile.Type.ToString());
                return tile;
            }
        }
        Debug.LogWarning("failed to find attackTile : BossTerraManager:227");
        SetAttackArea(bossTile);//if no tiles are reachable. set the area to the current boss area
        Tile setTile = FindAttackTile(bossTile);
        return setTile;

        //if(attackArea.Contains(bossTile)) // in attackArea
        //{
        //    foreach(Vector2Int dir in directions)
        //    {
        //        Tile tile = tileManager.GetTile(bossTile.GridPosition + dir);
                
        //        if(tile == null) continue;
        //        if (tile.Type == TileType.Concrete) continue; //lake?
        //        if(!attackArea.Contains(tile)) continue;

        //        List<Tile> path = new List<Tile>();
        //        path.Add(bossTile);
        //        path.Add(tile);

        //        boss.ClosestAttackTilePath = path;

        //        if (boss.DebugScores) Debug.Log("Terraform boss tile type " + tile.Type.ToString());
        //        return tile;
        //    }
        //}

        //foreach(Tile tile in attackArea) // find a tile next to beach. ensures a path hopefully
        //{
        //    if (tile.Type == TileType.Concrete) continue; //lake?
        //    foreach (Vector2Int dir in directions)
        //    {
        //        Tile checkTile = tileManager.GetTile(tile.GridPosition + dir);
        //        if(checkTile == null) continue;
        //        if (checkTile.Type != TileType.Beach) continue;

        //        boss.ClosestAttackTilePath = boss.MovementScript.PathFinder.GetPathAStar(bossTile, tile, boss.MovementScript.IsBossTraversableBeach, boss.MovementScript.MaxHeightDifference, 0);
        //        if(boss.ClosestAttackTilePath != null)
        //        {
        //            if (boss.DebugScores) Debug.Log("Terraform boss tile type " + tile.Type.ToString());
        //            return tile;
        //        }
        //    }
        //}
        //Debug.LogWarning("no attack tile was found for bossTerraManager");
        //return null;
    }

    public override bool CheckToLeave()
    {
        foreach(Tile tile in attackArea)
        {
            if (tile.Type == TileType.Lake) continue;
            if(tile.Type != TileType.Concrete)
            {
                return false;
            }
        }
        return true;
    }

    void Update()
    {
        
    }
}
