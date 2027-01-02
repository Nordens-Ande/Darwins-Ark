using UnityEngine;
using Assets.Scripts.Environment;
using System.Collections;
using Unity.VisualScripting;

public class PlantFire : MonoBehaviour
{
    private LightningDeityManager lightningDeityManager;
    private RainDeityManager rainDeityManager;
    private TileManager tileManager;

    [SerializeField] private Plant plant;
    private Tile tile;
    [SerializeField] private ParticleSystem partSystem;
    private ParticleSystem.EmissionModule emissionModule;

    private bool isActive = false;

    private float fireDuration = 7;
    private float fireTimer = 0;

    public bool IsActive => isActive;

    private void Start()
    {
        lightningDeityManager = LightningDeityManager.Instance;
        if(lightningDeityManager != null )
        {
            lightningDeityManager.OnLightningTriggered += LightningStruck;
        }

        rainDeityManager = RainDeityManager.Instance;
        if(rainDeityManager != null)
        {
            rainDeityManager.OnRainTriggered += RainStarted;
        }

        tileManager = TileManager.Instance;
        if(tileManager != null)
        {
            tileManager.ChunksCleaned += ChunksChanged;
        }

        tile = plant.CurrentTile;

        emissionModule = partSystem.emission;
        emissionModule.enabled = false;
    }

    private void LightningStruck(LightningEventData data)
    {
        if (data.Tile != tile) return;
        StartFire();
    }

    private void RainStarted(RainEventData data)
    {
        if (!isActive) return;
        if (!data.Tiles.Contains(tile)) return;
        StopFire();
    }

    private void ChunksChanged(Chunk[] chunks)
    {
        if (!isActive) return;

        PlantManager.Instance.RefreshWaterProximity(plant);

        if (plant.WaterProximity == WaterProximity.Close)
        {
            StopFire();
        }
    }

    public bool StartFire()
    {
        if (isActive) return false;
        if (tile.IsWetFromRain) return false;
        if (plant.WaterProximity == WaterProximity.Close) return false;
        isActive = true;
        emissionModule.enabled = true;
        return true;
    }

    private void StopFire()
    {
        isActive = false;
        emissionModule.enabled = false;
        fireTimer = 0;
    }

    private void Update()
    {
        if(!isActive) return;
        fireTimer += Time.deltaTime;
        if(fireTimer >= fireDuration)
        {
            Unsubscribe();
            plant.DamagePlant(plant.Health);
        }
    }

    private void Unsubscribe()
    {
        if (lightningDeityManager != null)
            lightningDeityManager.OnLightningTriggered -= LightningStruck;

        if (rainDeityManager != null)
            rainDeityManager.OnRainTriggered -= RainStarted;

        if (tileManager != null)
            tileManager.ChunksCleaned -= ChunksChanged;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }
}

