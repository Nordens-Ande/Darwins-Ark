using System;
using UnityEngine;
using Assets.Scripts.Environment;
using System.Collections.Generic;
using UnityEditor;
using System.Linq;

public class WindDeityManager : SingletonManager<WindDeityManager>
{
    private CurrencyManager currencyManager;
    private TileManager tileManager;
    private VFXManager vFXManager;

    private List<Wind> activeWindInstances;

    private int baseCost;

    public event Action OnWindSpawned;
    
    private float windWidth;
    private float windHeight; //the height of a tile to fully block wind.
    private float maxWindStrength; 

    [SerializeField] public bool triggerWind = false;

    public int BaseCost => baseCost;
    public float MaxWindStrength => maxWindStrength;

    private void Start()
    {
        currencyManager = CurrencyManager.Instance;
        tileManager = TileManager.Instance;
        vFXManager = VFXManager.Instance;

        activeWindInstances = new List<Wind>();

        baseCost = 10;

        windWidth = 50f;
        windHeight = 2;
        maxWindStrength = 10; 
    }

    public void TriggerWind(Tile anchorPoint, Vector3 direction)
    {
        if (currencyManager != null)
        {
            if (!currencyManager.SpendDeityPoints(baseCost)) return;
        }
        if (anchorPoint == null) return;
        direction.y = 0;
        Vector2 vec2Dir = new Vector2(direction.x, direction.z);

        if(vFXManager != null)
        {
            vFXManager.ShakeCamera(5f, 0.03f);
        }
        Wind wind = new Wind(FindWindStrips(anchorPoint, vec2Dir), vec2Dir, windHeight, maxWindStrength);
        activeWindInstances.Add(wind);
    }

    Vector2Int TileToVector2Int(Tile tile)
    {
        return new Vector2Int((int)tile.Position.x, (int)tile.Position.z);
    }

    private List<Tile> FindTilesInWindZone(Tile anchorPoint, Vector2 direction)
    {
        List<Tile> tilesAffectedByWind = new List<Tile>();
        foreach(Chunk chunk in tileManager.islandChunks)
        {
            foreach(Tile tile in chunk.Tiles)
            {
                if (tile.Type == TileType.Ocean) continue;
                if (tile == anchorPoint) continue;

                Vector2 offset = TileToVector2Int(tile) - TileToVector2Int(anchorPoint);
                float distanceAlongWind = Vector3.Dot(offset, direction);
                Vector2 perpendicular = new Vector2(-direction.y, direction.x);

                float distanceFromWind = Math.Abs(Vector2.Dot(offset, perpendicular));

                if (distanceFromWind > windWidth * 0.5f) continue;
                
                tilesAffectedByWind.Add(tile);
            }
        }
        tilesAffectedByWind.Add(anchorPoint);
        return tilesAffectedByWind;
    }
    private Dictionary<int, SortedDictionary<int, List<Tile>>> FindWindStrips(Tile anchorPoint, Vector2 direction)
    {
        //List<List<Tile>> windStrips = new List<List<Tile>>();
        Dictionary<int, SortedDictionary<int, List<Tile>>> windStrips = new Dictionary<int, SortedDictionary<int, List<Tile>>>();

        List<Tile> tilesAffectedByWind = FindTilesInWindZone(anchorPoint, direction);

        if (tilesAffectedByWind.Count <= 0) return null;

        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        Vector2 anchorPos = new Vector2(anchorPoint.Position.x, anchorPoint.Position.z);

        float tileSize = 1; //tile size

        foreach(Tile tile in tilesAffectedByWind)
        {
            Vector2 tilePos = new Vector2(tile.Position.x, tile.Position.z);
            Vector2 offset = tilePos - anchorPos;
            float distanceAlongWind = Vector2.Dot(offset, direction);
            float distanceSideways = Vector2.Dot(offset, perpendicular);

            int stripIndex = Mathf.RoundToInt(distanceSideways / tileSize);
            int tileIndex = Mathf.RoundToInt(distanceAlongWind / tileSize);

            if (!windStrips.ContainsKey(stripIndex))
            {
                windStrips[stripIndex] = new SortedDictionary<int, List<Tile>>();
            }

            if(!windStrips[stripIndex].ContainsKey(tileIndex))
            {
                windStrips[stripIndex][tileIndex] = new List<Tile>();
            }
            windStrips[stripIndex][tileIndex].Add(tile);
        }

        //this is debug below

        //bool tilefound = false;
        //foreach(Tile tile in tilesAffectedByWind)
        //{
        //    foreach(var strip in windStrips.Values)
        //    {
        //        foreach(List<Tile> tiles in strip.Values)
        //        {
        //            foreach(Tile tile2 in tiles)
        //            {
        //                if (tile == tile2)
        //                {
        //                    tilefound = true;
        //                }
        //            }
        //        }
        //    }
        //    if(!tilefound) Debug.Log("tile was not assigned into a wind strip");
        //}

        return windStrips;
    }

    private void Update()
    {
        if(triggerWind == true)
        {
            TriggerWind(tileManager.GetTile(new Vector2(0, 0)), new Vector3(0, 0, 1).normalized);
            //TriggerWind(tileManager.GetTile(new Vector2(0, 0)), new Vector3(1, 0, 0));
            triggerWind = false;
        }
        
        for(int i = activeWindInstances.Count - 1;  i >= 0; i--)
        {
            Wind wind = activeWindInstances[i];
            if (wind == null) continue;

            if (wind.WindComplete == true)
            {
                activeWindInstances.RemoveAt(i);
                continue;
            }

            wind.Update(Time.deltaTime);
        }
    }
}
