using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;


/// <summary>
/// this script is meant to be a general script to visually selection tool to show what is selected in the UI
/// it is originally meant to be used for the inventory to see what slot is selected when planting
/// but hopefully it can be used for other things as well
///
/// It finds the Canvas in the scene by name, and whenever you click on something inside that canvas
/// it remembers the clicked object and draws the selection marker over it.
/// </summary>


public class GeneralVisualSelection : MonoBehaviour
{
    [SerializeField] Sprite selectionSprite; // image to use for the selection marker
    [SerializeField, ReadOnly] int sortingOrder = 100;

    [Header("What can be selected")]
    [SerializeField] string targetCanvasName = "Canvas"; // name of the canvas gameobject in the scene
    [SerializeField] string selectableTag = "Selectable"; // tag that the selectable UI elements must have
    [SerializeField] bool preferClickHandler = true; // if true, when clicking on a button we select the button instead of the text inside it

    [Header("Text buttons")]
    [Tooltip("Extra space between the text and the marker, on each side")]
    [SerializeField] Vector2 textPadding = new Vector2(10f, 3f);

    [Header("Debug")]
    [SerializeField] bool debug = false; // debug toggle
    [SerializeField] Vector2 debugPosition = new Vector2(950, 600);
    [SerializeField] Vector2 debugSize = new Vector2(500, 200);
    [SerializeField, ReadOnly] string selectedObjectName; // to see what is selected in the inspector, hopefully we can select index of the inventory slot or something like that later

    private Canvas canvas; // the new canvas we create to draw the selection marker on top
    private Canvas targetCanvas; // main ui cavas
    private RectTransform selectionRect; 
    private GameObject activeSelectionInstance;
    private bool debugWasShown = false;

    private GameObject selectedObject; // the currently selected UI object
    private RectTransform selectedRect;
    private bool hasSelection;
    private int lastClickFrame = -10;

    private readonly Vector3[] corners = new Vector3[4];
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

    // other scripts can listen to this to know what got selected (null = nothing selected)
    public event System.Action<GameObject> SelectionChanged;
    public GameObject SelectedObject => selectedObject;




    // on start we create a new canvas to draw the new sprite selection sprite over everything
    void Start()
    {
        // gameobject to hold the canvas component
        GameObject canvasSelectionObject = new GameObject("VisualSelectionCanvas");
        canvasSelectionObject.transform.SetParent(this.transform, false);

        canvas = canvasSelectionObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        // Add the CanvasScaler for responsive UI scaling
        CanvasScaler canvasScaler = canvasSelectionObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        // get the resolution of the screen and set it as the reference resolution for the CanvasScaler
        canvasScaler.referenceResolution = new Vector2(Screen.width, Screen.height);

        // The marker must never block clicks on the UI underneath it.
        // That is why there is no GraphicRaycaster here, and why the CanvasGroup doesn't block raycasts.
        CanvasGroup group = canvasSelectionObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        if (selectionSprite != null)
        {
            // we build a simple image from the sprite
            activeSelectionInstance = new GameObject("SelectionMarker", typeof(RectTransform), typeof(Image));
            activeSelectionInstance.transform.SetParent(canvas.transform, false);

            Image image = activeSelectionInstance.GetComponent<Image>();
            image.sprite = selectionSprite;
            image.type = Image.Type.Sliced; // if the sprite has 9-slice borders the corners won't stretch
            image.raycastTarget = false;
        }
        else
        {
            Debug.LogWarning("GeneralVisualSelection: assign a selectionSprite.");
            return;
        }

        selectionRect = activeSelectionInstance.GetComponent<RectTransform>();

        // anchored to the bottom left corner of the screen with the pivot in the middle,
        // so anchoredPosition = where the center of the marker is
        selectionRect.anchorMin = Vector2.zero;
        selectionRect.anchorMax = Vector2.zero;
        selectionRect.pivot = new Vector2(0.5f, 0.5f);
        selectionRect.localScale = Vector3.one;

        // Initially hide it until an element is selected
        activeSelectionInstance.SetActive(false);

    }



    private void Update()
    {
        // for debug purposes we can show the selection marker at a fixed position and size, without selecting anything
        if (debug)
        {
            ShowAtCanvasPosition(debugPosition, debugSize);
            debugWasShown = true;
            return;
        }
        else if (debugWasShown)
        {
            Hide();
            debugWasShown = false;
        }

        if (Mouse.current != null)
        {
            // buttons usually fire on release, so we remember both press and release
            if (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.leftButton.wasReleasedThisFrame)
                lastClickFrame = Time.frameCount;

            if (Mouse.current.leftButton.wasPressedThisFrame)
                DetectAndSelectUIElement();
        }
    }


    // LateUpdate so we follow the object after clicked, for example if clikcing a button removes that button
    private void LateUpdate()
    {
        if (debug || selectionRect == null)
            return;

        // nothing selected, or the selected object was destroyed
        if (selectedObject == null)
        {
            if (hasSelection)
            {
                //Debug.Log("GeneralVisualSelection: selected object was destroyed, clearing selection.");
                ClearSelection();
            }
            return;
        }

        if (!selectedObject.activeInHierarchy)
        {
            // seeds in the inventory stay selected when the inventory panel closes, so we can keep planting
            // (includeInactive has to be true, because the panel is hidden when we check this)
            bool isInventorySeed = selectedObject.GetComponentInParent<SeedDropdownUI>(true) != null;
            bool hiddenByClick = !selectedObject.activeSelf && Time.frameCount <= lastClickFrame + 1;

            // everything else (like the terraform button) gets deselected when it disappears,
            // no matter if the object itself or one of its parents was switched off
            if (!isInventorySeed || hiddenByClick)
            {
                //Debug.Log($"GeneralVisualSelection: '{selectedObject.name}' disappeared, clearing selection.");
                ClearSelection();
                return;
            }

            // the inventory panel got closed, we keep the selection but hide the marker
            Hide();
            return;
        }

        PositionSelectionOverElement(selectedRect);
    }



    void FindTargetCanvas()
    {
        GameObject found = GameObject.Find(targetCanvasName); // has to be active
        if (found != null)
        {
            targetCanvas = found.GetComponent<Canvas>();
        }
    }


    // check what UI object is under the mouse, and if it's inside our target canvas we select it
    void DetectAndSelectUIElement()
    {
        if (EventSystem.current == null)
            return;

        // ask the EventSystem what UI is under the mouse
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };

        raycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, raycastResults);

        if (raycastResults.Count == 0)
            return; // clicked on nothing in the UI

        // we only look at the top most thing that was clicked
        GameObject clicked = raycastResults[0].gameObject;
        //Debug.Log($"GeneralVisualSelection: clicked '{clicked.name}'");

        // walk up from what we clicked until we find something tagged as selectable
        GameObject selectable = FindSelectableParent(clicked);
        if (selectable == null)
        {
            //Debug.Log($"GeneralVisualSelection: clicked '{clicked.name}', but nothing above it has the tag '{selectableTag}'.");
            return; // clicked UI that isn't selectable, keep the current selection
        }

        // clicking the already selected object again deselects it
        if (selectable == selectedObject)
            ClearSelection();
        else
            SelectObject(selectable);
    }


    GameObject FindSelectableParent(GameObject start)
    {
        Transform transform = start.transform;
        while (transform != null)
        {
            if (transform.CompareTag(selectableTag))
                return transform.gameObject;
            transform = transform.parent;
        }
        return null;
    }



    // save the object and put the marker on it
    public void SelectObject(GameObject target)
    {
        RectTransform rect = target != null ? target.GetComponent<RectTransform>() : null;
        if (rect == null)
        {
            ClearSelection();
            return;
        }

        selectedObject = target;
        selectedRect = rect;
        hasSelection = true;
        selectedObjectName = target.name;

        PositionSelectionOverElement(selectedRect);
        SelectionChanged?.Invoke(selectedObject);
    }


    // moves the marker to a new object that replaces the old one, for example when the inventory rebuilds its seeds
    // SelectionChanged is not called, because it's still the same thing that is selected
    public void ReplaceSelectedObject(GameObject newObject)
    {
        if (newObject == null)
        {
            return;
        }

        RectTransform newRect = newObject.GetComponent<RectTransform>();
        if (newRect == null)
        {
            return;
        }

        selectedObject = newObject;
        selectedRect = newRect;
        hasSelection = true;
        selectedObjectName = newObject.name;
    }


    public void ClearSelection()
    {
        selectedObject = null;
        selectedRect = null;
        hasSelection = false;
        selectedObjectName = "";

        Hide();
        SelectionChanged?.Invoke(null);
    }


    // show the marker at a fixed position, in canvas units
    void ShowAtCanvasPosition(Vector2 position, Vector2 size)
    {
        if (selectionRect == null)
            return;

        activeSelectionInstance.SetActive(true);

        selectionRect.anchoredPosition = position;
        selectionRect.sizeDelta = size;
    }


    public void Hide()
    {
        if (activeSelectionInstance != null)
        {
            activeSelectionInstance.SetActive(false);
        }
    }


    // call this with any UI element and the marker will cover it
    public void PositionSelectionOverElement(RectTransform target)
    {
        if (selectionRect == null || target == null)
            return;

       

        // if the target is in a camera canvas we need that camera to get the screen position
        Camera targetCamera = null;
        Canvas parentCanvas = target.GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            parentCanvas = parentCanvas.rootCanvas;
            if (parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                targetCamera = parentCanvas.worldCamera;
            }
        }

        // the bottom left and top right corner of what the marker should cover
        Vector3 bottomLeft;
        Vector3 topRight;
        Vector2 padding = Vector2.zero;

        TMP_Text buttonText = FindTextToSelect(target);
        if (buttonText != null)
        {
            // cover the text, since it can be bigger than the button
            Bounds textBounds = buttonText.textBounds;
            bottomLeft = buttonText.transform.TransformPoint(textBounds.min);
            topRight = buttonText.transform.TransformPoint(textBounds.max);
            padding = textPadding;
        }
        else
        {
            // cover the whole object
            target.GetWorldCorners(corners);
            bottomLeft = corners[0];
            topRight = corners[2];
        }

        // convert the corners to screen pixels
        Vector2 min = RectTransformUtility.WorldToScreenPoint(targetCamera, bottomLeft);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(targetCamera, topRight);

        float scale = canvas.scaleFactor;

        activeSelectionInstance.SetActive(true);
        selectionRect.anchoredPosition = ((min + max) * 0.5f) / scale;
        selectionRect.sizeDelta = (max - min) / scale + padding * 2f;
    }


    // returns the text the marker should cover, or null if it should cover the whole object instead
    private TMP_Text FindTextToSelect(RectTransform target)
    {
        // only buttons, and not the seeds in the inventory because they should be marked around their icon
        Button button = target.GetComponent<Button>();
        SeedDropdownUI seedDropdown = target.GetComponentInParent<SeedDropdownUI>(true);
        if (button == null || seedDropdown != null)
        {
            return null;
        }

        // if we can see the button's background, the marker should go around the background
        Image background = target.GetComponent<Image>();
        if (background != null && background.enabled && background.color.a > 0f)
        {
            return null;
        }

        // only look at the objects directly under the button, and not deeper
        // the whole inventory is inside the inventory button, so otherwise we would find the text on a seed
        foreach (Transform child in target)
        {
            TMP_Text text = child.GetComponent<TMP_Text>();
            if (text == null || !child.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(text.text))
            {
                return text;
            }
        }

        // the button has no text
        return null;
    }

}