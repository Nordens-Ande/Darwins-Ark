using System;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting;
using UnityEditor.Build.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace Assets.Scripts.Environment
{
    public class Chunk
    {
        private IslandNoise noise = null;
        private LakeGenerator lakeGenerator = null;
        private BiomeManager biomeManager = null;

        private Tile[,] tiles;
        private Dictionary<TileType, HashSet<Vector2Int>> tileTypes;

        public bool isDirty = false;

        public Vector2 position;
        private int size;

        public Mesh mesh /*{ get; set; }*/;

        public List<Vector3> vertices;
        public List<Color> colors /*{ get; set; }*/;
        public List<int> triangles;

        public LineMeshData gridMeshData;

        public int Size => size; 
        public Tile[,] Tiles => tiles;

        [Obsolete] public HashSet<Vector2Int> OceanTiles => GetTiles(TileType.Ocean);
        [Obsolete] public HashSet<Vector2Int> BeachTiles => GetTiles(TileType.Beach);
        [Obsolete] public HashSet<Vector2Int> GrassTiles => GetTiles(TileType.Grass);
        [Obsolete] public HashSet<Vector2Int> RiverTiles => GetTiles(TileType.River);
        [Obsolete] public HashSet<Vector2Int> ConcreteTiles => GetTiles(TileType.Concrete);

        private bool useNoise => noise != null;

        public Chunk(Vector2 position, int size)
        {
            noise = IslandNoise.Instance;
            lakeGenerator = LakeGenerator.Instance;
            biomeManager = BiomeManager.Instance;

            this.position = position;
            this.size = size;

            //Create tileType hashsets
            tileTypes = new Dictionary<TileType, HashSet<Vector2Int>>();
            InitializeTileHashsets();

            gridMeshData = new LineMeshData();

            //Creates all the tiles (and assigns to tile hashsets)
            tiles = new Tile[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    TileType type = TileType.Ocean; //type is assigned to avoid compile-time error

                    float y = useNoise ? noise.GetHeight(x + position.x, z + position.y, out type) : 0f;

                    // Currently we are checking every tile if it could be a lake (even the ocean) this could be optimized
                    if (lakeGenerator != null && lakeGenerator.IsLake(Mathf.RoundToInt(x + position.x), Mathf.RoundToInt(z + position.y)))
                    {
                        float waterHeight = lakeGenerator.GetLakeWaterHeight(Mathf.RoundToInt(x + position.x), Mathf.RoundToInt(z + position.y));
                        tiles[x, z] = new Tile(this, new Vector2Int(x, z), new Vector3(x + position.x, waterHeight - 0.65f, z + position.y), new Vector3(x, waterHeight - 0.65f, z), waterHeight);
                    }
                    else
                    {
                        tiles[x, z] = new Tile(this, new Vector2Int(x, z), new Vector3(x + position.x, y, z + position.y), new Vector3(x, y, z), type);
                    }

                    Vector2Int gridPosition = new Vector2Int((int)tiles[x, z].Position.x, (int)tiles[x, z].Position.z);
                    tileTypes[tiles[x, z].Type].Add(gridPosition);
                }
            }
        }
        public Chunk(Vector2 position, int size, TileType chunkType, float height)
        {
            this.position = position;
            this.size = size;

            //Create tileType hashsets
            tileTypes = new Dictionary<TileType, HashSet<Vector2Int>>();
            InitializeTileHashsets();

            gridMeshData = new LineMeshData();

            //Creates all the tiles (and assigns to tile hashsets)
            tiles = new Tile[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    tiles[x, z] = new Tile(this, new Vector2Int(x, z), new Vector3(x + position.x, height, z + position.y), new Vector3(x, height, z), chunkType);

                    Vector2Int gridPosition = tiles[x, z].GridPosition;
                    tileTypes[tiles[x, z].Type].Add(gridPosition);
                }
            }
        }


        // The developer can grab specific tiles either by calling the method or using the thiss[TileType] indexer.
        // You use the indexer like this: Chunk chunk = new Chunk(); oceanTiles = chunk[TileType.Ocean];
        public HashSet<Vector2Int> this[TileType type] => tileTypes[type];
        public HashSet<Vector2Int> GetTiles(TileType type) => tileTypes[type];

        public HashSet<Vector2Int> this[params TileType[] types] => GetTiles(types);
        public HashSet<Vector2Int> GetTiles(params TileType[] types)
        {
            HashSet<Vector2Int> result = new HashSet<Vector2Int>();
            foreach (TileType type in types)
            {
                result.UnionWith(tileTypes[type]);
            }
            return result;
        }

        public Tile this[int x, int z, Space space = Space.World] => GetTile(x, z, space);
        public Tile this[Vector2Int positionXZ, Space space = Space.World] => GetTile(positionXZ, space);

        private float GetTileHeight(int x, int z, Space space = Space.World)
        {
            if (space == Space.World)
            {
                x -= (int)position.x;
                z -= (int)position.y;
            }

            //If the position is outside of the chunk, we return a low height inorder to ensure a border is created around every chunk
            if (x > tiles.GetLength(0) - 1 || z > tiles.GetLength(1) - 1 || x < 0 || z < 0)
                return -10f;

            return tiles[x, z].Position.y;
        }
        private float GetTileHeight(Vector2Int positionXZ, Space space = Space.World) => GetTileHeight(positionXZ.x, positionXZ.y, space);

        public Tile GetTile(int x, int z, Space space = Space.World)
        {
            if (tiles == null)
            {
                Debug.LogError($"Chunk at {position} has a null tiles array!");
                return null;
            }

            if (space == Space.World)
            {
                x -= (int)position.x;
                z -= (int)position.y;
            }

            if (x >= tiles.GetLength(0) || z >= tiles.GetLength(1) || x < 0 || z < 0)
            {
                Debug.LogWarning($"Out of bounds: local ({x}, {z}), array ({tiles.GetLength(0)}, {tiles.GetLength(1)}), chunk position {position}");

                return null;
            }
            if (tiles[x, z] == null) Debug.Log($"tile X: {x} Z: {z} is null but is still being returned from chunk.GetTile");
            return tiles[x, z];
        }
        public Tile GetTile(Vector2Int positionXZ, Space space = Space.World) => GetTile(positionXZ.x, positionXZ.y, space);


        public void InitializeTileHashsets()
        {
            foreach (TileType tileType in Enum.GetValues(typeof(TileType)))
            {
                tileTypes[tileType] = new HashSet<Vector2Int>();
            }
        }


        public void CleanChunk()
        {
            InitializeTileHashsets();
            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    //Tile tile = GetTile(x, z, Space.Self);
                    Tile tile = tiles[x, z];
                    // Rules for Tile conversion
                    if (/*tile.Type == TileType.River || */(tile.IsSweetWater && tile.Height > tile.WaterHeight))
                    {
                        tile.SetType(TileType.Grass);
                    }

                    if (tile.HasPlant && tile.IsWater)
                    {
                        tile.ClearPlant();
                    }

                    tileTypes[tile.Type].Add(tile.GridPosition);
                }
            }

            GenerateMeshData();
            foreach (Tile tile in tiles)
                tile.CleanUpTile();

            isDirty = false;
        }


        public void GenerateMeshData()
        {
            vertices = new List<Vector3>();
            colors = new List<Color>();
            triangles = new List<int>();

            isDirty = false;

            for (int x = 0; x < size; x++)
            {
                for (int z = 0; z < size; z++)
                {
                    Vector3 tilePos = tiles[x, z].Position/* + new Vector3(position.x, 0, position.y)*/;
                    float[] neighbourHeights = new float[4] 
                    { 
                        GetTileHeight(x, z + 1, Space.Self), // Noth
                        GetTileHeight(x - 1, z, Space.Self), // West
                        GetTileHeight(x, z - 1, Space.Self), // South
                        GetTileHeight(x + 1, z, Space.Self)  // East
                    };

                    //Color tileColor = useNoise ? IslandNoise.Instance.GetColor(new Vector2(tilePos.x, tilePos.z)) : Color.white;
                    // we want to get the color from the BiomeManager instead of the IslandNoise
                    Color tileColor = Color.white;
                    float colorVariation = 0f;

                    int currentVertexIndex = 0;

                    if (biomeManager != null)
                    {
                        // If BiomeManager is available, we get the color from it based on the tile type
                        tileColor = biomeManager.GetTileColor(tiles[x, z]);
                        colorVariation = biomeManager.GetColorVariation(tiles[x, z]);
                    }
                    else
                    {
                        // If BiomeManager is not available, we fall back to white color
                        tileColor = Color.white;
                        if (noise != null)
                            colorVariation = noise.DefaultColorVariation;
                    }

                    if(tiles[x, z].Type == TileType.Concrete)
                    {
                        tileColor = Color.gray8;
                    }

                    int startIndex = vertices.Count; 

                    // Assign start index, this will be used for biomes color
                    tiles[x, z].VertexStartIndex = startIndex;

                    Color VertexColor() => CalculateVertexColor(tileColor, colorVariation, x, z, currentVertexIndex++);

                    //Top face
                    //AddFace(
                    //    new Vector3(-0.5f, 0, 0.5f) + tilePos,  // top-left
                    //    new Vector3(+0.5f, 0, 0.5f) + tilePos,  // top-right
                    //    new Vector3(+0.5f, 0, -0.5f) + tilePos, // bottom-right
                    //    new Vector3(-0.5f, 0, -0.5f) + tilePos, // bottom-left
                    //    tileColor * (1f + (1f - 2f * IslandNoise.Hash01((uint)x, (uint)z, 0)) * colorVariation),
                    //    tileColor * (1f + (1f - 2f * IslandNoise.Hash01((uint)x, (uint)z, 1)) * colorVariation),
                    //    tileColor * (1f + (1f - 2f * IslandNoise.Hash01((uint)x, (uint)z, 2)) * colorVariation),
                    //    tileColor * (1f + (1f - 2f * IslandNoise.Hash01((uint)x, (uint)z, 3)) * colorVariation)
                    //);
                    AddFace(
                        new Vector3(-0.5f, 0, 0.5f) + tilePos,  // top-left
                        new Vector3(+0.5f, 0, 0.5f) + tilePos,  // top-right
                        new Vector3(+0.5f, 0, -0.5f) + tilePos, // bottom-right
                        new Vector3(-0.5f, 0, -0.5f) + tilePos, // bottom-left
                        VertexColor(), 
                        VertexColor(), 
                        VertexColor(),
                        VertexColor()
                    );

                    //gridMeshData.AddFace(
                    //    new Vector3(-0.5f, 0.01f, 0.5f) + tilePos,  // top-left
                    //    new Vector3(+0.5f, 0.01f, 0.5f) + tilePos,  // top-right
                    //    new Vector3(+0.5f, 0.01f, -0.5f) + tilePos, // bottom-right
                    //    new Vector3(-0.5f, 0.01f, -0.5f) + tilePos  // bottom-left
                    //);

                    float tileHeight = tilePos.y;

                    for (int i = 0; i < 4; i++)
                    {
                        float neighbourHeight = neighbourHeights[i];

                        if (neighbourHeight >= tileHeight)
                            continue;

                        float low = neighbourHeight;
                        float high = tileHeight;

                        switch (i)
                        {
                            case 0: // +Z (North)
                                AddFace(
                                    new Vector3(tilePos.x - 0.5f, low, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x + 0.5f, low, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x + 0.5f, high, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x - 0.5f, high, tilePos.z + 0.5f),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor()
                                );
                                break;

                            case 1: // -X (West)
                                AddFace(
                                    new Vector3(tilePos.x - 0.5f, low, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x - 0.5f, low, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x - 0.5f, high, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x - 0.5f, high, tilePos.z - 0.5f),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor()
                                );
                                break;

                            case 2: // -Z (South)
                                AddFace(
                                    new Vector3(tilePos.x + 0.5f, low, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x - 0.5f, low, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x - 0.5f, high, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x + 0.5f, high, tilePos.z - 0.5f),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor()
                                );
                                break;

                            case 3: // +X (East)
                                AddFace(
                                    new Vector3(tilePos.x + 0.5f, low, tilePos.z + 0.5f),
                                    new Vector3(tilePos.x + 0.5f, low, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x + 0.5f, high, tilePos.z - 0.5f),
                                    new Vector3(tilePos.x + 0.5f, high, tilePos.z + 0.5f),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor(),
                                    VertexColor()
                                );
                                break;
                        }
                    }

                    tiles[x, z].VertexEndIndex = vertices.Count;
                }
            }

            Color CalculateVertexColor(Color tileColor, float colorVariation, float x, float z, int index)
            {
                return tileColor * (1f + (1f - 2f * IslandNoise.Hash01((uint)x, (uint)z, (uint)index)) * colorVariation);
            }
        }

        //Ideally we would not like to use abcd variables, but I cannot think of any other names that would work in this context
        private void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colorA, Color colorB, Color colorC, Color colorD)
        {
            int index = vertices.Count;

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);

            colors.Add(colorA);
            colors.Add(colorB);
            colors.Add(colorC);
            colors.Add(colorD);

            triangles.Add(index + 0);
            triangles.Add(index + 1);
            triangles.Add(index + 2);

            triangles.Add(index + 0);
            triangles.Add(index + 2);
            triangles.Add(index + 3);
        }
        private void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) => AddFace(a, b, c, d, color, color, color, color);


        // Returns true if the position is within the chunk, false if not
        private bool LocalizePositions(ref int x, ref int z, Space space = Space.World)
        {
            if (space == Space.World)
            {
                x -= (int)position.x;
                z -= (int)position.y;
            }

            return !(x > size - 1 || z > size - 1 || x < 0 || z < 0);
        }


        public void ModifyTile(int x, int z, float newY, Space space = Space.World)
        {
            //if (space == Space.World)
            //{
            //    x -= (int)position.x;
            //    z -= (int)position.y;
            //}

            //if (x > size - 1 || z > size - 1 || x < 0 || z < 0)
            //    return;
            if (!LocalizePositions(ref x, ref z, space))
                return;

            isDirty = true;

            //Vector3 localPosition = new Vector3();
            //tiles[x, z].Position.y = newY;
            //tiles[x, z].LocalPosition.y = newY;
            tiles[x, z].Height += newY;
        }
        public void ModifyTile(Vector2Int positionXZ, float newY, Space space = Space.World) => ModifyTile(positionXZ.x, positionXZ.y, newY, space);


        public void IncreaseTileHeight(int x, int z, float yIncrement, Space space = Space.World)
        {
            if (!LocalizePositions(ref x, ref z, space))
                return;

            isDirty = true;

            //tiles[x, z].Position.y += yIncrement;
            //tiles[x, z].LocalPosition.y += yIncrement;
            tiles[x, z].Height += yIncrement;
        }
        public void IncreaseTileHeight(Vector2Int positionXZ, float yIncrement, Space space = Space.World) => IncreaseTileHeight(positionXZ.x, positionXZ.y, yIncrement, space);


        public void RefereshVertexColors()
        {
            if (mesh == null)
                Debug.Log("Mesh is missing");
            else
                mesh.SetColors(colors, 0, colors.Count);
        }
    }
}
