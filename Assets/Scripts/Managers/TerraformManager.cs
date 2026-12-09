using Assets.Enums.GameTransitions;
using Assets.Scripts.Events.Data;
using Assets.Scripts.Managers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.Environment
{
    public class TerraformManager : SingletonManager<TerraformManager>
    {
        private GameManager gameManager;
        private TileManager tileManager;
        private TileSelectionManager tileSelectionManager;

        private HashSet<Vector2Int> selectedTiles;

        [SerializeField, ReadOnly] private bool isActive = false;
        [SerializeField, ReadOnly] private bool modifySelectionEnabled = false;

        private List<Chunk> chunksModified = new List<Chunk>();
        public event Action<Chunk[]> ChunksModified;

        void Start()
        {
            tileManager = TileManager.Instance;
            tileSelectionManager = TileSelectionManager.Instance;
            gameManager = GameManager.Instance;

            //gameManager.OnGameModeChanged += HandleModeChanged;

            gameManager.OnGameModeChanged += HandleModeChanged;
            tileManager.ChunksCleaned += HandleChunksCleaned;

            HandleModeChanged(new GameModeChangedData(gameObject, GameMode.Game, gameManager.CurrentMode));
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

        private float heightStep = 0.2f;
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

                foreach (Vector2Int tile in selectedTiles)
                {
                    tileManager.GetChunk(tile).IncreaseTileHeight(tile, delta);
                }
            }

            //foreach (Vector2Int tile in selectedTiles)
            //{
            //    tileManager.GetChunk(tile).IncreaseTileHeight(tile, mouseDelta.y * Time.deltaTime);
            //}
        }
    }
}
