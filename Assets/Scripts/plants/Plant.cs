using UnityEngine;
using Assets.Scripts.Environment;


/// <summary>
/// This script is what every plant is, it holds thier atributes stats etc
/// </summary>


public class Plant : MonoBehaviour
{
    [SerializeField] private PlantFire plantFire;

    //every plant has this:
    [Header("Plant Stats")]
    [SerializeField] float growthSpeed = 1.0f;
    [SerializeField] float health = 100.0f;
    [SerializeField] float hungerEffectiveness = 1f;
    [SerializeField, ReadOnly] float timeSinceLastGrowth = 0.0f;
    [SerializeField, ReadOnly] bool canBeEaten = false;
    [SerializeField] float PlantSmellRadius = 5.0f; // the radius of where animals can smell the plant
    [SerializeField, ReadOnly] Tile currentTile; // the tile that the plant is currently on
    [Space]
    [SerializeField] float isCloseToWaterRange = 4.0f; // how close a plant needs to be to water to be considered close to water
    [SerializeField] float isFarFromWaterRange = 9.0f; // how far away a plant needs to be from water to be considered far away from water
    [SerializeField, ReadOnly] bool isCloseToWater = false;
    [Space]
    public ParticleSystem waterParticles;   
    public bool activeParticles = false;
    public WaterProximity waterProximity = WaterProximity.Unknown;
    public float hungerEffectivenessModifier = 1f;

    [Header("Plant Growth Stage")]
    [SerializeField] GrowthStage currentStage = GrowthStage.seed;
    [Space]

    // this is the models for the different stages of the plant
    [Header("Plant Models")]
    [SerializeField] GameObject seedPrefab;
    [SerializeField] GameObject sproutPrefab;
    [SerializeField] GameObject growthlingPrefab;
    [SerializeField] GameObject grownPrefab;
    [Space]

    private PlantValues initialValues;
    private PlantValues currentValues;
    private BiomeType effectType = BiomeType.Normal;

    public PlantValues InitialValues 
    { 
        get => initialValues; 
        set => initialValues = value;
    }
    public PlantValues CurrentValues 
    { 
        get => currentValues; 
        set => currentValues = value;
    }
    public BiomeType EffectType 
    {
        get => effectType; 
        set => effectType = value;
    }

    BiomeManager biomeManager;

    // the seed this plant came from, this is what the player gets when an animal eats the plant
    public Seed SourceSeed { get; set; }

    private GameObject currentModelInstance; // this is the model currently used for the plant
    public Tile CurrentTile => currentTile; // this is the tile that the plant is currently on

    public PlantFire FireScript => plantFire;

    public WaterProximity WaterProximity => waterProximity;

    public enum GrowthStage
    {
        seed,
        sprout,
        growthling,
        grown,
    }


    void Start()
    {
        biomeManager = BiomeManager.Instance;
        PlantParticleSystem particleSystem = gameObject.GetComponent<PlantParticleSystem>();
        if (particleSystem == null) gameObject.AddComponent<PlantParticleSystem>();
        initialValues = new PlantValues(health, IsCloseToWaterRange, isFarFromWaterRange, GrowthSpeed, PlantSmellRadius);
        CurrentValues = initialValues;
        updateVisulas();
        biomeManager.OnBiomeChange += OnBiomeChangePlant;
    }

    private void Update()
    {
        // Update the time since last growth
        timeSinceLastGrowth += Time.deltaTime;

    }


    // unity calls this everytime something is changed in the inspector
#if UNITY_EDITOR
    private void OnValidate()
    {
        // we only want to update the prefab if the game is not running and the object is in the scene
        if (gameObject.scene.rootCount == 0)
        {
            return;
        }

        //This makes sure that the updateVisuals function is called after the inspector
        //has finished updating the serialized fields. So it does not create a new model
        //for every change in the inspector, but only after all changes have been made.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
            {
                updateVisulas();
            }
        };
    }
#endif


    void ResetGrowthTimer()
    {
        timeSinceLastGrowth = 0.0f;
    }


    void updateVisulas()
    {
        //Clear out the previous model instance if it exists
        clearAllChildren();


        //Figure out which prefab to instantiate
        GameObject prefabToSpawn = null;

        switch (currentStage)
        {
            case GrowthStage.seed:
                prefabToSpawn = seedPrefab;
                break;
            case GrowthStage.sprout:
                prefabToSpawn = sproutPrefab;
                break;
            case GrowthStage.growthling:
                prefabToSpawn = growthlingPrefab;
                break;
            case GrowthStage.grown:
                prefabToSpawn = grownPrefab;
                break;
        }

        //Spawn the new model directly as a child of this object
        if (prefabToSpawn != null)
        {
            currentModelInstance = Instantiate(prefabToSpawn, transform);
            currentModelInstance.transform.localPosition = Vector3.zero;

            //we keep the local y x z rotation of the prefab so x/z rot is right and y rot i kept from random rot in the manager
            currentModelInstance.transform.localRotation = prefabToSpawn.transform.localRotation;
        }

        // the new model needs to be wilted too if the plant already was
        if (Application.isPlaying) GetWilt().SetModel(currentModelInstance);
    }

    private PlantWilt GetWilt()
    {
        if (!TryGetComponent(out PlantWilt wilt)) wilt = gameObject.AddComponent<PlantWilt>();
        return wilt;
    }

    private void clearAllChildren()
    {
        // dont run if its just an asset
        if (gameObject.scene.rootCount == 0) return;

        // loop backwards so DestroyImmediate doesn't skip children
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            // keep the water particle effect
            if (waterParticles != null && child == waterParticles.transform) continue;

            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                // in editor mode we need to use DestroyImmediate instead of Destroy
                DestroyImmediate(child.gameObject);
            }
        }
    }

    private void OnDestroy()
    {
        //if the plant is destroyed, we need to clear the tile it was on
        if (currentTile != null)
        {
            currentTile.ClearPlant();
        }
    }







    ///////////////////// <summary>
    ///////////////////// This is public functions
    public void DamagePlant(float damageAmount)
    {
        health -= damageAmount;
        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    public void GrowPlant()
    {
        //Increase the growth stage of the plant
        if (currentStage < GrowthStage.grown)
        {
            currentStage++;
            ResetGrowthTimer();
            updateVisulas();
        }

        //if the plant is fully gorwn we can eat it
        if (currentStage == GrowthStage.grown)
        {
            canBeEaten = true;
        }

    }

    //this will destroy the plant
    public void EatPlant()
    {
        if (canBeEaten)
        {
            DamagePlant(health);
        }
    }

    public void OccupyTile(Tile tile)
    {
        currentTile = tile;
        if (tile != null)
        {
            tile.SetPlant(this);
        }
    }

    public void SetWilted(bool wilted)
    {
        GetWilt().SetWilted(wilted);
    }

    public void SetGrowthStage(GrowthStage newStage)
    {
        currentStage = newStage;
        ResetGrowthTimer();
        updateVisulas();

        // Uppdatera om plantan kan �tas baserat p� stadiet
        if (currentStage == GrowthStage.grown)
        {
            canBeEaten = true;
        }
    }

    // Smell strength from the tile plant is on (needed for wind deity)
    public float GetSmellStrengthAtTile(Tile targetTile)
    {
        if (targetTile == null || currentTile == null)
            return 0f;

        Vector2Int plantPos = currentTile.GridPosition;
        Vector2Int targetPos = targetTile.GridPosition;

        Vector3 directionToTargetTile = new Vector3(targetPos.x, 0, targetPos.y) - new Vector3(plantPos.x, 0, plantPos.y);
        float distance = Vector2Int.Distance(plantPos, targetPos);

        float strength = 0f;

        if (distance <= PlantSmellRadius)
        {
            strength = 1f - (distance / PlantSmellRadius);
        }

        if (currentTile.WindStrength > 0f && distance > 0f)
        {
            float alignment = Vector3.Dot(currentTile.WindDirection, directionToTargetTile.normalized);
            strength += alignment * currentTile.WindStrength;
        }
        
        return Mathf.Max(strength, 0f);
    }

    public void OnBiomeChangePlant(BiomeType type) 
    {
        float charge = biomeManager.BiomeEffect.GetValueChange(type, effectType);
        biomeManager.BiomeEffect.ResetPlantValue(charge, this);
    }

    public void NewInitialValues(float health, float isclosetowaterrange, float isFarFromWaterRange, float growthspeed, float plantsmellradius) 
    {
        initialValues = new PlantValues(health, isclosetowaterrange, isFarFromWaterRange, growthspeed, plantsmellradius);
    }

    ///////////////////// <summary>
    ///////////////////// This is where getters are loctaed
    public float GrowthSpeed
    {
        get
        {
            return growthSpeed;
        }
        set
        {
            growthSpeed = value;
        }
    }

    public float TimeSinceLastGrowth => timeSinceLastGrowth;
    public bool IsCloseToWater => isCloseToWater;
    public float IsCloseToWaterRange
    {
       get => isCloseToWaterRange;
       set => isCloseToWaterRange = value;
    }
    public float IsFarFromWaterRange
    {
        get => isFarFromWaterRange;
        set => isFarFromWaterRange = value;
    }
    public float Health
    { 
        get => health; 
        set => health = value;
    }
    public float HungerEffectiveness
    {
        get => hungerEffectiveness * hungerEffectivenessModifier;
        set => hungerEffectiveness = value;
    }


    //[SerializeField] GameObject seedPrefab;
    //[SerializeField] GameObject sproutPrefab;
    //[SerializeField] GameObject growthlingPrefab;
    //[SerializeField] GameObject grownPrefab;

    public GameObject SeedPrefab 
    { 
        get => seedPrefab;
        set => seedPrefab = value;
    }

    public GameObject SproutPrefab 
    {
        get => sproutPrefab;
        set => sproutPrefab = value;
    }

    public GameObject GrowthlingPrefab 
    { 
        get => growthlingPrefab;
        set => growthlingPrefab = value;
    }

    public GameObject GrownPrefab 
    { 
        get => grownPrefab;
        set => grownPrefab = value;
    }


    public bool CanBeEaten
    {
        get
        {
            //returns true if the plant can be eaten or if it is fully grown
            return canBeEaten || currentStage == GrowthStage.grown;
        }
    }

    public float PlantSmellRadiusValue
    {
        get
        {
            return PlantSmellRadius;
        }
        set
        {
            PlantSmellRadius = value;
        }
    }
    
}