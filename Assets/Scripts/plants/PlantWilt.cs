using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes a plant sag and lose its color when it is wilted, using the Plant Wilt shader.
/// Healthy plants keep their normal materials.
/// </summary>
public class PlantWilt : MonoBehaviour
{
    private const float secondsToWilt = 2f;

    private static readonly int wiltId = Shader.PropertyToID("_Wilt");
    private static readonly int baseId = Shader.PropertyToID("_PlantBase");
    private static readonly int heightId = Shader.PropertyToID("_PlantHeight");
    private static readonly int radiusId = Shader.PropertyToID("_PlantRadius");

    // one wilting copy per original material, shared by all plants
    private static readonly Dictionary<Material, Material> wiltMaterials = new Dictionary<Material, Material>();

    private Shader wiltShader;
    private float target = 0f;
    private float amount = 0f;
    private float height = 1f;
    private float radius = 0.5f;
    private Vector3 appliedPosition;

    private Renderer[] renderers = new Renderer[0];
    private Material[][] healthyMaterials;
    private bool usingWiltMaterials = false;
    private MaterialPropertyBlock block;

    public void SetWilted(bool wilted, Shader shader)
    {
        wiltShader = shader;
        target = wilted && shader != null ? 1f : 0f;
        enabled = true;
    }

    // call this every time the plant gets a new model, like when it grows
    public void SetModel(GameObject model)
    {
        renderers = model != null ? model.GetComponentsInChildren<MeshRenderer>() : new Renderer[0];
        healthyMaterials = new Material[renderers.Length][];
        usingWiltMaterials = false;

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

        Apply();
    }

    // LateUpdate, so the plant has already been moved this frame if its tile changed height
    private void LateUpdate()
    {
        float previous = amount;
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / secondsToWilt);

        // the shader needs the plant's position, so a wilted plant has to update when it moves
        if (amount != previous || (amount > 0f && transform.position != appliedPosition))
        {
            Apply();
        }

        // a healthy plant has nothing to do until the water state changes again
        if (amount == 0f && target == 0f) enabled = false;
    }

    private void Apply()
    {
        bool wilting = amount > 0f && wiltShader != null;

        if (wilting != usingWiltMaterials)
        {
            SwapMaterials(wilting);
        }

        if (!wilting) return;

        if (block == null) block = new MaterialPropertyBlock();
        // amount counts up evenly, the smoothstep makes the plant ease in and out
        block.SetFloat(wiltId, Mathf.SmoothStep(0f, 1f, amount));
        appliedPosition = transform.position;
        block.SetVector(baseId, appliedPosition);
        block.SetFloat(heightId, height);
        block.SetFloat(radiusId, radius);

        foreach (Renderer rend in renderers)
        {
            if (rend != null) rend.SetPropertyBlock(block);
        }
    }

    private void SwapMaterials(bool wilting)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            if (wilting)
            {
                Material[] materials = new Material[healthyMaterials[i].Length];
                for (int j = 0; j < materials.Length; j++)
                {
                    materials[j] = GetWiltMaterial(healthyMaterials[i][j]);
                }
                renderers[i].sharedMaterials = materials;
            }
            else
            {
                renderers[i].sharedMaterials = healthyMaterials[i];
                renderers[i].SetPropertyBlock(null);
            }
        }

        usingWiltMaterials = wilting;
    }

    private Material GetWiltMaterial(Material source)
    {
        if (source == null) return null;

        if (!wiltMaterials.TryGetValue(source, out Material material) || material == null)
        {
            // copying keeps the color and texture of the original
            material = new Material(source) { shader = wiltShader, name = source.name + " (wilt)" };
            wiltMaterials[source] = material;
        }
        return material;
    }
}
