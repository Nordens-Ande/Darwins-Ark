using UnityEngine;
using UnityEngine.UI;
using Assets.Scripts.Environment;

public class SliderBiomeChangerUI : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private bool countDown = false;
    private Image fillImage; // the color of the fill area of the slider

    void Start()
    {
        if (slider == null)
        {
            slider = GetComponentInChildren<Slider>(true);
        }

        if (slider == null)
        {
            Debug.LogWarning("SliderBiomeChangerUI: no Slider found in children", this);
            enabled = false;
            return;
        }

       
        slider.interactable = false; // Display only, cannot be interacted with
        slider.transition = Selectable.Transition.None; // stops it greying out
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        if (slider.handleRect != null)
        {
            slider.handleRect.gameObject.SetActive(false); // hide the knob
        }

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        if (slider.fillRect != null)
        {
            fillImage = slider.fillRect.GetComponent(typeof(Image)) as Image;
        }
    }

    void Update()
    {
        BiomeManager biomeManager = BiomeManager.Instance;
        if (biomeManager == null) return;

        float progress;
        if (biomeManager.IsTransitioning)
        {
            progress = 1f; // stays full while the biome spreads
        }
        else
        {
            progress = Mathf.Clamp01(biomeManager.TimerSeconds / biomeManager.CurrentIntervalSeconds);
        }

        // If countDown is true, the slider will fill from right to left (1 to 0), otherwise it fills from left to right (0 to 1)
        slider.value = countDown ? 1f - progress : progress;
        if (fillImage != null) fillImage.color = biomeManager.NextBiomeColor;
    }
}