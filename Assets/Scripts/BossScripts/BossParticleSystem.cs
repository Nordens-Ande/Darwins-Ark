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
    private const float maxRateOverTime = 3.0f;

    private const float minParticleSize = 0.6f;
    private const float maxParticleSize = 1.4f;

    private Color minStartColor = new Color(0.7f, 0.7f, 0.7f);
    private Color maxStartColor = new Color(0.085f, 0.085f, 0.085f);

    private void Start()
    {
        partSystem = gameObject.GetComponent<ParticleSystem>();
        if (partSystem == null) return;
        healthScript = GetComponentInParent<BossHealth>();
        if (healthScript == null) return;

        healthScript.OnBossTakeDamage += BossTakeDamage;

        emission = partSystem.emission;
        main = partSystem.main;

        emission.rateOverTime = minRateOverTime;
        main.startSize = minParticleSize;
        main.startColor = minStartColor;
    }

    private void BossTakeDamage(BossTakeDamageData data)
    {
        float healthRatio = data.NewHealth / data.MaxHealth;
        float damage = 1 - healthRatio;
        emission.rateOverTime = Mathf.Lerp(minRateOverTime, maxRateOverTime, damage);
        main.startSize = Mathf.Lerp(minParticleSize, maxParticleSize, damage);
        main.startColor = Color.Lerp(minStartColor, maxStartColor, damage);
    }
    private void OnDestroy()
    {
        if (healthScript != null)
            healthScript.OnBossTakeDamage -= BossTakeDamage;
    }
}
