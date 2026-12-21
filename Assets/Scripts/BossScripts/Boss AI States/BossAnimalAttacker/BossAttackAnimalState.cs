using UnityEngine;
using System.Collections.Generic;
using Assets.Scripts.Environment;

public class BossAttackAnimalState : BossAIState
{
    private BossAnimalManager bossAnimalManager;

    private Tile animalTile;
    private AnimalAI animalAI;
    private bool canAttack;//?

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
        canBeInterupted = false;
        if (animalAI.IsLeaving)
        {
            taskCompleted = true;
            canBeInterupted = true;
        }

        if(Vector3.Distance(transform.position, animalAI.transform.position) <= bossAnimalManager.AttackReach && canAttack)
        {
            boss.transform.rotation = Quaternion.LookRotation(new Vector3(animalAI.transform.position.x, 0, animalAI.transform.position.z) - new Vector3(transform.position.x, 0, transform.position.z));
            if (attackTimer >= boss.AttackTime)
            {
                animalAI.TakeDMG(bossAnimalManager.Damage);
                attackTimer = 0;
                return;
            }
        }
        else
        {
            canAttack = false;
            (bool reachedTarget, bool reachedNext) = boss.MovementScript.BossMove();
            if (reachedNext)
            {
                canAttack = true;
                canBeInterupted = true;
                taskCompleted = true;
            }
        }
        attackTimer += Time.deltaTime;
        
    }

    public override void OnExitState()
    {
        
    }
}
