using System.Collections.Generic;
using Assets.Scripts.Environment;
using UnityEngine;

public class BoatManager : SingletonManager<BoatManager>
{
    private TileManager tileManager;
    private IslandNoise islandNoise;

    //[SerializeField] GameObject BoatPrefab;

    List<Boat> boats = new List<Boat>();

    void Start()
    {
        tileManager = TileManager.Instance;
        islandNoise = IslandNoise.Instance;
    }

    public void AddToList(Boat boat)
    {
        boats.Add(boat);
    }

    Tile GetSpawnTile()
    {   
        float spawnDistanceFromCenter = (tileManager.ChunkGridSize.x * tileManager.ChunkSize / 2) - 6;
        float angle = Random.Range(0, Mathf.PI * 2);
        Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        Vector3 spawnPos = direction.normalized * spawnDistanceFromCenter;
        spawnPos = new Vector3((int)spawnPos.x, 0, (int)spawnPos.z);
        //Debug.Log("boat spawn: " + spawnPos);
        Tile spawnTile = tileManager.GetTile(spawnPos);
        return spawnTile;
    }

    Tile GetBeachTile()
    {
        //Vector2Int[] directions =
        //{
        //    new Vector2Int(1, 0),
        //    new Vector2Int(0, 1),
        //    new Vector2Int(-1, 0),
        //    new Vector2Int(0, -1),
        //};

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


                //foreach (Vector2Int direction in directions)
                //{
                //    Tile tile = tileManager.GetTile(tilePos.x + direction.x, tilePos.y + direction.y);
                //    if(tile != null)
                //    {
                //        if(tile.Type is TileType.Ocean)
                //        {
                //            possibleTiles.Add(tileManager.GetTile(tilePos.x, tilePos.y));
                //            break;
                //        }
                //    }
                //}
            }
        }

        if(possibleTiles.Count > 0)
        {
            return possibleTiles[Random.Range(0, possibleTiles.Count)];
        }
        return null;
    }

    public GameObject SpawnBoat(GameObject boatPrefab)
    {
        Tile spawnTile = GetSpawnTile();
        Tile beachTile = GetBeachTile();

        if(spawnTile == null)
        {
            return null;
        }

        if(beachTile == null)
        {
            Debug.Log("beach tile null");
            return null;
        }

        Vector3 spawnPosition = spawnTile.Position;
        spawnPosition.y = 0.5f;

        GameObject boat = Instantiate(boatPrefab, spawnPosition, Quaternion.identity);
        if(boat != null)
        {
            Boat boatScript = boat.GetComponent<Boat>();
            if(boatScript != null)
            {
                //boatScript.SetBoatModel(model);
                boatScript.Initialize(beachTile, spawnTile, Boat.BoatType.DropOff);
                boats.Add(boatScript);
            }
        }
        return boat;
    }

    void Update()
    {
        for(int i = boats.Count - 1; i >= 0; i--)
        {
            Boat boat = boats[i];
            if (boat == null) continue;

            if(boat.BoatFinished)
            {
                if(boat.Type == Boat.BoatType.PickUp && boat.LoadObject != null)
                {
                    if(boat.LoadObject is Boss boss)
                    {
                        if(boss == null)
                        {
                            //Debug.Log("boss null when boss leaves with boat");
                        }
                        else
                        {
                            if(boss.IsLeaveBoat(boat))
                            {
                                boss.HealthScript.TakeDamage(boss.HealthScript.MaxHealth, false);
                                boat.LoadObject.Transform.SetParent(null);
                            }
                        }
                    }
                }
                Destroy(boat.gameObject);
                boats.RemoveAt(i);
            }
        }
    }
}
