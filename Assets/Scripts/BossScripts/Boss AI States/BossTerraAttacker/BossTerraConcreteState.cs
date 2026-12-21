using Assets.Scripts.Environment;
using UnityEngine;

public class BossTerraConcreteState : BossAIState
{
    private BossTerraManager bossTerraManager;
    private TileManager tileManager;

    private Tile attackTile;
    private bool atTarget;

    private float attackTimer;

    public override void Initialize(Boss boss)
    {
        this.boss = boss;
        bossTerraManager = gameObject.GetComponent<BossTerraManager>();
        container = new BossConcreteContainer();
        tileManager = TileManager.Instance;
    }

    public override bool OnEnterState()
    {
        canBeInterupted = false;
        taskCompleted = false;

        if (boss.ClosestAttackTilePath == null) return false;

        attackTile = boss.ClosestAttackTilePath[^1];
        boss.MovementScript.CurrentPath = boss.ClosestAttackTilePath;

        atTarget = false;
        attackTimer = 0;

        return true;
    }

    public override void Tick()
    {
        canBeInterupted = false;
        taskCompleted = false;
        if (!atTarget)
        {
            (bool reachedTarget, bool reachedNext) = boss.MovementScript.BossMove();

            if (reachedNext && !reachedTarget)
            {
                canBeInterupted = true;
            }
            atTarget = reachedTarget;
        }
        else
        {
            if(attackTile != null && attackTile.Type == TileType.Concrete)
            {
                taskCompleted = true;
                canBeInterupted = true;
            }
            if(attackTimer >= boss.AttackTime)
            {
                attackTimer = 0;
                //lay concrete
                attackTile.SetType(TileType.Concrete);
                attackTile.ClearPlant();
                canBeInterupted = true;
                taskCompleted = true;
            }
            else
            {
                attackTimer += Time.deltaTime;
            }
        }
    }

    public override void OnExitState()
    {
       
    }
}
