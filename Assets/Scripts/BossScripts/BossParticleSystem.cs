using UnityEngine;

/// <summary>
/// manages the smoke particle from the boss
/// </summary>
public class BossParticleSystem : MonoBehaviour
{
    private ParticleSystem partSystem;
    private ParticleSystem.EmissionModule emission;
    private ParticleSystem.MainModule main;
    private ParticleSystem.VelocityOverLifetimeModule velocity;
    private ParticleSystem.ShapeModule shape;

    private BossHealth healthScript;

    private const float minRateOverTime = 0;
    private const float maxRateOverTime = 2;

    private void Start()
    {
        partSystem = gameObject.GetComponent<ParticleSystem>();
        if (partSystem == null) return;
        healthScript = GetComponentInParent<BossHealth>();
        if (healthScript == null) return;

        healthScript.OnBossTakeDamage += BossTakeDamage;

        emission = partSystem.emission;
        main = partSystem.main;
    }

    private void BossTakeDamage(BossTakeDamageData data)
    {
        float healthRatio = data.NewHealth / data.MaxHealth;
        emission.rateOverTime = 1 - Mathf.Lerp(minRateOverTime, maxRateOverTime, healthRatio);

        //change size?
        //change color?
    }
}
