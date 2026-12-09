using System;
using UnityEngine;

public class BossTakeDamageData
{
    private float damageAmount;
    private float newHealth;
    private float maxHealth;

    public float DamageAmount => damageAmount;
    public float NewHealth => newHealth;
    public float MaxHealth => maxHealth;

    public BossTakeDamageData(float damageAmount, float newHealth, float maxHealth)
    {
        this.damageAmount = damageAmount;
        this.newHealth = newHealth;
        this.maxHealth = maxHealth;
    }
}
