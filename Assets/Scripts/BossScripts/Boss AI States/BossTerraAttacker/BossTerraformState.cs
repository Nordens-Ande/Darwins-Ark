using Assets.Scripts.Environment;
using System.Collections.Generic;
using UnityEngine;

public class BossTerraformState : BossAIState
{
    private BossTerraManager bossTerraManager;
    private TileManager tileManager;

    private Tile attackTile;
    private bool atStopTile;

    private float attackTimer;
    private const float attackTime = 0.5f;

    public override void Initialize(Boss boss)
    {
        this.boss = boss;
        bossTerraManager = gameObject.GetComponent<BossTerraManager>();
        container = new BossTerraformContainer();
        tileManager = TileManager.Instance;
    }

    public override bool OnEnterState()
    {
        canBeInterupted = false;
        taskCompleted = false;

        if (boss.ClosestAttackTilePath == null) return false;

        attackTile = boss.ClosestAttackTilePath[^1];

        boss.ClosestAttackTilePath.RemoveAt(boss.ClosestAttackTilePath.Count - 1);
        boss.MovementScript.CurrentPath = boss.ClosestAttackTilePath;

        attackTimer = 0;
        atStopTile = false;

        return true;
    }

    public override void Tick()
    {
        canBeInterupted = false;
        taskCompleted = false;
        if (!atStopTile)
        {
            (bool reachedTarget, bool reachedNext) = boss.MovementScript.BossMove();
            if (reachedNext)
            {
                canBeInterupted = true;
            }
            atStopTile = reachedTarget;
            return;
        }

        boss.transform.rotation = Quaternion.LookRotation(new Vector3(attackTile.Position.x, 0, attackTile.Position.z) - new Vector3(transform.position.x, 0 , transform.position.z));

        if(attackTimer >= attackTime)
        {
            attackTimer = 0;
            Chunk chunk = tileManager.GetChunk(attackTile.GridPosition);
            if (attackTile.GetHeight() > bossTerraManager.ConcreteHeight)
            {
                chunk.IncreaseTileHeight(attackTile.GridPosition, -bossTerraManager.HeightDelta);
                if (attackTile.GetHeight() < bossTerraManager.ConcreteHeight)
                {
                    attackTile.Height = bossTerraManager.ConcreteHeight;
                    taskCompleted = true;
                    canBeInterupted = true;
                }
            }
            else if (attackTile.GetHeight() < bossTerraManager.ConcreteHeight)
            {
                chunk.IncreaseTileHeight(attackTile.GridPosition, bossTerraManager.HeightDelta);
                if (attackTile.GetHeight() > bossTerraManager.ConcreteHeight)
                {
                    attackTile.Height = bossTerraManager.ConcreteHeight;
                    taskCompleted = true;
                    canBeInterupted = true;
                }
            }
            else
            {
                taskCompleted = true;
                canBeInterupted = true;
            }
        }
        else
        {
            attackTimer += Time.deltaTime;
        }
        
    }

    public override void OnExitState()
    {

    }
}
