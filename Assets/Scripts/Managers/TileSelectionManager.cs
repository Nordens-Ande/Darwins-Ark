using Assets.Enums.GameTransitions;
using Assets.Scripts.Environment;
using Assets.Scripts.Events.Data;
using Assets.Scripts.Managers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// This class currenlty lacks the ability to change the color of selected tiles, this should be addressed and fixed in future.
// Curently you can find the colors of the grids in TileManager where the grids are instansiated.
public class TileSelectionManager : SingletonManager<TileSelectionManager>
{
    // Managers
    private GameManager gameManager;
    private TileManager tileManager;


    [Tooltip("Tile types the user can select.")]
    [SerializeField] private List<TileType> mask = new List<TileType>() { TileType.Grass, TileType.River };

    [Space]

    [SerializeField] private TileGridVisibilityMode visibilityMode = TileGridVisibilityMode.AllTiles;


    [SerializeField] private bool autoDeselectTiles = true;

    [SerializeField] private float doubleClickTime = 0.2f;

    [SerializeField, ReadOnly] private Vector2Int? highlightedTile;
    /*[SerializeField, ReadOnly] */ private List<Vector2Int> highlights = new List<Vector2Int>();

    private HashSet<Vector2Int> selectedTiles = new HashSet<Vector2Int>();

    [SerializeField, ReadOnly] private int selectionRadius = 0;

    //Mouse input
    [SerializeField] private float mouseMoveThreshold = 20f;
    private Vector2 mouseAccumulator;
    //---------------------------------------

    [SerializeField, ReadOnly] private bool selectHeld;
    [SerializeField, ReadOnly] private bool isAddingTiles;

    private bool wasTerraforming = false;

    public HashSet<Vector2Int> SelectedTiles => selectedTiles;

    private void Start()
    {
        //uiStateManager = UIStateManager.Instance;
        gameManager = GameManager.Instance;
        tileManager = TileManager.Instance;

        gameManager.OnGameModeChanged += HandleModeChange;

        SetGridVisible(false);
    }

    [SerializeField, ReadOnly] float doubleClickTimer = 0;
    private void Update()
    {
        if (doubleClickTimer < doubleClickTime)
        {
            doubleClickTimer += Time.deltaTime;
        }
    }

    //private void Update()
    //{
    //    if (uiStateManager == null)
    //        return;

    //    bool isTerraforming = uiStateManager.IsTerraforming();

    //    // Just entered terraform mode
    //    //if (isTerraforming && !wasTerraforming)
    //    //{
    //    //    SetMiddleTile();
    //    //    RefreshAllTileVisibility();
    //    //}

    //    // Just existed terraform mode
    //    //if(!isTerraforming && wasTerraforming)
    //    //{
    //    //    ClearEverything();
    //    //}

    //    wasTerraforming = isTerraforming;
    //}

    public IEnumerable<Tile> GetSelectedTiles()
    {
        return selectedTiles
            .Select(pos => tileManager.GetTile(pos))
            .Where(tile => tile != null);
    }


    // Initial highlight
    public void SetMiddleTile()
    {
        MousePositionManager.Instance.TryGetWorldPosition(out Vector3 cameraMid);

        Tile middleTile = tileManager.GetTile(cameraMid.x, cameraMid.y);

        highlightedTile = middleTile != null ? middleTile.GridPosition : Vector2Int.zero;
    }

    private void SetHighlight(int x, int z)
    {
        Tile newTile = tileManager.GetTile(x, z);

        if (newTile == null)
            return;

        if (mask.Count > 0 && !mask.Contains(newTile.Type))
            return;


        if (!highlightedTile.HasValue)
        {
            highlightedTile = newTile.GridPosition;
        }
        else if (newTile.GridPosition == highlightedTile.Value)
        {
            return;
        }

        highlightedTile = newTile.GridPosition;

        HashSet<Vector2Int> newHighlightedTiles = GetCircularSelection(newTile.GridPosition, selectionRadius);
        tileManager.SetHighlightGridTiles(newHighlightedTiles);

        if (selectHeld)
        {
            if (!isAddingTiles)
            {
                selectedTiles.ExceptWith(newHighlightedTiles);
            }
            else
            {
                selectedTiles.UnionWith(newHighlightedTiles);
            }

            tileManager.SetSelectionGridTiles(selectedTiles);
        }
    }

    private void MoveHighlight(int xDirection, int zDirection)
    {
        Vector2Int oldHighlightedTilePos = highlightedTile ?? Vector2Int.zero;

        int newX = Mathf.RoundToInt(highlightedTile.Value.x) + xDirection;
        int newZ = Mathf.RoundToInt(highlightedTile.Value.y) + zDirection;

        SetHighlight(newX, newZ);
    }


    public void SetGridVisible(bool visible)
    {
        RefreshGrids();

        if (tileManager == null)
        {
            Debug.LogError("Could not set grid visibility for tiles, TileManager.Instance does not exist or has not been found.");
            return;
        }

        // Visibility of the Chunk Grid (i.e all tiles)
        if (visibilityMode == TileGridVisibilityMode.AllTiles || !visible)
        {
            List<GameObject> chunks = tileManager.chunkObjects;
            foreach (GameObject chunk in chunks)
            {
                GameObject chunkGrid = chunk.transform.Find("Chunk Grid").gameObject;
                if (chunkGrid != null)
                {
                    chunkGrid.gameObject.SetActive(visible);
                }
                else
                {
                    Debug.LogWarning($"Grid object in {chunk.name} could not set visibility because it was not found.");
                }
            }
        }

        // Visibility of the selection
        GameObject selectionGrid = tileManager.transform.Find("Selection Grid").gameObject;
        if (selectionGrid != null)
        {
            selectionGrid.SetActive(visible);
        }
        else
        {
            Debug.LogWarning($"{selectionGrid.name} object could not set visibility because it was not found.");
        }

        // Visibility of the cursor
        GameObject cursorGrid = tileManager.transform.Find("Highlight Grid").gameObject;
        if (cursorGrid != null)
        {
            cursorGrid.SetActive(visible);
        }
        else
        {
            Debug.LogWarning($"{cursorGrid.name} object could not set visibility because it was not found.");
        }
    }


    private void RefreshGrids()
    {
        if (highlightedTile.HasValue)
            tileManager.SetHighlightGridTiles(new HashSet<Vector2Int> { highlightedTile.Value });

        tileManager.SetSelectionGridTiles(selectedTiles);
    }


    // Clear selection
    public void ClearSelection()
    {
        selectedTiles.Clear();
        
        RefreshGrids();
    }
    public void ClearEverything()
    {
        selectedTiles.Clear();

        highlightedTile = null;

        selectHeld = false;

        RefreshGrids();
    }


    //private void AddSelectTile(Tile tile)
    //{
    //    if (mask.Count > 0)
    //    {
    //        if (!selectedTiles.Contains(tile.GridPosition) && mask.Contains(tile.Type))
    //            selectedTiles.Add(tile.GridPosition);
    //    }
    //    else
    //    {
    //        selectedTiles.Add(tile.GridPosition);
    //    }
    //}
    //private void AddSelectTile(Vector2Int tile)
    //{
    //    if (mask.Count > 0)
    //    {
    //        AddSelectTile(tileManager.GetTile(tile));
    //    }
    //    else
    //    {
    //        selectedTiles.Add(tile);
    //    }
    //}

    private void RemoveSelectTile(Tile tile)
    {

    }
    private void RemoveSelectTile(Vector2Int tile)
    {

    }

    // Player Input Map
    public void OnTileSelect(InputAction.CallbackContext context)
    {
        if (gameManager.CurrentMode != GameMode.Terraform)
            return;

        if (!highlightedTile.HasValue)
            return;

        if (context.started)
        {
            selectHeld = true;

            if (autoDeselectTiles && !continueSelection)
            {
                ClearSelection();
            }

            isAddingTiles = !selectedTiles.Contains(highlightedTile.Value);

            // If a current highlight already exists, we add it
            if(highlightedTile.HasValue)
            {
                HashSet<Vector2Int> newSelectedTiles = GetCircularSelection(highlightedTile.Value, selectionRadius);

                //if (!isAddingTiles)
                //{
                //    selectedTiles.Remove(highlightedTile.Value);
                //}
                //else
                //{
                //    selectedTiles.Add(highlightedTile.Value);
                //    //AddSelectTile(highlightedTile.Value);
                //}

                if (!isAddingTiles)
                {
                    selectedTiles.ExceptWith(newSelectedTiles);
                }
                else
                {
                    selectedTiles.UnionWith(newSelectedTiles);
                }

                RefreshGrids();
            }


            if (doubleClickTimer < doubleClickTime)
            {
                //Debug.Log("Double click occured");
                ClearSelection();
            }
            else
            {
                doubleClickTimer = 0;
            }

            //ToggleHighlightedTile();
        }

        if (context.canceled)
        {
            selectHeld = false;
        }
    }
    public void OnTileMove(InputAction.CallbackContext context)
    {
        // Debug
        //Debug.Log("TIleMove event: " + context.phase);

        if (gameManager.CurrentMode != GameMode.Terraform)
            return;

        if (!context.performed)
            return;

        // Handles Mouse input
        if (context.control.device is Mouse)
        {
            Vector3 mouseWorldPosition = MousePositionManager.Instance.WorldPosition;
            Vector2Int mouseGridPosition = new Vector2Int(Mathf.RoundToInt(mouseWorldPosition.x), Mathf.RoundToInt(mouseWorldPosition.z));
            
            SetHighlight(mouseGridPosition.x, mouseGridPosition.y);
            return;
        }
        // Handles Keyboard input
        Vector2 direction = context.ReadValue<Vector2>();

        // Debug
        Debug.Log("Direction: " + direction);

        int xDirection = Mathf.RoundToInt(direction.x);
        int zDirection = Mathf.RoundToInt(direction.y);

        MoveHighlight(xDirection, zDirection);
    }
    public void OnChangeSelectionSize(InputAction.CallbackContext context)
    {
        if (gameManager.CurrentMode != GameMode.Terraform)
            return;

        int maxRadius = 8;

        if (context.performed)
        {
            Vector2 scrollValue = context.ReadValue<Vector2>();
            float scroll = scrollValue.y;

            selectionRadius = scroll > 0 ? Mathf.Min(maxRadius, selectionRadius + 1) : Mathf.Max(0, selectionRadius - 1);

            if (highlightedTile == null)
                return;

            HashSet<Vector2Int> newHighlightedTiles = GetCircularSelection(highlightedTile.Value, selectionRadius);
            tileManager.SetHighlightGridTiles(newHighlightedTiles);

            //RefreshGrids();
        }
    }

    public bool continueSelection = false;
    public void OnContinueSelection(InputAction.CallbackContext context)
    {
        if (gameManager.CurrentMode != GameMode.Terraform)
            return;

        continueSelection = context.performed;
    }


    private void HandleModeChange(GameModeChangedData data)
    {
        GameMode mode = data.NewValue;

        switch (mode)
        {
            case GameMode.Terraform:
                SetGridVisible(true);
                SetMiddleTile();
                break;

            default:
                ClearEverything();
                SetGridVisible(false);
                break;
        }
    }


    private HashSet<Vector2Int> GetCircularSelection(Vector2Int tile, float radius)
    {
        //Vector2 tilePosition = new Vector2(tile.Position.x, tile.Position.z);

        HashSet<Vector2Int> circularSelection = new HashSet<Vector2Int>();

        int radInt = Mathf.CeilToInt(radius);
        float radSquared = radius * radius;
        for (int x = -radInt; x <= radInt; x++)
        {
            for (int z = -radInt; z <= radInt; z++)
            {
                if (x * x + z * z > radSquared) 
                    continue;

                Tile otherTile = tileManager.GetTile(tile.x + x, tile.y + z);

                if (otherTile != null && mask.Contains(otherTile.Type))
                    circularSelection.Add(otherTile.GridPosition);

                //circularSelection.Add(new Vector2Int(tile.x + x, tile.y + z));
            }
        }

        return circularSelection;
    }
}
