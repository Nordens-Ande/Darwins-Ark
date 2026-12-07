using UnityEngine;

public abstract class BossTypeManager : MonoBehaviour
{
    protected Boss boss;

    public abstract bool CheckToLeave();
    public abstract void Initialize(Boss boss);
    public abstract void OnTick();
}
