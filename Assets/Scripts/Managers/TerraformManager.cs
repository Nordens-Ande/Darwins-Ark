using Assets.Enums.GameTransitions;
using Assets.Scripts.Events.Data;
using Assets.Scripts.Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.Environment
{
    public class TerraformManager : SingletonManager<TerraformManager>
    {
        private GameManager gameManager;
        private TileManager tileManager;
        private IslandNoise islandNoise;
        private TileSelectionManager tileSelectionManager;

        private HashSet<Vector2Int> selectedTiles;

        [SerializeField, ReadOnly] private bool isActive = false;
        [SerializeField, ReadOnly] private bool modifySelectionEnabled = false;

        [Space]

        [SerializeField] private float maxHeight = 8f;
        [SerializeField] private float minRelativeHeight = 0.5f;

        [Space]

        [SerializeField] private float heightStep = 0.1f;
        [SerializeField, ReadOnly] private float baseHeight;

        private List<Chunk> chunksModified = new List<Chunk>();
        public event Action<Chunk[]> ChunksModified;

        void Start()
        {
            gameManager = GameManager.Instance;
            tileManager = TileManager.Instance;
            islandNoise = IslandNoise.Instance;
            tileSelectionManager = TileSelectionManager.Instance;

            //gameManager.OnGameModeChanged += HandleModeChanged;

            gameManager.OnGameModeChanged += HandleModeChanged;
            tileManager.ChunksCleaned += HandleChunksCleaned;

            HandleModeChanged(new GameModeChangedData(gameObject, GameMode.Game, gameManager.CurrentMode));

            baseHeight = islandNoise.BaseHeight;
        }

        //private void OnEnable()
        //{
        //    gameManager.OnGameModeChanged += HandleModeChanged;
        //    tileManager.ChunksCleaned += HandleChunksCleaned;
        //}

        //private void OnDisable()
        //{
        //    gameManager.OnGameModeChanged -= HandleModeChanged;
        //    tileManager.ChunksCleaned -= HandleChunksCleaned;
        //}

        // Update is called once per frame
        void Update()
        {
            if (!isActive)
                return;
        }


        private void HandleChunksCleaned(Chunk[] chunksCleaned)
        {
            foreach (Chunk chunk in chunksCleaned)
            {
                if (!chunksModified.Contains(chunk))
                    chunksModified.Add(chunk);
            }
        }

        private void HandleModeChanged(GameModeChangedData data)
        {
            //isActive = data.NewValue switch
            //{
            //    GameMode.Terraform => true,
            //    _ => false
            //};

            if (data.NewValue == GameMode.Terraform)
            {
                isActive = true;
                chunksModified.Clear();
            }
            else if (data.PreviousValue == GameMode.Terraform)
            {
                isActive = false;
                ChunksModified.Invoke(chunksModified.ToArray());
            }
        }


        public void OnModifySelection(InputAction.CallbackContext context)
        {
            //Debug.Log($"OnModifySelection called: {context.phase}");
            

            if (context.performed)
            {
                selectedTiles = tileSelectionManager.SelectedTiles;
                modifySelectionEnabled = true;
            }
            else
            {
                modifySelectionEnabled = false;
            }

        }

        //private float heightStep = 0.2f;
        private float currentStep = 0f;
        public void OnTerraformSelection(InputAction.CallbackContext context)
        {
            //Debug.Log($"OnTerraformSelection called: {context.phase}");

            if (!modifySelectionEnabled)
                return;

            //Debug.Log("We are terraforming");
            Vector2 mouseDelta = context.ReadValue<Vector2>();
            //float increment = 10.0f * mouseDelta.y > 0 ? 1f : -1f;
            currentStep += mouseDelta.y * Time.deltaTime;
            if (Mathf.Abs(currentStep) > heightStep)
            {
                float delta = heightStep * Mathf.Sign(currentStep);
                currentStep = 0;

                foreach (Vector2Int tilePos in selectedTiles)
                {
                    Tile tile = tileManager.GetTile(tilePos);

                    if (delta < 0)
                    {
                        float trueHeight = islandNoise.GetHeight(tilePos);
                        float waterHeight = trueHeight - minRelativeHeight;

                        if (tile.Height + delta > waterHeight)  tile.Height = Mathf.Floor(tile.Height / heightStep) * heightStep;
                        else                                    tile.Height = waterHeight;
                    }
                    else
                    {
                        if (tile.Height + delta < maxHeight)    tile.Height = Mathf.Ceil(tile.Height / heightStep) * heightStep;
                        else                                    tile.Height = maxHeight;
                    }


                    tileManager.GetChunk(tilePos).IncreaseTileHeight(tilePos, delta);
                }
            }
        }













        //public void OnTerraformSelection(InputAction.CallbackContext context)
        //{
        //    //Debug.Log($"OnTerraformSelection called: {context.phase}");

        //    if (!modifySelectionEnabled)
        //        return;

        //    //Debug.Log("We are terraforming");
        //    Vector2 mouseDelta = context.ReadValue<Vector2>();
        //    //float increment = 10.0f * mouseDelta.y > 0 ? 1f : -1f;
        //    currentStep += mouseDelta.y * Time.deltaTime;
        //    if (Mathf.Abs(currentStep) > heightStep)
        //    {
        //        float delta = heightStep * Mathf.Sign(currentStep);
        //        currentStep = 0;

        //        if (!Mathf.Approximately(mouseDelta.y, 0) && tileHeightShift == null)
        //            tileHeightShift = StartCoroutine(TileHeightShift(selectedTiles.ToList(), delta));
        //    }

        //        if (!Mathf.Approximately(mouseDelta.y, 0) && tileHeightShift == null)
        //            tileHeightShift = StartCoroutine(TileHeightShift(selectedTiles.ToList(), delta));

        //    //foreach (Vector2Int tile in selectedTiles)
        //    //{
        //    //    tileManager.GetChunk(tile).IncreaseTileHeight(tile, mouseDelta.y * Time.deltaTime);
        //    //}
        //}

        // Fancy animation (just lags and doesn't really provide anything) will not be used
        private Coroutine tileHeightShift = null;
        public IEnumerator TileHeightShift(List<Vector2Int> tiles, float heighShift)
        {
            float duration = 0.15f;
            float elapsed = 0f;

            float[] startHeight = tiles.Select(tile => tileManager.GetTile(tile).Height).ToArray();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                
                for (int i = 0; i < tiles.Count; i++)
                {
                    Tile tile = tileManager.GetTile(tiles[i]);
                    float newHeight = startHeight[i] + Mathf.Lerp(0, heighShift, elapsed / duration);
                    
                    tile.Height = newHeight;
                }

                yield return null;
            }

            for (int i = 0; i < tiles.Count; i++)
            {
                Tile tile = tileManager.GetTile(tiles[i]);
                float endHeight = startHeight[i] + heighShift;

                tile.Height = endHeight;
            }

            tileHeightShift = null;
        }
    }
}
