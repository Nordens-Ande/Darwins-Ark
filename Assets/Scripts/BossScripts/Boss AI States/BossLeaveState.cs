using UnityEngine;

public class BossLeaveState
{
    private Boss boss;
    private Boat boat;

    private bool reachedBeachTile = false;

    public void Initialize(Boss boss, Boat boat)
    {
        this.boss = boss;
        this.boat = boat;
    }

    public void Tick()
    {
        if(!reachedBeachTile)
        {
            (bool reachedTarget, bool reachedNext) = boss.MovementScript.BossMove();
            reachedBeachTile = reachedTarget;
            return;
        }

        if(boat.AtBeachTile && !boss.IsLoaded)
        {
            if(boss.LoadOntoBoat())
            {
                boat.LeaveBeachTile();
            }
        }
    }
}
