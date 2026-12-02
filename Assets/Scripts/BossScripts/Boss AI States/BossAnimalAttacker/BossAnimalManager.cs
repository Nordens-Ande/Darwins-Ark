using Assets.Scripts.Environment;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BossAnimalManager : BossTypeManager
{
    private AnimalManager animalManager;
    private TileManager tileManager;

    private AnimalAI closestAnimal;

    private const float attackReach = 2f;
    private const float damage = 25f;//40

    public AnimalAI ClosestAnimal => closestAnimal;
    public float AttackReach => attackReach;
    public float Damage => damage;

    public override void Initialize(Boss boss)
    {
        this.boss = boss;
        animalManager = AnimalManager.Instance;
        tileManager = TileManager.Instance;
    }

    public AnimalAI FindClosestAnimal()
    {
        List<AnimalAI> orderedList = animalManager.Animals.OrderBy(animal => Vector3.Distance(transform.position, animal.transform.position)).ToList();

        AnimalAI closestAnimal;
        for (int i = 0; i < orderedList.Count; i++)
        {
            if (orderedList[i].IsLeaving) continue;

            float distance = Vector3.Distance(transform.position, orderedList[i].transform.position);
            if (distance > boss.SightDistanceToTiles) continue;

            boss.ClosestAttackTilePath = boss.MovementScript.PathFinder.GetPathAStar(tileManager.GetTile(transform.position), tileManager.GetTile(orderedList[i].transform.position), boss.MovementScript.IsBossTraversable, boss.MovementScript.MaxHeightDifference, (int)(boss.SightDistanceToTiles * 2));
            if (boss.ClosestAttackTilePath != null)
            {
                closestAnimal = orderedList[i];
                return closestAnimal;
            }
        }
        return null;
    }

    public override bool CheckToLeave()
    {
        foreach(AnimalAI animal in animalManager.Animals)
        {
            if (!animal.IsLeaving)
            {
                return false;
            }
        }
        return true;
    }

    public override void OnTick()
    {
        closestAnimal = FindClosestAnimal();
    }
}
