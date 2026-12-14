using Assets.Scripts.Environment;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Assets.Scripts.Environment
{
    public class IslandNoise : SingletonManager<IslandNoise>
    {
        [Serializable]
        private struct NoiseDetailLevels
        {
            //public float largeNoise, mediumNoise, smallNoise;
            //public float largeOffset, mediumOffset, smallOffset;

            public float largeScaler;
            public float largeOffset;
            [Space]
            public float mediumScaler;
            public float mediumOffset;
            [Space]
            public float smallScaler;
            public float smallOffset;

            public NoiseDetailLevels(float largeScaler, float largeOffset, float mediumScaler, float mediumOffset, float smallScaler, float smallOffset)
            {
                this.largeScaler = largeScaler;
                this.largeOffset = largeOffset;

                this.mediumScaler = mediumScaler;
                this.mediumOffset = mediumOffset;

                this.smallScaler = smallScaler;
                this.smallOffset = smallOffset;
            }
        }

        private TileManager tileManager;
        private LakeGenerator lakeGenerator;

        [SerializeField] private int seed = -1;

        [Space]

        [Header("Island")]
        [SerializeField] private float islandRadius = 30;
        //[SerializeField] private float coastlineAngleStep = 30;

        [Space]

        [Header("Coastline Noise")]
        [SerializeField] private float coastlineFrequency = 1f;
        [SerializeField] private float coastlineVariation = 0.15f; //percent variation from islandRadius
        [SerializeField] private NoiseDetailLevels coastlineNoiseLevels = new NoiseDetailLevels(2f, 0, 4f, 100f, 12f, 200f);

        [Space]

        [Header("Beach")]
        [SerializeField] private float beachStartHeight = 1f;
        [SerializeField] private float beachWidth = 4;
        [SerializeField] private float beachMinHeight = 0.5f;

        [Space]

        [Header("Terrain")]
        [SerializeField] private bool generateTerrain = true;
        [SerializeField] private float baseHeight = 1f;
        [SerializeField] private float defaultColorVariation = 0.05f;
        
        [SerializeField] private NoiseDetailLevels terrainNoiseLevels = new NoiseDetailLevels(0.01f, 0, 0.03f, 100f, 0.08f, 200f);

        [Space]

        [Header("Ocean")]
        [SerializeField] private bool slopeOceanFloor = true;

        public int Seed => seed;

        public float MaxIslandRadius => islandRadius * (1 + coastlineVariation);

        public float DefaultColorVariation => defaultColorVariation;

        public float BaseHeight => baseHeight; // for concrete boss

        protected override void Awake()
        {
            base.Awake();

            if (seed < 0)
            {
                //seed = (int)System.DateTime.Now.Ticks;
                seed = UnityEngine.Random.Range(short.MinValue, short.MaxValue);
            }

            UnityEngine.Random.InitState(seed);
        }

        //void Start()
        //{
        //    tileManager = TileManager.Instance;
        //    lakeGenerator = LakeGenerator.Instance;

        //    //if (seed < 0)
        //    //{
        //    //    //seed = (int)System.DateTime.Now.Ticks;
        //    //    seed = UnityEngine.Random.Range(short.MinValue, short.MaxValue);
        //    //}
        //}
        public void Initialize()
        {
            tileManager = TileManager.Instance;
            lakeGenerator = LakeGenerator.Instance;

        }

        // Update is called once per frame
        void Update()
        {

        }

        private float GetCoastlineRadius(float angle)
        {
            float x = Mathf.Cos(angle) * coastlineFrequency;
            float y = Mathf.Sin(angle) * coastlineFrequency;

            //Different detail levels (large is the coast shape while the small is the details)
            NoiseDetailLevels levels = coastlineNoiseLevels; //make a method for this part

            float large = Mathf.PerlinNoise(x * levels.largeScaler + seed + levels.largeOffset, y * levels.largeScaler + seed + levels.largeOffset);
            float medium = Mathf.PerlinNoise(x * levels.mediumScaler + seed + levels.mediumOffset, y * levels.mediumScaler + seed + levels.mediumOffset);
            float small = Mathf.PerlinNoise(x * levels.smallScaler + seed + levels.smallOffset, y * levels.smallScaler + seed + levels.smallOffset);

            //resulting noise
            float noise = large * 0.60f + medium * 0.30f + small * 0.10f; //add ratio drawer for this

            //changing noise range from 0..1 to -1..1
            float centeredNoise = (noise - 0.5f) * 2f;

            //return Mathf.Lerp(islandRadius * (1f - coastlineVariation), islandRadius * (1f + coastlineVariation), noise);
            return islandRadius * (1f + centeredNoise * coastlineVariation);
        }


        //[Obsolete] float GetIslandMask(Vector2 worldPos)
        //{
        //    float distance = worldPos.magnitude;
        //    float angle = Mathf.Atan2(worldPos.y, worldPos.x);

        //    float coastlineRadius = GetCoastlineRadius(angle);

        //    float distance01 = distance / coastlineRadius;

        //    return 1f - Mathf.SmoothStep(0.98f, 1.0f, distance01);
        //}

        private float GetTerrainHeight(Vector2 worldPos)
        {
            //float large = Mathf.PerlinNoise(worldPos.x * 0.1f + seed, worldPos.y * 0.1f + seed);

            //float medium = Mathf.PerlinNoise(worldPos.x * 0.03f + seed + 100, worldPos.y * 0.03f + seed + 100);

            //float small = Mathf.PerlinNoise(worldPos.x * 0.08f + seed + 200, worldPos.y * 0.08f + seed + 200);

            if (!generateTerrain)
                return 0f;

            float x = worldPos.x;
            float y = worldPos.y;

            NoiseDetailLevels levels = terrainNoiseLevels;

            float large = Mathf.PerlinNoise(x * levels.largeScaler + seed + levels.largeOffset, y * levels.largeScaler + seed + levels.largeOffset);
            float medium = Mathf.PerlinNoise(x * levels.mediumScaler + seed + levels.mediumOffset, y * levels.mediumScaler + seed + levels.mediumOffset);
            float small = Mathf.PerlinNoise(x * levels.smallScaler + seed + levels.smallOffset, y * levels.smallScaler + seed + levels.smallOffset);

            return large * 0.65f + medium * 0.25f + small * 0.10f;
        }

        public float GetHeight(Vector2 worldPos)
        {
            //float distance = worldPos.magnitude;
            //float angle = Mathf.Atan2(worldPos.y, worldPos.x);

            //float coastlineRadius = GetCoastlineRadius(angle);

            ////islandMask
            //if (distance < coastlineRadius - beachWidth * 2)
            //{
            //    return baseHeight + GetTerrainHeight(worldPos);
            //}

            //if (distance < coastlineRadius - beachWidth)
            //{
            //    return Mathf.SmoothStep(beachStartHeight, baseHeight + GetTerrainHeight(worldPos), (coastlineRadius - distance - beachWidth) / beachWidth);
            //}

            //if (distance < coastlineRadius)
            //{
            //    return Mathf.SmoothStep(beachMinHeight, beachStartHeight, (coastlineRadius - distance) / beachWidth);
            //}

            //return 0f;
            TileType deadEnd;
            return GetHeight(worldPos, out deadEnd);
        }

        public Color GetColor(Vector2 worldPos)
        {
            float distance = worldPos.magnitude;
            float angle = Mathf.Atan2(worldPos.y, worldPos.x);

            float coastlineRadius = GetCoastlineRadius(angle);

            if (distance < coastlineRadius - beachWidth)
                return Color.lawnGreen;
            else
                return Color.softYellow;
        }

        public float GetHeight(float x, float z)
        {
            return GetHeight(new Vector2(x, z));
        }

        public float GetHeight(float x, float z, out TileType type)
        {
            return GetHeight(new Vector2(x, z), out type);
        }

        public float GetHeight(Vector2 worldPos, out TileType type)
        {
            float heightResult = 0;

            float distance = worldPos.magnitude;
            float angle = Mathf.Atan2(worldPos.y, worldPos.x);

            float coastlineRadius = GetCoastlineRadius(angle);

            //islandMask
            if (distance < coastlineRadius - beachWidth * 2)
            {
                heightResult = baseHeight + GetTerrainHeight(worldPos);
                type = TileType.Grass;
            }
               
            else if (distance < coastlineRadius - beachWidth)
            {
                heightResult = Mathf.SmoothStep(beachStartHeight, baseHeight + GetTerrainHeight(worldPos), (coastlineRadius - distance - beachWidth) / beachWidth);
                type = TileType.Grass;
            }
                
            else if (distance < coastlineRadius)
            {
                heightResult = Mathf.SmoothStep(beachMinHeight, beachStartHeight, (coastlineRadius - distance) / beachWidth);
                type = TileType.Beach;
            }
            else
            {
                type = TileType.Ocean;
                //heightResult = coastlineRadius / distance;
                if (slopeOceanFloor)
                    heightResult = - (distance - coastlineRadius) / coastlineRadius;
            }

            return heightResult;
        }


#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying || tileManager == null)
                return;

            UnityEngine.Random.InitState(seed);

            //lakeGenerator = new LakeGenerator(this);
            
            if (lakeGenerator != null)
            {
                lakeGenerator.GenerateLakes();

                if (lakeGenerator.resolveLakeAmount)
                    lakeGenerator.ResolveLakes();
            }

            for (int i = 0; i < tileManager.chunks.Count; i++)
            {
                Chunk chunk = tileManager.chunks[i];

                //for (int x = 0; x < chunk.Size; x++)
                //{
                //    for (int z = 0; z < chunk.Size; z++)
                //    {
                //        TileType type = TileType.Ocean;
                //        float y = useNoise ? IslandNoise.Instance.GetHeight(x + chunk.position.x, z + position.y, out type) : 0f;
                //        tiles[x, z] = new Tile(new Vector3(x + position.x, y, z + position.y), new Vector3(x, y, z), type);
                //    }
                //}
                tileManager.chunks[i] = new Chunk(chunk.position, chunk.Size);

                tileManager.chunks[i].isDirty = true;
            }

            tileManager.GenerateSaltWater();
        }
#endif


        public static uint Hash(uint x, uint y, uint z, uint index)
        {
            uint h = x * 374761393u;
            h += y * 668265263u;
            h += z * 2147483647u;
            h += index * 1274126177u;

            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;

            return h;
        }

        public static float Hash01(uint x, uint y, uint z, uint index)
        {
            return Hash(x, y, z, index) / (float)uint.MaxValue;
        }
        public static float Hash01(uint x, uint z, uint index)
        {
            return Hash(x, 0, z, index) / (float)uint.MaxValue;
        }
    }
}

