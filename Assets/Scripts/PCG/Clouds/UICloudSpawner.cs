using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UICloudSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Material cloudMaterial;
    [SerializeField] private RectTransform cloudLayer;

    [Header("What To Decorate")]
    [SerializeField] private bool decorateButtons = true;
    [SerializeField] private bool decoratePanels = true;

    [Tooltip("Makes panel images invisible so the clouds are the background")]
    [SerializeField] private bool hidePanelBackground = true;

    [Tooltip("Objects containing this word are considered panels.")]
    [SerializeField] private string panelNameContains = "Panel";

    [Header("Panel Detection")]
    [SerializeField]
    private Vector2 minimumPanelSize =
        new Vector2(100f, 60f);

    [Header("Edge Puffs")]
    [Tooltip("Height of the bumps around the edge. Shrinks on small elements.")]
    [SerializeField] private float edgePuffSize = 70f;

    [Tooltip("Distance between bumps relative to their size. Higher = more separate bumps")]
    [Range(0.3f, 0.9f)]
    [SerializeField] private float edgeSpacing = 0.6f;

    [Tooltip("How far outside the edge the bumps are centered, relative to their size")]
    [Range(0f, 0.5f)]
    [SerializeField] private float edgeOutset = 0.1f;

    [Header("Fill")]
    [Tooltip("Height of the clouds covering the inside")]
    [SerializeField] private float fillPuffSize = 160f;

    [Header("Cloud Look")]
    [Tooltip("Width of a cloud compared to its height")]
    [Range(0.5f, 3f)]
    [SerializeField] private float cloudAspectRatio = 1.3f;

    [Range(0f, 0.4f)]
    [SerializeField] private float sizeVariation = 0.15f;

    [Tooltip("How much of its rectangle the shader actually fills")]
    [Range(0.3f, 1f)]
    [SerializeField] private float visibleFraction = 0.75f;

    [Tooltip("Number of different cloud shapes shared by all clouds")]
    [SerializeField] private int shapeVariants = 8;

    private const float MinPuffSize = 24f;

    private int lastScreenWidth;
    private int lastScreenHeight;

    private bool regenerateRequested;

    private readonly List<Material> edgeMaterials =
        new List<Material>();

    private readonly List<Material> fillMaterials =
        new List<Material>();

    private readonly List<CloudDecoration> decorations =
        new List<CloudDecoration>();


    private class CloudDecoration
    {
        public RectTransform target;
        public RectTransform sortingTarget;
        public RectTransform cloudGroup;
    }


    private void Start()
    {
        GenerateAllClouds();

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }


    private void LateUpdate()
    {
        if (regenerateRequested)
        {
            regenerateRequested = false;

            Canvas.ForceUpdateCanvases();
            RegenerateClouds();
            return;
        }

        //bool resolutionChanged = HasResolutionChanged();

        // the window was resized, so rebuild the clouds next frame when the UI has its new size
        if (HasResolutionChanged())
        {
            RequestRegenerate();
            return;
        }

        foreach (CloudDecoration decoration in decorations)
        {
            if (decoration.cloudGroup == null)
            {
                continue;
            }

            // the object the clouds belong to has been destroyed, so hide its clouds
            if (decoration.target == null || decoration.sortingTarget == null)
            {
                decoration.cloudGroup.gameObject.SetActive(false);
                continue;
            }

            //if (resolutionChanged)
            //{
            //    UpdateCloudGroupPosition(decoration);
            //}

            bool shouldBeVisible =
                decoration.target.gameObject.activeInHierarchy &&
                decoration.sortingTarget.gameObject.activeInHierarchy;

            if (decoration.cloudGroup.gameObject.activeSelf != shouldBeVisible)
            {
                decoration.cloudGroup.gameObject.SetActive(
                    shouldBeVisible
                );
            }
        }
    }

    public void RequestRegenerate()
    {
        regenerateRequested = true;
    }

    public void RegenerateClouds()
    {
        ClearGeneratedClouds();

        Canvas.ForceUpdateCanvases();

        GenerateAllClouds();

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
    }

    private void GenerateAllClouds()
    {
        CreateMaterials();

        // Layout groups need to have sized their children first
        Canvas.ForceUpdateCanvases();

        if (decoratePanels)
        {
            SpawnCloudsForPanels();
        }

        if (decorateButtons)
        {
            SpawnCloudsForButtons();
        }
    }

    private void ClearGeneratedClouds()
    {
        foreach (CloudDecoration decoration in decorations)
        {
            if (decoration.cloudGroup != null)
            {
                Destroy(decoration.cloudGroup.gameObject);
            }
        }

        decorations.Clear();

        foreach (Material material in edgeMaterials)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }

        edgeMaterials.Clear();

        foreach (Material material in fillMaterials)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }

        fillMaterials.Clear();
    }

    private void CreateMaterials()
    {
        for (int i = 0; i < Mathf.Max(1, shapeVariants); i++)
        {
            Material edge = new Material(cloudMaterial);
            edge.SetFloat("_Seed", UnityEngine.Random.Range(0f, 1000f));
            edgeMaterials.Add(edge);

            // No shading inside, so the fill reads as one surface
            Material fill = new Material(edge);
            fill.SetFloat("_ShadowStrength", 0f);
            fillMaterials.Add(fill);
        }
    }
    // -------------------------------------------------------
    // BUTTONS
    // -------------------------------------------------------

    private void SpawnCloudsForButtons()
    {
        Button[] buttons =
            GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            RectTransform target =
                button.GetComponent<RectTransform>();

            if (target == null)
                continue;

            RectTransform sortingTarget =
                FindCorrectSortingTarget(target);

            CreateCloudsForTarget(
                target,
                sortingTarget
            );
        }
    }


    // -------------------------------------------------------
    // PANELS
    // -------------------------------------------------------

    private void SpawnCloudsForPanels()
    {

        Image[] images =
            GetComponentsInChildren<Image>(true);

        foreach (Image image in images)
        {

            // Buttons are handled separately
            if (image.GetComponent<Button>() != null)
                continue;

            RectTransform target =
                image.rectTransform;

            if (target == null)
                continue;

            bool looksLikePanel =
                image.gameObject.name.IndexOf(
                    panelNameContains,
                    StringComparison.OrdinalIgnoreCase
                ) >= 0;

            if (!looksLikePanel)
                continue;

            CreateCloudsForTarget(
                target,
                target
            );

            if (hidePanelBackground)
            {
                Color color = image.color;
                color.a = 0f;
                image.color = color;
            }
        }
       
    }


    // -------------------------------------------------------
    // FIND WHAT CLOUDS MUST BE BEHIND
    // -------------------------------------------------------

    private RectTransform FindCorrectSortingTarget(
        RectTransform target)
    {
        Transform current =
            target.parent;

        while (current != null &&
               current != transform)
        {
            RectTransform currentRect =
                current as RectTransform;

            Image image =
                current.GetComponent<Image>();

            if (currentRect != null &&
                image != null)
            {
                bool looksLikePanel =
                    current.name.IndexOf(
                        panelNameContains,
                        StringComparison.OrdinalIgnoreCase
                    ) >= 0;

                if (looksLikePanel)
                {
                    return currentRect;
                }
            }

            current =
                current.parent;
        }

        // No panel found.
        // Put clouds directly behind button.
        return target;
    }


    // -------------------------------------------------------
    // CREATE CLOUD GROUP
    // -------------------------------------------------------

    private void CreateCloudsForTarget(
    RectTransform target,
    RectTransform sortingTarget)
    {
        if (target == null || cloudLayer == null)
            return;

        GameObject cloudGroupObject =
            new GameObject(
                target.name + "_Clouds",
                typeof(RectTransform),
                typeof(LayoutElement)
            );

        cloudGroupObject
            .GetComponent<LayoutElement>()
            .ignoreLayout = true;

        RectTransform cloudGroup =
            cloudGroupObject.GetComponent<RectTransform>();

        cloudGroup.SetParent(cloudLayer, false);

        // Match the civibility of the UI object immediately
        bool shouldBeVisible =
            target.gameObject.activeInHierarchy &&
            sortingTarget.gameObject.activeInHierarchy;

        cloudGroup.anchorMin =
            new Vector2(0.5f, 0.5f);

        cloudGroup.anchorMax =
            new Vector2(0.5f, 0.5f);

        cloudGroup.pivot =
            new Vector2(0.5f, 0.5f);

        Bounds bounds =
            RectTransformUtility.CalculateRelativeRectTransformBounds(
                cloudLayer,
                target
            );

        cloudGroup.localPosition =
            new Vector3(
                bounds.center.x,
                bounds.center.y,
                0f
            );

        cloudGroup.sizeDelta =
            bounds.size;

        CloudDecoration decoration =
            new CloudDecoration
            {
                target = target,
                sortingTarget = sortingTarget,
                cloudGroup = cloudGroup
            };

        decorations.Add(decoration);

        SpawnClouds(cloudGroup);

        cloudGroupObject.SetActive(shouldBeVisible);
    }




    // -------------------------------------------------------
    // CORRECT UI POSITION
    // -------------------------------------------------------

    // old way: only moved the clouds on resize, replaced by RequestRegenerate() in LateUpdate
    //private void UpdateCloudGroupPosition(
    //    CloudDecoration decoration)
    //{
    //    RectTransform parent =
    //        decoration.cloudGroup.parent as RectTransform;

    //    if (parent == null)
    //        return;

    //    Bounds bounds =
    //        RectTransformUtility.CalculateRelativeRectTransformBounds(
    //            parent,
    //            decoration.target
    //        );

    //    decoration.cloudGroup.localPosition =
    //        new Vector3(
    //            bounds.center.x,
    //            bounds.center.y,
    //            0f
    //        );

    //    decoration.cloudGroup.sizeDelta =
    //        new Vector2(
    //            bounds.size.x,
    //            bounds.size.y
    //        );
    //}


    // -------------------------------------------------------
    // CLOUD COUNT
    // -------------------------------------------------------

    // -------------------------------------------------------
    // PLACEMENT
    // -------------------------------------------------------

    private void SpawnClouds(RectTransform cloudGroup)
    {
        Vector2 size = cloudGroup.rect.size;
        float shortSide = Mathf.Min(size.x, size.y);

        float edgePuff =
            Mathf.Min(edgePuffSize, Mathf.Max(MinPuffSize, shortSide * 0.8f));

        float fillPuff =
            Mathf.Min(fillPuffSize, Mathf.Max(MinPuffSize, shortSide));

        // Edge first, so the fill covers the inner half of the bumps
        SpawnEdgeClouds(cloudGroup, size, edgePuff);
        SpawnFillClouds(cloudGroup, size, edgePuff, fillPuff);
    }

    private void SpawnEdgeClouds(
        RectTransform cloudGroup,
        Vector2 size,
        float puff)
    {
        float outset = puff * edgeOutset;
        Vector2 half = size * 0.5f + new Vector2(outset, outset);

        Vector2[] corners =
        {
            new Vector2(-half.x, half.y),
            new Vector2(half.x, half.y),
            new Vector2(half.x, -half.y),
            new Vector2(-half.x, -half.y)
        };

        var puffs = new List<(Vector2 position, float height)>();

        for (int side = 0; side < 4; side++)
        {
            Vector2 from = corners[side];
            Vector2 to = corners[(side + 1) % 4];

            // Sides 0 and 2 are horizontal, where clouds are wider
            float step =
                puff * edgeSpacing * (side % 2 == 0 ? cloudAspectRatio : 1f);

            int count =
                Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / step));

            // Starts on a corner, the next side places the other corner
            for (int i = 0; i < count; i++)
            {
                // Alternating big and small bumps gives a cloud outline
                float height =
                    puff * (i % 2 == 0 ? 1.15f : 0.9f) * RandomScale();

                puffs.Add((Vector2.Lerp(from, to, i / (float)count), height));
            }
        }

        // Top to bottom, so lower bumps overlap the shading of upper ones
        puffs.Sort((a, b) => b.position.y.CompareTo(a.position.y));

        foreach (var cloud in puffs)
        {
            CreateCloud(
                cloudGroup,
                "EdgeCloud",
                edgeMaterials,
                cloud.position,
                cloud.height
            );
        }
    }


    private void SpawnFillClouds(
         RectTransform cloudGroup,
         Vector2 size,
         float edgePuff,
         float fillPuff)
    {
        // Keeps the fill from reaching far past the edge and hiding the bumps
        float overhang = edgePuff * 0.2f;

        float areaWidth =
            Mathf.Max(0f, size.x - fillPuff * cloudAspectRatio + overhang * 2f);

        float areaHeight =
            Mathf.Max(0f, size.y - fillPuff + overhang * 2f);

        // Spacing below the cloud size, so neighbours overlap without gaps
        int columns =
            Mathf.CeilToInt(areaWidth / (fillPuff * cloudAspectRatio * 0.6f)) + 1;

        int rows =
            Mathf.CeilToInt(areaHeight / (fillPuff * 0.6f)) + 1;

        float jitter = fillPuff * 0.04f;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Vector2 position = new Vector2(
                    GridPosition(column, columns, areaWidth),
                    GridPosition(row, rows, areaHeight)
                );

                position +=
                    UnityEngine.Random.insideUnitCircle * jitter;

                CreateCloud(
                    cloudGroup,
                    "FillCloud",
                    fillMaterials,
                    position,
                    fillPuff * RandomScale()
                );
            }
        }
    }


    private static float GridPosition(int index, int count, float length)
    {
        if (count <= 1)
            return 0f;

        return Mathf.Lerp(-length * 0.5f, length * 0.5f, index / (count - 1f));
    }


    private float RandomScale()
    {
        return UnityEngine.Random.Range(1f - sizeVariation, 1f + sizeVariation);
    }


    private void CreateCloud(
        RectTransform cloudGroup,
        string cloudName,
        List<Material> materials,
        Vector2 position,
        float visibleHeight)
    {
        GameObject cloud =
            new GameObject(
                cloudName,
                typeof(RectTransform),
                typeof(RawImage)
            );

        RectTransform cloudRect =
            cloud.GetComponent<RectTransform>();

        cloudRect.SetParent(cloudGroup, false);

        cloudRect.anchorMin = new Vector2(0.5f, 0.5f);
        cloudRect.anchorMax = new Vector2(0.5f, 0.5f);
        cloudRect.pivot = new Vector2(0.5f, 0.5f);
        cloudRect.anchoredPosition = position;

        // The rectangle is larger than the cloud drawn inside it
        float height = visibleHeight / visibleFraction;

        cloudRect.sizeDelta =
            new Vector2(height * cloudAspectRatio, height);

        RawImage image =
            cloud.GetComponent<RawImage>();

        image.raycastTarget = false;

        image.material =
            materials[UnityEngine.Random.Range(0, materials.Count)];

        // Mirroring doubles the number of shapes
        if (UnityEngine.Random.value < 0.5f)
        {
            image.uvRect = new Rect(1f, 0f, -1f, 1f);
        }
    }


    private void OnDestroy()
    {
        foreach (Material material in edgeMaterials)
        {
            Destroy(material);
        }

        foreach (Material material in fillMaterials)
        {
            Destroy(material);
        }
    }

    private bool HasResolutionChanged()
    {
        if (Screen.width == lastScreenWidth && Screen.height == lastScreenHeight)
        {
            return false;
        }

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        return true;
    }
}
