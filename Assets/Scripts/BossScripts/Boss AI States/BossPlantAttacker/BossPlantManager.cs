using Assets.Scripts.Environment;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// this class is part of boss ai, boss type that attacks plants
/// </summary>
public class BossPlantManager : BossTypeManager
{
    private TileManager tileManager;
    private AnimalManager animalManager;

    public override void Initialize(Boss boss)
    {
        tileManager = TileManager.Instance;
        animalManager = AnimalManager.Instance;
        this.boss = boss;
    }

    List<Tile> FindAllTilesWithPlants()
    {
        List<Tile> tilesWithPlants = new List<Tile>();
        foreach (Chunk chunk in tileManager.chunks)
        {
            foreach (Tile tile in chunk.Tiles)
            {
                if (tile.HasPlant)
                {
                    tilesWithPlants.Add(tile);
                }
            }
        }
        //Debug.Log("tile with plants: " + tilesWithPlants.Count);
        return tilesWithPlants;
    }

    /// <summary>
    /// Finds the closest reachable plant by the boss.
    /// </summary>
    /// <returns>Returns the Tile the plant is on, or null if tile is unreachable</returns>
    public void FindClosestPlantTile()
    {
        List<Tile> tilesWithPlants = FindAllTilesWithPlants();
        if (tilesWithPlants.Count <= 0)
        {
            boss.ClosestAttackTilePath = null;
            return;
        }

        tilesWithPlants = tilesWithPlants.OrderBy(tile => Vector3.Distance(transform.position, tile.Position)).ToList();

        for (int i = 0; i < tilesWithPlants.Count; i++)
        {
            float distance = Vector3.Distance(transform.position, tilesWithPlants[i].Position);
            if (distance > boss.SightDistanceToTiles) continue;

            boss.ClosestAttackTilePath = boss.MovementScript.PathFinder.GetPathAStar(tileManager.GetTile(transform.position), tilesWithPlants[i], boss.MovementScript.IsBossTraversable, boss.MovementScript.MaxHeightDifference, (int)(boss.SightDistanceToTiles * 2));
            if (boss.ClosestAttackTilePath != null)
            {
                return;
            }
        }
    }

    public List<AnimalAI> FindClosestAnimals(int amountOfAnimals)
    {
        List<AnimalAI> orderedList = animalManager.Animals.OrderBy(animal => Vector3.Distance(transform.position, animal.transform.position)).ToList();

        int amountAdded = 0;
        List<AnimalAI> closestAnimals = new List<AnimalAI>();
        for (int i = 0; i < orderedList.Count; i++)
        {
            if (orderedList[i].IsLeaving) continue;
            float distance = Vector3.Distance(transform.position, orderedList[i].transform.position);
            if (distance > boss.SightDistanceToAnimals) continue;

            closestAnimals.Add(orderedList[i]);
            amountAdded++;
            if (amountAdded >= amountOfAnimals)
            {
                break;
            }
        }
        //Debug.Log("amount of animals parameter: " + amountOfAnimals + " list count: "+ closestAnimals.Count);
        return closestAnimals;
    }

    public override void OnTick()
    {
        FindClosestPlantTile();
    }

    public override bool CheckToLeave()
    {
        if (FindAllTilesWithPlants().Count > 0) return false;
        return true;
    }

    void Update()
    {
        
    }
}
