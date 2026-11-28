using UnityEngine;
using System.Collections.Generic;
using Assets.Scripts.Environment;

public class BossAttackAnimalState : BossAIState
{
    private BossAnimalManager bossAnimalManager;

    private Tile animalTile;
    private AnimalAI animalAI;
    private bool atAnimalTile;//?

    private float attackTimer;
    
    public override void Initialize(Boss boss)
    {
        this.boss = boss;
        container = new BossAttackAnimalContainer();
        bossAnimalManager = boss.BossTypeManager as BossAnimalManager;
    }

    public override bool OnEnterState()
    {
        canBeInterupted = false;
        taskCompleted = false;

        if (boss.ClosestAttackTilePath == null) return false;
        animalTile = boss.ClosestAttackTilePath[boss.ClosestAttackTilePath.Count - 1];
        if (animalTile == null) return false;

        animalAI = bossAnimalManager.ClosestAnimal;
        if(animalAI == null) return false;

        boss.MovementScript.CurrentPath = boss.ClosestAttackTilePath;

        attackTimer = 0;
        return true;
    }

    public override void Tick()
    {
        if(attackTimer >= boss.AttackTime)
        {
            if (Vector3.Distance(transform.position, animalAI.transform.position) <= bossAnimalManager.AttackReach)
            {
                animalAI.TakeDMG(bossAnimalManager.Damage);
                attackTimer = 0;
                return;
            }
        }
        else
        {
            attackTimer += Time.deltaTime;
        }

        (bool reachedTarget, bool reachedNext) = boss.MovementScript.BossMove();
        if(reachedNext)
        {
            canBeInterupted = true;
            taskCompleted = true;
        }
    }

    public override void OnExitState()
    {
        
    }
}
