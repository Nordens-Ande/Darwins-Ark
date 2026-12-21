using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts.Environment;

/// <summary>
/// Puts the Plant Biome Blend shader on a plant: the root takes the color of the ground,
/// and the plant sags and loses its color when it is wilted.
/// </summary>
public class PlantWilt : MonoBehaviour
{
    private const float secondsToWilt = 2f;

    private static readonly int wiltId = Shader.PropertyToID("_Wilt");
    private static readonly int baseId = Shader.PropertyToID("_PlantBase");
    private static readonly int heightId = Shader.PropertyToID("_PlantHeight");
    private static readonly int radiusId = Shader.PropertyToID("_PlantRadius");
    private static readonly int groundColorId = Shader.PropertyToID("_GroundColor");

    private static Shader plantShader;

    // one copy per original material, shared by all plants
    private static readonly Dictionary<Material, Material> wiltMaterials = new Dictionary<Material, Material>();

    private Plant plant;
    private Vector4 groundColor;
    private float target = 0f;
    private float amount = 0f;
    private float height = 1f;
    private float radius = 0.5f;
    private Vector3 appliedPosition;

    private Renderer[] renderers = new Renderer[0];
    private Material[][] healthyMaterials;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        plant = GetComponent<Plant>();
        // loaded from a Resources folder, so it doesn't have to be assigned and is included in builds
        if (plantShader == null) plantShader = Resources.Load<Shader>("PlantBiomeBlend");
    }

    public void SetWilted(bool wilted)
    {
        target = wilted ? 1f : 0f;
    }

    // call this every time the plant gets a new model, like when it grows
    public void SetModel(GameObject model)
    {
        renderers = model != null ? model.GetComponentsInChildren<MeshRenderer>() : new Renderer[0];
        healthyMaterials = new Material[renderers.Length][];

        // measure the model so small and big plants sag equally much
        Vector3 basePos = transform.position;
        height = 0.001f;
        radius = 0.001f;
        for (int i = 0; i < renderers.Length; i++)
        {
            healthyMaterials[i] = renderers[i].sharedMaterials;

            Bounds bounds = renderers[i].bounds;
            height = Mathf.Max(height, bounds.max.y - basePos.y);
            radius = Mathf.Max(radius,
                Mathf.Abs(bounds.min.x - basePos.x), Mathf.Abs(bounds.max.x - basePos.x),
                Mathf.Abs(bounds.min.z - basePos.z), Mathf.Abs(bounds.max.z - basePos.z));
        }

        if (plantShader != null) SwapMaterials();

        groundColor = GetGroundColor();
        Apply();
    }

    // LateUpdate, so the plant has already been moved this frame if its tile changed height
    private void LateUpdate()
    {
        float previous = amount;
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / secondsToWilt);

        // the ground color changes while a biome spreads, so it is read every frame
        Vector4 previousColor = groundColor;
        groundColor = GetGroundColor();

        if (amount != previous || groundColor != previousColor || transform.position != appliedPosition)
        {
            Apply();
        }
    }

    // average vertex color of the tile the plant stands on, which is what the ground is drawn with
    private Vector4 GetGroundColor()
    {
        Tile tile = plant != null ? plant.CurrentTile : null;
        if (tile == null || TileManager.Instance == null) return Vector4.zero;

        Chunk chunk = TileManager.Instance.GetChunk(tile.GridPosition.x, tile.GridPosition.y);
        if (chunk == null || chunk.colors == null) return Vector4.zero;

        int start = tile.VertexStartIndex;
        int end = Mathf.Min(tile.VertexEndIndex, chunk.colors.Count);
        if (start < 0 || end <= start) return Vector4.zero;

        Vector4 sum = Vector4.zero;
        for (int i = start; i < end; i++)
        {
            sum += (Vector4)chunk.colors[i];
        }

        sum /= end - start;
        sum.w = 1f;
        return sum;
    }

    private void Apply()
    {
        if (plantShader == null) return;

        if (block == null) block = new MaterialPropertyBlock();
        // amount counts up evenly, the smoothstep makes the plant ease in and out
        block.SetFloat(wiltId, Mathf.SmoothStep(0f, 1f, amount));
        appliedPosition = transform.position;
        block.SetVector(baseId, appliedPosition);
        block.SetFloat(heightId, height);
        block.SetFloat(radiusId, radius);
        // as a vector and not a color, the ground's vertex colors aren't color space converted either
        block.SetVector(groundColorId, groundColor);

        foreach (Renderer rend in renderers)
        {
            if (rend != null) rend.SetPropertyBlock(block);
        }
    }

    private void SwapMaterials()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Material[] materials = new Material[healthyMaterials[i].Length];
            for (int j = 0; j < materials.Length; j++)
            {
                materials[j] = GetPlantMaterial(healthyMaterials[i][j]);
            }
            renderers[i].sharedMaterials = materials;
        }
    }

    private Material GetPlantMaterial(Material source)
    {
        if (source == null) return null;

        if (!wiltMaterials.TryGetValue(source, out Material material) || material == null)
        {
            // copying keeps the color and texture of the original
            material = new Material(source) { shader = plantShader, name = source.name + " (plant)" };
            wiltMaterials[source] = material;
        }
        else
        {
            // mutations can recolor the original after the copy was made
            material.CopyPropertiesFromMaterial(source);
            // the copy above also brings the original shader back, so the plant shader has to be set again
            material.shader = plantShader;
        }
        return material;
    }
}
