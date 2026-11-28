using Assets.Scripts.Environment;
using UnityEngine;

public class BossTerraformContainer : Container<Boss>
{
    private TileManager tileManager = TileManager.Instance;
    public override float Evaluate(Boss boss)
    {
        if(tileManager == null)
        {
            Debug.LogWarning("tileManager null in bossTerraformContainer");
            return 0f;
        }

        BossTerraManager manager = boss.BossTypeManager as BossTerraManager;
        if(manager == null)
        {
            Debug.LogWarning("cast failed in BossTerraformContainer");
            return 0f;
        }

        Tile bossTile = tileManager.GetTile(boss.transform.position);
        if (bossTile == null)
        {
            //Debug.Log("bossTile not found, BossTerraformContainer");
            return 0f;
        }

        if(boss.ClosestAttackTilePath == null)
        {
            //Debug.Log("boss.closesAttackTilePath == null, BossTerraformContainer");
            return 0f;
        }
        
        if(boss.ClosestAttackTilePath.Count < 2) return 0f;

        if (tileManager.GetTile(boss.transform.position) == boss.ClosestAttackTilePath[^2] && !manager.AttackTileIsLevel)
        {
            if (boss.DebugScores) Debug.Log("BossTerraFormContainer : 1f");
            return 1f;
        }
        if (boss.DebugScores) Debug.Log("BossTerraFormContainer : 0f");
        return 0f;
    }
}
