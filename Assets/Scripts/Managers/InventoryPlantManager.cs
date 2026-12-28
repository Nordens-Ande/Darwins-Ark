using Assets.Enums.GameTransitions;
using Assets.Scripts.Environment;
using Assets.Scripts.Managers;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;


/// <summary>
/// this script does the doesgic for taking plants from the inventory
/// choosing a tile for it to be planted on and then planting it
/// </summary>

public class InventoryPlantManager : SingletonManager<InventoryPlantManager>
{
    private TileManager tileManager;
    private InventoryManager inventoryManager;

    [SerializeField, ReadOnly] private Vector2Int? highlightedTile;
    [SerializeField, ReadOnly] private int selectedInventorySlotIndex;

    private bool isSelectingTileToPlant = false;
    private GeneralVisualSelection visualSelection;


    private void Start()
    {
        tileManager = TileManager.Instance;
        inventoryManager = InventoryManager.Instance;

        if (inventoryManager == null)
        {
            Debug.LogError("InventoryManager instance could not be found!");
        }

        // we enter planting mode whenever a seed entry in the inventory gets selected
        visualSelection = FindAnyObjectByType<GeneralVisualSelection>();
        if (visualSelection != null)
        {
            visualSelection.SelectionChanged += HandleUISelectionChanged;
        }
        else
        {
            Debug.LogWarning("InventoryPlantManager: no GeneralVisualSelection found in the scene, planting from the inventory won't work.");
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (visualSelection != null)
        {
            visualSelection.SelectionChanged -= HandleUISelectionChanged;
        }
    }


    private void HandleUISelectionChanged(GameObject selected)
    {
        //Debug.Log($"InventoryPlantManager: UI selection changed to '{(selected != null ? selected.name : "nothing")}'");
        // selection cleared (clicked again, or the entry disappeared) -> leave planting mode
        if (selected == null)
        {
            if (isSelectingTileToPlant)
                ResetSelection();
            return;
        }

        SeedEntryUI entry = selected.GetComponentInParent<SeedEntryUI>();
        if (entry == null || entry.Slot == null || inventoryManager == null || inventoryManager.playerInventory == null)
            return; // selected something that isn't a seed, leave planting as it is

        // find which inventory slot this entry shows, and plant from that one
        int slotIndex = inventoryManager.playerInventory.Slots.IndexOf(entry.Slot);
        if (slotIndex < 0)
            return;

        //Debug.Log($"InventoryPlantManager: entering planting mode with slot {slotIndex}");
        SelectInventorySlot(slotIndex);
    }


    public void Update()
    {
        // Press Escape to cancel planting mode
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ResetSelection();
            Debug.Log("Test: Cancelled planting mode.");
        }

        // Handle hover and click polling while selecting a tile
        if (isSelectingTileToPlant)
        {
            HandleMouseHover();

            // Leftclick to plant, but not when the click was on the UI (for example when selecting a seed)
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                TryPlantSelectedSeed();
            }
        }

    }


    private void HandleMouseHover()
    {
        if (MousePositionManager.Instance == null)
        {
            Debug.LogWarning("MousePositionManager.Instance is null");
            return;
        }

        if (MousePositionManager.Instance.TryGetWorldPosition(out Vector3 mouseWorldPosition))
        {
            Vector2Int mouseGridPosition = new Vector2Int(Mathf.RoundToInt(mouseWorldPosition.x), Mathf.RoundToInt(mouseWorldPosition.z));
            SetHighlight(mouseGridPosition.x, mouseGridPosition.y);
        }
    }




    // we call this from the ui when we click on a inventory slot
    // it will set the selectedInventorySlotIndex to the index of the slot we clicked on
    public void SelectInventorySlot(int slotIndex) 
    {
        GetComponent<PlayerInput>().SwitchCurrentActionMap("Inventory");

        if (inventoryManager == null || inventoryManager.playerInventory == null)
            return;

        List<InventorySlot> slots = inventoryManager.playerInventory.Slots;
        if (slotIndex < 0 || slotIndex >= slots.Count)
            return;

        InventorySlot slot = slots[slotIndex];
        if (slot.IsEmpty)
        {
            Debug.Log("Selected slot is empty; cannot plant.");
            selectedInventorySlotIndex = -1;
            isSelectingTileToPlant = false;
            return;
        }

        selectedInventorySlotIndex = slotIndex;
        SetHighlightGridActive(true);
        isSelectingTileToPlant = true;
    }

    private void SetHighlightGridActive(bool active)
    {
        if (tileManager == null) return;

        Transform grid = tileManager.transform.Find("Highlight Grid");
        if (grid != null)
            grid.gameObject.SetActive(active);
    }

    private void SetHighlight(int x, int z)
    {
        if (tileManager == null) return;

        Tile newTile = tileManager.GetTile(x, z);
        if (newTile == null) return;

        Vector2Int newPos = newTile.GridPosition;
        if (highlightedTile == newPos) return;

        highlightedTile = newPos;
        tileManager.SetHighlightGridTiles(new HashSet<Vector2Int> { newPos });
    }

    public void TryPlantSelectedSeed()
    {
        if (!highlightedTile.HasValue)
        {
            Debug.Log("You tried to plant while not having a tile highlighted");
            return;
        }

        if (selectedInventorySlotIndex == -1)
        {
            Debug.Log("No inventory slot selected");
            return;
        }

        Tile targetTile = tileManager.GetTile(highlightedTile.Value);
        if (targetTile == null)
        {
            Debug.LogWarning("Highlighted tile does not exist.");
            return;
        }

        if (targetTile.HasPlant)
        {
            Debug.Log("This tile already has a plant.");
            return;
        }

        if (targetTile.IsConcrete || targetTile.IsWater || targetTile.IsBeach)
        {
            Debug.Log("Cannot plant on concrete, water, or beach.");
            return;
        }

        // we try to plant on the tile
        bool success = inventoryManager.TryPlantFromSlot(selectedInventorySlotIndex, targetTile);

        if (!success)
        {
            Debug.LogWarning("failed to plant seed from the selected slot");
            return;
        }

        // planting sound
        SoundManager soundManager = SoundManager.Instance;
        AudioClip plantClip = soundManager != null ? soundManager.GetAudioClipFromIndex(AudioType.plantSeed) : null;
        if (plantClip != null)
        {
            soundManager.PlaySoundEffectAtVec3(targetTile.Position, plantClip, 1, 100, 0.3f);
        }

        // keep planting until there are no seeds left in the slot
        InventorySlot slot = inventoryManager.playerInventory.Slots[selectedInventorySlotIndex];
        if (slot.IsEmpty)
        {
            StopPlanting();
        }
    }





    // removes the selection marker and leaves planting mode
    private void StopPlanting()
    {
        if (visualSelection != null)
        {
            visualSelection.ClearSelection(); // this also calls ResetSelection, through HandleUISelectionChanged
        }
        else
        {
            ResetSelection();
        }
    }


    private void ResetSelection()
    {
        selectedInventorySlotIndex = -1;
        isSelectingTileToPlant = false;
        highlightedTile = null;

        tileManager.SetHighlightGridTiles(new HashSet<Vector2Int>());

        // terraform and the deity modes use the same highlight grid, so don't hide it if one of them just turned it on
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.CurrentMode == GameMode.Game || gameManager.CurrentMode == GameMode.Boss)
            SetHighlightGridActive(false);

        GetComponent<PlayerInput>().SwitchCurrentActionMap("Player");
    }

}
