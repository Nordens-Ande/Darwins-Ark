using UnityEngine;

public class BossAttackAnimalContainer : Container<Boss>
{
    public override float Evaluate(Boss boss)
    {
        if (boss.ClosestAttackTilePath == null) return 0f;//no plants that are reachable

        if (boss.DebugScores)
            Debug.Log("BossAttackAnimalContainer : 1f");

        return 1f;
        
    }
}
