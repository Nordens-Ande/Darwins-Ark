using Assets.Scripts.Environment;
using System;
using UnityEngine;

public class BossHealth : MonoBehaviour
{
    private LightningDeityManager lightningDeityManager;
    private TileManager tileManager;

    private int deityPoints; //how much deity points will be rewarded on kill.

    [SerializeField] float maxHealth;
    [SerializeField, ReadOnly] private float health;
    private bool isAlive;

    private float damageFromLightning = 75;

    public event Action<BossDeathEventData> OnBossDeath;
    public event Action<BossTakeDamageData> OnBossTakeDamage;

    public int DeityPoints
    {
        get { return deityPoints; }
        set { deityPoints = value; }
    }
    public float MaxHealth => maxHealth;
    public float Health => health;
    public bool IsAlive => isAlive;

    private void Start()
    {
        lightningDeityManager = LightningDeityManager.Instance;
        if(lightningDeityManager != null )
        {
            lightningDeityManager.OnLightningTriggered += TakeLightningDamage;
        }

        tileManager = TileManager.Instance;

        isAlive = true;
        health = maxHealth;
    }

    public void TakeLightningDamage(LightningEventData data)
    {
        if (tileManager == null) return;
        if(tileManager.GetTile(transform.position) == data.Tile)
        {
            TakeDamage(damageFromLightning, true);
        }
    }

    public void TakeDamage(float damage, bool awardDeity)
    {
        health -= damage;

        OnBossTakeDamage?.Invoke(new BossTakeDamageData(damage, health, maxHealth));

        if (health <= 0)
        {
            if (awardDeity)
            {
                OnBossDeath?.Invoke(new BossDeathEventData(this, deityPoints));
            } 
            else
            {
                OnBossDeath?.Invoke(new BossDeathEventData(this, 0));
            }

            if(lightningDeityManager != null)
            {
                lightningDeityManager.OnLightningTriggered -= TakeLightningDamage;
            }
        }
        
    }
}
