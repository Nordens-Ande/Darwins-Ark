using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Environment
{
    public enum BiomeType
    {
        Normal, // just the green grass
        Infected,
        Autumn,
        Ice,
        fire

        // if you add a new biome you have to make it in List<BiomeDefinition> 
    }

    [System.Serializable]
    public struct BiomeDefinition
    {
        public BiomeType type;
        public Color color;
        public float colorVariation;

        public BiomeDefinition(BiomeType type, Color color, float colorVariation)
        {
            this.type = type;
            this.color = color;
            this.colorVariation = colorVariation;
        }
    }

    public class BiomeManager : SingletonManager<BiomeManager>
    {
        //public static BiomeManager Instance = null; //we dont need this because we inherit from SingletonManager

        [Header("Base Colours")]
        [SerializeField] private Color grassColor = Color.lawnGreen;
        [SerializeField] private Color sandColor = Color.yellow; // beach

        [Header("Biome Settings")]
        [SerializeField]
        private List<BiomeDefinition> biomes = new List<BiomeDefinition>
        {
            new BiomeDefinition(BiomeType.Infected, Color.purple, 0.05f),
            new BiomeDefinition(BiomeType.Autumn, new Color(1f, 0.55f, 0.1f), 0.05f),
            new BiomeDefinition(BiomeType.fire, Color.indianRed, 0.05f), 
            new BiomeDefinition(BiomeType.Ice, Color.aliceBlue, 0.05f),
            new BiomeDefinition(BiomeType.Normal, Color.lawnGreen, 0.05f)
        };

        [Tooltip("Higher = rounder patches with fewer holes. 1 = fully random growth.")]
        [SerializeField, Range(1, 10)] private int compactness = 3;
        [Tooltip("Fill leftover single-tile holes")]
        [SerializeField] private bool fillHoles = true;

        [Header("Biome Cycle")]
        [SerializeField] private float minutesUntilFirstChange = 5f;
        [SerializeField] private float minutesBetweenChanges = 5f;
        [SerializeField] private float transitionSeconds = 30f; // how long one swap takes to spread
        [SerializeField, ReadOnly] private float timerSeconds = 0f; // elapsed time
        [SerializeField] private bool triggerChangeNow = false; // debug button

        [Space]

        [SerializeField] private float colorLerpTime = 1f;
        [Tooltip("Where x is lower bounds and y upper bounds.")]
        [SerializeField] private Vector2 colorLerpTimeVariation;

        private readonly List<BiomeType> activeBiomes = new List<BiomeType> { BiomeType.Normal };
        private bool isTransitioning = false;
        private bool tilesRegistered = false;

        private BiomeEffect biomeEffect; //For getting, applying changes to animal/plants
        public BiomeEffect BiomeEffect => biomeEffect;



        // For UI to see how long it is until next change, and if we are in a transition
        public float TimerSeconds => timerSeconds;
        public bool IsTransitioning => isTransitioning;
        public float CurrentIntervalSeconds => (activeBiomes.Count < 2 ? minutesUntilFirstChange : minutesBetweenChanges) * 60f;

        private BiomeType? nextBiome = null;
        private int nextReplaceIndex = 0;
        public Color NextBiomeColor => nextBiome.HasValue ? GetBiomeColor(nextBiome.Value, grassColor) : grassColor;


        // Only tiles that are NOT Normal are stored. Key = world grid position.
        private readonly Dictionary<Vector2Int, BiomeType> tileBiomes = new Dictionary<Vector2Int, BiomeType>();
        private readonly Dictionary<BiomeType, Color> biomeColors = new Dictionary<BiomeType, Color>();
        private readonly Dictionary<BiomeType, BiomeDefinition> biomeDefinitions = new Dictionary<BiomeType, BiomeDefinition>();

        private static readonly Vector2Int[] Directions4 =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };

        private static readonly Vector2Int[] Directions8 =
        {
            new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
            new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1)
        };

        //Event for other scripts 
        public event System.Action<BiomeType> OnBiomeChange;

        private void Start()
        {
            RebuildColorLookup();
            RebuildBiomeDefinitionsLookup();
            PrepareNextBiome();
            biomeEffect = new BiomeEffect();
        }

        private void OnValidate()
        {
            // if we change values in the unity editor they change when we do it
            if (Application.isPlaying)
            {
                RebuildColorLookup();
                RebuildBiomeDefinitionsLookup();
            }
        }

        // rebuilds the dictionary of colors 
        private void RebuildColorLookup()
        {
            biomeColors.Clear();
            foreach (BiomeDefinition def in biomes)
            {
                biomeColors[def.type] = def.color;
            }
        }
        private void RebuildBiomeDefinitionsLookup()
        {
            biomeDefinitions.Clear();
            foreach (BiomeDefinition def in biomes)
            {
                biomeDefinitions[def.type] = def;
            }
        }

        private void Update()
        {
            if (triggerChangeNow)
            {
                triggerChangeNow = false;
                if (!isTransitioning) StartBiomeChange();
            }

            if (isTransitioning) return;

            timerSeconds += Time.deltaTime;
            float minutes = activeBiomes.Count < 2 ? minutesUntilFirstChange : minutesBetweenChanges;
            if (timerSeconds >= minutes * 60f) StartBiomeChange();
        }

        /// 
        /// reading biomes
        /// 

        // returns what biometype is on a gird position
        public BiomeType GetBiome(Vector2Int gridPos)
        {
            BiomeType biome;
            if (tileBiomes.TryGetValue(gridPos, out biome))
            {
                return biome;
            }
            return BiomeType.Normal;
        }

        // returns biome based on a tile
        public BiomeType GetBiome(Tile tile)
        {
            return GetBiome(tile.GridPosition);
        }


        // returns biome based on coordinates
        public BiomeType GetBiome(float x, float z)
        {
            int convertedX = Mathf.FloorToInt(x);
            int convertedZ = Mathf.FloorToInt(z);
            return GetBiome(new Vector2Int(convertedX, convertedZ));
        }



        ///
        /// changing biomes
        ///

        // this is the funtion that starts the biome change
        public void SpreadBiome(BiomeType biome, int targetTileCount, float durationSeconds, BiomeType source, Vector2Int? origin = null)
        {
            StartCoroutine(SpreadBiomeRoutine(biome, targetTileCount, durationSeconds, source, origin));
        }


        private IEnumerator SpreadBiomeRoutine(BiomeType biome, int targetTileCount, float durationSeconds, BiomeType source, Vector2Int? origin)
        {
            if (biome == source || TileManager.Instance == null || TileManager.Instance.chunks == null)
            {
                yield break;
            }

            List<Vector2Int> frontier = new List<Vector2Int>(); // this is the tiles that lay at the edge and are the next to be taken over
            HashSet<Vector2Int> inFrontier = new HashSet<Vector2Int>(); // hashset to check if a tile already is in fronttier so we dont add same tiles multible times

            // if we set a startpos we check if it can be changed
            if (origin.HasValue)
            {
                if (CanConvert(origin.Value, biome, source))
                {
                    // we add it as the start and let it spread from here
                    AddToFrontier(origin.Value, frontier, inFrontier);
                }
            }

            int converted = 0;
            float elapsed = 0f;

            // we keep going until we have converted enough tiles or there are no more tiles to convert
            while (converted < targetTileCount)
            {
                if (frontier.Count == 0)
                {
                    Vector2Int? newSeed = PickCoastalSeed(biome, source);
                    if (!newSeed.HasValue) break;   // nothing left to convert
                    AddToFrontier(newSeed.Value, frontier, inFrontier);
                }

                elapsed += Time.deltaTime;

                // we calculate how many tiles should be converted based on the time and the duration
                int shouldBeConverted;
                if (durationSeconds <= 0f)
                {
                    shouldBeConverted = targetTileCount;
                }
                else
                {
                    float progress = elapsed / durationSeconds;
                    shouldBeConverted = Mathf.Min(targetTileCount, Mathf.CeilToInt(progress * targetTileCount));
                }

                // we convert tiles until we reach the amount that should be converted
                while (converted < shouldBeConverted && frontier.Count > 0)
                {
                    int i = PickFrontierIndex(frontier, biome);
                    Vector2Int pos = frontier[i];

                    frontier[i] = frontier[frontier.Count - 1];
                    frontier.RemoveAt(frontier.Count - 1);
                    inFrontier.Remove(pos);

                    if (!CanConvert(pos, biome, source))
                    {
                        continue;
                    }

                    SetTileBiome(pos, biome);
                    StartCoroutine(LerpColor(pos, biome));
                    converted++;

                    AddNeighbours(pos, biome, frontier, inFrontier, source);
                    if (fillHoles)
                    {
                        foreach (Vector2Int dir in Directions4)
                        {
                            Vector2Int n = pos + dir;
                            if (converted < targetTileCount
                                && CanConvert(n, biome, source)
                                && CountBiomeNeighbours(n, biome, false) >= 3)
                            {
                                SetTileBiome(n, biome);
                                StartCoroutine(LerpColor(n, biome));

                                converted++;
                                AddNeighbours(n, biome, frontier, inFrontier, source);
                            }
                        }
                    }
                }

                // Updates all the chunks (with then new colors)
                TileManager.Instance.RefreshVertexColors();
                yield return null;
            }

            // after the spread is finished, convert any grass still showing the source biome
            foreach (Chunk chunk in TileManager.Instance.chunks)
            {
                foreach (Tile tile in chunk.Tiles)
                {
                    Vector2Int pos = tile.GridPosition;
                    if (CanConvert(pos, biome, source))
                    {
                        SetTileBiome(pos, biome);
                        StartCoroutine(LerpColor(pos, biome));
                    }
                }
            }

            float finalElapsed = 0f;
            float duration = colorLerpTime + Mathf.Max(colorLerpTimeVariation.y, 0);

            while (finalElapsed < duration)
            {
                finalElapsed += Time.deltaTime;

                TileManager.Instance.RefreshVertexColors();
                yield return null;
            }
        }


        // sets the biome of a tile at a grid position, returns true if successful
        //private bool SetTileBiome(Vector2Int gridPos, BiomeType biome)
        //{
        //    Chunk chunk = GetChunkAt(gridPos);
        //    if (chunk == null)
        //    {
        //        return false;
        //    }

        //    Tile tile = chunk.GetTile(gridPos.x, gridPos.y);
        //    if (tile == null) return false;
        //    if (tile.Type == TileType.Ocean || tile.Type == TileType.Beach) return false;

        //    if (GetBiome(gridPos) == biome)
        //    {
        //        return false;
        //    }


        //    // we always set the biome
        //    tileBiomes[gridPos] = biome;
        //    chunk.isDirty = true;
        //    return true;
        //}

        // These method have been updated, the SetTileBiomes responsibility now is to only set the new biome
        // The LerpColor method is instead the one responsible for settings the new biome color, and all of the colors gets updated in the spread biome routine
        private bool SetTileBiome(Vector2Int gridPos, BiomeType biome)
        {
            Chunk chunk = GetChunkAt(gridPos);
            if (chunk == null)
            {
                return false;
            }

            Tile tile = chunk.GetTile(gridPos.x, gridPos.y);
            if (tile == null || tile.Type == TileType.Ocean || tile.Type == TileType.Beach) 
                return false;

            if (GetBiome(gridPos) == biome)
            {
                return false;
            }

            // we always set the biome
            tileBiomes[gridPos] = biome;
            return true;
        }

        private IEnumerator LerpColor(Vector2Int tilePos, BiomeType biome)
        {
            Chunk chunk = GetChunkAt(tilePos);
            if (chunk == null) yield break;

            Tile tile = chunk.GetTile(tilePos);
            if (tile == null) yield break;

            if (tile.Type == TileType.Ocean || tile.Type == TileType.Beach || tile.Type == TileType.Concrete) 
                yield break;

            int startIndex = tile.VertexStartIndex;
            int indexLength = tile.VertexEndIndex - startIndex;

            Color[] startColors = new Color[indexLength];
            chunk.colors.CopyTo(startIndex, startColors, 0, indexLength);

            Color endColor = GetBiomeColor(biome, Color.pink);
            
            float variation = GetBiomeColorVariation(biome);


            float elapsed = 0f;
            float duration = colorLerpTime + Mathf.Lerp(colorLerpTimeVariation.x, colorLerpTimeVariation.y, UnityEngine.Random.value);


            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (tile.Type == TileType.Concrete) yield break;

                for (int i = 0; i < indexLength; i++)
                {
                    float noise = IslandNoise.Hash01((uint)tile.GridPosition.x, (uint)tile.GridPosition.y, (uint)i);
                    float colorVariation = 1f + (noise * 2f - 1f) * variation;
                    Color color = Color.Lerp(startColors[i], endColor, t);

                    chunk.colors[i + tile.VertexStartIndex] = color * colorVariation;
                }

                yield return null;
            }

            for (int i = tile.VertexStartIndex; i < tile.VertexEndIndex; i++)
            {
                float noise = IslandNoise.Hash01((uint)tile.GridPosition.x, (uint)tile.GridPosition.y, (uint)i);
                float colorVariation = 1f + (noise * 2f - 1f) * variation;

                //chunk.colors[i + tile.VertexStartIndex] = color * colorVariation;
                chunk.colors[i] = endColor * colorVariation;
            }
        }

        // Spread helpers


        // picks a tile from the frontier list to convert next, based on the compactness setting
        private int PickFrontierIndex(List<Vector2Int> frontier, BiomeType biome)
        {
            int best = Random.Range(0, frontier.Count);
            if (compactness <= 1 || frontier.Count == 1)
            {
                return best;
            }

            int bestScore = CountBiomeNeighbours(frontier[best], biome, true);

            // we pick a random tile from the frontier and check how many neighbours it has of the same biome
            // we do this compactness times and pick the one with the most neighbours
            for (int k = 1; k < compactness; k++)
            {
                int i = Random.Range(0, frontier.Count);
                int score = CountBiomeNeighbours(frontier[i], biome, true);
                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                }
            }

            return best;
        }

        // counts how many neighbours of a tile are of the same biome
        private int CountBiomeNeighbours(Vector2Int pos, BiomeType biome, bool includeDiagonals)
        {
            int count = 0;
            Vector2Int[] dirs;
            if (includeDiagonals)
            {
                dirs = Directions8;
            }
            else
            {
                dirs = Directions4;
            }

            foreach (Vector2Int dir in dirs)
            {
                // we check if the neighbour tile is in the dictionary and if it has the same biome
                if (tileBiomes.TryGetValue(pos + dir, out BiomeType b) && b == biome)
                {
                    count++;
                } 
            }

            return count;
        }

       

        // adds the neighbours of a tile to the frontier if they can be converted to the biome
        private void AddNeighbours(Vector2Int pos, BiomeType biome, List<Vector2Int> frontier, HashSet<Vector2Int> inFrontier, BiomeType source)
        {
            foreach (Vector2Int dir in Directions4)
            {
                Vector2Int neighbour = pos + dir;
                if (!inFrontier.Contains(neighbour) && CanConvert(neighbour, biome, source))
                {
                    AddToFrontier(neighbour, frontier, inFrontier);
                }
            }
        }

        // adds a tile to the frontier if it is not already in the frontier
        private void AddToFrontier(Vector2Int pos, List<Vector2Int> frontier, HashSet<Vector2Int> inFrontier)
        {
            if (inFrontier.Add(pos))
            {
                frontier.Add(pos);
            }
        }

        // checks if a tile can be converted to a biome, based on its type and current biome
        private bool CanConvert(Vector2Int gridPos, BiomeType biome, BiomeType source)
        {
            Tile tile = GetTileAt(gridPos);
            if (tile == null) return false;
            // changed back to beach and ocean because concrete, river, grass and lake has to be able to convert
            if (tile.Type == TileType.Ocean || tile.Type == TileType.Beach) return false; 

            return GetBiome(gridPos) == source;
        }

        // checks if a tile is coastal, meaning it has at least one neighbour that is not grass (e.g., water or beach)
        private bool IsCoastal(Vector2Int gridPos)
        {
            foreach (Vector2Int dir in Directions4)
            {
                Tile tile = GetTileAt(gridPos + dir);
                if (tile == null || (tile.Type != TileType.Grass && tile.Type != TileType.Concrete && tile.Type != TileType.River && tile.Type != TileType.Lake))
                {
                    return true;
                }
            }
            return false;
        }

        // picks a random tile that is coastal to start spreading the biome from
        private Vector2Int? PickCoastalSeed(BiomeType biome, BiomeType source)
        {
            List<Vector2Int> coastal = new List<Vector2Int>();
            List<Vector2Int> any = new List<Vector2Int>();

            foreach (Chunk chunk in TileManager.Instance.chunks)
            {
                foreach (Vector2Int gridPos in chunk.GetTiles(TileType.Grass))
                {
                    if (!CanConvert(gridPos, biome, source))
                    {
                        continue;
                    }

                    any.Add(gridPos);
                    if (IsCoastal(gridPos))
                    {
                        coastal.Add(gridPos);
                    }
                }
            }

            List<Vector2Int> pool;
            if (coastal.Count > 0)
            {
                pool = coastal;
            }
            else
            {
                pool = any;
            }

            if (pool.Count == 0)
            {
                return null;
            }

            return pool[Random.Range(0, pool.Count)];
        }

        // helper functions to get the chunk and tile at a grid position
        private Chunk GetChunkAt(Vector2Int gridPos)
        {
            if (TileManager.Instance == null)
            {
                return null;
            }

            return TileManager.Instance.GetChunk(gridPos.x, gridPos.y);
        }

        // helper function to get the tile at a grid position
        private Tile GetTileAt(Vector2Int gridPos)
        {
            Chunk chunk = GetChunkAt(gridPos);
            if (chunk == null)
            {
                return null;
            }
            return chunk.GetTile(gridPos.x, gridPos.y);
        }


        public bool TryGetBiomeDefinition(BiomeType biome, out BiomeDefinition definition)
        {
            return biomeDefinitions.TryGetValue(biome, out definition);
        }
        // returns the color for a biome
        public Color GetBiomeColor(BiomeType biome, Color defaultColor)
        {
            Color color;
            if (biomeColors.TryGetValue(biome, out color))
            {
                return color;
            }
            return defaultColor;
        }
        // get the color variation for a biome
        public float GetBiomeColorVariation(BiomeType biome, float defaultVariation = 0.05f)
        {
            if (biomeDefinitions.TryGetValue(biome, out BiomeDefinition definition))
            {
                return definition.colorVariation;
            }
            return defaultVariation;
        }

        // returns the color for a tile based on its type and biome
        public Color GetTileColor(Tile tile)
        {
            if (tile.Type != TileType.Grass)
            {
                return sandColor;
            }

            BiomeType biome = GetBiome(tile.GridPosition);
            return GetBiomeColor(biome, grassColor);
        }

        // returns the color variation for a tile based on its type and biome
        public float GetColorVariation(Tile tile)
        {
            if (tile.Type != TileType.Grass)
            {
                return 0f;
            }

            BiomeType biome = GetBiome(tile.GridPosition);
            return GetBiomeColorVariation(biome);
        }

        // runs once at the start to register all grass tiles in the world so we can change their biomes later
        private void RegisterGrassTiles()
        {
            if (tilesRegistered || TileManager.Instance == null || TileManager.Instance.chunks == null)
                return;

            foreach (Chunk chunk in TileManager.Instance.chunks)
            {
                foreach (Vector2Int pos in chunk.GetTiles(TileType.Grass))
                {

                    tileBiomes[pos] = BiomeType.Normal;
                }

                tilesRegistered = true;
            }
        }


        private int CountGrassWithBiome(BiomeType biome)
        {
            if (TileManager.Instance == null || TileManager.Instance.chunks == null) return 0;

            int count = 0;
            foreach (Chunk chunk in TileManager.Instance.chunks)
            {
                foreach (Tile tile in chunk.Tiles)
                {
                    Vector2Int pos = tile.GridPosition;
                    if (tile.Type != TileType.Ocean && tile.Type != TileType.Beach && GetBiome(pos) == biome) count++; // GetBiome defaults to Normal, so unregistered grass is counted too
                }
            }
            return count;
        }

        // Any defined biome plus Normal, minus the ones we exclude
        private BiomeType? PickNewBiome(params BiomeType[] exclude)
        {
            List<BiomeType> pool = new List<BiomeType> { BiomeType.Normal };
            foreach (BiomeDefinition def in biomes) pool.Add(def.type);
            pool.RemoveAll(b => System.Array.IndexOf(exclude, b) >= 0);

            if (pool.Count == 0) return null;
            return pool[Random.Range(0, pool.Count)];
        }

        private void StartBiomeChange()
        {
            timerSeconds = 0f;

            if (!nextBiome.HasValue) PrepareNextBiome();
            if (!nextBiome.HasValue) return;
            BiomeType newBiome = nextBiome.Value;

            if (activeBiomes.Count < 2)
            {
                BiomeType source = activeBiomes[0];
                activeBiomes.Clear();
                activeBiomes.Add(newBiome);
                StartCoroutine(BiomeChangeRoutine(newBiome, source));
            }
            else
            {
                BiomeType replaced = activeBiomes[nextReplaceIndex];
                activeBiomes[nextReplaceIndex] = newBiome;
                StartCoroutine(BiomeChangeRoutine(newBiome, replaced));
            }
        }

        private IEnumerator BiomeChangeRoutine(BiomeType newBiome, BiomeType source)
        {
            isTransitioning = true;
            int count = CountGrassWithBiome(source); // counted now, so it matches what the spread can convert
            yield return SpreadBiomeRoutine(newBiome, count, transitionSeconds, source, null);
            isTransitioning = false;
            PrepareNextBiome();
            OnBiomeChange?.Invoke(newBiome);
            timerSeconds = 0f;
        }


        /// picks the next biome to change to, based on the current active biomes, we need to to know what biome will happen before it does so we can show it in the UI
        private void PrepareNextBiome()
        {
            if (activeBiomes.Count < 2)
            {
                nextBiome = PickNewBiome(activeBiomes[0]);
            }
            else
            {
                nextReplaceIndex = Random.Range(0, 2);
                nextBiome = PickNewBiome(activeBiomes[nextReplaceIndex], activeBiomes[1 - nextReplaceIndex]);
            }
        }
    }
}
