using UnityEngine;

public class BossTerraMoveContainer : Container<Boss>
{
    public override float Evaluate(Boss boss)
    {
        if (boss.DebugScores) Debug.Log("BossTerraMoveContainer : 0f");
        return 0.5f;
    }
}
