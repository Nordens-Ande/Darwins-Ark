using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SeedEntryUI : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text amountText;

    public void Setup(
        InventorySlot slot)
    {
        icon.sprite = slot.seed.Icon;

        amountText.text =
            "x" + slot.count;

        if (!slot.seed.IsMutated || slot.seed.Mutations == null || slot.seed.Mutations.Count == 0)
        {
            nameText.text =
                "Normal " + slot.seed.SeedName;

            icon.color = Color.white;

            return;
        }
        else
        {
            SO_PlantMutations mutations = slot.seed.Mutations[0];

            nameText.text = mutations.MutationName + " " + slot.seed.SeedName;

            icon.color = mutations.Color;
        }
            
        // Hide text by default
        nameText.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        nameText.gameObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        nameText.gameObject.SetActive(false);
    }
}
